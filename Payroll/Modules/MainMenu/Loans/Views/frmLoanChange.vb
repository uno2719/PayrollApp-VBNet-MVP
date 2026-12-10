' ============================================================
' Modules/MainMenu/Loans/Views/frmLoanChange.vb
' ============================================================
' D17: Loans > Details > Change deduction. Input + preview lang; walang database call. Ang rules ay nasa LoanChangeRules at
' inuulit ng EmployeeLoanService bago mag-save.
' ============================================================
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Models
Imports Payroll.Loans.Services

Public Class frmLoanChange

    Private ReadOnly _loan As EmployeeLoanModel
    Private ReadOnly _schedule As List(Of EmployeeLoanScheduleModel)
    Private ReadOnly _lockedIds As List(Of Integer)
    Private _paydays As New List(Of Date)
    Private _isLoading As Boolean = True

    ''' <summary>Ang pagbabagong pinili (may laman kapag OK).</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Request As LoanChangeRequest

    Public Sub New(detail As EmployeeLoanDetailModel, lockedIds As List(Of Integer))
        InitializeComponent()
        _loan = detail.Loan
        _schedule = detail.Schedule
        _lockedIds = lockedIds
    End Sub

    Private Sub frmLoanChange_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim unpaid = _schedule.Where(Function(s) Not s.IsPaid).ToList()

        lblInfo.Text = $"{_loan.EmployeeNo}  -  {_loan.EmployeeName}" & Environment.NewLine &
                       $"{_loan.LoanCode}  |  Balance {_loan.Balance:N2}  |  {unpaid.Count} deduction(s) left  |  {_loan.Frequency}"

        cboFrequency.Properties.Items.Clear()
        cboFrequency.Properties.Items.AddRange(LoanFrequency.All)
        cboFrequency.Text = _loan.Frequency
        rgMode.EditValue = CInt(LoanChangeMode.UntilPaid)
        ' Ang regular na hulog (hindi ang maliit na huli).
        spnAmount.Value = unpaid.Select(Function(s) s.AmountDue).DefaultIfEmpty(0D).Max()
        chkOverdue.Visible = unpaid.Any(Function(s) s.ScheduledDate.Date < Date.Today)

        _isLoading = False
        ApplyMode()
    End Sub

    Private Function CurrentMode() As LoanChangeMode
        Return If(rgMode.EditValue IsNot Nothing AndAlso CInt(rgMode.EditValue) = CInt(LoanChangeMode.OneTime),
                  LoanChangeMode.OneTime, LoanChangeMode.UntilPaid)
    End Function

    Private Sub ApplyMode()
        Dim isOneTime = (CurrentMode() = LoanChangeMode.OneTime)

        _isLoading = True
        Try
            lblPayday.Text = If(isOneTime, "Payday:", "Starting payday:")
            lblAmount.Text = If(isOneTime, "Deduct on that payday:", "New deduction per payday:")
            cboFrequency.Enabled = Not isOneTime
            chkOverdue.Enabled = Not isOneTime

            Dim previous As Date? = Nothing
            If cboPayday.SelectedIndex >= 0 AndAlso cboPayday.SelectedIndex < _paydays.Count Then previous = _paydays(cboPayday.SelectedIndex)

            _paydays = LoanChangeRules.PaydayChoices(_schedule, _lockedIds, CurrentMode(), Date.Today)
            cboPayday.Properties.Items.Clear()
            For Each d In _paydays
                cboPayday.Properties.Items.Add(d.ToString(AppConstants.DisplayDateFormat))
            Next

            Dim idx = If(previous.HasValue, _paydays.IndexOf(previous.Value), -1)
            cboPayday.SelectedIndex = If(idx >= 0, idx, If(_paydays.Count > 0, 0, -1))
        Finally
            _isLoading = False
        End Try

        UpdatePreview()
    End Sub

    Private Sub rgMode_EditValueChanged(sender As Object, e As EventArgs) Handles rgMode.EditValueChanged
        If _isLoading Then Return
        ApplyMode()
    End Sub

    Private Sub Inputs_Changed(sender As Object, e As EventArgs) _
        Handles cboPayday.SelectedIndexChanged, spnAmount.EditValueChanged, cboFrequency.SelectedIndexChanged, chkOverdue.CheckedChanged
        If _isLoading Then Return
        UpdatePreview()
    End Sub

    Private Function BuildRequest() As LoanChangeRequest
        Return New LoanChangeRequest With {
            .Mode = CurrentMode(),
            .EffectiveDate = _paydays(cboPayday.SelectedIndex),
            .Amount = spnAmount.Value,
            .Frequency = If(CurrentMode() = LoanChangeMode.OneTime, _loan.Frequency, cboFrequency.Text),
            .MoveOverdue = chkOverdue.Visible AndAlso chkOverdue.Enabled AndAlso chkOverdue.Checked,
            .Reason = If(txtReason.Text, "").Trim()}
    End Function

    Private Sub UpdatePreview()
        Dim plan As LoanChangePlan = Nothing
        Dim text As String

        If cboPayday.SelectedIndex < 0 OrElse cboPayday.SelectedIndex >= _paydays.Count Then
            text = "There is no payday that can still be changed."
        Else
            plan = LoanChangeRules.Build(_loan, _schedule, _lockedIds, BuildRequest(), Date.Today)
            text = If(plan.Success, PreviewText(plan), plan.ErrorMessage)
        End If

        Dim ok = plan IsNot Nothing AndAlso plan.Success
        lblPreview.Text = text
        lblPreview.Appearance.ForeColor = If(ok, Color.Empty, Color.Firebrick)
        lblPreview.Appearance.Options.UseForeColor = True
        btnOk.Enabled = ok
    End Sub

    Private Shared Function PreviewText(plan As LoanChangePlan) As String
        Dim fmt = AppConstants.DisplayDateFormat
        Dim first = plan.NewRows.First()
        Dim last = plan.NewRows.Last()

        Dim text = $"Balance covered: {plan.Total:N2} (does not change)" & Environment.NewLine &
                   $"Now:    {plan.OldCount} deduction(s), last on {plan.OldLastDate.ToString(fmt)}" & Environment.NewLine &
                   $"After:  {plan.NewRows.Count} deduction(s), last on {plan.NewLastDate.ToString(fmt)}" & Environment.NewLine &
                   $"First: {first.AmountDue:N2} on {first.ScheduledDate.ToString(fmt)}.   Last: {last.AmountDue:N2}."
        If plan.OverdueLeft > 0 Then
            text &= Environment.NewLine & $"{plan.OverdueLeft} overdue deduction(s) stay as they are and will still block Post."
        End If
        Return text
    End Function

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim picked = BuildRequest()

        If picked.Reason.Length = 0 Then
            XtraMessageBox.Show(Me, "Please enter the reason (e.g. employee request).", Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
            txtReason.Focus()
            Return
        End If

        If XtraMessageBox.Show(Me, lblPreview.Text & Environment.NewLine & Environment.NewLine & "Save this change?", Text,
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        Request = picked
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class
