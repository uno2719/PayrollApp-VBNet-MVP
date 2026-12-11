Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    Public Interface IPayrollReportsService

        ' ---- Payroll Register ----
        Function GetRegisterCutoffsAsync() As Task(Of List(Of CutoffModel))
        Function BuildRegisterAsync(cutoffIds As IList(Of Integer), options As RegisterOptions) As Task(Of RegisterTable)
        Function ExportRegisterAsync(table As RegisterTable, path As String) As Task
        Function RegisterFileName(table As RegisterTable) As String

        ' ---- Remittance Summary ----
        Function GetRemittanceMonthsAsync() As Task(Of List(Of RemittanceMonthModel))
        ''' <summary>D18: previous = naunang pay month (para sa Variance sheet); Nothing = walang ikukumpara.</summary>
        Function BuildRemittanceAsync(month As RemittanceMonthModel, previous As RemittanceMonthModel, options As RemittanceOptions) As Task(Of RemittanceReport)
        Function ExportRemittanceAsync(report As RemittanceReport, path As String) As Task
        Function RemittanceFileName(report As RemittanceReport) As String

        ' ---- Withholding Tax on Compensation (D15) ----
        Function BuildWithholdingTaxAsync(allMonths As IList(Of RemittanceMonthModel), selected As RemittanceMonthModel,
                                          options As WithholdingTaxOptions) As Task(Of WithholdingTaxReport)
        Function ExportWithholdingTaxAsync(report As WithholdingTaxReport, path As String) As Task
        Function WithholdingTaxFileName(report As WithholdingTaxReport, extension As String) As String

        ' ---- Alphalist 1604-C (D18) ----
        Function BuildAlphalistAsync(allMonths As IList(Of RemittanceMonthModel), year As Integer, options As AlphalistOptions) As Task(Of AlphalistReport)
        Function ExportAlphalistAsync(report As AlphalistReport, path As String) As Task
        Function AlphalistFileName(report As AlphalistReport) As String

        ''' <summary>D15: pangalan ng PDF ng Register/Remittance (parehong pangalan ng Excel, .pdf).</summary>
        Function PdfFileName(excelFileName As String) As String

    End Interface

End Namespace
