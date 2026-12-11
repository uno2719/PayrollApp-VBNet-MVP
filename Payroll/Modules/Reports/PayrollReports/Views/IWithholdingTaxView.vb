Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Views

    ''' <summary>D15: Reports > Withholding Tax (on Compensation).</summary>
    Public Interface IWithholdingTaxView

        ''' <summary>Mga pay month (pinakabago ang una). selectMonthKey: piliin kung nandoon pa (0 = una).</summary>
        Sub DisplayMonths(months As List(Of RemittanceMonthModel), selectMonthKey As Integer)

        Function GetAllMonths() As List(Of RemittanceMonthModel)
        Function GetSelectedMonth() As RemittanceMonthModel
        Function GetOptions() As WithholdingTaxOptions

        ''' <summary>Nothing = linisin.</summary>
        Sub DisplayReport(report As WithholdingTaxReport)

        Sub SetBusy(isBusy As Boolean)
        Function AskSaveFile(defaultFileName As String) As String
        Function AskSavePdf(defaultFileName As String) As String
        ''' <summary>D18: Save dialog ng Alphalist (Excel).</summary>
        Function AskSaveAlphalist(defaultFileName As String) As String
        Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String)
        Function AskConfirm(message As String, title As String) As Boolean
        Sub OpenFile(path As String)

        Sub ShowMessage(message As String)
        Sub ShowError(message As String)

    End Interface

End Namespace
