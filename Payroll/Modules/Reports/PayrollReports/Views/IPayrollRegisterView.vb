Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Views

    Public Interface IPayrollRegisterView

        ''' <summary>Per-cutoff mode. selectCutoffIds: piliin ang may ganitong ID kung meron.</summary>
        Sub DisplayCutoffs(cutoffs As List(Of CutoffModel), selectCutoffIds As List(Of Integer))

        ''' <summary>Group by pay date mode: isang pay date kada item.</summary>
        Sub DisplayPayDates(groups As List(Of PayDateGroupModel), selectCutoffIds As List(Of Integer))

        Function IsGroupByPayDate() As Boolean
        Sub SetGroupByPayDate(value As Boolean)

        Function GetSelectedCutoffs() As List(Of CutoffModel)
        Function GetOptions() As RegisterOptions

        ''' <summary>Ipinapakita ang register sa grid (Nothing = linisin).</summary>
        Sub DisplayRegister(table As RegisterTable)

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
