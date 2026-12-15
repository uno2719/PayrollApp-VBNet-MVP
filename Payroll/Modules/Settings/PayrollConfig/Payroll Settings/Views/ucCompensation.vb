Imports DevExpress.Mvvm.Native
Imports DevExpress.XtraBars.Docking2010
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollSettings.Presenters
Imports Payroll.PayrollSettings.Views

Public Class ucCompensation
    Implements ICompensationMaintenanceView
    Implements IAsyncLoadable

    Private _presenter As CompensationPresenter
    Private _isEditing As Boolean = False
    Private _isNewRecord As Boolean = False

    ' index 0 = separator
    Private Const BTN_NEW As Integer = 1
    Private Const BTN_EDIT As Integer = 2
    Private Const BTN_DEACTIVATE As Integer = 3
    Private Const BTN_DELETE As Integer = 4
    ' index 5 = separator
    Private Const BTN_REFRESH As Integer = 6
    Private _isActive As Boolean = True
    ' index 7 = separator

    ' Iisang instance lang si Compensation (hindi tulad ng
    ' FlaggedEntry/RateEntry na 2 instances) - naka-fix na ang title.
    Public Sub SetPresenter(presenter As CompensationPresenter)
        _presenter = presenter
        lblTabPageTitle.Text = "COMPENSATION"
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Settings > Payroll Setup > Payroll > Compensation"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Compensation"
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task _
        Implements IAsyncLoadable.LoadFormAsync

        SetupCommandImages()
        SetupGrid()
        SetupCombos()

        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            DisplayValidationError(ex.Message)
        End Try

        ApplyReadOnlyMode(wbpMainCommands)
    End Function

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return Payroll.GlobalShared.Constants.ModuleCodes.Settings_Payroll
        End Get
    End Property

    Private Sub SetupGrid()
        With gridviewCompensationList
            .OptionsBehavior.Editable = False
            .OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.None
            .OptionsView.ShowAutoFilterRow = True
            .OptionsSelection.EnableAppearanceFocusedCell = False
        End With
    End Sub

    ' Base sa nakikita sa C1Pay reference screenshot lang muna (pwedeng
    ' dagdagan pa sa future kapag may kulang - sabi mo tanungin sa
    ' accounting officer niyo).
    Private Sub SetupCombos()
        cbo2316Component.Properties.Items.Clear()
        cbo2316Component.Properties.Items.AddRange({"COLA", "NDIF", "HOLI", "COMM", "REPR", "TRANS"})

        cboFrequency.Properties.Items.Clear()
        cboFrequency.Properties.Items.AddRange({"Monthly", "Semi-Monthly", "Yearly"})
    End Sub

    Private Sub SetupCommandImages()
        wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_add_property_24_png
        wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Add New Entry"

        wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ImageOptions.Image = My.Resources.icon_edit_property_24
        wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ToolTip = "Edit Selected"

        CommandBarHelper.InitDeactivateDeleteButtons(wbpMainCommands, BTN_DEACTIVATE, BTN_DELETE)

        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.ImageOptions.Image = My.Resources.icon_refresh_24
        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.ToolTip = "Reload from Database"
    End Sub

    ' =============================================
    ' ICompensationMaintenanceView - FORM FIELDS
    ' =============================================
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Code As String Implements ICompensationMaintenanceView.Code
        Get
            Return txtCode.Text
        End Get
        Set(value As String)
            txtCode.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Description As String Implements ICompensationMaintenanceView.Description
        Get
            Return txtDescription.Text
        End Get
        Set(value As String)
            txtDescription.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property TaxFlag As Boolean Implements ICompensationMaintenanceView.TaxFlag
        Get
            Return chkTaxFlag.Checked
        End Get
        Set(value As Boolean)
            chkTaxFlag.Checked = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SSSFlag As Boolean Implements ICompensationMaintenanceView.SSSFlag
        Get
            Return chkSSSFlag.Checked
        End Get
        Set(value As Boolean)
            chkSSSFlag.Checked = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property PhilHealthFlag As Boolean Implements ICompensationMaintenanceView.PhilHealthFlag
        Get
            Return chkPhilHealthFlag.Checked
        End Get
        Set(value As Boolean)
            chkPhilHealthFlag.Checked = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property PagIbigFlag As Boolean Implements ICompensationMaintenanceView.PagIbigFlag
        Get
            Return chkPagIbigFlag.Checked
        End Get
        Set(value As Boolean)
            chkPagIbigFlag.Checked = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Component2316 As String Implements ICompensationMaintenanceView.Component2316
        Get
            Return cbo2316Component.Text
        End Get
        Set(value As String)
            cbo2316Component.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DeminimisFlag As Boolean Implements ICompensationMaintenanceView.DeminimisFlag
        Get
            Return chkDeminimisFlag.Checked
        End Get
        Set(value As Boolean)
            chkDeminimisFlag.Checked = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsPayslipAllowance As Boolean Implements ICompensationMaintenanceView.IsPayslipAllowance
        Get
            Return chkIsPayslipAllowance.Checked
        End Get
        Set(value As Boolean)
            chkIsPayslipAllowance.Checked = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property CeilingAmount As Decimal Implements ICompensationMaintenanceView.CeilingAmount
        Get
            Return If(Decimal.TryParse(txtCeilingAmount.Text, Nothing), CDec(txtCeilingAmount.Text), 0D)
        End Get
        Set(value As Decimal)
            txtCeilingAmount.Text = value.ToString("0.00")
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Frequency As String Implements ICompensationMaintenanceView.Frequency
        Get
            Return cboFrequency.Text
        End Get
        Set(value As String)
            cboFrequency.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsActive As Boolean Implements ICompensationMaintenanceView.IsActive
        Get
            Return _isActive
        End Get
        Set(value As Boolean)
            _isActive = value
            CommandBarHelper.ShowStatus(lblStatus, value)
            CommandBarHelper.RefreshToggleCaption(wbpMainCommands, BTN_DEACTIVATE, value, HasEditAccess)
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property InputUnit As PayrollInputUnit Implements ICompensationMaintenanceView.InputUnit
        Get
            Return CType(Math.Max(cboInputUnit.SelectedIndex, 0), PayrollInputUnit)
        End Get
        Set(value As PayrollInputUnit)
            cboInputUnit.SelectedIndex = CInt(value)
        End Set
    End Property

    ' D22: multiplier ng employee rate (1 = 100%, 0.10 = 10%). Amount = laging 1 (hindi ginagamit).
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Rate As Decimal Implements ICompensationMaintenanceView.Rate
        Get
            Dim value As Decimal
            If Decimal.TryParse(Convert.ToString(txtRate.EditValue), value) Then Return value
            Return If(Decimal.TryParse(txtRate.Text, value), value, 0D)
        End Get
        Set(value As Decimal)
            txtRate.EditValue = value
        End Set
    End Property

    ' Naka-lock ang Rate kapag Amount ang Input unit (ang peso na tinype ang halaga).
    Private Sub ApplyRateState()
        Dim isAmount = (InputUnit = PayrollInputUnit.Amount)
        If isAmount AndAlso Rate <> 1D Then Rate = 1D
        txtRate.Properties.ReadOnly = (Not _isEditing) OrElse isAmount
    End Sub

    Private Sub cboInputUnit_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboInputUnit.SelectedIndexChanged
        If _isEditing Then ApplyRateState()
    End Sub

    Public Function ConfirmUnitChange(message As String) As Boolean Implements ICompensationMaintenanceView.ConfirmUnitChange
        Return DevExpress.XtraEditors.XtraMessageBox.Show(message, "Change Input Unit",
                                                          MessageBoxButtons.YesNo,
                                                          MessageBoxIcon.Warning) = DialogResult.Yes
    End Function

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsEssential As Boolean Implements ICompensationMaintenanceView.IsEssential
        Get
            Return chkIsEssential.Checked
        End Get
        Set(value As Boolean)
            chkIsEssential.Checked = value
        End Set
    End Property

    ' =============================================
    ' ICompensationMaintenanceView - GRID
    ' =============================================
    Public Sub BindList(items As List(Of CompensationModel)) Implements ICompensationMaintenanceView.BindList
        gridconCompensationList.DataSource = items
    End Sub

    ' =============================================
    ' ICompensationMaintenanceView - STATE / UX
    ' =============================================
    Public Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean) _
        Implements ICompensationMaintenanceView.SetFormMode

        _isEditing = isEditable
        _isNewRecord = isNewRecord

        txtCode.Properties.ReadOnly = Not isEditable
        txtDescription.Properties.ReadOnly = Not isEditable
        chkTaxFlag.Properties.ReadOnly = Not isEditable
        chkSSSFlag.Properties.ReadOnly = Not isEditable
        chkPhilHealthFlag.Properties.ReadOnly = Not isEditable
        chkPagIbigFlag.Properties.ReadOnly = Not isEditable
        cbo2316Component.Properties.ReadOnly = Not isEditable
        chkDeminimisFlag.Properties.ReadOnly = Not isEditable
        chkIsPayslipAllowance.Properties.ReadOnly = Not isEditable
        txtCeilingAmount.Properties.ReadOnly = Not isEditable
        cboFrequency.Properties.ReadOnly = Not isEditable
        chkIsEssential.Properties.ReadOnly = Not isEditable
        cboInputUnit.Properties.ReadOnly = Not isEditable
        ApplyRateState()

        gridconCompensationList.Enabled = Not isEditable

        If isEditable Then
            If isNewRecord Then
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.Caption = " Save"
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_save_24
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Save New Entry"
            Else
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.Caption = " Update"
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_saveAs_24
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Amend Record"
            End If
        Else
            wbpMainCommands.Buttons.Item(BTN_NEW).Properties.Caption = " New"
            wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_add_property_24_png
            wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Add New Entry"
        End If

        If isEditable Then
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.Caption = " Cancel"
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ImageOptions.Image = My.Resources.icon_cancel_24
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ToolTip = "Cancel"
        Else
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.Caption = " Edit"
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ImageOptions.Image = My.Resources.icon_edit_property_24
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ToolTip = "Edit Selected"
        End If

        CommandBarHelper.ApplyModeState(wbpMainCommands, BTN_DEACTIVATE, BTN_DELETE, isEditable, IsActive, HasEditAccess)
        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.Enabled = Not isEditable

    End Sub

    Public Sub ClearFields() Implements ICompensationMaintenanceView.ClearFields
        txtCode.Text = String.Empty
        txtDescription.Text = String.Empty
        chkTaxFlag.Checked = False
        chkSSSFlag.Checked = False
        chkPhilHealthFlag.Checked = False
        chkPagIbigFlag.Checked = False
        cbo2316Component.Text = String.Empty
        chkDeminimisFlag.Checked = False
        chkIsPayslipAllowance.Checked = False
        txtCeilingAmount.Text = "0.00"
        cboFrequency.Text = String.Empty
        IsActive = True
        chkIsEssential.Checked = True
        cboInputUnit.SelectedIndex = 0
        txtRate.EditValue = 1D
    End Sub

    Public Sub DisplayInfo(message As String) Implements ICompensationMaintenanceView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements ICompensationMaintenanceView.ShowError
        ShowError(message)
    End Sub

    ' =============================================
    ' GRID SELECTION
    ' =============================================
    Private Sub gridviewCompensationList_FocusedRowChanged(
        sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) _
        Handles gridviewCompensationList.FocusedRowChanged

        If _isEditing Then Return

        Dim id = gridviewCompensationList.GetFocusedRowCellValue("Id")
        If id Is Nothing Then Return

        _presenter.SelectItem(CInt(id))
    End Sub

    Private Sub gridviewCompensationList_Click(sender As Object, e As EventArgs) _
        Handles gridviewCompensationList.Click

        If _isEditing Then Return
        If gridviewCompensationList.SelectedRowsCount = 0 Then Return

        Dim id = gridviewCompensationList.GetFocusedRowCellValue("Id")
        If id Is Nothing Then Return

        _presenter.SelectItem(CInt(id))
    End Sub

    ' =============================================
    ' BUTTON COMMANDS
    ' =============================================
    Private Async Sub wbpMainCommands_ButtonClick(sender As Object, e As ButtonEventArgs) _
        Handles wbpMainCommands.ButtonClick

        Dim tag = e.Button.Properties.Tag?.ToString().Trim()

        Select Case tag
            Case "New"
                If _isEditing Then
                    If ConfirmSaveStatus() Then
                        Await _presenter.SaveAsync()
                    End If
                Else
                    _presenter.StartNew()
                End If

            Case "Edit"
                If _isEditing Then
                    _presenter.CancelEdit()
                Else
                    _presenter.StartEdit()
                End If

            Case "Deactivate"
                If Not _isEditing Then
                    Dim action = If(IsActive, "deactivate", "reactivate")

                    Dim confirm = XtraMessageBox.Show($"Are you sure you want to {action} this entry?",
                                                        "Confirm",
                                                        MessageBoxButtons.YesNo,
                                                        MessageBoxIcon.Question)

                    If confirm = DialogResult.Yes Then
                        Await _presenter.ToggleActiveSelectedAsync()
                    End If
                End If

            Case "Delete"
                If Not _isEditing Then
                    If Not _presenter.HasSelection() Then
                        XtraMessageBox.Show("Please select an entry first.", "Delete",
                                            MessageBoxButtons.OK, MessageBoxIcon.Information)
                    ElseIf CommandBarHelper.ConfirmDelete(Me, $"'{Code}'") Then
                        Await _presenter.DeleteSelectedAsync()
                    End If
                End If

            Case "Refresh"
                If Not _isEditing Then
                    Await _presenter.LoadAsync()
                End If

        End Select

    End Sub


    ' Kapag ine-edit ang INACTIVE na record at sine-save: itanong kung ibabalik sa Active
    ' o mananatiling Inactive. (Ang Status ay hindi na checkbox na pwedeng galawin ng user.)
    Private Function ConfirmSaveStatus() As Boolean
        If IsActive OrElse Not _presenter.IsEditingExisting() Then Return True

        Select Case CommandBarHelper.AskInactiveSaveChoice(Me)
            Case DialogResult.Yes
                IsActive = True
                Return True
            Case DialogResult.No
                Return True
            Case Else
                Return False
        End Select
    End Function

End Class
