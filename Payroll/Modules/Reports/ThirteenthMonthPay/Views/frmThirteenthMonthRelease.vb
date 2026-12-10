Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Models

''' <summary>New / Edit ng isang 13th month release (D14).</summary>
Public Class frmThirteenthMonthRelease

    Private ReadOnly _release As ThirteenthMonthRelease
    Private _loading As Boolean = True

    Public Sub New(release As ThirteenthMonthRelease)
        InitializeComponent()
        _release = release
        spnYear.EditValue = CDec(release.PayYear)
        txtTitle.Text = release.Title
        dtPayDate.EditValue = release.PayDate
        dtCoverTo.EditValue = release.CoverTo
        spnPercent.EditValue = release.PercentToDate
        chkPayWithPayroll.Checked = release.PayWithPayroll
        _loading = False
    End Sub

    ' Pinalitan ang taon: isunod ang mga petsa at ang taon sa title.
    Private Sub spnYear_EditValueChanged(sender As Object, e As EventArgs) Handles spnYear.EditValueChanged
        If _loading Then Return
        Dim y = CInt(spnYear.Value)
        If y < 2020 OrElse y > 2100 Then Return
        If dtPayDate.EditValue IsNot Nothing Then dtPayDate.EditValue = ToYear(dtPayDate.DateTime, y)
        If dtCoverTo.EditValue IsNot Nothing Then dtCoverTo.EditValue = ToYear(dtCoverTo.DateTime, y)
        txtTitle.Text = System.Text.RegularExpressions.Regex.Replace(txtTitle.Text, "\b20\d\d\b", y.ToString())
    End Sub

    Private Shared Function ToYear(d As Date, y As Integer) As Date
        Return New Date(y, d.Month, Math.Min(d.Day, Date.DaysInMonth(y, d.Month)))
    End Function

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim y = CInt(spnYear.Value)
        Dim problem As String = Nothing
        If String.IsNullOrWhiteSpace(txtTitle.Text) Then
            problem = "Enter a title."
        ElseIf dtPayDate.EditValue Is Nothing OrElse dtCoverTo.EditValue Is Nothing Then
            problem = "Enter the pay date and the date to count months up to."
        ElseIf dtCoverTo.DateTime.Year <> y Then
            problem = $"""Count months up to"" must be in {y}."
        ElseIf dtPayDate.DateTime.Year <> y Then
            problem = $"The pay date must be in {y}."
        ElseIf spnPercent.Value <= 0D OrElse spnPercent.Value > 100D Then
            problem = "Percent must be more than 0, up to 100."
        End If
        If problem IsNot Nothing Then
            XtraMessageBox.Show(Me, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        _release.PayYear = y
        _release.Title = txtTitle.Text.Trim()
        _release.PayDate = dtPayDate.DateTime.Date
        _release.CoverTo = dtCoverTo.DateTime.Date
        _release.PercentToDate = spnPercent.Value
        _release.PayWithPayroll = chkPayWithPayroll.Checked
        DialogResult = DialogResult.OK
    End Sub

End Class
