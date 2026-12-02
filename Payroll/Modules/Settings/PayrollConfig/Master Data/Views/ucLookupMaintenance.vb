Imports DevExpress.Mvvm.Native
Imports DevExpress.XtraBars.Docking2010
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Models
Imports Payroll.Lookups.Presenters
Imports Payroll.Lookups.Views

Public Class ucLookupMaintenance
    Implements ILookupMaintenanceView
    Implements IAsyncLoadable

    Private _presenter As LookupPresenter
    Private _isEditing As Boolean = False
    Private _isNewRecord As Boolean = False
    Private _tabTitle As String = "Master Data"

    ' index 0 = separator
    Private Const BTN_NEW As Integer = 1
    Private Const BTN_EDIT As Integer = 2
    Private Const BTN_DEACTIVATE As Integer = 3
    Private Const BTN_DELETE As Integer = 4
    ' index 5 = separator
    Private Const BTN_REFRESH As Integer = 6
    Private _isActive As Boolean = True
    ' index 7 = separator

    ' Tinatawag ito ng AppComposition kapag ginagawa yung 8 instances -
    ' tabTitle ay display text lang (hal. "Branch") para sa Breadcrumb/
    ' PageTitle. Ang tableName mismo ay nasa Presenter na (constructor
    ' injected doon), hindi na kailangan ulitin dito sa View.
    Public Sub SetPresenter(presenter As LookupPresenter, tabTitle As String)
        _presenter = presenter
        _tabTitle = tabTitle
        lblTabPageTitle.Text = tabTitle.ToUpper
    End Sub

    ' =============================================
    ' BREADCRUMB / TITLE - dynamic per instance (8 magkaibang tabTitle)
    ' =============================================
    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return $"Settings > Payroll Setup > Master Data > {_tabTitle}"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return _tabTitle
        End Get
    End Property

    ' =============================================
    ' LOAD (lazy - tinatawag ito ng parent shell sa unang pagbukas
    ' ng bawat tab, hindi lahat ng 8 agad pagbukas ng Settings)
    ' =============================================
    Public Overrides Async Function LoadFormAsync() As Task _
        Implements IAsyncLoadable.LoadFormAsync

        SetupCommandImages()
        SetupGrid()

        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            DisplayValidationError(ex.Message)
        End Try

        ApplyReadOnlyMode(wbpMainCommands)
    End Function

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return Payroll.GlobalShared.Constants.ModuleCodes.Settings_MasterData
        End Get
    End Property

    ' Sadyang naka-OFF ang inline grid editing (kahit pinagana natin ang
    ' NewItemRowPosition sa Designer) - ang TOP FORM (Code/Name/Active)
    ' + buttons na lang ang single edit path, gaya ng Users/Employee
    ' modules. Iniiwasan nito ang pagkalito kung magkaiba ang laman ng
    ' grid cell at ng form kapag pareho silang pwedeng i-edit nang sabay.
    Private Sub SetupGrid()
        With gridviewLookupList
            .OptionsBehavior.Editable = False
            .OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.None
            .OptionsView.ShowAutoFilterRow = True
            .OptionsSelection.EnableAppearanceFocusedCell = False
        End With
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
    ' ILookupMaintenanceView - FORM FIELDS
    ' =============================================
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Code As String Implements ILookupMaintenanceView.Code
        Get
            Return txtCode.Text
        End Get
        Set(value As String)
            txtCode.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Shadows Property Name As String Implements ILookupMaintenanceView.Name
        Get
            Return txtName.Text
        End Get
        Set(value As String)
            txtName.Text = value
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsActive As Boolean Implements ILookupMaintenanceView.IsActive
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
    ' ILookupMaintenanceView - GRID
    ' =============================================
    Public Sub BindList(items As List(Of LookupModel)) Implements ILookupMaintenanceView.BindList
        gridconLookupList.DataSource = items
    End Sub

    ' =============================================
    ' ILookupMaintenanceView - STATE / UX
    ' =============================================
    Public Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean) _
        Implements ILookupMaintenanceView.SetFormMode

        _isEditing = isEditable
        _isNewRecord = isNewRecord

        '========================================
        ' Fields
        '========================================
        txtCode.Properties.ReadOnly = Not isEditable
        txtName.Properties.ReadOnly = Not isEditable

        gridconLookupList.Enabled = Not isEditable

        '========================================
        ' NEW / SAVE / UPDATE BUTTON
        '========================================
        If isEditable Then
            If isNewRecord Then
                ' New Record
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.Caption = " Save"
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_save_24
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Save New Entry"
            Else
                ' Existing Record
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.Caption = " Update"
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ImageOptions.Image = My.Resources.icon_saveAs_24
                wbpMainCommands.Buttons.Item(BTN_NEW).Properties.ToolTip = "Amend Record"
            End If
        Else
            ' Normal View Mode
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
            ' Use your actual Edit icon here if available.
            ' For now, don't change the image if you don't have one.
        End If

        '========================================
        ' DELETE
        '========================================
        CommandBarHelper.ApplyModeState(wbpMainCommands, BTN_DEACTIVATE, BTN_DELETE, isEditable, IsActive, HasEditAccess)

        '========================================
        ' REFRESH
        '========================================
        wbpMainCommands.Buttons.Item(BTN_REFRESH).Properties.Enabled =
        Not isEditable

    End Sub

    Public Sub ClearFields() Implements ILookupMaintenanceView.ClearFields
        txtCode.Text = String.Empty
        txtName.Text = String.Empty
        IsActive = True
    End Sub

    ' NOTE: DisplayInfo/DisplayValidationError (HINDI ShowMessage/
    ' ShowError) - parehong pangalan kasi ang ginagamit ng GlobalShared.
    ' Base.ucBase (minana rito), kaya iba ang pangalan dito para hindi
    ' mag-conflict - eksaktong parehong ayos ng ginawa sa ucUsers.
    ' Sa loob, tinatawag pa rin natin ang minanang ShowMessage/ShowError
    ' mismo (walang duplicate na status label na kailangang gawin dito).
    Public Sub DisplayInfo(message As String) Implements ILookupMaintenanceView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements ILookupMaintenanceView.ShowError
        ShowError(message)
    End Sub

    ' =============================================
    ' GRID SELECTION - dalawang handler (FocusedRowChanged AT Click),
    ' parehong pattern gaya ng ucUsers/ucEmployees.
    ' =============================================
    Private Sub gridviewLookupList_FocusedRowChanged(
        sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) _
        Handles gridviewLookupList.FocusedRowChanged

        If _isEditing Then Return

        Dim id = gridviewLookupList.GetFocusedRowCellValue("Id")
        If id Is Nothing Then Return

        _presenter.SelectItem(CInt(id))
    End Sub

    Private Sub gridviewLookupList_Click(sender As Object, e As EventArgs) _
        Handles gridviewLookupList.Click

        If _isEditing Then Return
        If gridviewLookupList.SelectedRowsCount = 0 Then Return

        Dim id = gridviewLookupList.GetFocusedRowCellValue("Id")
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
                    ' New mode = Save
                    If ConfirmSaveStatus() Then
                        Await _presenter.SaveAsync()
                    End If
                Else
                    ' View mode = New
                    _presenter.StartNew()
                End If

            Case "Edit"
                If _isEditing Then
                    ' Edit mode = Cancel
                    _presenter.CancelEdit()
                Else
                    ' View mode = Edit
                    _presenter.StartEdit()
                End If

            Case "Deactivate"
                If Not _isEditing Then
                    Dim action = If(IsActive,
                                "deactivate",
                                "reactivate")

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
                    ElseIf CommandBarHelper.ConfirmDelete(Me, $"'{Code} - {Name}'") Then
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