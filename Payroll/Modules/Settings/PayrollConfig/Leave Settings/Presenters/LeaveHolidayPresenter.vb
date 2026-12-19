' ============================================================
' Leave Settings > Holidays (D24). Parehong daloy ng LeaveTypePresenter: piliin -> Edit -> Save/Cancel.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace LeaveSettings.Presenters

    Public Class LeaveHolidayPresenter

        Private ReadOnly _view As Views.ILeaveHolidayView
        Private ReadOnly _service As Services.ILeaveHolidayService
        Private ReadOnly _userName As String

        Private _selectedId As Integer = 0
        Private _isNewMode As Boolean = False
        Private _currentList As New List(Of LeaveHolidayModel)

        Public Sub New(view As Views.ILeaveHolidayView, service As Services.ILeaveHolidayService, userName As String)
            _view = view
            _service = service
            _userName = userName
        End Sub

        Public Async Function LoadAsync() As Task
            Await LoadListAsync()
            _selectedId = 0
            _isNewMode = False
            _view.ClearFields()
            _view.SetFormMode(False, False)
        End Function

        Private Async Function LoadListAsync() As Task
            _currentList = (Await _service.GetAllAsync()).
                OrderByDescending(Function(h) h.IsRecurring).ThenBy(Function(h) h.SortKey).ToList()
            _view.BindList(_currentList)
        End Function

        Public Function HasSelection() As Boolean
            Return _selectedId > 0
        End Function

        Public Function SelectedItem() As LeaveHolidayModel
            Return _currentList.FirstOrDefault(Function(x) x.Id = _selectedId)
        End Function

        Public Sub StartNew()
            _selectedId = 0
            _isNewMode = True
            _view.ClearFields()
            _view.SetFormMode(True, True)
        End Sub

        Public Sub SelectItem(id As Integer)
            _selectedId = id
            _isNewMode = False
            Dim h = SelectedItem()
            If h IsNot Nothing Then
                _view.HolidayName = h.HolidayName
                _view.HolidayType = h.HolidayType
                _view.IsRecurring = h.IsRecurring
                _view.HolidayDate = ToFormDate(h)
                _view.IsActive = h.IsActive
            End If
            _view.SetFormMode(False, False)
        End Sub

        ''' <summary>Recurring: ipakita bilang petsa sa taong ito (Feb 29 = sa susunod na leap year).</summary>
        Private Shared Function ToFormDate(h As LeaveHolidayModel) As Date?
            If Not h.IsRecurring Then Return h.HolidayDate
            If Not h.HolidayMonth.HasValue OrElse Not h.HolidayDay.HasValue Then Return Nothing
            Dim y = Date.Today.Year
            While h.HolidayDay.Value > Date.DaysInMonth(y, h.HolidayMonth.Value)
                y += 1
            End While
            Return New Date(y, h.HolidayMonth.Value, h.HolidayDay.Value)
        End Function

        Public Sub StartEdit()
            If _selectedId = 0 Then
                _view.ShowError("Please select an entry first.")
                Return
            End If
            _isNewMode = False
            _view.SetFormMode(True, False)
        End Sub

        Public Sub CancelEdit()
            If _selectedId > 0 AndAlso Not _isNewMode Then
                SelectItem(_selectedId)
            Else
                _selectedId = 0
                _isNewMode = False
                _view.ClearFields()
                _view.SetFormMode(False, False)
            End If
        End Sub

        Public Async Function SaveAsync() As Task
            Dim d = _view.HolidayDate
            Dim item As New LeaveHolidayModel With {
                .Id = If(_isNewMode, 0, _selectedId),
                .HolidayName = If(_view.HolidayName, "").Trim(),
                .HolidayType = If(_view.HolidayType, "").Trim(),
                .IsRecurring = _view.IsRecurring,
                .HolidayMonth = If(d.HasValue AndAlso _view.IsRecurring, d.Value.Month, CType(Nothing, Integer?)),
                .HolidayDay = If(d.HasValue AndAlso _view.IsRecurring, d.Value.Day, CType(Nothing, Integer?)),
                .HolidayDate = If(_view.IsRecurring, CType(Nothing, Date?), d),
                .IsActive = _view.IsActive}

            Dim err As String
            Try
                err = Await _service.SaveAsync(item, _userName)
            Catch ex As Exception
                err = ex.Message
            End Try
            If err IsNot Nothing Then
                _view.ShowError(err)
                Return
            End If

            _view.ShowMessage(If(_isNewMode, "Holiday added.", "Holiday updated."))
            _selectedId = 0
            _isNewMode = False
            _view.ClearFields()
            _view.SetFormMode(False, False)
            Await LoadListAsync()
        End Function

        Public Async Function DeleteSelectedAsync() As Task
            Dim h = SelectedItem()
            If h Is Nothing Then
                _view.ShowError("Please select an entry first.")
                Return
            End If
            Dim err As String
            Try
                err = Await _service.DeleteAsync(h, _userName)
            Catch ex As Exception
                err = ex.Message
            End Try
            If err IsNot Nothing Then
                _view.ShowError(err)
                Return
            End If
            _view.ShowMessage("Holiday deleted.")
            _selectedId = 0
            _view.ClearFields()
            _view.SetFormMode(False, False)
            Await LoadListAsync()
        End Function

    End Class

End Namespace
