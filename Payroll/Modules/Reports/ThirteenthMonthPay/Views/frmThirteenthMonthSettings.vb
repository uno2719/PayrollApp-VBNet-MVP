Imports Payroll.GlobalShared.Models

''' <summary>Settings ng 13th Month Pay (D14). Ang 90k ceiling mismo ay nasa Settings > General (Bonus Ceiling).</summary>
Public Class frmThirteenthMonthSettings

    Private ReadOnly _settings As ThirteenthMonthSettings
    Private ReadOnly _bonuses As List(Of ThirteenthMonthBonusFlag)

    Public Sub New(settings As ThirteenthMonthSettings, bonuses As List(Of ThirteenthMonthBonusFlag))
        InitializeComponent()
        _settings = settings
        _bonuses = bonuses
        spnMin.EditValue = settings.MinServiceMonths
        spnEst.EditValue = CDec(settings.EstimateCutoffs)
        chkLwop.Checked = settings.DeductLwop
        chkLate.Checked = settings.DeductLate
        For Each b In bonuses
            lstBonus.Items.Add(b.Code, $"{b.Code} - {b.Description}{If(b.TaxFlag, "  (taxable: not counted)", "")}",
                               If(b.CountsToCeiling, CheckState.Checked, CheckState.Unchecked), True)
        Next
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        _settings.MinServiceMonths = spnMin.Value
        _settings.EstimateCutoffs = CInt(spnEst.Value)
        _settings.DeductLwop = chkLwop.Checked
        _settings.DeductLate = chkLate.Checked
        For i = 0 To _bonuses.Count - 1
            _bonuses(i).CountsToCeiling = (lstBonus.Items(i).CheckState = CheckState.Checked)
        Next
        DialogResult = DialogResult.OK
    End Sub

End Class
