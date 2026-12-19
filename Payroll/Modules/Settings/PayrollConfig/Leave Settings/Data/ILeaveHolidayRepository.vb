' ============================================================
' Leave Settings > Holidays (D24): Leave holiday calendar (tblLeaveHoliday).
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace LeaveSettings.Data
    Public Interface ILeaveHolidayRepository
        Function GetAllAsync() As Task(Of List(Of LeaveHolidayModel))
        ''' <summary>May ibang holiday na sa parehong recurring Month/Day o one-time na petsa?</summary>
        Function DuplicateExistsAsync(item As LeaveHolidayModel) As Task(Of Boolean)
        Function InsertAsync(item As LeaveHolidayModel, userName As String) As Task(Of Integer)
        Function UpdateAsync(item As LeaveHolidayModel, userName As String) As Task(Of Boolean)
        Function DeleteAsync(id As Integer) As Task(Of Integer)
    End Interface
End Namespace
