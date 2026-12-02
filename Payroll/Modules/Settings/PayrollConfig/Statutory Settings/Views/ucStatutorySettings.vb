Imports DevExpress.XtraBars.Docking2010
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Extensions
Imports Payroll.GlobalShared.Models
Imports Payroll.StatutorySettings.Presenters
Imports Payroll.StatutorySettings.Views

Public Class ucStatutorySettings
    Implements IStatutorySettingsMaintenanceView
    Implements IAsyncLoadable

    Private _presenter As StatutorySettingsPresenter
    Private _isEditing As Boolean = False
    Private _isNewRecord As Boolean = False
    Private _tabTitle As String = "Statutory"

    ' index 0 = separator
    Private Const BTN_NEW As Integer = 1
    Private Const BTN_EDIT As Integer = 2
    Private Const BTN_DEACTIVATE As Integer = 3
    Private Const BTN_DELETE As Integer = 4
    ' index 5 = separator
    Private Const BTN_REFRESH As Integer = 6
    Private _isActive As Boolean = True
    ' index 7 = separator

    ' Tinatawag ito ng AppComposition kapag ginagawa yung 3 instances
    ' (SSS/PhilHealth/Pag-IBIG) - parehong pattern gaya ng Master Data.
    Public Sub SetPresenter(presenter As StatutorySettingsPresenter, tabTitle As String)
        _presenter = presenter
        _tabTitle = tabTitle
        lblTabPageTitle.Text = tabTitle
    End Sub

    ' =============================================
    ' BREADCRUMB / TITLE - dynamic per instance
    ' =============================================
    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return $"Settings > Payroll Setup > Statutory > {_tabTitle}"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return _tabTitle
        End Get
    End Property

    ' =============================================
    ' LOAD (lazy - isang beses lang per tab, gaya ng Master Data)
    ' =============================================
    Public Overrides Async Function LoadFormAsync() As Task _
        Implements IAsyncLoadable.LoadFormAsync

        SetupCommandImages()
        SetupGrid()
        SetupNumericFields()

        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            DisplayValidationError(ex.Message)
        End Try

        ApplyReadOnlyMode(wbpMainCommands)
    End Function

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return Payroll.GlobalShared.Constants.ModuleCodes.Settings_Statutory
        End Get
    End Property

    Private Sub SetupGrid()
        With gridviewStatutoryList
            .OptionsBehavior.Editable = False
            .OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.None
            .OptionsView.ShowAutoFilterRow = True
            .OptionsSelection.EnableAppearanceFocusedCell = False
        End With
    End Sub

    ' Currency mask sa lahat ng peso-value fields - isang beses lang
    ' i-set sa Load, hindi kailangan ulitin sa Designer.
    Private Sub SetupNumericFields()
        txtSalaryFrom.SetAsCurrency()
        txtSalaryTo.SetAsCurrency()
        txtEEShare.SetAsCurrency()
        txtERShare.SetAsCurrency()
        txtECCAmount.SetAsCurrency()
        txtEEMPF.SetAsCurrency()
        txtERMPF.SetAsCurrency()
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
    ' IStatutoryMaintenanceView - FORM FIELDS
    ' Peso-value fields: TextEdit na naka-Numeric mask (SetAsCurrency),
    ' kaya Decimal na agad ang EditValue - walang manual string parsing.
    ' =============================================
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SalaryFrom As Decimal Implements IStatutorySettingsMaintenanceView.SalaryFrom
        Get
            Return If(txtSalaryFrom.EditValue Is Nothing, 0D, Convert.ToDecimal(txtSalaryFrom.EditValue))
        End Get
        Set(value As Decimal)
            txtSalaryFrom.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SalaryTo As Decimal Implements IStatutorySettingsMaintenanceView.SalaryTo
        Get
            Return If(txtSalaryTo.EditValue Is Nothing, 0D, Convert.ToDecimal(txtSalaryTo.EditValue))
        End Get
        Set(value As Decimal)
            txtSalaryTo.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property EEShare As Decimal Implements IStatutorySettingsMaintenanceView.EEShare
        Get
            Return If(txtEEShare.EditValue Is Nothing, 0D, Convert.ToDecimal(txtEEShare.EditValue))
        End Get
        Set(value As Decimal)
            txtEEShare.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property EEContriType As String Implements IStatutorySettingsMaintenanceView.EEContriType
        Get
            Return cboEEContriType.Text
        End Get
        Set(value As String)
            cboEEContriType.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ERShare As Decimal Implements IStatutorySettingsMaintenanceView.ERShare
        Get
            Return If(txtERShare.EditValue Is Nothing, 0D, Convert.ToDecimal(txtERShare.EditValue))
        End Get
        Set(value As Decimal)
            txtERShare.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ERContriType As String Implements IStatutorySettingsMaintenanceView.ERContriType
        Get
            Return cboERContriType.Text
        End Get
        Set(value As String)
            cboERContriType.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ECCAmount As Decimal Implements IStatutorySettingsMaintenanceView.ECCAmount
        Get
            Return If(txtECCAmount.EditValue Is Nothing, 0D, Convert.ToDecimal(txtECCAmount.EditValue))
        End Get
        Set(value As Decimal)
            txtECCAmount.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property EEMPF As Decimal Implements IStatutorySettingsMaintenanceView.EEMPF
        Get
            Return If(txtEEMPF.EditValue Is Nothing, 0D, Convert.ToDecimal(txtEEMPF.EditValue))
        End Get
        Set(value As Decimal)
            txtEEMPF.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ERMPF As Decimal Implements IStatutorySettingsMaintenanceView.ERMPF
        Get
            Return If(txtERMPF.EditValue Is Nothing, 0D, Convert.ToDecimal(txtERMPF.EditValue))
        End Get
        Set(value As Decimal)
            txtERMPF.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsActive As Boolean Implements IStatutorySettingsMaintenanceView.IsActive
        Get
            Return _isActive
        End Get
        Set(value As Boolean)
            _isActive = value
            CommandBarHelper.ShowStatus(lblStatus, value)
            CommandBarHelper.RefreshToggleCaption(wbpMainCommands, BTN_DEACTIVATE, value, HasEditAccess)
        End Set
    End Property

    ' =============================================
    ' IStatutoryMaintenanceView - GRID
    ' =============================================
    Public Sub BindList(items As List(Of StatutoryBracketModel)) Implements IStatutorySettingsMaintenanceView.BindList
        gridconStatutoryList.DataSource = items
    End Sub

    ' =============================================
    ' IStatutoryMaintenanceView - STATE / UX
    ' =============================================
    Public Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean) _
        Implements IStatutorySettingsMaintenanceView.SetFormMode

        _isEditing = isEditable
        _isNewRecord = isNewRecord

        '========================================
        ' Fields
        '========================================
        txtSalaryFrom.Properties.ReadOnly = Not isEditable
        txtSalaryTo.Properties.ReadOnly = Not isEditable
        txtEEShare.Properties.ReadOnly = Not isEditable
        cboEEContriType.Properties.ReadOnly = Not isEditable
        txtERShare.Properties.ReadOnly = Not isEditable
        cboERContriType.Properties.ReadOnly = Not isEditable
        txtECCAmount.Properties.ReadOnly = Not isEditable
        txtEEMPF.Properties.ReadOnly = Not isEditable
        txtERMPF.Properties.ReadOnly = Not isEditable

        gridconStatutoryList.Enabled = Not isEditable

        ' #6: hindi pwedeng lumipat/gumawa ng version habang may ine-edit na bracket
        cboVersion.Enabled = Not isEditable
        btnNewVersion.Enabled = Not isEditable AndAlso HasEditAccess
        btnChangeVersionDate.Enabled = Not isEditable AndAlso HasEditAccess AndAlso _presenter IsNot Nothing AndAlso _presenter.SelectedVersion.HasValue

        '========================================
        ' NEW / SAVE / UPDATE BUTTON
        '========================================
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

        '========================================
        ' EDIT / CANCEL BUTTON
        '========================================
        If isEditable Then
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.Caption = " Cancel"
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ImageOptions.Image = My.Resources.icon_cancel_24
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ToolTip = "Cancel"
        Else
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.Caption = " Edit"
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ImageOptions.Image = My.Resources.icon_edit_property_24
            wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ToolTip = "Edit Selected"
        End If

        '========================================
        ' DELETE / REFRESH
        '========================================
        CommandBarHelper.ApplyModeState(wbpMainCommands, BTN_DEACTIVATE, BTN_DELETE, isEditable, IsActive, HasEditAccess)
        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.Enabled = Not isEditable

    End Sub

    Public Sub ClearFields() Implements IStatutorySettingsMaintenanceView.ClearFields
        txtSalaryFrom.EditValue = Nothing
        txtSalaryTo.EditValue = Nothing
        txtEEShare.EditValue = Nothing
        cboEEContriType.SelectedIndex = -1
        txtERShare.EditValue = Nothing
        cboERContriType.SelectedIndex = -1
        txtECCAmount.EditValue = Nothing
        txtEEMPF.EditValue = Nothing
        txtERMPF.EditValue = Nothing
        IsActive = True
    End Sub

    Public Sub DisplayInfo(message As String) Implements IStatutorySettingsMaintenanceView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements IStatutorySettingsMaintenanceView.ShowError
        ShowError(message)
    End Sub

    ' =============================================
    ' #6 VERSIONS (Effective From)
    ' Ang grid ay nagpapakita ng IISANG version. Ang payroll ay gumagamit ng
    ' version na umiiral sa Pay Date ng cutoff (hindi ang napili dito).
    ' =============================================
    Private _bindingVersions As Boolean = False

    Public Sub BindVersions(items As List(Of EffectiveVersionItem), selected As EffectiveVersionItem) _
        Implements IStatutorySettingsMaintenanceView.BindVersions

        _bindingVersions = True
        Try
            cboVersion.Properties.Items.BeginUpdate()
            Try
                cboVersion.Properties.Items.Clear()
                For Each it In items
                    cboVersion.Properties.Items.Add(it)
                Next
            Finally
                cboVersion.Properties.Items.EndUpdate()
            End Try

            Dim match = If(selected Is Nothing, Nothing,
                           items.FirstOrDefault(Function(i) i.EffectiveFrom = selected.EffectiveFrom))
            cboVersion.SelectedItem = match
            If match Is Nothing Then cboVersion.EditValue = Nothing
        Finally
            _bindingVersions = False
        End Try

        btnChangeVersionDate.Enabled = Not _isEditing AndAlso HasEditAccess AndAlso selected IsNot Nothing
    End Sub

    Private Sub cboVersion_SelectedIndexChanged(sender As Object, e As EventArgs) _
        Handles cboVersion.SelectedIndexChanged

        If _bindingVersions OrElse _isEditing Then Return
        Dim it = TryCast(cboVersion.SelectedItem, EffectiveVersionItem)
        If it Is Nothing Then Return
        _presenter.SelectVersion(it.EffectiveFrom)
    End Sub

    Private Async Sub btnNewVersion_Click(sender As Object, e As EventArgs) Handles btnNewVersion.Click
        If _isEditing Then Return
        If Not HasEditAccess Then
            DisplayValidationError("You have View Only access to this module.")
            Return
        End If

        Dim message As String
        If Not _presenter.HasAnyVersion Then
            message = $"This {_tabTitle} table has no rows yet. Enter the Effective From date of its first version " &
                      "(the date the government rates you will enter took effect)."
        ElseIf _presenter.SelectedVersion.HasValue Then
            message = $"All brackets of the version effective {_presenter.SelectedVersion.Value:yyyy-MM-dd} will be copied " &
                      "to a new version. Then edit the new version to the new rates." & Environment.NewLine &
                      "New version is effective from:"
        Else
            DisplayValidationError("Select the version to copy first.")
            Return
        End If

        Dim d = frmVersionDate.Ask(Me, $"{_tabTitle} - New version", message, _presenter.SuggestNewVersionDate())
        If Not d.HasValue Then Return

        Try
            Await _presenter.CreateVersionAsync(d.Value)
        Catch ex As Exception
            DisplayValidationError(ex.Message)
        End Try
    End Sub

    Private Async Sub btnChangeVersionDate_Click(sender As Object, e As EventArgs) Handles btnChangeVersionDate.Click
        If _isEditing Then Return
        If Not HasEditAccess Then
            DisplayValidationError("You have View Only access to this module.")
            Return
        End If
        If Not _presenter.SelectedVersion.HasValue Then
            DisplayValidationError("Select a version first.")
            Return
        End If

        Dim current = _presenter.SelectedVersion.Value
        Dim message = $"Change the Effective From of the version {current:yyyy-MM-dd}." & Environment.NewLine &
                      "Use this only to correct a wrong date (not allowed once it was used in processed payroll). " &
                      "For new rates, use 'New version' instead."

        Dim d = frmVersionDate.Ask(Me, $"{_tabTitle} - Change version date", message, current)
        If Not d.HasValue OrElse d.Value = current Then Return

        Try
            Await _presenter.ChangeVersionDateAsync(d.Value)
        Catch ex As Exception
            DisplayValidationError(ex.Message)
        End Try
    End Sub

    ' =============================================
    ' GRID SELECTION
    ' =============================================
    Private Sub gridviewStatutoryList_FocusedRowChanged(
        sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) _
        Handles gridviewStatutoryList.FocusedRowChanged

        If _isEditing Then Return

        Dim id = gridviewStatutoryList.GetFocusedRowCellValue("Id")
        If id Is Nothing Then Return

        _presenter.SelectItem(CInt(id))
    End Sub

    Private Sub gridviewStatutoryList_Click(sender As Object, e As EventArgs) _
        Handles gridviewStatutoryList.Click

        If _isEditing Then Return
        If gridviewStatutoryList.SelectedRowsCount = 0 Then Return

        Dim id = gridviewStatutoryList.GetFocusedRowCellValue("Id")
        If id Is Nothing Then Return

        _presenter.SelectItem(CInt(id))
    End Sub

    ' =============================================
    ' BUTTON COMMANDS (New / Save / Delete-Cancel / Refresh)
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

                    Dim confirm = XtraMessageBox.Show($"Are you sure you want to {action} this bracket?",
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
                    ElseIf CommandBarHelper.ConfirmDelete(Me, "this bracket") Then
                        Await _presenter.DeleteSelectedAsync()
                    End If
                End If

            Case "Refresh"
                If Not _isEditing Then
                    Await _presenter.LoadAsync()
                End If

        End Select

    End Sub

    ' =============================================
    ' EXCEL IMPORT / EXPORT (hiwalay sa wbpMainCommands,
    ' kaya sarili nilang SimpleButton sa loob ng grpDetails)
    ' =============================================
    ' =============================================
    ' EXCEL IMPORT / EXPORT (hiwalay sa wbpMainCommands, kaya
    ' sarili niyang SimpleButton sa loob ng grpDetails) - iisang
    ' button lang, may lalabas na prompt para pumili ng Import o
    ' Export, para hindi na kailangang dalawang button pa.
    ' =============================================
    Private Async Sub btnExcel_Click(sender As Object, e As EventArgs) _
        Handles btnExcel.Click

        If _isEditing Then Return

        Select Case ExcelHelper.PromptImportOrExport($"{_tabTitle} - Import Data Options")

            Case ExcelAction.Import
                If Not HasEditAccess Then
                    DisplayValidationError("You have View Only access to this module and cannot import data.")
                    Return
                End If

                Dim filePath = ExcelHelper.PromptOpenExcelFile($"Import {_tabTitle} Brackets from Excel")
                If String.IsNullOrEmpty(filePath) Then Return

                Try
                    Await _presenter.ImportFromExcelAsync(filePath)
                Catch ex As Exception
                    DisplayValidationError(ex.Message)
                End Try

            Case ExcelAction.Export
                Dim defaultFileName = $"{_tabTitle}_Template.xlsx"
                Dim filePath = ExcelHelper.PromptSaveExcelFile(defaultFileName, $"Export {_tabTitle} Brackets to Excel")
                If String.IsNullOrEmpty(filePath) Then Return

                Try
                    Await _presenter.ExportToExcelAsync(filePath, _tabTitle)
                Catch ex As Exception
                    DisplayValidationError(ex.Message)
                End Try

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