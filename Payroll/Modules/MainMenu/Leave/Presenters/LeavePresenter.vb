' ============================================================
' Modules/MainMenu/Leave/Presenters/LeavePresenter.vb
' ============================================================
' D23 (Leave L1): Main > Leave.
'   Balances tab ... balance bawat employee + leave type (kinuwenta mula sa ledger)
'   Ledger tab ..... lahat ng credit/debit ng taon (audit trail ng leave)
'   Mga aksyon ..... Year Credit (preview -> post), Adjustment, Delete Entry, Undo Credit Run, Settings
'   D24 (L2) ....... Applications tab: New, Edit/Revise, Approve, Reject, Cancel, Form Received, View
' ============================================================
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.LeaveModule.Services
Imports Payroll.LeaveModule.Views

Namespace LeaveModule.Presenters

    Public Class LeavePresenter
        Inherits BasePresenter(Of ILeaveView)

        Private ReadOnly _service As LeaveService
        Private ReadOnly _currentUser As String

        Public Sub New(view As ILeaveView, service As LeaveService, currentUser As String)
            MyBase.New(view)
            _service = service
            _currentUser = currentUser
        End Sub

        Public ReadOnly Property CanEdit As Boolean
            Get
                Return LeaveService.CanEdit()
            End Get
        End Property

        Public ReadOnly Property IsAdmin As Boolean
            Get
                Return LeaveService.IsAdmin()
            End Get
        End Property

        ' ========================================================
        ' LOAD / REFRESH
        ' ========================================================
        Public Function LoadAsync() As Task
            Return RefreshAsync()
        End Function

        ''' <summary>IRefreshOnShow: bagong employee / leave rule / credit mula sa ibang PC.</summary>
        Public Function RefreshOnShowAsync() As Task
            Return RefreshAsync()
        End Function

        Public Async Function RefreshAsync() As Task
            _view.ShowLoading()
            Try
                Dim data = Await _service.GetYearAsync(_view.SelectedYear)
                _view.BindYear(data)
            Catch ex As Exception
                _view.ShowError("Could not load the leave balances: " & ex.Message)
            Finally
                _view.HideLoading()
            End Try
        End Function

        ' ========================================================
        ' YEAR CREDIT
        ' ========================================================
        Public Async Function RunYearCreditAsync() As Task
            If Not CanEdit Then
                _view.ShowError("You have View Only access to the Leave module.")
                Return
            End If

            Dim choice = _view.ShowCreditRunDialog(_view.SelectedYear,
                                                   Function(y, asOf) _service.BuildCreditPreviewAsync(y, asOf))
            If Not choice.HasValue Then Return

            Await RunActionAsync(Function() _service.PostCreditRunAsync(choice.Value.Year, choice.Value.AsOf, _currentUser),
                                 choice.Value.Year)
        End Function

        Public Async Function UndoLatestRunAsync() As Task
            If Not IsAdmin Then
                _view.ShowError("Only administrators can undo a leave credit run.")
                Return
            End If

            Dim run As LeaveCreditRunInfo
            Try
                run = Await _service.GetLatestRunAsync(_view.SelectedYear)
            Catch ex As Exception
                _view.ShowError(ex.Message)
                Return
            End Try

            If run Is Nothing Then
                _view.ShowMessage($"There is no credit run to undo for {_view.SelectedYear}.")
                Return
            End If

            If Not _view.Confirm($"Undo leave credit run #{run.RunId} for {run.LeaveYear}?" & Environment.NewLine & Environment.NewLine &
                                 $"Posted {run.RunAt:MM/dd/yyyy hh:mm tt} by {run.RunBy} (as of {run.AsOfDate:MM/dd/yyyy}), {run.PostedCount} line(s)." &
                                 Environment.NewLine &
                                 "Those credit lines will be removed from the ledger. Adjustments are not touched.") Then Return

            Await RunActionAsync(Function() _service.UndoRunAsync(run, _currentUser), _view.SelectedYear)
        End Function

        ' ========================================================
        ' ADJUSTMENT / DELETE
        ' ========================================================
        Public Async Function AddAdjustmentAsync() As Task
            If Not CanEdit Then
                _view.ShowError("You have View Only access to the Leave module.")
                Return
            End If

            Dim employees As List(Of LeaveEmployeeItem)
            Dim types As List(Of LeaveLookupItem)
            Try
                employees = Await _service.GetEmployeesAsync()
                types = Await _service.GetCreditLeaveTypesAsync()
            Catch ex As Exception
                _view.ShowError(ex.Message)
                Return
            End Try

            Dim sel = _view.SelectedBalance
            Dim request = _view.ShowAdjustDialog(employees, types, _view.SelectedYear,
                                                 If(sel Is Nothing, CType(Nothing, Integer?), sel.RecordId),
                                                 If(sel Is Nothing, CType(Nothing, Integer?), sel.LeaveTypeId))
            If request Is Nothing Then Return

            Await RunActionAsync(Function() _service.AddAdjustmentAsync(request, _currentUser), request.LeaveYear)
        End Function

        Public Async Function DeleteEntryAsync() As Task
            Dim entry = _view.SelectedLedgerEntry
            If entry Is Nothing Then
                _view.ShowError("Select an entry in the Ledger tab first.")
                Return
            End If
            If Not _view.Confirm($"Delete this {entry.EntryType} entry?" & Environment.NewLine & Environment.NewLine &
                                 $"{entry.EmployeeNo} {entry.EmployeeName} - {entry.LeaveTypeCode} {entry.LeaveYear}: " &
                                 $"{entry.Days:+0.##;-0.##} day(s)" & Environment.NewLine & $"Remarks: {entry.Remarks}") Then Return

            Await RunActionAsync(Function() _service.DeleteEntryAsync(entry, _currentUser), _view.SelectedYear)
        End Function

        ' ========================================================
        ' SETTINGS
        ' ========================================================
        Public Async Function EditSettingsAsync() As Task
            If Not IsAdmin Then
                _view.ShowError("Only administrators can change the Leave module settings.")
                Return
            End If

            Dim settings As LeaveSettingsModel
            Dim groups As List(Of LeaveLookupItem)
            Try
                settings = Await _service.GetSettingsAsync()
                groups = Await _service.GetLeaveGroupsAsync()
            Catch ex As Exception
                _view.ShowError(ex.Message)
                Return
            End Try

            Dim edited = _view.ShowSettingsDialog(settings, groups)
            If edited Is Nothing Then Return

            Await RunActionAsync(Function() _service.SaveSettingsAsync(edited, _currentUser), Nothing)
        End Function

        ' ========================================================
        ' D24 (L2) APPLICATIONS
        ' ========================================================
        Public Async Function NewApplicationAsync() As Task
            If Not CanEdit Then
                _view.ShowError("You have View Only access to the Leave module.")
                Return
            End If
            Dim ctx = Await BuildDialogContextAsync(LeaveDialogMode.NewApplication, Nothing)
            If ctx Is Nothing Then Return
            Await ShowAndSaveAsync(ctx)
        End Function

        ''' <summary>PENDING = Edit; APPROVED = Revise (cancel luma + bagong application).</summary>
        Public Async Function EditOrReviseSelectedAsync() As Task
            If Not CanEdit Then
                _view.ShowError("You have View Only access to the Leave module.")
                Return
            End If
            Dim app = _view.SelectedApplication
            If app Is Nothing Then
                _view.ShowError("Select an application first.")
                Return
            End If

            Dim mode As LeaveDialogMode
            If LeaveApplicationRules.CanEditPending(app) Then
                mode = LeaveDialogMode.EditPending
            ElseIf LeaveApplicationRules.CanRevise(app) Then
                If Not _view.Confirm($"{app.AppNo} is already APPROVED." & Environment.NewLine & Environment.NewLine &
                                     "Revise = the old application will be CANCELLED (its paid days go back to the balance) and a new " &
                                     "application will be saved in its place. Both stay in the history." & Environment.NewLine & Environment.NewLine &
                                     "Continue?") Then Return
                mode = LeaveDialogMode.Revise
            Else
                _view.ShowError($"{app.AppNo} is {app.Status}. Only PENDING (edit) or APPROVED (revise) applications can be changed.")
                Return
            End If

            Dim ctx = Await BuildDialogContextAsync(mode, app)
            If ctx Is Nothing Then Return
            Await ShowAndSaveAsync(ctx)
        End Function

        Public Async Function ViewSelectedApplicationAsync() As Task
            Dim app = _view.SelectedApplication
            If app Is Nothing Then
                _view.ShowError("Select an application first.")
                Return
            End If
            Await ViewApplicationByIdAsync(app.ApplicationId)
        End Function

        ''' <summary>Read-only na view (hal. double-click sa USE/UNUSE ng Ledger).</summary>
        Public Async Function ViewApplicationByIdAsync(applicationId As Integer) As Task
            Dim app As LeaveApplicationRow
            Try
                app = Await _service.GetApplicationAsync(applicationId)
            Catch ex As Exception
                _view.ShowError(ex.Message)
                Return
            End Try
            If app Is Nothing Then
                _view.ShowError("The application was not found. Refresh and check.")
                Return
            End If
            Dim ctx = Await BuildDialogContextAsync(LeaveDialogMode.ViewOnly, app)
            If ctx Is Nothing Then Return
            _view.ShowApplicationDialog(ctx)
        End Function

        Public Async Function ApproveSelectedAsync() As Task
            If Not CanEdit Then
                _view.ShowError("You have View Only access to the Leave module.")
                Return
            End If
            Dim app = _view.SelectedApplication
            If app Is Nothing Then
                _view.ShowError("Select an application first.")
                Return
            End If
            If Not LeaveApplicationRules.CanApprove(app) Then
                _view.ShowError($"{app.AppNo} is {app.Status}. Only PENDING applications can be approved.")
                Return
            End If

            Dim p As LeaveApprovePreview
            _view.ShowLoading()
            Try
                p = Await _service.PreviewApproveAsync(app)
            Catch ex As Exception
                _view.HideLoading()
                _view.ShowError(ex.Message)
                Return
            End Try
            _view.HideLoading()
            If p.ErrorMessage IsNot Nothing Then
                _view.ShowError(p.ErrorMessage)
                Return
            End If

            Dim nl = Environment.NewLine
            Dim msg = $"Approve {app.AppNo}?{nl}{nl}{app.EmployeeNo} {app.EmployeeName}{nl}" &
                      $"{app.LeaveTypeCode} {app.DatesDisplay}: {p.Split.TotalDays:0.##} day(s){nl}" &
                      $"Paid: {p.Split.PaidDays:0.##}    LWOP: {p.Split.LwopDays:0.##}"
            If p.Split.Message IsNot Nothing Then msg &= nl & nl & p.Split.Message
            If Not app.FormReceived Then msg &= nl & nl & "Note: the Leave Form is still pending (it stays in the reminder list)."
            If Not _view.Confirm(msg) Then Return

            Await RunActionAsync(Function() _service.ApproveAsync(app, _currentUser), app.LeaveYear)
        End Function

        Public Async Function RejectSelectedAsync() As Task
            Dim app = RequireSelected(AddressOf LeaveApplicationRules.CanReject, "Only PENDING applications can be rejected.")
            If app Is Nothing Then Return
            Dim answer = _view.AskReason("Reject Leave Application",
                                         $"Reject {app.AppNo} ({app.EmployeeName}, {app.LeaveTypeCode} {app.DatesDisplay})?" &
                                         Environment.NewLine & "Reason:", Nothing, False, Nothing)
            If Not answer.HasValue Then Return
            Await RunActionAsync(Function() _service.RejectAsync(app, answer.Value.Reason, _currentUser), app.LeaveYear)
        End Function

        Public Async Function CancelSelectedAsync() As Task
            Dim app = RequireSelected(AddressOf LeaveApplicationRules.CanCancel, "Only PENDING or APPROVED applications can be cancelled.")
            If app Is Nothing Then Return
            Dim prompt = $"Cancel {app.AppNo} ({app.EmployeeName}, {app.LeaveTypeCode} {app.DatesDisplay})?"
            If app.Status = LeaveAppStatus.Approved AndAlso app.PaidDays > 0D Then
                prompt &= Environment.NewLine & $"{app.PaidDays:0.##} paid day(s) will be returned to the balance (UNUSE in the ledger)."
            End If
            prompt &= Environment.NewLine & "Reason (e.g. reported for work):"
            Dim answer = _view.AskReason("Cancel Leave Application", prompt, Nothing, False, Nothing)
            If Not answer.HasValue Then Return
            Await RunActionAsync(Function() _service.CancelAsync(app, answer.Value.Reason, _currentUser), app.LeaveYear)
        End Function

        Public Async Function FormReceivedSelectedAsync() As Task
            Dim app = RequireSelected(AddressOf LeaveApplicationRules.CanMarkFormReceived,
                                      "This application is not waiting for a Leave Form (already received, or rejected/cancelled).")
            If app Is Nothing Then Return
            Dim answer = _view.AskReason("Leave Form Received",
                                         $"{app.AppNo} ({app.EmployeeName}, {app.LeaveTypeCode} {app.DatesDisplay})" &
                                         Environment.NewLine & "Reason (copy it from the Leave Form):",
                                         app.Reason, True, app.FormApprovedBy)
            If Not answer.HasValue Then Return
            Await RunActionAsync(Function() _service.MarkFormReceivedAsync(app, answer.Value.Reason, answer.Value.ApprovedBy, _currentUser),
                                 Nothing)
        End Function

        Private Function RequireSelected(allowed As Func(Of LeaveApplicationRow, Boolean), notAllowedMessage As String) As LeaveApplicationRow
            If Not CanEdit Then
                _view.ShowError("You have View Only access to the Leave module.")
                Return Nothing
            End If
            Dim app = _view.SelectedApplication
            If app Is Nothing Then
                _view.ShowError("Select an application first.")
                Return Nothing
            End If
            If Not allowed(app) Then
                _view.ShowError($"{app.AppNo} ({app.Status}): {notAllowedMessage}")
                Return Nothing
            End If
            Return app
        End Function

        ''' <summary>Kinukuha ang lahat ng kailangan ng dialog nang sabay. Nothing kapag pumalya (naipakita na ang error).</summary>
        Private Async Function BuildDialogContextAsync(mode As LeaveDialogMode, existing As LeaveApplicationRow) As Task(Of LeaveApplicationDialogContext)
            _view.ShowLoading()
            Try
                Dim employeesTask = _service.GetEmployeesAsync()
                Dim typesTask = _service.GetApplicationLeaveTypesAsync()
                Dim holidaysTask = _service.GetActiveHolidaysAsync()
                Dim settingsTask = _service.GetSettingsAsync()
                Dim daysTask As Task(Of List(Of LeaveApplicationDay)) =
                    If(existing Is Nothing, Task.FromResult(New List(Of LeaveApplicationDay)),
                       _service.GetApplicationDaysAsync(existing.ApplicationId))
                Await Task.WhenAll(employeesTask, typesTask, holidaysTask, settingsTask, daysTask)

                Dim employees = employeesTask.Result
                Dim types = typesTask.Result
                If existing IsNot Nothing Then
                    ' Inactive na employee / leave type: idagdag para makita pa rin sa dialog.
                    If Not employees.Any(Function(e) e.RecordId = existing.RecordId) Then
                        employees.Add(New LeaveEmployeeItem With {.RecordId = existing.RecordId, .EmployeeNo = existing.EmployeeNo,
                                                                  .EmployeeName = existing.EmployeeName, .EmployeeStatus = existing.EmployeeStatus})
                    End If
                    If Not types.Any(Function(t) t.Id = existing.LeaveTypeId) Then
                        types.Add(New LeaveLookupItem With {.Id = existing.LeaveTypeId, .Code = existing.LeaveTypeCode,
                                                            .Category = existing.LeaveCategory})
                    End If
                End If

                Dim excludeId As Integer? = If(mode = LeaveDialogMode.EditPending, existing.ApplicationId, CType(Nothing, Integer?))
                Dim reviseId As Integer? = If(mode = LeaveDialogMode.Revise, existing.ApplicationId, CType(Nothing, Integer?))

                Return New LeaveApplicationDialogContext With {
                    .Mode = mode,
                    .Existing = existing,
                    .ExistingDays = daysTask.Result,
                    .Employees = employees,
                    .LeaveTypes = types,
                    .Holidays = holidaysTask.Result,
                    .AutoSplitLwop = settingsTask.Result.AutoSplitLwop,
                    .CanApprove = CanEdit,
                    .DefaultYear = _view.SelectedYear,
                    .AvailabilityFunc = Function(r, t, y) _service.GetAvailabilityAsync(r, t, y, excludeId, reviseId),
                    .ValidateFunc = Async Function(i As LeaveApplicationInput) As Task(Of String)
                                        Dim check = Await _service.CheckApplicationAsync(i)
                                        Return check.ErrorMessage
                                    End Function}
            Catch ex As Exception
                _view.ShowError("Could not open the leave application: " & ex.Message)
                Return Nothing
            Finally
                _view.HideLoading()
            End Try
        End Function

        Private Async Function ShowAndSaveAsync(ctx As LeaveApplicationDialogContext) As Task
            Dim input = _view.ShowApplicationDialog(ctx)
            If input Is Nothing Then Return
            Await RunActionAsync(Function() _service.SaveApplicationAsync(input, _currentUser), input.LeaveYear)
        End Function

        ' ========================================================
        ' HELPER
        ' ========================================================
        ''' <summary>Patakbuhin ang aksyon, ipakita ang resulta, at i-reload (sa taon ng aksyon kung iba).</summary>
        Private Async Function RunActionAsync(action As Func(Of Task(Of LeaveActionResult)), reloadYear As Integer?) As Task
            Dim result As LeaveActionResult
            _view.ShowLoading()
            Try
                result = Await action()
            Catch ex As Exception
                _view.HideLoading()
                _view.ShowError(ex.Message)
                Return
            End Try
            _view.HideLoading()

            If Not result.Success Then
                _view.ShowError(result.Message)
                Return
            End If

            If reloadYear.HasValue AndAlso reloadYear.Value <> _view.SelectedYear Then
                _view.SelectedYear = reloadYear.Value     ' ang pagpalit ng taon sa View ang magre-reload
            Else
                Await RefreshAsync()
            End If
            _view.ShowMessage(result.Message)
        End Function

    End Class

End Namespace
