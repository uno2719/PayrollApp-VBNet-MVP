' ============================================================
' GlobalShared/Logging/AuditTrail.vb
' ============================================================
' #5 AUDIT TRAIL: "sino, kailan, saan, ano ang binago" - naka-save sa dbo.tblAuditLog.
'
' Iba ito sa AppLog (file sa PC, para sa ERRORS at debugging). Ang audit ay nasa DATABASE, para sa
' mga desisyon at pagbabago na mahalaga sa pera at sa access: Process, Export, Post, rate ng employee,
' loans, statutory/tax tables, users at permissions, login.
'
' Patakaran:
'   - HINDI ito naghahagis ng exception: kapag pumalya ang pagsulat ng audit, tuloy pa rin ang trabaho ng user
'     (naka-log sa AppLog bilang Warn). Tinatawag ito PAGKATAPOS magtagumpay ang aksyon.
'   - Walang password o PIN na isinusulat dito.
'   - Ang Details ay JSON (hal. {"BasicSalary":{"Old":20000,"New":22000}}) - galing sa Changes().
'   - Sa SQL: may DENY UPDATE/DELETE sa payroll_app para hindi ito mabago mula sa app.
' ============================================================
Imports System.Reflection
Imports System.Text.Json
Imports Dapper
Imports Payroll.GlobalShared.Database

Namespace GlobalShared.Logging

    Public NotInheritable Class AuditModule
        Public Const Login As String = "Login"
        Public Const Payroll As String = "Payroll"
        Public Const Employee As String = "Employee"
        Public Const Loans As String = "Loans"
        Public Const Settings As String = "Settings"
        Public Const Users As String = "Users"
        Public Const Leave As String = "Leave"     ' D23
    End Class

    Public NotInheritable Class AuditAction
        Public Const LoginOk As String = "Login"
        Public Const LoginFailed As String = "Login failed"
        Public Const Process As String = "Process"
        Public Const Export As String = "Export"
        Public Const Post As String = "Post"
        Public Const VarianceReviewed As String = "Variance reviewed"
        Public Const Create As String = "Create"
        Public Const Update As String = "Update"
        Public Const Delete As String = "Delete"
        Public Const Activate As String = "Activate"
        Public Const Deactivate As String = "Deactivate"
        Public Const Movement As String = "Movement"
        Public Const Correction As String = "Correction"
        Public Const Payment As String = "Payment"
        Public Const PasswordReset As String = "Password reset"
        Public Const PermissionsChanged As String = "Permissions changed"
        ' #6 Effective-dated statutory/tax tables
        Public Const CopyVersion As String = "Copy version"
        Public Const ChangeVersionDate As String = "Change version date"
        ' D21 Database Backup / Restore
        Public Const Backup As String = "Backup"
        Public Const Restore As String = "Restore"
        ' D24 Leave applications
        Public Const Approve As String = "Approve"
        Public Const Reject As String = "Reject"
        Public Const Cancel As String = "Cancel"
    End Class

    ' Class (hindi Module) para HINDI kumalat ang mga pangalan (hal. Info, Compare) sa bawat file na nag-Imports.
    Public NotInheritable Class AuditTrail

        Private Sub New()
        End Sub
        Private Const InsertSql As String =
            "INSERT INTO dbo.tblAuditLog (UserName, MachineName, ModuleName, ActionName, EntityType, EntityKey, Summary, Details)
             VALUES (@UserName, @MachineName, @ModuleName, @ActionName, @EntityType, @EntityKey, @Summary, @Details)"

        ''' <summary>
        ''' Isulat ang isang audit entry. details: Nothing, String (isasave nang ganoon), o kahit anong object (gagawing JSON).
        ''' userName: Nothing = ang naka-login (AppSession.CurrentUser).
        ''' </summary>
        Public Shared Async Function WriteAsync(moduleName As String, actionName As String, entityType As String, entityKey As String,
                                         summary As String, Optional details As Object = Nothing,
                                         Optional userName As String = Nothing) As Task
            Try
                Dim detailsText As String = Nothing
                If details IsNot Nothing Then
                    detailsText = If(TypeOf details Is String, CStr(details), JsonSerializer.Serialize(details))
                End If

                Dim who = If(String.IsNullOrWhiteSpace(userName), Global.Payroll.GlobalShared.Constants.AppSession.CurrentUser, userName)

                Using conn = DbConnectionFactory.CreateConnection()
                    Await conn.OpenAsync()
                    Await conn.ExecuteAsync(InsertSql, New With {
                        .UserName = Cut(If(String.IsNullOrWhiteSpace(who), "(unknown)", who), 100),
                        .MachineName = Cut(Environment.MachineName, 100),
                        .ModuleName = Cut(moduleName, 50),
                        .ActionName = Cut(actionName, 50),
                        .EntityType = Cut(entityType, 50),
                        .EntityKey = Cut(entityKey, 100),
                        .Summary = Cut(summary, 500),
                        .Details = detailsText
                    })
                End Using
            Catch ex As Exception
                ' Hindi dapat pumalya ang trabaho ng user dahil lang sa audit.
                AppLog.Warn($"Audit write failed ({moduleName} / {actionName} / {entityType} {entityKey}): {ex.Message}", "AuditTrail")
            End Try
        End Function

        ''' <summary>
        ''' Mga property na nagbago sa pagitan ng dalawang object (simple types lang: numero, text, petsa, bool).
        ''' Resulta: {"Pangalan": {"Old": ..., "New": ...}}. Kung Nothing ang before (bagong record), lahat ng may laman ay "New".
        ''' Hindi isinasama ang mga field na mukhang password/salt/hash, at ang CreatedAt/By, UpdatedAt/By.
        ''' </summary>
        Public Shared Function Changes(before As Object, after As Object) As Dictionary(Of String, Object)
            Dim result As New Dictionary(Of String, Object)()
            If after Is Nothing Then Return result

            For Each p In after.GetType().GetProperties(BindingFlags.Public Or BindingFlags.Instance)
                If Not p.CanRead OrElse p.GetIndexParameters().Length > 0 Then Continue For
                If Not IsSimple(p.PropertyType) OrElse IsSkipped(p.Name) Then Continue For

                Dim newValue = p.GetValue(after)
                Dim oldValue As Object = Nothing
                If before IsNot Nothing Then
                    Dim bp = before.GetType().GetProperty(p.Name)
                    If bp Is Nothing OrElse Not bp.CanRead Then Continue For
                    oldValue = bp.GetValue(before)
                End If

                If Not SameValue(oldValue, newValue) Then
                    If IsMasked(p.Name) Then
                        ' Bank account / gov't ID: huling 4 na character lang ang naka-save sa audit.
                        result(p.Name) = New With {.Old = Mask(oldValue), .[New] = Mask(newValue)}
                    Else
                        result(p.Name) = New With {.Old = oldValue, .[New] = newValue}
                    End If
                End If
            Next
            Return result
        End Function

        Private Shared Function IsSimple(t As Type) As Boolean
            Dim u = If(Nullable.GetUnderlyingType(t), t)
            Return u.IsPrimitive OrElse u.IsEnum OrElse u Is GetType(String) OrElse u Is GetType(Decimal) OrElse
                   u Is GetType(DateTime) OrElse u Is GetType(Guid)
        End Function

        Private Shared Function IsMasked(name As String) As Boolean
            Dim n = name.ToLowerInvariant()
            If n.Contains("account") AndAlso Not n.Contains("name") Then Return True
            Select Case n
                Case "tin", "sssno", "pagibigno", "philhealthno"
                    Return True
            End Select
            Return False
        End Function

        Private Shared Function Mask(value As Object) As Object
            If value Is Nothing Then Return Nothing
            Dim t = value.ToString()
            If t.Length <= 4 Then Return New String("*"c, t.Length)
            Return New String("*"c, t.Length - 4) & t.Substring(t.Length - 4)
        End Function

        Private Shared Function IsSkipped(name As String) As Boolean
            Dim n = name.ToLowerInvariant()
            If n.Contains("password") OrElse n.Contains("salt") OrElse n.Contains("hash") OrElse n = "pin" Then Return True
            Select Case n
                Case "createdat", "createdby", "updatedat", "updatedby", "modifiedby", "modifieddate", "createddate"
                    Return True
            End Select
            Return False
        End Function

        Private Shared Function SameValue(a As Object, b As Object) As Boolean
            If a Is Nothing AndAlso b Is Nothing Then Return True
            ' Ang blangkong text at Nothing ay itinuturing na pareho (hal. "" -> NULL sa DB).
            If (a Is Nothing OrElse TypeOf a Is String AndAlso CStr(a) = "") AndAlso
               (b Is Nothing OrElse TypeOf b Is String AndAlso CStr(b) = "") Then Return True
            If a Is Nothing OrElse b Is Nothing Then Return False
            Return a.Equals(b)
        End Function

        Private Shared Function Cut(value As String, maxLength As Integer) As String
            If value Is Nothing Then Return Nothing
            Return If(value.Length <= maxLength, value, value.Substring(0, maxLength - 3) & "...")
        End Function

    End Class
End Namespace
