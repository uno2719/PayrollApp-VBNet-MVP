Imports DevExpress.XtraBars.Docking2010
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Extensions
Imports Payroll.GlobalShared.Models
Imports Payroll.IncomeTaxTable.Presenters
Imports Payroll.IncomeTaxTable.Views

Public Class ucIncomeTaxTable
    Implements IIncomeTaxTableMaintenanceView
    Implements IAsyncLoadable

    Private _presenter As IncomeTaxTablePresenter
    Private _isEditing As Boolean = False
    Private _isNewRecord As Boolean = False
    Private _tabTitle As String = "Yearly"

    ' index 0 = separator
    Private Const BTN_NEW As Integer = 1
    Private Const BTN_EDIT As Integer = 2
    Private Const BTN_DEACTIVATE As Integer = 3
    Private Const BTN_DELETE As Integer = 4
    ' index 5 = separator
    Private Const BTN_REFRESH As Integer = 6
    Private _isActive As Boolean = True
    ' index 7 = separator

    ' Tinatawag ito ng AppComposition kapag ginagawa yung 5 instances
    ' (Yearly/Monthly/Semi-Monthly/Weekly/Daily) - parehong pattern
    ' gaya ng Statutory Settings.
    Public Sub SetPresenter(presenter As IncomeTaxTablePresenter, tabTitle As String)
        _presenter = presenter
        _tabTitle = tabTitle
        lblTabPageTitle.Text = tabTitle
    End Sub

    ' =============================================
    ' BREADCRUMB / TITLE - dynamic per instance
    ' =============================================
    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return $"Settings > Payroll Setup > Income Tax Table > {_tabTitle}"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return _tabTitle
        End Get
    End Property

    ' =============================================
    ' LOAD (lazy - isang beses lang per tab, gaya ng Statutory)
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
            Return Payroll.GlobalShared.Constants.ModuleCodes.Settings_TaxTable
        End Get
    End Property

    Private Sub SetupGrid()
        With gridviewIncomeTaxList
            .OptionsBehavior.Editable = False
            .OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.None
            .OptionsView.ShowAutoFilterRow = True
            .OptionsSelection.EnableAppearanceFocusedCell = False
        End With
    End Sub

    ' Currency mask sa peso-value fields, plain 2-decimal number sa
    ' Tax Percentage (hindi ito peso, kaya walang currency symbol) -
    ' isang beses lang i-set sa Load, hindi kailangan ulitin sa Designer.
    Private Sub SetupNumericFields()
        txtSalaryFrom.SetAsCurrency()
        txtSalaryTo.SetAsCurrency()
        txtFixTaxAmount.SetAsCurrency()

        txtTaxPercentage.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric
        txtTaxPercentage.Properties.Mask.EditMask = "n2"
        txtTaxPercentage.Properties.Mask.UseMaskAsDisplayFormat = True
    End Sub

    Private Sub SetupCommandImages()

        wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_add_property_24_png
        wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Add New Entry"

        wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ImageOptions.Image = My.Resources.icon_edit_property_24
        wbpMainCommands.Buttons.Item(BTN_EDIT).Properties.ToolTip = "Edit Selected"

        CommandBarHelper.InitDeactivateDeleteButtons(wbpMainCommands, BTN_DEACTIVATE, BTN_DELETE)

        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.ImageOptions.Image = My.Resources.icon_refresh_24
        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.ToolTip = "Reload from Database"

        ' Shared Excel SVG na ginagamit na rin ng ibang module - kaya
        ' hindi na kailangan ng duplicate na resx entry para dito.
        btnExcel.ImageOptions.SvgImage = My.Resources.excel2_svgrep

    End Sub

    ' =============================================
    ' IIncomeTaxTableMaintenanceView - FORM FIELDS
    ' Peso-value fields: TextEdit na naka-Numeric mask (SetAsCurrency),
    ' kaya Decimal na agad ang EditValue - walang manual string parsing.
    ' =============================================
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SalaryFrom As Decimal Implements IIncomeTaxTableMaintenanceView.SalaryFrom
        Get
            Return If(txtSalaryFrom.EditValue Is Nothing, 0D, Convert.ToDecimal(txtSalaryFrom.EditValue))
        End Get
        Set(value As Decimal)
            txtSalaryFrom.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SalaryTo As Decimal Implements IIncomeTaxTableMaintenanceView.SalaryTo
        Get
            Return If(txtSalaryTo.EditValue Is Nothing, 0D, Convert.ToDecimal(txtSalaryTo.EditValue))
        End Get
        Set(value As Decimal)
            txtSalaryTo.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property TaxPercentage As Decimal Implements IIncomeTaxTableMaintenanceView.TaxPercentage
        Get
            Return If(txtTaxPercentage.EditValue Is Nothing, 0D, Convert.ToDecimal(txtTaxPercentage.EditValue))
        End Get
        Set(value As Decimal)
            txtTaxPercentage.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property FixTaxAmount As Decimal Implements IIncomeTaxTableMaintenanceView.FixTaxAmount
        Get
            Return If(txtFixTaxAmount.EditValue Is Nothing, 0D, Convert.ToDecimal(txtFixTaxAmount.EditValue))
        End Get
        Set(value As Decimal)
            txtFixTaxAmount.EditValue = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsActive As Boolean Implements IIncomeTaxTableMaintenanceView.IsActive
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
    ' IIncomeTaxTableMaintenanceView - GRID
    ' =============================================
    Public Sub BindList(items As List(Of IncomeTaxBracketModel)) Implements IIncomeTaxTableMaintenanceView.BindList
        gridconIncomeTaxList.DataSource = items
    End Sub

    ' =============================================
    ' IIncomeTaxTableMaintenanceView - STATE / UX
    ' =============================================
    Public Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean) _
        Implements IIncomeTaxTableMaintenanceView.SetFormMode

        _isEditing = isEditable
        _isNewRecord = isNewRecord

        '========================================
        ' Fields
        '========================================
        txtSalaryFrom.Properties.ReadOnly = Not isEditable
        txtSalaryTo.Properties.ReadOnly = Not isEditable
        txtTaxPercentage.Properties.ReadOnly = Not isEditable
        txtFixTaxAmount.Properties.ReadOnly = Not isEditable

        gridconIncomeTaxList.Enabled = Not isEditable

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

    Public Sub ClearFields() Implements IIncomeTaxTableMaintenanceView.ClearFields
        txtSalaryFrom.EditValue = Nothing
        txtSalaryTo.EditValue = Nothing
        txtTaxPercentage.EditValue = Nothing
        txtFixTaxAmount.EditValue = Nothing
        IsActive = True
    End Sub

    Public Sub DisplayInfo(message As String) Implements IIncomeTaxTableMaintenanceView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements IIncomeTaxTableMaintenanceView.ShowError
        ShowError(message)
    End Sub

    ' =============================================
    ' #6 VERSIONS (Effective From)
    ' Ang grid ay nagpapakita ng IISANG version. Ang payroll ay gumagamit ng
    ' version na umiiral sa Pay Date ng cutoff (hindi ang napili dito).
    ' =============================================
    Private _bindingVersions As Boolean = False

    Public Sub BindVersions(items As List(Of EffectiveVersionItem), selected As EffectiveVersionItem) _
        Implements IIncomeTaxTableMaintenanceView.BindVersions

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
    Private Sub gridviewIncomeTaxList_FocusedRowChanged(
        sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) _
        Handles gridviewIncomeTaxList.FocusedRowChanged

        If _isEditing Then Return

        Dim id = gridviewIncomeTaxList.GetFocusedRowCellValue("Id")
        If id Is Nothing Then Return

        _presenter.SelectItem(CInt(id))
    End Sub

    Private Sub gridviewIncomeTaxList_Click(sender As Object, e As EventArgs) _
        Handles gridviewIncomeTaxList.Click

        If _isEditing Then Return
        If gridviewIncomeTaxList.SelectedRowsCount = 0 Then Return

        Dim id = gridviewIncomeTaxList.GetFocusedRowCellValue("Id")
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
    ' EXCEL IMPORT / EXPORT (hiwalay sa wbpMainCommands, kaya
    ' sarili niyang SimpleButton sa loob ng grpDetails) - iisang
    ' button lang, may lalabas na prompt para pumili ng Import o
    ' Export.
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