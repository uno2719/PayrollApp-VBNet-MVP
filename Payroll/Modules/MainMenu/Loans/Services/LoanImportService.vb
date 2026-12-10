' ============================================================
' Modules/MainMenu/Loans/Services/LoanImportService.vb
' ============================================================
' D16: Loan Import - basahin -> i-validate (preview) -> i-save lahat sa isang transaction.
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Security
Imports Payroll.Loans.Data
Imports Payroll.Loans.Models

Namespace Loans.Services

    Public Class LoanImportService

        Private ReadOnly _repo As New LoanImportRepository()
        Private ReadOnly _payCycleRepo As New PayrollSettings.Data.PayCycleRepository()
        ' Compute/GenerateSchedule lang ang ginagamit dito - para iisa ang formula ng import at ng Loans screen.
        Private ReadOnly _loanService As New EmployeeLoanService(New EmployeeLoanRepository())

        Public Shared Function CanImport() As Boolean
            Return PermissionService.CanEdit(ModuleCodes.Main_Loan)
        End Function

        Public Async Function GetReferenceAsync() As Task(Of LoanImportReference)
            Dim reference = Await _repo.GetReferenceAsync()

            ' Regular na payday ng bawat cutoff - kapareho ng gagamitin ng Process (LoanDueRules).
            Dim cycles = Await _payCycleRepo.GetAllAsync()
            For Each c In reference.Cutoffs
                Dim cycleType = PayCycleChoices.Normalize(c.CycleType)
                Dim cycle = cycles.FirstOrDefault(Function(x) String.Equals(PayCycleChoices.Normalize(x.PayCycleType), cycleType, StringComparison.OrdinalIgnoreCase))
                c.RegularPayDate = LoanDueRules.RegularPayDate(New CutoffModel With {
                    .CutoffStart = c.CutoffStart, .CutoffEnd = c.CutoffEnd, .PayDate = c.PayDate}, cycle)
            Next

            Return reference
        End Function

        Public Function ReadFile(filePath As String) As LoanImportReadResult
            Return LoanImportExcel.Read(filePath)
        End Function

        Public Sub Validate(rows As List(Of LoanImportRow), reference As LoanImportReference, options As LoanImportOptions)
            LoanImportRules.Validate(rows, reference, options, _loanService)
        End Sub

        Public Async Function ImportAsync(rows As List(Of LoanImportRow)) As Task(Of Integer)

            If Not CanImport() Then
                Throw New UnauthorizedAccessException("You need Edit access to Loans to import.")
            End If

            Dim bad = rows.Where(Function(r) r.Status = LoanImportStatus.Error).Count()
            If bad > 0 Then Throw New InvalidOperationException($"{bad} row(s) have errors. Nothing was saved.")

            Dim ready = rows.Where(Function(r) r.WillImport).ToList()
            If ready.Count = 0 Then Throw New InvalidOperationException("There is nothing to import.")

            Dim userName = AppSession.CurrentUser
            Dim count = Await _repo.ImportAsync(ready, userName)

            Dim totals = LoanImportRules.Totals(ready)
            Dim details = ready.Select(Function(r) New With {
                .Row = r.RowNo, .RecordId = r.RecordId, .Code = r.LoanCode, .Balance = r.Loan.PrincipalAmount,
                .Deduction = r.Loan.TotalAmortization, .Installments = r.Installments, .First = r.FirstDate}).ToList()

            Await AuditTrail.WriteAsync(AuditModule.Loans, AuditAction.Create, "Loan", "Import from Excel",
                                        $"Imported {count} loan(s) of {totals.Employees} employee(s): balance {totals.Balance:N2}, per payday {totals.Deduction:N2}",
                                        details, userName)
            Return count
        End Function

    End Class

End Namespace
