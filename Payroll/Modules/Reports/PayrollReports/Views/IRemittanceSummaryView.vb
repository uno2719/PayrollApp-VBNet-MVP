Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Views

    Public Interface IRemittanceSummaryView

        ''' <summary>Mga pay month (pinakabago ang una). selectMonthKey: piliin kung nandoon pa (0 = una).</summary>
        Sub DisplayMonths(months As List(Of RemittanceMonthModel), selectMonthKey As Integer)

        ''' <summary>D18: lahat ng pay month sa dropdown (para makuha ang naunang buwan ng Variance).</summary>
        Function GetAllMonths() As List(Of RemittanceMonthModel)
        Function GetSelectedMonth() As RemittanceMonthModel
        Function GetSelectedAgency() As RemittanceAgency
        Function GetOptions() As RemittanceOptions

        ''' <summary>Ipinapakita ang listahan ng napiling agency (Nothing = linisin).</summary>
        Sub DisplayReport(report As RemittanceReport)

        Sub SetBusy(isBusy As Boolean)
        Function AskSaveFile(defaultFileName As String) As String

        ''' <summary>D15: Save dialog ng PDF.</summary>
        Function AskSavePdf(defaultFileName As String) As String

        ''' <summary>D15: PDF ng kasalukuyang grid (landscape, kasya sa lapad ng pahina).</summary>
        Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String)
        Function AskConfirm(message As String, title As String) As Boolean
        Sub OpenFile(path As String)

        Sub ShowMessage(message As String)
        Sub ShowError(message As String)

    End Interface

End Namespace
