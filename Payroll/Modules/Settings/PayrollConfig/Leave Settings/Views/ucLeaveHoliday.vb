' ============================================================
' Leave Settings > Holidays (D24): Leave holiday calendar.
'   Recurring ..... bawat taon sa parehong buwan/araw (hal. Dec 25) - isang beses lang i-encode.
'   One-time ...... isang petsa lang (Holy Week, National Heroes Day, Eid, Nov 2, Dec 24, special holiday).
' Ang mga holiday dito ay AUTO-UNCHECK sa per-date grid ng Leave Application (hindi binibilang sa leave).
' ============================================================
Imports DevExpress.XtraBars.Docking2010
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.LeaveSettings.Presenters
Imports Payroll.LeaveSettings.Views

Public Class ucLeaveHoliday
    Implements ILeaveHolidayView
    Implements IAsyncLoadable

    Private _presenter As LeaveHolidayPresenter
    Private _isEditing As Boolean = False

    ' index 0 = separator
    Private Const BTN_NEW As Integer = 1
    Private Const BTN_EDIT As Integer = 2
    Private Const BTN_DELETE As Integer = 3
    ' index 4 = separator
    Private Const BTN_REFRESH As Integer = 5

    Public Sub SetPresenter(presenter As LeaveHolidayPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Settings > Payroll Setup > Leave Settings > Holidays"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Holidays"
        End Get
    End Property

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return ModuleCodes.Settings_Leave
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        cboType.Properties.Items.Clear()
        cboType.Properties.Items.AddRange(LeaveHolidayType.All)
        With gridviewHolidays
            .OptionsBehavior.Editable = False
            .OptionsView.ShowAutoFilterRow = True
            .OptionsSelection.EnableAppearanceFocusedCell = False
        End With

        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            DisplayError(ex.Message)
        End Try

        ApplyReadOnlyMode(wbpMainCommands)
    End Function

    ' ---------------- ILeaveHolidayView ----------------
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property HolidayName As String Implements ILeaveHolidayView.HolidayName
        Get
            Return txtName.Text
        End Get
        Set(value As String)
            txtName.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property HolidayType As String Implements ILeaveHolidayView.HolidayType
        Get
            Return cboType.Text
        End Get
        Set(value As String)
            cboType.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsRecurring As Boolean Implements ILeaveHolidayView.IsRecurring
        Get
            Return chkRecurring.Checked
        End Get
        Set(value As Boolean)
            chkRecurring.Checked = value
            UpdateDateFormat()
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property HolidayDate As Date? Implements ILeaveHolidayView.HolidayDate
        Get
            If dtDate.EditValue Is Nothing OrElse dtDate.EditValue Is DBNull.Value Then Return Nothing
            Return dtDate.DateTime.Date
        End Get
        Set(value As Date?)
            If value.HasValue Then dtDate.EditValue = value.Value Else dtDate.EditValue = Nothing
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsActive As Boolean Implements ILeaveHolidayView.IsActive
        Get
            Return chkActive.Checked
        End Get
        Set(value As Boolean)
            chkActive.Checked = value
        End Set
    End Property

    Public Sub BindList(items As List(Of LeaveHolidayModel)) Implements ILeaveHolidayView.BindList
        gridconHolidays.DataSource = items
    End Sub

    Public Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean) Implements ILeaveHolidayView.SetFormMode
        _isEditing = isEditable
        txtName.Properties.ReadOnly = Not isEditable
        cboType.Properties.ReadOnly = Not isEditable
        chkRecurring.Properties.ReadOnly = Not isEditable
        dtDate.Properties.ReadOnly = Not isEditable
        chkActive.Properties.ReadOnly = Not isEditable
        gridconHolidays.Enabled = Not isEditable

        Dim btnNew = wbpMainCommands.Buttons.Item(BTN_NEW).Properties
        Dim btnEdit = wbpMainCommands.Buttons.Item(BTN_EDIT).Properties
        If isEditable Then
            btnNew.Caption = If(isNewRecord, " Save", " Update")
            btnNew.ImageOptions.Image = If(isNewRecord, My.Resources.icon_save_24, My.Resources.icon_saveAs_24)
            btnEdit.Caption = " Cancel"
            btnEdit.ImageOptions.Image = My.Resources.icon_cancel_24
        Else
            btnNew.Caption = " New"
            btnNew.ImageOptions.Image = My.Resources.icon_add_property_24_png
            btnEdit.Caption = " Edit"
            btnEdit.ImageOptions.Image = My.Resources.icon_edit_property_24
        End If
        If HasEditAccess Then
            btnNew.Enabled = True
            btnEdit.Enabled = True
            wbpMainCommands.Buttons.Item(BTN_DELETE).Properties.Enabled = Not isEditable
        End If
        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.Enabled = Not isEditable
    End Sub

    Public Sub ClearFields() Implements ILeaveHolidayView.ClearFields
        txtName.Text = String.Empty
        cboType.Text = LeaveHolidayType.Regular
        IsRecurring = False
        dtDate.EditValue = Nothing
        chkActive.Checked = True
    End Sub

    Private Sub DisplayInfo(message As String) Implements ILeaveHolidayView.ShowMessage
        ShowMessage(message)
    End Sub

    Private Sub DisplayError(message As String) Implements ILeaveHolidayView.ShowError
        ShowError(message)
    End Sub

    ''' <summary>Recurring: "MMMM dd" (walang taon); one-time: buong petsa.</summary>
    Private Sub UpdateDateFormat()
        Dim fmt = If(chkRecurring.Checked, "MMMM dd", AppConstants.DisplayDateFormat)
        dtDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtDate.Properties.DisplayFormat.FormatString = fmt
        lblDate.Text = If(chkRecurring.Checked, "Month / day (every year)", "Date")
    End Sub

    Private Sub chkRecurring_CheckedChanged(sender As Object, e As EventArgs) Handles chkRecurring.CheckedChanged
        UpdateDateFormat()
    End Sub

    ' ---------------- grid ----------------
    Private Sub gridviewHolidays_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) _
        Handles gridviewHolidays.FocusedRowChanged
        SelectFocused()
    End Sub

    Private Sub gridviewHolidays_Click(sender As Object, e As EventArgs) Handles gridviewHolidays.Click
        SelectFocused()
    End Sub

    Private Sub SelectFocused()
        If _isEditing OrElse _presenter Is Nothing Then Return
        Dim h = TryCast(gridviewHolidays.GetFocusedRow(), LeaveHolidayModel)
        If h Is Nothing Then Return
        _presenter.SelectItem(h.Id)
    End Sub

    ' ---------------- commands ----------------
    Private Async Sub wbpMainCommands_ButtonClick(sender As Object, e As ButtonEventArgs) Handles wbpMainCommands.ButtonClick
        If _presenter Is Nothing Then Return
        Dim tag = e.Button.Properties.Tag?.ToString().Trim()
        Try
            Select Case tag
                Case "New"
                    If _isEditing Then
                        Await _presenter.SaveAsync()
                    Else
                        _presenter.StartNew()
                    End If
                Case "Edit"
                    If _isEditing Then
                        _presenter.CancelEdit()
                    Else
                        _presenter.StartEdit()
                    End If
                Case "Delete"
                    If _isEditing Then Return
                    Dim h = _presenter.SelectedItem()
                    If h Is Nothing Then
                        XtraMessageBox.Show(FindForm(), "Please select an entry first.", "Delete", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    ElseIf CommandBarHelper.ConfirmDelete(Me, $"'{h.HolidayName} ({h.WhenDisplay})'") Then
                        Await _presenter.DeleteSelectedAsync()
                    End If
                Case "Refresh"
                    If Not _isEditing Then Await _presenter.LoadAsync()
            End Select
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

End Class
