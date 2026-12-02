Imports System.Globalization
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Data

Namespace PayrollReports.Services

    ''' <summary>
    ''' D12: Payroll Register + Remittance Summary. Ang repository ang kumukuha ng data, ang mga builder ang nagkukuwenta
    ''' (pure logic, may unit tests), at ang PayrollReportsExcel ang nagsusulat ng .xlsx.
    ''' </summary>
    Public Class PayrollReportsService
        Implements IPayrollReportsService

        Private ReadOnly _repo As IPayrollReportsRepository

        Public Sub New(repo As IPayrollReportsRepository)
            _repo = repo
        End Sub

        ' =============================================
        ' PAYROLL REGISTER
        ' =============================================

        Public Function GetRegisterCutoffsAsync() As Task(Of List(Of CutoffModel)) _
            Implements IPayrollReportsService.GetRegisterCutoffsAsync
            Return _repo.GetCutoffsWithResultsAsync()
        End Function

        Public Async Function BuildRegisterAsync(cutoffIds As IList(Of Integer), options As RegisterOptions) As Task(Of RegisterTable) _
            Implements IPayrollReportsService.BuildRegisterAsync

            Dim src = Await _repo.LoadRegisterSourceAsync(cutoffIds)
            Return Await Task.Run(Function() PayrollRegisterBuilder.Build(src, options))
        End Function

        Public Function ExportRegisterAsync(table As RegisterTable, path As String) As Task _
            Implements IPayrollReportsService.ExportRegisterAsync
            Return Task.Run(Sub() PayrollReportsExcel.WriteRegister(table, path))
        End Function

        ''' <summary>Hal. "PayrollRegister_S1Dec2026_2026-12-15_DRAFT.xlsx" o "PayrollRegister_PayDate_2026-12-15.xlsx".</summary>
        Public Function RegisterFileName(table As RegisterTable) As String _
            Implements IPayrollReportsService.RegisterFileName

            If table Is Nothing OrElse table.Cutoffs.Count = 0 Then Return "PayrollRegister.xlsx"
            Dim first = table.Cutoffs(0)
            Dim payDate = If(first.PayDate.HasValue, first.PayDate.Value, first.CutoffEnd)
            Dim label = If(table.Cutoffs.Count > 1, "PayDate",
                           If(String.IsNullOrWhiteSpace(first.CutoffLabel), first.CycleType, first.CutoffLabel).Replace(" ", ""))
            Dim name = $"PayrollRegister_{label}_{payDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{If(table.Options.IncludeAllowance, "", "_NoAllowance")}{If(table.IsDraft, "_DRAFT", "")}.xlsx"
            Return SharedFileStorage.SanitizeFileName(name)
        End Function

        ' =============================================
        ' REMITTANCE SUMMARY
        ' =============================================

        Public Async Function GetRemittanceMonthsAsync() As Task(Of List(Of RemittanceMonthModel)) _
            Implements IPayrollReportsService.GetRemittanceMonthsAsync

            Dim withResults = Await _repo.GetCutoffsWithResultsAsync()
            Dim drafts = Await _repo.GetDraftCutoffsAsync()
            Return RemittanceBuilder.BuildMonths(withResults, drafts)
        End Function

        Public Async Function BuildRemittanceAsync(month As RemittanceMonthModel, options As RemittanceOptions) As Task(Of RemittanceReport) _
            Implements IPayrollReportsService.BuildRemittanceAsync

            Dim src = Await _repo.LoadRemittanceSourceAsync(month)
            Return Await Task.Run(Function() RemittanceBuilder.Build(src, options))
        End Function

        Public Function ExportRemittanceAsync(report As RemittanceReport, path As String) As Task _
            Implements IPayrollReportsService.ExportRemittanceAsync
            Return Task.Run(Sub() PayrollReportsExcel.WriteRemittance(report, path))
        End Function

        ''' <summary>Hal. "Remittance_2026-12_DRAFT.xlsx".</summary>
        Public Function RemittanceFileName(report As RemittanceReport) As String _
            Implements IPayrollReportsService.RemittanceFileName

            If report Is Nothing OrElse report.Month Is Nothing Then Return "Remittance.xlsx"
            Return $"Remittance_{report.Month.MonthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture)}{If(report.IsDraft, "_DRAFT", "")}.xlsx"
        End Function

    End Class

End Namespace
