' ============================================================
' Modules/MainMenu/Loans/Data/LoanImportRepository.vb
' ============================================================
' D16: Loan Import - reference data para sa validation, at pag-save ng LAHAT ng loan sa iisang transaction.
' ============================================================
Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Models

Namespace Loans.Data

    Public Class LoanImportRepository
        Inherits BaseRepository(Of EmployeeLoanModel)

        Private Const EmployeeSql As String =
            "SELECT e.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo,
                    LTRIM(RTRIM(e.LastName)) + ', ' + LTRIM(RTRIM(e.FirstName)) AS FullName,
                    CAST(ISNULL(e.IsActive, 0) AS BIT)  AS IsActive,
                    CAST(ISNULL(e.IsDeleted, 0) AS BIT) AS IsDeleted,
                    CAST(ISNULL(ee.PayrollFlag, 0) AS BIT) AS PayrollFlag,
                    ee.PayCycle
             FROM tblEmployee e
                  OUTER APPLY (SELECT TOP 1 x.PayrollFlag, x.PayCycle FROM tblEmployeeEarnings x WHERE x.RecordId = e.RecordId) ee
             WHERE e.EmployeeNo IS NOT NULL"

        Private Const ExistingSql As String =
            "SELECT EmployeeLoanId AS LoanId, EmployeeRecordId, LoanCode, Status
             FROM tblEmployeeLoan
             WHERE Status IN @statuses"

        Private Const CutoffSql As String =
            "SELECT CycleType, ISNULL(NULLIF(CutoffLabel, ''), CycleType) AS CutoffLabel, CutoffStart, CutoffEnd, PayDate, Status
             FROM tblCutoff
             WHERE PayDate IS NOT NULL AND Status IN @statuses"

        Public Async Function GetReferenceAsync() As Task(Of LoanImportReference)
            Dim result As New LoanImportReference()

            Using conn = GetConnection()
                result.Employees = (Await conn.QueryAsync(Of LoanImportEmployee)(EmployeeSql)).ToList()

                result.LoanCodes = (Await conn.QueryAsync(Of LoanModel)(
                    "SELECT LoanId AS Id, Code, Description, LoanType, IsActive FROM tblLoan WHERE IsActive = 1 ORDER BY Code")).ToList()

                result.ExistingLoans = (Await conn.QueryAsync(Of LoanImportExistingLoan)(ExistingSql, New With {
                    .statuses = New String() {LoanStatus.Active, LoanStatus.Inactive}})).ToList()

                ' Integer, hindi Byte(): ang Byte array ay nagiging iisang varbinary na parameter kay Dapper.
                result.Cutoffs = (Await conn.QueryAsync(Of LoanImportCutoff)(CutoffSql, New With {
                    .statuses = New Integer() {CInt(CutoffStatus.Processed), CInt(CutoffStatus.Posted), CInt(CutoffStatus.Closed)}})).ToList()
            End Using

            Return result
        End Function

        ''' <summary>Lahat o wala: kapag may pumalya kahit isang row, walang mase-save.</summary>
        Public Async Function ImportAsync(rows As List(Of LoanImportRow), userName As String) As Task(Of Integer)

            Using conn = GetConnection()
                Using tran = conn.BeginTransaction()
                    Try
                        For Each row In rows

                            ' Muling check sa loob ng transaction (baka may nag-import o nag-encode habang nakabukas ang preview).
                            ' UPDLOCK/HOLDLOCK: hindi makakalusot ang dalawang sabay na import.
                            Dim existing = Await conn.ExecuteScalarAsync(Of Integer)(
                                "SELECT COUNT(*) FROM tblEmployeeLoan WITH (UPDLOCK, HOLDLOCK)
                                 WHERE EmployeeRecordId = @recordId AND LoanCode = @loanCode AND Status = @active",
                                New With {.recordId = row.RecordId, .loanCode = row.LoanCode, .active = LoanStatus.Active}, tran)

                            If existing > 0 Then
                                Throw New InvalidOperationException(
                                    $"Row {row.RowNo}: employee {row.EmployeeNo} already has an Active {row.LoanCode} loan. Click 'Validate again'.")
                            End If

                            Dim loanId = Await conn.ExecuteScalarAsync(Of Integer)(
                                EmployeeLoanRepository.InsertLoanSql, EmployeeLoanRepository.InsertLoanParams(row.Loan, userName), tran)

                            Await EmployeeLoanRepository.InsertScheduleRowsAsync(conn, tran, loanId, row.Schedule, userName)
                        Next

                        tran.Commit()
                        Return rows.Count

                    Catch
                        tran.Rollback()
                        Throw
                    End Try
                End Using
            End Using

        End Function

    End Class

End Namespace
