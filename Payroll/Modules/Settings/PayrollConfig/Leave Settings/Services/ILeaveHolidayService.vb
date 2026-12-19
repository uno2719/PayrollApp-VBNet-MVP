Imports Payroll.GlobalShared.Models

Namespace LeaveSettings.Services
    Public Interface ILeaveHolidayService
        Function GetAllAsync() As Task(Of List(Of LeaveHolidayModel))
        ''' <summary>Nothing = OK; kung hindi, ang mensahe ng mali.</summary>
        Function SaveAsync(item As LeaveHolidayModel, userName As String) As Task(Of String)
        Function DeleteAsync(item As LeaveHolidayModel, userName As String) As Task(Of String)
    End Interface
End Namespace
