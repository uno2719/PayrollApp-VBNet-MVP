Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Logging

Namespace StatutorySettings.Services
    Public Class StatutorySettingsService
        Implements IStatutorySettingsService

        Private ReadOnly _repository As Data.IStatutorySettingsRepository

        Public Sub New(repository As Data.IStatutorySettingsRepository)
            _repository = repository
        End Sub

        Public Async Function GetAllAsync(tableName As String) As Task(Of List(Of StatutoryBracketModel)) _
            Implements IStatutorySettingsService.GetAllAsync

            Return Await _repository.GetAllAsync(tableName)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SaveAsyncCore. Itinatala ang luma at bagong halaga ng bracket.
        Public Async Function SaveAsync(tableName As String, item As StatutoryBracketModel, userName As String) As Task(Of StatutorySettingsSaveResult) _
            Implements IStatutorySettingsService.SaveAsync
            Dim before As StatutoryBracketModel = Nothing
            If item.Id > 0 Then
                before = (Await GetAllAsync(tableName)).FirstOrDefault(Function(x) x.Id = item.Id)
            End If
            Dim r = Await SaveAsyncCore(tableName, item, userName)
            If r IsNot Nothing AndAlso r.Success Then
                Dim changed = AuditTrail.Changes(before, item)
                If changed.Count > 0 Then
                    Await AuditTrail.WriteAsync(AuditModule.Settings, If(before Is Nothing, AuditAction.Create, AuditAction.Update), "Statutory bracket",
                                                $"{tableName} #{item.Id}", $"{tableName}: {item.SalaryFrom:N2} - {item.SalaryTo:N2}",
                                                changed, userName:=userName)
                End If
            End If
            Return r
        End Function

        Private Async Function SaveAsyncCore(tableName As String, item As StatutoryBracketModel, userName As String) As Task(Of StatutorySettingsSaveResult)

            If item.SalaryTo <= item.SalaryFrom Then
                Return New StatutorySettingsSaveResult With {.Success = False, .ErrorMessage = "Salary To must be greater than Salary From."}
            End If

            Dim isOverlapping = Await _repository.OverlapExistsAsync(tableName, item.SalaryFrom, item.SalaryTo, item.Id)
            If isOverlapping Then
                Return New StatutorySettingsSaveResult With {.Success = False, .ErrorMessage = "This salary range overlaps with an existing bracket."}
            End If

            If item.Id = 0 Then
                Await _repository.InsertAsync(tableName, item, userName)
            Else
                Await _repository.UpdateAsync(tableName, item, userName)
            End If

            Return New StatutorySettingsSaveResult With {.Success = True}
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SetActiveStatusAsyncCore.
        Public Async Function SetActiveStatusAsync(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean) _
            Implements IStatutorySettingsService.SetActiveStatusAsync
            Dim ok = Await SetActiveStatusAsyncCore(tableName, id, isActive, userName)
            If ok Then
                Await AuditTrail.WriteAsync(AuditModule.Settings, If(isActive, AuditAction.Activate, AuditAction.Deactivate), "Statutory bracket",
                                            $"{tableName} #{id}", If(isActive, "Set active", "Set inactive"), userName:=userName)
            End If
            Return ok
        End Function

        Private Async Function SetActiveStatusAsyncCore(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean)

            Return Await _repository.SetActiveStatusAsync(tableName, id, isActive, userName)
        End Function


        ' Totoong pagbura - admin lang at may in-use check (nasa repository/RecordDeleter).
        ' #5 Audit: wrapper lang - ang totoong logic ay nasa DeleteAsyncCore. Itinatala ang buong row na binura.
        Public Async Function DeleteAsync(tableName As String, id As Integer) As Task(Of DeleteResult) _
            Implements IStatutorySettingsService.DeleteAsync
            Dim before = (Await GetAllAsync(tableName)).FirstOrDefault(Function(x) x.Id = id)
            Dim r = Await DeleteAsyncCore(tableName, id)
            If r IsNot Nothing AndAlso r.Success Then
                Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Delete, "Statutory bracket", $"{tableName} #{id}",
                                            "Bracket deleted", AuditTrail.Changes(Nothing, before))
            End If
            Return r
        End Function

        Private Async Function DeleteAsyncCore(tableName As String, id As Integer) As Task(Of DeleteResult)

            If Not AppSession.IsAdmin Then
                Return DeleteResult.Fail("Only administrators can delete records.")
            End If

            Return Await _repository.DeleteAsync(tableName, id)
        End Function

    End Class
End Namespace