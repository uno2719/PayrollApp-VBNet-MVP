' ============================================================
' Modules/MainMenu/Leave/Presenters/LeavePresenter.vb
' ============================================================
' D23 (Leave L1): Main > Leave.
'   Balances tab ... balance bawat employee + leave type (kinuwenta mula sa ledger)
'   Ledger tab ..... lahat ng credit/debit ng taon (audit trail ng leave)
'   Mga aksyon ..... Year Credit (preview -> post), Adjustment, Delete Entry, Undo Credit Run, Settings
' ============================================================
Imports Payroll.GlobalShared.Base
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
                _view.BindYear(data.Balances, data.Ledger)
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
