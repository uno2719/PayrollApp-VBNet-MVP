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
        Function BuildRemittanceAsync(month As RemittanceMonthModel, options As RemittanceOptions) As Task(Of RemittanceReport)
        Function ExportRemittanceAsync(report As RemittanceReport, path As String) As Task
        Function RemittanceFileName(report As RemittanceReport) As String

    End Interface

End Namespace
