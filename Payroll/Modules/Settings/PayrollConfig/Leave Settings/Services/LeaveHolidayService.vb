' ============================================================
' Leave Settings > Holidays (D24). Validation = LeaveApplicationRules.ValidateHoliday (may xUnit).
' Save: may Edit access sa settings_Leave (ang View ang nagdi-disable ng buttons). Delete: Admin lang.
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models

Namespace LeaveSettings.Services
    Public Class LeaveHolidayService
        Implements ILeaveHolidayService

        Private ReadOnly _repository As Data.ILeaveHolidayRepository

        Public Sub New(repository As Data.ILeaveHolidayRepository)
            _repository = repository
        End Sub

        Public Function GetAllAsync() As Task(Of List(Of LeaveHolidayModel)) Implements ILeaveHolidayService.GetAllAsync
            Return _repository.GetAllAsync()
        End Function

        Public Async Function SaveAsync(item As LeaveHolidayModel, userName As String) As Task(Of String) Implements ILeaveHolidayService.SaveAsync
            Dim err = LeaveApplicationRules.ValidateHoliday(item)
            If err IsNot Nothing Then Return err

            If Await _repository.DuplicateExistsAsync(item) Then
                Return $"There is already a holiday on {item.WhenDisplay}. Edit that one instead."
            End If

            If item.Id = 0 Then
                item.Id = Await _repository.InsertAsync(item, userName)
                Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Create, "Leave Holiday", "#" & item.Id,
                                            $"Leave holiday added: {item.HolidayName} ({item.WhenDisplay})", userName:=userName)
            Else
                If Not Await _repository.UpdateAsync(item, userName) Then Return "The holiday was not found (it may have been deleted). Refresh and check."
                Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Update, "Leave Holiday", "#" & item.Id,
                                            $"Leave holiday updated: {item.HolidayName} ({item.WhenDisplay}), active = {item.IsActive}", userName:=userName)
            End If
            Return Nothing
        End Function

        Public Async Function DeleteAsync(item As LeaveHolidayModel, userName As String) As Task(Of String) Implements ILeaveHolidayService.DeleteAsync
            If Not AppSession.IsAdmin Then Return "Only administrators can delete records. Untick 'Active' instead."
            If item Is Nothing OrElse item.Id = 0 Then Return "Please select an entry first."
            Dim n = Await _repository.DeleteAsync(item.Id)
            If n = 0 Then Return "The holiday was not found (it may have been deleted already)."
            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Delete, "Leave Holiday", "#" & item.Id,
                                        $"Leave holiday deleted: {item.HolidayName} ({item.WhenDisplay})", userName:=userName)
            Return Nothing
        End Function

    End Class
End Namespace
