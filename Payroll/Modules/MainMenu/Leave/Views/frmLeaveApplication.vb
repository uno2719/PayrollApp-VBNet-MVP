' ============================================================
' Modules/MainMenu/Leave/Views/frmLeaveApplication.vb
' ============================================================
' D24 (Leave L2): Leave Application (kopya ng hard-copy Leave Form).
'   Mode: New / Edit (PENDING) / Revise (APPROVED -> cancel luma + bagong application) / View (read-only).
'
'   Kaliwa ... Employee, Leave type (+ Emergency), From/To, Whole/AM/PM, With/Without Pay, Date filed,
'              Form pending, Reason, Approved by (sa form), at buod ng balance (Paid vs LWOP).
'   Kanan .... isang row bawat petsa: uncheck ang rest day (holiday = naka-uncheck na), Whole/AM/PM bawat araw.
'
' Ang Paid/LWOP sa screen ay PREVIEW (LeaveApplicationRules.ComputeSplit). Ang totoo ay kinukuwenta ulit
' ng Service pag-save/approve gamit ang pinakabagong balance. Bago isara, tinatawag ang context.ValidateFunc
' (overlap, kulang na balance, atbp.) para hindi mawala ang na-type kapag may mali.
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Controls
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Columns
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Public Class frmLeaveApplication

    Private ReadOnly _ctx As LeaveApplicationDialogContext
    Private _days As New BindingList(Of LeaveApplicationDay)
    Private _avail As LeaveAvailability
    Private _split As LeaveSplitResult
    Private _loading As Boolean = True
    ''' <summary>Para hindi mapatungan ng lumang sagot ang bago (mabilis na palit ng employee/leave type).</summary>
    Private _availRequest As Integer

    Private Const RestDayNote As String = "Rest day"

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property Result As LeaveApplicationInput

    Public Sub New(context As LeaveApplicationDialogContext)
        InitializeComponent()
        _ctx = context
    End Sub

    Private ReadOnly Property IsViewOnly As Boolean
        Get
            Return _ctx.Mode = LeaveDialogMode.ViewOnly
        End Get
    End Property

    ' ========================================================
    ' LOAD
    ' ========================================================
    Private Async Sub frmLeaveApplication_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _loading = True
        SetupLookups()
        SetupDaysGrid()

        Dim ex = _ctx.Existing
        Select Case _ctx.Mode
            Case LeaveDialogMode.NewApplication
                Text = "New Leave Application"
                lblAppNoValue.Text = "(new - number is given on save)"
            Case LeaveDialogMode.EditPending
                Text = $"Edit Leave Application - {ex.AppNo}"
                lblAppNoValue.Text = $"{ex.AppNo}  (PENDING)"
            Case LeaveDialogMode.Revise
                Text = $"Revise Leave Application - {ex.AppNo}"
                lblAppNoValue.Text = $"(new) - revision of {ex.AppNo}"
            Case Else
                Text = $"Leave Application - {ex.AppNo}"
                lblAppNoValue.Text = $"{ex.AppNo}  ({ex.Status})"
        End Select

        If ex Is Nothing Then
            If _ctx.DefaultRecordId.HasValue Then lueEmployee.EditValue = _ctx.DefaultRecordId.Value
            If _ctx.DefaultLeaveTypeId.HasValue Then lueLeaveType.EditValue = _ctx.DefaultLeaveTypeId.Value
            rgPay.EditValue = True
            dtFiled.EditValue = Date.Today
            cboPortion.SelectedItem = PortionCaption(LeaveDayPortion.Whole)
        Else
            lueEmployee.EditValue = ex.RecordId
            lueLeaveType.EditValue = ex.LeaveTypeId
            chkEmergency.Checked = ex.IsEmergency
            rgPay.EditValue = ex.WithPay
            dtFiled.EditValue = ex.DateFiled
            chkFormPending.Checked = Not ex.FormReceived
            memoReason.Text = If(ex.Reason, "")
            txtApprovedBy.Text = If(ex.FormApprovedBy, "")
            dtFrom.EditValue = ex.DateFrom
            dtTo.EditValue = ex.DateTo

            Dim existingDays = If(_ctx.ExistingDays, New List(Of LeaveApplicationDay)).Select(Function(d) d.Clone()).ToList()
            If _ctx.Mode <> LeaveDialogMode.ViewOnly Then
                For Each d In existingDays
                    d.DayId = 0
                    d.ApplicationId = 0
                Next
            End If
            Dim allSame = existingDays.Where(Function(d) d.IsCounted).Select(Function(d) d.Portion).Distinct().ToList()
            cboPortion.SelectedItem = PortionCaption(If(allSame.Count = 1, allSame(0), LeaveDayPortion.Whole))
            _days = New BindingList(Of LeaveApplicationDay)(existingDays)
            gridDays.DataSource = _days
        End If

        ApplyMode()
        _loading = False

        If IsViewOnly Then
            ShowStoredSummary()
        Else
            Await RefreshAvailabilityAsync()
        End If
    End Sub

    Private Sub SetupLookups()
        With lueEmployee.Properties
            .DataSource = _ctx.Employees
            .ValueMember = "RecordId"
            .DisplayMember = "Display"
            .NullText = "(select employee)"
            .ShowHeader = False
            .SearchMode = SearchMode.AutoFilter
            .AutoSearchColumnIndex = 0
            ' Mas malapad ang popup kaysa sa editor para buo ang "EmployeeNo - Pangalan" (r2).
            .BestFitMode = BestFitMode.None
            .PopupWidth = 470
            .DropDownRows = 12
            .Columns.Clear()
            .Columns.Add(New LookUpColumnInfo("Display", "Employee", 360))
            .Columns.Add(New LookUpColumnInfo("EmployeeStatus", "Status", 100))
        End With

        With lueLeaveType.Properties
            .DataSource = _ctx.LeaveTypes
            .ValueMember = "Id"
            .DisplayMember = "Display"
            .NullText = "(select leave type)"
            .ShowHeader = False
            .BestFitMode = BestFitMode.None
            .PopupWidth = 300
            .Columns.Clear()
            .Columns.Add(New LookUpColumnInfo("Display", "Leave Type", 210))
            .Columns.Add(New LookUpColumnInfo("Category", "Category", 80))
        End With

        cboPortion.Properties.Items.Clear()
        cboPortion.Properties.Items.AddRange(LeaveDayPortion.All.Select(Function(p) PortionCaption(p)).ToArray())

        rgPay.Properties.Items.Clear()
        rgPay.Properties.Items.Add(New RadioGroupItem(True, "With Pay"))
        rgPay.Properties.Items.Add(New RadioGroupItem(False, "Without Pay"))

        cboWeekday.Properties.Items.Clear()
        cboWeekday.Properties.Items.AddRange([Enum].GetNames(GetType(DayOfWeek)))
        cboWeekday.SelectedItem = DayOfWeek.Sunday.ToString()
    End Sub

    Private Shared Function PortionCaption(portion As String) As String
        Select Case portion
            Case LeaveDayPortion.AM : Return "AM half"
            Case LeaveDayPortion.PM : Return "PM half"
            Case Else : Return "Whole day"
        End Select
    End Function

    Private Shared Function PortionFromCaption(caption As String) As String
        Select Case caption
            Case "AM half" : Return LeaveDayPortion.AM
            Case "PM half" : Return LeaveDayPortion.PM
            Case Else : Return LeaveDayPortion.Whole
        End Select
    End Function

    Private Sub SetupDaysGrid()
        Dim repoCheck As New RepositoryItemCheckEdit()
        Dim repoPortion As New RepositoryItemComboBox()
        repoPortion.Items.AddRange(LeaveDayPortion.All)
        repoPortion.TextEditStyle = TextEditStyles.DisableTextEditor
        Dim repoNote As New RepositoryItemTextEdit()
        repoNote.MaxLength = 150
        gridDays.RepositoryItems.AddRange(New RepositoryItem() {repoCheck, repoPortion, repoNote})

        ' Ang checkbox ay agad na "post" para agad ma-recompute ang Paid/LWOP.
        AddHandler repoCheck.EditValueChanged, Sub(s, a) viewDays.PostEditor()
        AddHandler repoPortion.EditValueChanged, Sub(s, a) viewDays.PostEditor()

        With viewDays
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ColumnAutoWidth = False
            .OptionsView.ShowFooter = True
            .OptionsCustomization.AllowSort = False
            .OptionsCustomization.AllowFilter = False
            .OptionsBehavior.Editable = Not IsViewOnly
            .Columns.Clear()
        End With

        Dim colDate = AddDayCol("LeaveDate", "Date", 80, False)
        colDate.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        colDate.DisplayFormat.FormatString = AppConstants.DisplayDateFormat
        AddDayCol("DayName", "Day", 40, False)
        Dim cCounted = AddDayCol("IsCounted", "Leave?", 50, True)
        cCounted.ColumnEdit = repoCheck
        Dim cPortion = AddDayCol("Portion", "Whole/Half", 75, True)
        cPortion.ColumnEdit = repoPortion
        Dim cDays = AddDayCol("Days", "Days", 45, False)
        cDays.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        cDays.DisplayFormat.FormatString = "0.##"
        cDays.Summary.Add(DevExpress.Data.SummaryItemType.Sum, "Days", "{0:0.##}")
        AddDayCol("PayDisplay", "Paid / LWOP", 105, False)
        Dim cNote = AddDayCol("Note", "Note", 140, True)
        cNote.ColumnEdit = repoNote
    End Sub

    Private Function AddDayCol(field As String, caption As String, width As Integer, editable As Boolean) As GridColumn
        Dim col = viewDays.Columns.AddVisible(field, caption)
        col.Width = width
        col.OptionsColumn.AllowEdit = editable AndAlso Not IsViewOnly
        col.OptionsColumn.TabStop = editable
        Return col
    End Function

    Private Sub ApplyMode()
        If IsViewOnly Then
            For Each c As Control In Controls
                Dim be = TryCast(c, BaseEdit)
                If be IsNot Nothing Then be.Properties.ReadOnly = True
            Next
            btnSave.Visible = False
            btnSaveApprove.Visible = False
            btnUncheckWeekday.Enabled = False
            btnCheckAll.Enabled = False
            cboWeekday.Enabled = False
            btnCancel.Text = "Close"
            lblDates.Text = "Dates"
            Return
        End If

        btnSaveApprove.Visible = _ctx.CanApprove
        UpdateReasonState()
    End Sub

    ' ========================================================
    ' DATES -> ROWS
    ' ========================================================
    Private Function SelectedFrom() As Date?
        If dtFrom.EditValue Is Nothing OrElse dtFrom.EditValue Is DBNull.Value Then Return Nothing
        Return dtFrom.DateTime.Date
    End Function

    Private Function SelectedTo() As Date?
        If dtTo.EditValue Is Nothing OrElse dtTo.EditValue Is DBNull.Value Then Return Nothing
        Return dtTo.DateTime.Date
    End Function

    Private Async Sub dtFrom_EditValueChanged(sender As Object, e As EventArgs) Handles dtFrom.EditValueChanged
        If _loading Then Return
        Dim f = SelectedFrom()
        Dim t = SelectedTo()
        ' Isang araw ang default: kapag wala pang "To" o mas maaga sa "From", sundan ang "From".
        If f.HasValue AndAlso (Not t.HasValue OrElse t.Value < f.Value) Then
            _loading = True
            dtTo.EditValue = f.Value
            _loading = False
        End If
        Await RebuildDaysAsync()
    End Sub

    Private Async Sub dtTo_EditValueChanged(sender As Object, e As EventArgs) Handles dtTo.EditValueChanged
        If _loading Then Return
        Await RebuildDaysAsync()
    End Sub

    Private Async Function RebuildDaysAsync() As Task
        Dim f = SelectedFrom()
        Dim t = SelectedTo()
        Dim oldYear = If(_days.Count > 0, _days(0).LeaveDate.Year, -1)

        If Not f.HasValue OrElse Not t.HasValue OrElse t.Value < f.Value Then
            _days = New BindingList(Of LeaveApplicationDay)()
        Else
            Dim rows = LeaveApplicationRules.BuildDays(f.Value, t.Value, PortionFromCaption(cboPortion.Text), _ctx.Holidays, _days)
            _days = New BindingList(Of LeaveApplicationDay)(rows)
        End If
        gridDays.DataSource = _days

        Dim newYear = If(_days.Count > 0, _days(0).LeaveDate.Year, -1)
        If newYear <> oldYear OrElse _avail Is Nothing Then
            Await RefreshAvailabilityAsync()
        Else
            RecomputeSplit()
        End If
    End Function

    Private Sub cboPortion_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboPortion.SelectedIndexChanged
        If _loading Then Return
        Dim p = PortionFromCaption(cboPortion.Text)
        For Each d In _days
            d.Portion = p
        Next
        gridDays.RefreshDataSource()
        RecomputeSplit()
    End Sub

    Private Sub viewDays_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles viewDays.CellValueChanged
        If _loading Then Return
        If e.Column.FieldName = "IsCounted" Then
            Dim d = TryCast(viewDays.GetRow(e.RowHandle), LeaveApplicationDay)
            If d IsNot Nothing Then
                If Not d.IsCounted AndAlso String.IsNullOrWhiteSpace(d.Note) Then d.Note = RestDayNote
                If d.IsCounted AndAlso d.Note = RestDayNote Then d.Note = Nothing
            End If
        End If
        RecomputeSplit()
    End Sub

    Private Sub btnUncheckWeekday_Click(sender As Object, e As EventArgs) Handles btnUncheckWeekday.Click
        Dim dayName = cboWeekday.Text
        Dim hits = 0
        For Each d In _days
            If d.LeaveDate.DayOfWeek.ToString() = dayName AndAlso d.IsCounted Then
                d.IsCounted = False
                If String.IsNullOrWhiteSpace(d.Note) Then d.Note = RestDayNote
                hits += 1
            End If
        Next
        gridDays.RefreshDataSource()
        RecomputeSplit()
        If hits = 0 Then XtraMessageBox.Show(Me, $"No checked {dayName} in the dates.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub btnCheckAll_Click(sender As Object, e As EventArgs) Handles btnCheckAll.Click
        For Each d In _days
            If LeaveApplicationRules.HolidayNames(d.LeaveDate, _ctx.Holidays) Is Nothing Then
                d.IsCounted = True
                If d.Note = RestDayNote Then d.Note = Nothing
            End If
        Next
        gridDays.RefreshDataSource()
        RecomputeSplit()
    End Sub

    ' ========================================================
    ' BALANCE / PAID vs LWOP
    ' ========================================================
    Private Async Sub lueEmployee_EditValueChanged(sender As Object, e As EventArgs) Handles lueEmployee.EditValueChanged
        If _loading Then Return
        Await RefreshAvailabilityAsync()
    End Sub

    Private Async Sub lueLeaveType_EditValueChanged(sender As Object, e As EventArgs) Handles lueLeaveType.EditValueChanged
        If _loading Then Return
        Await RefreshAvailabilityAsync()
    End Sub

    Private Sub rgPay_EditValueChanged(sender As Object, e As EventArgs) Handles rgPay.EditValueChanged
        If _loading Then Return
        RecomputeSplit()
    End Sub

    Private Sub chkFormPending_CheckedChanged(sender As Object, e As EventArgs) Handles chkFormPending.CheckedChanged
        UpdateReasonState()
    End Sub

    Private Sub UpdateReasonState()
        lblReason.Text = If(chkFormPending.Checked, "Reason (later):", "Reason:")
        memoReason.Properties.NullValuePrompt = If(chkFormPending.Checked,
            "optional for now - encode it when the Leave Form arrives",
            "copy the reason from the Leave Form (required)")
    End Sub

    Private Function SelectedRecordId() As Integer
        Return If(lueEmployee.EditValue Is Nothing OrElse lueEmployee.EditValue Is DBNull.Value, 0, CInt(lueEmployee.EditValue))
    End Function

    Private Function SelectedLeaveTypeId() As Integer
        Return If(lueLeaveType.EditValue Is Nothing OrElse lueLeaveType.EditValue Is DBNull.Value, 0, CInt(lueLeaveType.EditValue))
    End Function

    Private Function SelectedYear() As Integer
        Dim f = SelectedFrom()
        Return If(f.HasValue, f.Value.Year, _ctx.DefaultYear)
    End Function

    Private Function WithPay() As Boolean
        Return rgPay.EditValue Is Nothing OrElse rgPay.EditValue Is DBNull.Value OrElse CBool(rgPay.EditValue)
    End Function

    Private Async Function RefreshAvailabilityAsync() As Task
        If IsViewOnly Then Return
        Dim recordId = SelectedRecordId()
        Dim typeId = SelectedLeaveTypeId()
        _availRequest += 1
        Dim myRequest = _availRequest

        If recordId = 0 OrElse typeId = 0 OrElse _ctx.AvailabilityFunc Is Nothing Then
            _avail = Nothing
            RecomputeSplit()
            Return
        End If

        Try
            Dim a = Await _ctx.AvailabilityFunc(recordId, typeId, SelectedYear())
            If myRequest <> _availRequest OrElse IsDisposed Then Return     ' may mas bagong tanong na
            _avail = a
        Catch ex As Exception
            _avail = Nothing
            lblWarning.Text = "Could not read the balance: " & ex.Message
        End Try
        RecomputeSplit()
    End Function

    Private Sub RecomputeSplit()
        If IsViewOnly Then Return
        Dim counted = LeaveApplicationRules.CountedDays(_days)
        Dim warn As New List(Of String)
        Dim f = SelectedFrom()
        Dim t = SelectedTo()
        If f.HasValue AndAlso t.HasValue AndAlso f.Value.Year <> t.Value.Year Then
            warn.Add($"A leave can't cross the year: file Dec {f.Value.Year} and Jan {t.Value.Year} as two applications.")
        End If
        If f.HasValue AndAlso t.HasValue AndAlso (t.Value - f.Value).TotalDays + 1 > LeaveApplicationRules.MaxSpanDays Then
            warn.Add($"The leave is longer than {LeaveApplicationRules.MaxSpanDays} calendar days. Please check the dates.")
        End If

        If _avail Is Nothing Then
            _split = Nothing
            For Each d In _days
                d.PaidDays = 0D
                d.LwopDays = 0D
            Next
            lblSummary.Text = $"This leave: {counted:0.##} day(s)" & Environment.NewLine & Environment.NewLine &
                              "Select the employee and the leave type to see the balance."
        Else
            _split = LeaveApplicationRules.ComputeSplit(_days, _avail.Available, _avail.IsPaidType, WithPay(), _ctx.AutoSplitLwop)
            Dim year = SelectedYear()
            Dim nl = Environment.NewLine
            Dim summary = $"{year} balance (ledger) : {_avail.Remaining,7:0.##}" & nl
            If _avail.ReviseCredit <> 0D Then summary &= $"+ back from {_ctx.Existing?.AppNo}: {_avail.ReviseCredit:0.##}" & nl
            summary &= $"- other PENDING leaves : {_avail.PendingOthers,7:0.##}" & nl &
                       $"= Available            : {_avail.Available,7:0.##}" & nl & nl &
                       $"This leave: {_split.TotalDays:0.##} day(s)  ->  Paid {_split.PaidDays:0.##}   LWOP {_split.LwopDays:0.##}"
            lblSummary.Text = summary

            If _avail.IsPaidType AndAlso WithPay() AndAlso Not _avail.HasLedger Then
                If LeaveCreditRules.IsEligibleStatus(_avail.EmployeeStatus, LeaveEmployeeStatus.Regular) Then
                    warn.Add($"No {year} leave credit yet for this employee and leave type. Run 'Year Credit' first, " &
                             "or the days will be LWOP.")
                Else
                    warn.Add($"Status is {If(String.IsNullOrWhiteSpace(_avail.EmployeeStatus), "(blank)", _avail.EmployeeStatus)}: " &
                             "no leave credits, so the days are LWOP.")
                End If
            End If
            If _split.Message IsNot Nothing Then warn.Add(_split.Message)
        End If

        lblWarning.Text = String.Join(Environment.NewLine, warn)
        viewDays.RefreshData()
    End Sub

    ''' <summary>View mode: ipakita ang naka-save (hindi kinukuwenta ulit) + kasaysayan ng status.</summary>
    Private Sub ShowStoredSummary()
        Dim a = _ctx.Existing
        Dim nl = Environment.NewLine
        Dim summary = $"{a.TotalDays:0.##} day(s)  ->  Paid {a.PaidDays:0.##}   LWOP {a.LwopDays:0.##}" & nl &
                      $"Encoded {a.CreatedAt:MM/dd/yyyy hh:mm tt} by {a.CreatedBy}"
        If a.ApprovedAt.HasValue Then summary &= nl & $"Approved {a.ApprovedAt.Value:MM/dd/yyyy hh:mm tt} by {a.ApprovedBy}"
        If a.RejectedAt.HasValue Then summary &= nl & $"Rejected {a.RejectedAt.Value:MM/dd/yyyy hh:mm tt} by {a.RejectedBy}"
        If a.CancelledAt.HasValue Then summary &= nl & $"Cancelled {a.CancelledAt.Value:MM/dd/yyyy hh:mm tt} by {a.CancelledBy}"
        If Not String.IsNullOrWhiteSpace(a.RevisedFromAppNo) Then summary &= nl & $"Revision of {a.RevisedFromAppNo}"
        lblSummary.Text = summary
        grpSummary.Text = " STATUS: " & a.Status

        Dim warn As New List(Of String)
        If Not String.IsNullOrWhiteSpace(a.StatusReason) Then warn.Add("Remarks: " & a.StatusReason)
        If Not a.FormReceived AndAlso LeaveAppStatus.Active.Contains(a.Status) Then warn.Add("Leave Form still pending (reminder).")
        lblWarning.Text = String.Join(nl, warn)
    End Sub

    ' ========================================================
    ' SAVE
    ' ========================================================
    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        Await TrySaveAsync(False)
    End Sub

    Private Async Sub btnSaveApprove_Click(sender As Object, e As EventArgs) Handles btnSaveApprove.Click
        Await TrySaveAsync(True)
    End Sub

    Private Function BuildInput(approveNow As Boolean) As LeaveApplicationInput
        viewDays.PostEditor()
        viewDays.UpdateCurrentRow()
        Dim f = SelectedFrom()
        Dim t = SelectedTo()
        Return New LeaveApplicationInput With {
            .ApplicationId = If(_ctx.Mode = LeaveDialogMode.EditPending, _ctx.Existing.ApplicationId, 0),
            .ReviseOfId = If(_ctx.Mode = LeaveDialogMode.Revise, _ctx.Existing.ApplicationId, CType(Nothing, Integer?)),
            .RecordId = SelectedRecordId(),
            .LeaveTypeId = SelectedLeaveTypeId(),
            .DateFrom = If(f, Date.MinValue),
            .DateTo = If(t, Date.MinValue),
            .DateFiled = If(dtFiled.EditValue Is Nothing OrElse dtFiled.EditValue Is DBNull.Value, Date.MinValue, dtFiled.DateTime.Date),
            .IsEmergency = chkEmergency.Checked,
            .WithPay = WithPay(),
            .Reason = If(memoReason.Text, "").Trim(),
            .FormReceived = Not chkFormPending.Checked,
            .FormApprovedBy = If(txtApprovedBy.Text, "").Trim(),
            .Days = _days.Select(Function(d) d.Clone()).ToList(),
            .ApproveNow = approveNow}
    End Function

    Private Async Function TrySaveAsync(approveNow As Boolean) As Task
        Dim input = BuildInput(approveNow)

        Dim err = LeaveApplicationRules.ValidateInput(input)
        If err IsNot Nothing Then
            XtraMessageBox.Show(Me, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If approveNow AndAlso _split IsNot Nothing AndAlso _split.ShortDays > 0D Then
            If XtraMessageBox.Show(Me, _split.Message & Environment.NewLine & Environment.NewLine & "Save and approve anyway?", Text,
                                   MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
        End If

        ' Huling check sa database (overlap, status, balance) - bukas pa ang dialog kapag may mali.
        If _ctx.ValidateFunc IsNot Nothing Then
            SetBusy(True)
            Try
                err = Await _ctx.ValidateFunc(input)
            Catch ex As Exception
                err = ex.Message
            Finally
                SetBusy(False)
            End Try
            If err IsNot Nothing Then
                XtraMessageBox.Show(Me, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
        End If

        _Result = BuildInput(approveNow)     ' bagong kopya (ang ValidateFunc ay pwedeng nagbago ng Paid/LWOP ng kopya)
        DialogResult = DialogResult.OK
        Close()
    End Function

    Private Sub SetBusy(busy As Boolean)
        btnSave.Enabled = Not busy
        btnSaveApprove.Enabled = Not busy
        btnCancel.Enabled = Not busy
        UseWaitCursor = busy
    End Sub

End Class