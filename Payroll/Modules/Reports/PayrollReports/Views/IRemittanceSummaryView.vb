Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Views

    Public Interface IRemittanceSummaryView

        ''' <summary>Mga pay month (pinakabago ang una). selectMonthKey: piliin kung nandoon pa (0 = una).</summary>
        Sub DisplayMonths(months As List(Of RemittanceMonthModel), selectMonthKey As Integer)

        Function GetSelectedMonth() As RemittanceMonthModel
        Function GetSelectedAgency() As RemittanceAgency
        Function GetOptions() As RemittanceOptions

        ''' <summary>Ipinapakita ang listahan ng napiling agency (Nothing = linisin).</summary>
        Sub DisplayReport(report As RemittanceReport)

        Sub SetBusy(isBusy As Boolean)
        Function AskSaveFile(defaultFileName As String) As String
        Function AskConfirm(message As String, title As String) As Boolean
        Sub OpenFile(path As String)

        Sub ShowMessage(message As String)
        Sub ShowError(message As String)

    End Interface

End Namespace
