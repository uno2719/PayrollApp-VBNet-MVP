Imports Payroll.GlobalShared.Models

Namespace ThirteenthMonthPay.Views

    ''' <summary>D14: Reports > 13th Month Pay.</summary>
    Public Interface IThirteenthMonthPayView

        ''' <summary>selectId: piliin kung nandoon pa (0 = una).</summary>
        Sub DisplayReleases(releases As List(Of ThirteenthMonthRelease), selectId As Integer)
        Function GetSelectedRelease() As ThirteenthMonthRelease

        Sub DisplayRows(release As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthPayRow))
        ''' <summary>Tinatapos ang kasalukuyang pag-edit sa grid.</summary>
        Sub CommitEdits()
        Sub RefreshRows()

        Sub SetBusy(isBusy As Boolean)
        Function AskSaveFile(title As String, defaultFileName As String, filter As String, defaultExt As String) As String
        Function AskOpenExcel(title As String) As String
        Function AskInput(prompt As String, title As String, defaultValue As String) As String
        Function AskConfirm(message As String, title As String, Optional defaultNo As Boolean = False) As Boolean
        Sub OpenFile(path As String)
        Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String)

        ''' <summary>Dialog ng New/Edit. False kapag kinansela.</summary>
        Function EditRelease(release As ThirteenthMonthRelease) As Boolean
        Function EditSettings(settings As ThirteenthMonthSettings, bonuses As List(Of ThirteenthMonthBonusFlag)) As Boolean
        Sub ShowPayslips(release As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthRow))

        Sub ShowMessage(message As String)
        Sub ShowError(message As String)

    End Interface

End Namespace
