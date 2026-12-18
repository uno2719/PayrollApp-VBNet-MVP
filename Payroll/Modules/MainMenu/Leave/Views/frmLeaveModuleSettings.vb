' ============================================================
' Modules/MainMenu/Leave/Views/frmLeaveModuleSettings.vb
' ============================================================
' D23 (Leave L1): Leave module settings (tblLeaveSettings, Admin lang).
'   Default Leave Group ........... ginagamit kapag walang Leave Group ang employee (Employee > Employment)
'   Eligible statuses ............. sino ang may leave (default: Regular)
'   Round prorated credit to ...... 0.5 = pinakamalapit na kalahating araw; 0 = 2 decimals
'   Count regularization month .... kasama ang buwan kung ang araw ng regularization ay hanggang dito
'   Auto-split to LWOP (L2) ....... kulang na balance: ang sobra ay LWOP; kapag naka-off, bawal mag-file
' Ang ilang araw (15) at ang pagdami ayon sa YOS ay nasa Settings > Leave Settings > Leave Rule (brackets).
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Public Class frmLeaveModuleSettings

    Private ReadOnly _settings As LeaveSettingsModel
    Private ReadOnly _groups As List(Of LeaveLookupItem)

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property Result As LeaveSettingsModel

    Public Sub New(settings As LeaveSettingsModel, groups As List(Of LeaveLookupItem))
        InitializeComponent()
        _settings = If(settings, New LeaveSettingsModel())
        _groups = If(groups, New List(Of LeaveLookupItem))
    End Sub

    Private Sub frmLeaveModuleSettings_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        With lueDefaultGroup.Properties
            .DataSource = _groups
            .ValueMember = "Id"
            .DisplayMember = "Display"
            .NullText = "(select leave group)"
            .ShowHeader = False
            .Columns.Clear()
            .Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo("Display", "Leave Group"))
        End With
        If _settings.DefaultLeaveGroupId.HasValue Then lueDefaultGroup.EditValue = _settings.DefaultLeaveGroupId.Value

        ' Eligible statuses: ang listahan + anumang naka-save na wala sa listahan (para hindi mawala).
        Dim saved = LeaveCreditRules.SplitStatuses(_settings.EligibleStatuses)
        Dim all = LeaveEmployeeStatus.All.Concat(saved.Where(Function(s) Not LeaveEmployeeStatus.All.Contains(s, StringComparer.OrdinalIgnoreCase)))
        chkcboEligible.Properties.Items.Clear()
        For Each st In all
            chkcboEligible.Properties.Items.Add(New DevExpress.XtraEditors.Controls.CheckedListBoxItem(st, st,
                If(saved.Contains(st, StringComparer.OrdinalIgnoreCase), CheckState.Checked, CheckState.Unchecked)))
        Next

        spnRoundTo.Value = _settings.ProrateRoundTo
        spnCountDay.Value = _settings.ProrateCountMonthDay
        chkAutoSplit.Checked = _settings.AutoSplitLwop

        If Not String.IsNullOrWhiteSpace(_settings.UpdatedBy) AndAlso _settings.UpdatedAt.HasValue Then
            lblUpdated.Text = $"Last updated {_settings.UpdatedAt.Value:MM/dd/yyyy hh:mm tt} by {_settings.UpdatedBy}"
        Else
            lblUpdated.Text = ""
        End If
    End Sub

    Private Function CheckedStatuses() As String
        Dim list As New List(Of String)
        For Each item As DevExpress.XtraEditors.Controls.CheckedListBoxItem In chkcboEligible.Properties.Items
            If item.CheckState = CheckState.Checked Then list.Add(CStr(item.Value))
        Next
        Return String.Join(",", list)
    End Function

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim s As New LeaveSettingsModel With {
            .DefaultLeaveGroupId = If(lueDefaultGroup.EditValue Is Nothing, CType(Nothing, Integer?), CInt(lueDefaultGroup.EditValue)),
            .EligibleStatuses = CheckedStatuses(),
            .ProrateRoundTo = spnRoundTo.Value,
            .ProrateCountMonthDay = CInt(spnCountDay.Value),
            .AutoSplitLwop = chkAutoSplit.Checked}

        Dim err = LeaveCreditRules.ValidateSettings(s)
        If err IsNot Nothing Then
            XtraMessageBox.Show(Me, err, "Leave Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        _Result = s
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class
