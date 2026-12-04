Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Models

Namespace Payslips.Data

    ''' <summary>
    ''' 13th month payslip mula sa Excel: hanap ng empleyado ayon sa EmployeeNo, company header, at email log.
    ''' Walang sine-save na amount sa payroll tables (manual pa ang 13th month ngayong taon).
    ''' </summary>
    Public Class ThirteenthMonthRepository
        Inherits BaseRepository(Of ThirteenthMonthEmployeeInfo)

        ' Lahat ng hindi deleted (kasama ang Inactive/Resigned - may 13th month pa rin sila).
        Private Const EmployeesSql As String =
            "SELECT e.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo,
                    (e.LastName + ', ' + e.FirstName) AS EmployeeName,
                    p.PositionName, d.DepartmentName, b.BranchName,
                    st.SSSNo, st.PhilHealthNo, st.PagIBIGNo, st.TIN,
                    LTRIM(RTRIM(e.EmailAddress)) AS EmailAddress, e.BirthDate,
                    CAST(ISNULL(e.IsActive, 0) AS BIT) AS IsActive
             FROM tblEmployee e
                  LEFT JOIN tblEmployeeEmployment em ON em.RecordId = e.RecordId
                  LEFT JOIN tblPosition p ON p.PositionId = em.PositionId
                  LEFT JOIN tblDepartment d ON d.DepartmentId = em.DepartmentId
                  LEFT JOIN tblBranch b ON b.BranchId = em.BranchId
                  LEFT JOIN tblEmployeeStatutory st ON st.RecordId = e.RecordId
             WHERE ISNULL(e.IsDeleted, 0) = 0
               AND e.EmployeeNo IS NOT NULL"

        Private Const LastEmailSql As String =
            "SELECT x.RecordId, x.SentDate, x.IsSuccess, x.ErrorMessage
             FROM tbl13thMonthEmailLog x
             WHERE x.PayYear = @payYear
               AND x.EmailLogId = (SELECT TOP 1 y.EmailLogId FROM tbl13thMonthEmailLog y
                                   WHERE y.PayYear = x.PayYear AND y.RecordId = x.RecordId
                                   ORDER BY y.SentDate DESC, y.EmailLogId DESC)"

        Private Const InsertEmailLogSql As String =
            "INSERT INTO tbl13thMonthEmailLog
                (PayYear, RecordId, EmployeeNo, EmailAddress, ThirteenthMonth, Lwop, WithholdingTax, NetPay, PayDate,
                 IsSuccess, ErrorMessage, SourceFile, SentBy)
             VALUES
                (@PayYear, @RecordId, @EmployeeNo, @EmailAddress, @ThirteenthMonth, @Lwop, @WithholdingTax, @NetPay, @PayDate,
                 @IsSuccess, @ErrorMessage, @SourceFile, @SentBy)"

        Public Async Function GetEmployeesAsync() As Task(Of List(Of ThirteenthMonthEmployeeInfo))
            Using conn = GetConnection()
                Dim rows = Await conn.QueryAsync(Of ThirteenthMonthEmployeeInfo)(EmployeesSql)
                Return rows.ToList()
            End Using
        End Function

        Public Async Function GetLastEmailsAsync(payYear As Integer) As Task(Of List(Of ThirteenthMonthLastEmail))
            Using conn = GetConnection()
                Dim rows = Await conn.QueryAsync(Of ThirteenthMonthLastEmail)(LastEmailSql, New With {.payYear = payYear})
                Return rows.ToList()
            End Using
        End Function

        Public Async Function GetCompanyAsync() As Task(Of PayslipCompanyInfo)
            Using conn = GetConnection()
                Return Await PayslipRepository.LoadCompanyAsync(conn)
            End Using
        End Function

        Public Async Function InsertEmailLogAsync(entry As ThirteenthMonthEmailLogEntry) As Task
            If entry Is Nothing Then Return
            If entry.ErrorMessage IsNot Nothing AndAlso entry.ErrorMessage.Length > 1000 Then
                entry.ErrorMessage = entry.ErrorMessage.Substring(0, 997) & "..."
            End If
            If entry.SourceFile IsNot Nothing AndAlso entry.SourceFile.Length > 260 Then
                entry.SourceFile = entry.SourceFile.Substring(entry.SourceFile.Length - 260)
            End If
            Using conn = GetConnection()
                Await conn.ExecuteAsync(InsertEmailLogSql, entry)
            End Using
        End Function

    End Class

End Namespace
