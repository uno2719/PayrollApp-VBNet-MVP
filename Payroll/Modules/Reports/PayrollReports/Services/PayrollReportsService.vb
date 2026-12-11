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

        Public Async Function BuildRemittanceAsync(month As RemittanceMonthModel, previous As RemittanceMonthModel,
                                                   options As RemittanceOptions) As Task(Of RemittanceReport) _
            Implements IPayrollReportsService.BuildRemittanceAsync

            Dim src = Await _repo.LoadRemittanceSourceAsync(month, previous)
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

        ' =============================================
        ' WITHHOLDING TAX ON COMPENSATION (D15)
        ' =============================================

        Public Async Function BuildWithholdingTaxAsync(allMonths As IList(Of RemittanceMonthModel), selected As RemittanceMonthModel,
                                                       options As WithholdingTaxOptions) As Task(Of WithholdingTaxReport) _
            Implements IPayrollReportsService.BuildWithholdingTaxAsync

            If options Is Nothing Then options = New WithholdingTaxOptions()
            Dim months = WithholdingTaxBuilder.MonthsFor(allMonths, selected, options.YearToDate)
            Dim src = Await _repo.LoadWithholdingTaxSourceAsync(months)
            Return Await Task.Run(Function() WithholdingTaxBuilder.Build(src, options))
        End Function

        Public Function ExportWithholdingTaxAsync(report As WithholdingTaxReport, path As String) As Task _
            Implements IPayrollReportsService.ExportWithholdingTaxAsync
            Return Task.Run(Sub() PayrollReportsExcel.WriteWithholdingTax(report, path))
        End Function

        ''' <summary>Hal. "WithholdingTax_2026-12_DRAFT.xlsx" o "WithholdingTax_2026-01_to_2026-12_YTD.pdf".</summary>
        Public Function WithholdingTaxFileName(report As WithholdingTaxReport, extension As String) As String _
            Implements IPayrollReportsService.WithholdingTaxFileName

            Dim ext = If(String.IsNullOrWhiteSpace(extension), ".xlsx", If(extension.StartsWith("."), extension, "." & extension))
            If report Is Nothing OrElse report.Months.Count = 0 Then Return "WithholdingTax" & ext
            Dim inv = CultureInfo.InvariantCulture
            Dim last = report.Months.Max(Function(m) m.MonthStart)
            Dim period = If(report.Options.YearToDate,
                            $"{last.Year}-01_to_{last.ToString("yyyy-MM", inv)}_YTD",
                            last.ToString("yyyy-MM", inv))
            Return SharedFileStorage.SanitizeFileName($"WithholdingTax_{period}{If(report.IsDraft, "_DRAFT", "")}{ext}")
        End Function

        ' =============================================
        ' ALPHALIST 1604-C (D18)
        ' =============================================

        Public Async Function BuildAlphalistAsync(allMonths As IList(Of RemittanceMonthModel), year As Integer,
                                                  options As AlphalistOptions) As Task(Of AlphalistReport) _
            Implements IPayrollReportsService.BuildAlphalistAsync

            If options Is Nothing Then options = New AlphalistOptions()
            options.Year = year
            Dim src = Await _repo.LoadAlphalistSourceAsync(year, AlphalistBuilder.MonthsOfYear(allMonths, year))
            Return Await Task.Run(Function() AlphalistBuilder.Build(src, options))
        End Function

        Public Function ExportAlphalistAsync(report As AlphalistReport, path As String) As Task _
            Implements IPayrollReportsService.ExportAlphalistAsync
            Return Task.Run(Sub() PayrollReportsExcel.WriteAlphalist(report, path))
        End Function

        ''' <summary>Hal. "Alphalist_1604C_2026_DRAFT.xlsx".</summary>
        Public Function AlphalistFileName(report As AlphalistReport) As String _
            Implements IPayrollReportsService.AlphalistFileName
            If report Is Nothing Then Return "Alphalist_1604C.xlsx"
            Return SharedFileStorage.SanitizeFileName($"Alphalist_1604C_{report.Year}{If(report.IsDraft, "_DRAFT", "")}.xlsx")
        End Function

        Public Function PdfFileName(excelFileName As String) As String Implements IPayrollReportsService.PdfFileName
            If String.IsNullOrWhiteSpace(excelFileName) Then Return "Report.pdf"
            Return IO.Path.ChangeExtension(excelFileName, ".pdf")
        End Function

    End Class

End Namespace
