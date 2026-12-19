' ============================================================
' Modules/MainMenu/Leave/Views/ucLeave.vb
' ============================================================
' D23 (Leave L1) + D24 (Leave L2): Main > Leave.
'   Tab "Applications" (D24) ... leave filing galing sa Leave Form: New, Edit/Revise, Approve, Reject, Cancel,
'                      Form Received, View. May "Show" filter at reminder ng "Form pending" (lahat ng taon).
'   Tab "Balances" ... bawat employee + leave type: Entitlement, Carried fwd, Adjustments, Used, Pending, Year-end, Remaining
'                      (double-click = buksan ang Ledger ng employee + leave type na iyon)
'   Tab "Ledger" ..... lahat ng linya ng taon (credit/debit), may auto-filter
'
' Ang grid columns ay ginagawa sa code (SetupGrids), hindi sa Designer - para maikli ang Designer
' at iisang lugar lang ang caption/format.
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraBars.Docking2010
Imports DevExpress.XtraEditors
Imports DevExpress.XtraGrid.Columns
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.LeaveModule.Presenters
Imports Payroll.LeaveModule.Views

Public Class ucLeave
    Implements ILeaveView
    Implements IAsyncLoadable
    Implements IRefreshOnShow

    Private _presenter As LeavePresenter

    ''' <summary>Habang nagse-set ang code ng spnYear, huwag mag-reload sa EditValueChanged.</summary>
    Private _suppressYearEvent As Boolean = True

    ''' <summary>Lahat ng application na galing sa huling load (ang grid ay naka-filter mula rito).</summary>
    Private _applications As New List(Of LeaveApplicationRow)

    Public Sub SetPresenter(presenter As LeavePresenter)
        _presenter = presenter
    End Sub

    ' ========================================================
    ' IDENTITY
    ' ========================================================
    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Main > Leave"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Leave"
        End Get
    End Property

    ''' <summary>Kapareho ng aceLeave.Tag sa frmMain at ng ModuleCode sa tblModules.</summary>
    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return ModuleCodes.Main_Leave
        End Get
    End Property

    ' ========================================================
    ' LOAD / REFRESH
    ' ========================================================
    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        SetupGrids()
        cboAppStatus.Properties.Items.Clear()
        cboAppStatus.Properties.Items.AddRange(LeaveAppFilter.Items)
        cboAppStatus.SelectedItem = LeaveAppFilter.Active

        _suppressYearEvent = True
        spnYear.Value = Date.Today.Year
        _suppressYearEvent = False

        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try

        ' Sa DULO: View Only = Refresh/Export lang. Admin-only na buttons para sa hindi Admin.
        ApplyReadOnlyMode(wbpMainCommands)
        ApplyReadOnlyMode(wbpAppCommands)
        ApplyAdminOnlyButtons()
    End Function

    Public Async Function RefreshOnShowAsync() As Task Implements IRefreshOnShow.RefreshOnShowAsync
        If _presenter Is Nothing Then Return
        Await _presenter.RefreshOnShowAsync()
    End Function

    Private Sub ApplyAdminOnlyButtons()
        If _presenter Is Nothing OrElse _presenter.IsAdmin Then Return
        For Each btn As DevExpress.XtraEditors.ButtonPanel.IBaseButton In wbpMainCommands.Buttons
            If Not TypeOf btn Is WindowsUIButton Then Continue For
            Dim tag = btn.Properties.Tag?.ToString()
            If tag = "Delete" OrElse tag = "Undo" OrElse tag = "Settings" Then
                btn.Properties.Enabled = False
                btn.Properties.ToolTip = "Administrators only."
            End If
        Next
    End Sub

    ' ========================================================
    ' GRIDS
    ' ========================================================
    Private Sub SetupGrids()
        SetupView(gridviewBalances)
        gridviewBalances.Columns.Clear()
        AddCol(gridviewBalances, "EmployeeNo", "Employee No", 90)
        AddCol(gridviewBalances, "EmployeeName", "Employee Name", 200)
        AddCol(gridviewBalances, "DepartmentName", "Department", 140)
        AddCol(gridviewBalances, "EmployeeStatus", "Status", 80)
        AddCol(gridviewBalances, "LeaveTypeCode", "Leave", 55)
        AddDaysCol(gridviewBalances, "Entitlement", "Entitlement")
        AddDaysCol(gridviewBalances, "CarriedForward", "Carried Fwd")
        AddDaysCol(gridviewBalances, "Adjustments", "Adjustments")
        AddDaysCol(gridviewBalances, "Used", "Used")
        AddDaysCol(gridviewBalances, "Pending", "Pending")
        AddDaysCol(gridviewBalances, "YearEnd", "Converted / Forfeited")
        AddDaysCol(gridviewBalances, "Remaining", "Remaining")
        Dim available = AddDaysCol(gridviewBalances, "Available", "Available")
        available.AppearanceCell.Font = New Font(gridviewBalances.Appearance.Row.Font, FontStyle.Bold)
        available.AppearanceCell.Options.UseFont = True
        available.ToolTip = "Remaining minus Pending (paid days of leaves filed but not yet approved)"
        gridviewBalances.OptionsView.ShowFooter = True
        For Each f In {"Entitlement", "Used", "Pending", "Remaining"}
            gridviewBalances.Columns(f).Summary.Add(DevExpress.Data.SummaryItemType.Sum, f, "{0:n2}")
        Next

        SetupView(gridviewLedger)
        gridviewLedger.Columns.Clear()
        AddCol(gridviewLedger, "TxnDate", "Date", 80, "MM/dd/yyyy")
        AddCol(gridviewLedger, "EmployeeNo", "Employee No", 90)
        AddCol(gridviewLedger, "EmployeeName", "Employee Name", 190)
        AddCol(gridviewLedger, "LeaveTypeCode", "Leave", 55)
        AddCol(gridviewLedger, "EntryType", "Entry", 75)
        AddDaysCol(gridviewLedger, "Days", "Days", "+#,##0.##;-#,##0.##")
        AddCol(gridviewLedger, "BasisNote", "Basis", 220)
        AddCol(gridviewLedger, "Remarks", "Remarks", 220)
        AddCol(gridviewLedger, "RunId", "Run #", 55)
        AddCol(gridviewLedger, "CreatedBy", "By", 80)
        AddCol(gridviewLedger, "CreatedAt", "Created", 120, "MM/dd/yyyy hh:mm tt")

        ' D24 Applications
        SetupView(gridviewApplications)
        gridviewApplications.Columns.Clear()
        AddCol(gridviewApplications, "AppNo", "App No", 95)
        AddCol(gridviewApplications, "Status", "Status", 80)
        AddCol(gridviewApplications, "FormDisplay", "Leave Form", 75)
        AddCol(gridviewApplications, "EmployeeNo", "Employee No", 85)
        AddCol(gridviewApplications, "EmployeeName", "Employee Name", 180)
        AddCol(gridviewApplications, "LeaveTypeCode", "Leave", 50)
        Dim em = AddCol(gridviewApplications, "IsEmergency", "Emerg.", 50)
        em.ToolTip = "Emergency leave (on the Leave Form)"
        AddCol(gridviewApplications, "DatesDisplay", "Date/s", 150)
        AddDaysCol(gridviewApplications, "TotalDays", "Days")
        AddDaysCol(gridviewApplications, "PaidDays", "Paid")
        AddDaysCol(gridviewApplications, "LwopDays", "LWOP")
        AddCol(gridviewApplications, "PayDisplay", "Form says", 80)
        AddCol(gridviewApplications, "Reason", "Reason", 220)
        AddCol(gridviewApplications, "DateFiled", "Filed", 80, "MM/dd/yyyy")
        AddCol(gridviewApplications, "FormApprovedBy", "Approved by (form)", 110)
        AddCol(gridviewApplications, "StatusReason", "Status remarks", 200)
        AddCol(gridviewApplications, "RevisedFromAppNo", "Revision of", 95)
        AddCol(gridviewApplications, "ApprovedBy", "Approved by", 80)
        AddCol(gridviewApplications, "CreatedBy", "Encoded by", 80)
        AddCol(gridviewApplications, "CreatedAt", "Encoded", 120, "MM/dd/yyyy hh:mm tt")
        AddCol(gridviewApplications, "DepartmentName", "Department", 130)
        gridviewApplications.OptionsView.ShowFooter = True
        For Each f In {"TotalDays", "PaidDays", "LwopDays"}
            gridviewApplications.Columns(f).Summary.Add(DevExpress.Data.SummaryItemType.Sum, f, "{0:n2}")
        Next
        gridviewApplications.Columns("AppNo").Summary.Add(DevExpress.Data.SummaryItemType.Count, "AppNo", "{0} leave(s)")
    End Sub

    Private Shared Sub SetupView(view As GridView)
        With view
            .OptionsBehavior.Editable = False
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ShowAutoFilterRow = True
            .OptionsView.ColumnAutoWidth = False
            .OptionsSelection.EnableAppearanceFocusedCell = False
            .FocusRectStyle = DrawFocusRectStyle.RowFocus
        End With
    End Sub

    Private Shared Function AddCol(view As GridView, field As String, caption As String, width As Integer,
                                   Optional dateFormat As String = Nothing) As GridColumn
        Dim col = view.Columns.AddVisible(field, caption)
        col.Width = width
        If dateFormat IsNot Nothing Then
            col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
            col.DisplayFormat.FormatString = dateFormat
        End If
        Return col
    End Function

    Private Shared Function AddDaysCol(view As GridView, field As String, caption As String,
                                       Optional format As String = "#,##0.##") As GridColumn
        Dim col = AddCol(view, field, caption, 85)
        col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        col.DisplayFormat.FormatString = format
        col.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far
        col.AppearanceCell.Options.UseTextOptions = True
        col.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far
        col.AppearanceHeader.Options.UseTextOptions = True
        Return col
    End Function

    ' ========================================================
    ' ILeaveView
    ' ========================================================
    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property SelectedYear As Integer Implements ILeaveView.SelectedYear
        Get
            Return CInt(spnYear.Value)
        End Get
        Set(value As Integer)
            spnYear.Value = value      ' ang EditValueChanged ang magre-reload
        End Set
    End Property

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property SelectedBalance As LeaveBalanceRow Implements ILeaveView.SelectedBalance
        Get
            Return TryCast(gridviewBalances.GetFocusedRow(), LeaveBalanceRow)
        End Get
    End Property

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property SelectedLedgerEntry As LeaveLedgerRow Implements ILeaveView.SelectedLedgerEntry
        Get
            If tabLeave.SelectedTabPage IsNot tabLedger Then Return Nothing
            Return TryCast(gridviewLedger.GetFocusedRow(), LeaveLedgerRow)
        End Get
    End Property

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property SelectedApplication As LeaveApplicationRow Implements ILeaveView.SelectedApplication
        Get
            If tabLeave.SelectedTabPage IsNot tabApplications Then Return Nothing
            Return TryCast(gridviewApplications.GetFocusedRow(), LeaveApplicationRow)
        End Get
    End Property

    Public Sub BindYear(data As LeaveYearData) Implements ILeaveView.BindYear
        Dim balances = data.Balances
        Dim ledger = data.Ledger
        gridconBalances.DataSource = balances
        gridconLedger.DataSource = ledger

        _applications = If(data.Applications, New List(Of LeaveApplicationRow))
        ApplyApplicationFilter()

        lblFormPending.Visible = data.FormPendingCount > 0
        lblFormPending.Text = $"Reminder: {data.FormPendingCount} leave(s) still waiting for the Leave Form / reason (all years) - click to show"

        Dim employees = balances.Select(Function(b) b.RecordId).Distinct().Count()
        lblYearInfo.Text = If(ledger.Count = 0,
            $"No leave credits for {SelectedYear} yet. Click 'Year Credit' to post the Jan 1 credits.",
            $"{employees} employee(s), {ledger.Count} ledger line(s). Balances are computed from the ledger.")
    End Sub

    ''' <summary>Filter ng Applications grid (client-side). Ang "Form pending" ay lahat ng taon; ang iba ay taon na naka-pili.</summary>
    Private Sub ApplyApplicationFilter()
        Dim filter = If(cboAppStatus.SelectedItem?.ToString(), LeaveAppFilter.Active)
        Dim year = SelectedYear
        Dim inYear = _applications.Where(Function(a) a.LeaveYear = year)
        Dim rows As IEnumerable(Of LeaveApplicationRow)
        Select Case filter
            Case LeaveAppFilter.Pending : rows = inYear.Where(Function(a) a.Status = LeaveAppStatus.Pending)
            Case LeaveAppFilter.Approved : rows = inYear.Where(Function(a) a.Status = LeaveAppStatus.Approved)
            Case LeaveAppFilter.Rejected : rows = inYear.Where(Function(a) a.Status = LeaveAppStatus.Rejected)
            Case LeaveAppFilter.Cancelled : rows = inYear.Where(Function(a) a.Status = LeaveAppStatus.Cancelled)
            Case LeaveAppFilter.FormPending
                rows = _applications.Where(Function(a) Not a.FormReceived AndAlso LeaveAppStatus.Active.Contains(a.Status))
            Case LeaveAppFilter.All : rows = inYear
            Case Else : rows = inYear.Where(Function(a) LeaveAppStatus.Active.Contains(a.Status))
        End Select
        gridconApplications.DataSource = rows.ToList()
    End Sub

    Public Function ShowApplicationDialog(context As LeaveApplicationDialogContext) As LeaveApplicationInput _
        Implements ILeaveView.ShowApplicationDialog
        Using dlg As New frmLeaveApplication(context)
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return Nothing
            Return dlg.Result
        End Using
    End Function

    Public Function AskReason(title As String, prompt As String, initialReason As String,
                              askApprovedBy As Boolean, initialApprovedBy As String) As (Reason As String, ApprovedBy As String)? _
        Implements ILeaveView.AskReason
        Using dlg As New frmLeaveReason(title, prompt, initialReason, askApprovedBy, initialApprovedBy)
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return Nothing
            Return (dlg.ReasonText, dlg.ApprovedByText)
        End Using
    End Function

    Public Function Confirm(message As String) As Boolean Implements ILeaveView.Confirm
        Return XtraMessageBox.Show(FindForm(), message, "Confirm", MessageBoxButtons.YesNo,
                                   MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    Public Function ShowCreditRunDialog(year As Integer,
                                        previewFunc As Func(Of Integer, Date, Task(Of List(Of LeaveCreditPreviewRow)))) As (Year As Integer, AsOf As Date)? _
        Implements ILeaveView.ShowCreditRunDialog
        Using dlg As New frmLeaveCreditRun(year, previewFunc)
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return Nothing
            Return (dlg.SelectedYear, dlg.SelectedAsOf)
        End Using
    End Function

    Public Function ShowAdjustDialog(employees As List(Of LeaveEmployeeItem), leaveTypes As List(Of LeaveLookupItem),
                                     year As Integer, recordId As Integer?, leaveTypeId As Integer?) As LeaveAdjustRequest _
        Implements ILeaveView.ShowAdjustDialog
        Using dlg As New frmLeaveAdjust(employees, leaveTypes, year, recordId, leaveTypeId)
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return Nothing
            Return dlg.Request
        End Using
    End Function

    Public Function ShowSettingsDialog(settings As LeaveSettingsModel, groups As List(Of LeaveLookupItem)) As LeaveSettingsModel _
        Implements ILeaveView.ShowSettingsDialog
        Using dlg As New frmLeaveModuleSettings(settings, groups)
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return Nothing
            Return dlg.Result
        End Using
    End Function

    ' Ang ucBase na ang may ShowLoading/ShowError/... (IBaseView) - dito lang ikinakabit sa ILeaveView.
    Private Sub BeginBusy() Implements ILeaveView.ShowLoading
        ShowLoading()
    End Sub

    Private Sub EndBusy() Implements ILeaveView.HideLoading
        HideLoading()
    End Sub

    Private Sub DisplayError(message As String) Implements ILeaveView.ShowError
        ShowError(message)
    End Sub

    Private Sub DisplayMessage(message As String) Implements ILeaveView.ShowMessage
        ShowMessage(message)
    End Sub

    ' ========================================================
    ' EVENTS
    ' ========================================================
    Private Async Sub spnYear_EditValueChanged(sender As Object, e As EventArgs) Handles spnYear.EditValueChanged
        If _suppressYearEvent OrElse _presenter Is Nothing OrElse Not IsLoaded Then Return
        gridviewLedger.ActiveFilterString = String.Empty
        Await _presenter.RefreshAsync()
    End Sub

    ''' <summary>Double-click sa balance = ipakita ang ledger ng employee + leave type na iyon.</summary>
    Private Sub gridviewBalances_DoubleClick(sender As Object, e As EventArgs) Handles gridviewBalances.DoubleClick
        Dim b = SelectedBalance
        If b Is Nothing Then Return
        gridviewLedger.ActiveFilterString =
            $"[EmployeeNo] = '{b.EmployeeNo.Replace("'", "''")}' AND [LeaveTypeCode] = '{b.LeaveTypeCode.Replace("'", "''")}'"
        tabLeave.SelectedTabPage = tabLedger
    End Sub

    ' ---- D24 Applications ----
    Private Sub cboAppStatus_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboAppStatus.SelectedIndexChanged
        If Not IsLoaded Then Return
        ApplyApplicationFilter()
    End Sub

    Private Sub lblFormPending_Click(sender As Object, e As EventArgs) Handles lblFormPending.Click
        tabLeave.SelectedTabPage = tabApplications
        cboAppStatus.SelectedItem = LeaveAppFilter.FormPending
        ApplyApplicationFilter()
    End Sub

    Private Async Sub gridviewApplications_DoubleClick(sender As Object, e As EventArgs) Handles gridviewApplications.DoubleClick
        If _presenter Is Nothing OrElse SelectedApplication Is Nothing Then Return
        Try
            Await _presenter.ViewSelectedApplicationAsync()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

    ''' <summary>Double-click sa USE/UNUSE ng Ledger = buksan ang application.</summary>
    Private Async Sub gridviewLedger_DoubleClick(sender As Object, e As EventArgs) Handles gridviewLedger.DoubleClick
        Dim row = TryCast(gridviewLedger.GetFocusedRow(), LeaveLedgerRow)
        If _presenter Is Nothing OrElse row Is Nothing OrElse Not row.RefApplicationId.HasValue Then Return
        Try
            Await _presenter.ViewApplicationByIdAsync(row.RefApplicationId.Value)
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

    ''' <summary>Kulay: Form pending = pula; Rejected/Cancelled = abo.</summary>
    Private Sub gridviewApplications_RowStyle(sender As Object, e As RowStyleEventArgs) Handles gridviewApplications.RowStyle
        If e.RowHandle < 0 Then Return
        Dim app = TryCast(gridviewApplications.GetRow(e.RowHandle), LeaveApplicationRow)
        If app Is Nothing Then Return
        If Not LeaveAppStatus.Active.Contains(app.Status) Then
            e.Appearance.ForeColor = Color.Gray
        ElseIf Not app.FormReceived Then
            e.Appearance.ForeColor = Color.Firebrick
        End If
    End Sub

    Private Async Sub wbpAppCommands_ButtonClick(sender As Object, e As ButtonEventArgs) Handles wbpAppCommands.ButtonClick
        If _presenter Is Nothing Then Return
        Dim tag = e.Button.Properties.Tag?.ToString().Trim()
        Try
            Select Case tag
                Case "AppNew" : Await _presenter.NewApplicationAsync()
                Case "AppEdit" : Await _presenter.EditOrReviseSelectedAsync()
                Case "AppApprove" : Await _presenter.ApproveSelectedAsync()
                Case "AppReject" : Await _presenter.RejectSelectedAsync()
                Case "AppCancel" : Await _presenter.CancelSelectedAsync()
                Case "AppForm" : Await _presenter.FormReceivedSelectedAsync()
                Case "Details" : Await _presenter.ViewSelectedApplicationAsync()
            End Select
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

    Private Async Sub wbpMainCommands_ButtonClick(sender As Object, e As ButtonEventArgs) Handles wbpMainCommands.ButtonClick
        If _presenter Is Nothing Then Return
        Dim tag = e.Button.Properties.Tag?.ToString().Trim()
        Try
            Select Case tag
                Case "Credit" : Await _presenter.RunYearCreditAsync()
                Case "Adjust" : Await _presenter.AddAdjustmentAsync()
                Case "Delete"
                    If tabLeave.SelectedTabPage IsNot tabLedger Then
                        ShowError("Open the Ledger tab and select the adjustment to delete.")
                        Return
                    End If
                    Await _presenter.DeleteEntryAsync()
                Case "Undo" : Await _presenter.UndoLatestRunAsync()
                Case "Settings" : Await _presenter.EditSettingsAsync()
                Case "Export" : ExportActiveGrid()
                Case "Refresh" : Await _presenter.RefreshAsync()
            End Select
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Sub

    Private Sub ExportActiveGrid()
        Dim view As GridView
        Dim what As String
        If tabLeave.SelectedTabPage Is tabLedger Then
            view = gridviewLedger : what = "Ledger"
        ElseIf tabLeave.SelectedTabPage Is tabApplications Then
            view = gridviewApplications : what = "Applications"
        Else
            view = gridviewBalances : what = "Balances"
        End If
        If view.RowCount = 0 Then
            ShowError("Nothing to export.")
            Return
        End If

        Dim name = $"Leave{what}_{SelectedYear}.xlsx"
        Dim path = ExcelHelper.PromptSaveExcelFile(name, "Export leave " & what.ToLowerInvariant())
        If String.IsNullOrWhiteSpace(path) Then Return

        Try
            view.ExportToXlsx(path)
            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
        Catch ex As Exception
            ShowError("Could not export or open the file:" & Environment.NewLine & ex.Message)
        End Try
    End Sub

End Class
