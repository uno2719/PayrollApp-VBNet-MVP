Imports Payroll.GlobalShared.Models

Namespace LeaveSettings.Views
    ''' <summary>Leave Settings > Holidays (D24).</summary>
    Public Interface ILeaveHolidayView
        Property HolidayName As String
        Property HolidayType As String
        Property IsRecurring As Boolean
        ''' <summary>Recurring: buwan at araw lang ang ginagamit (ang taon ay hindi pinapansin).</summary>
        Property HolidayDate As Date?
        Property IsActive As Boolean

        Sub BindList(items As List(Of LeaveHolidayModel))
        Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean)
        Sub ClearFields()
        Sub ShowMessage(message As String)
        Sub ShowError(message As String)
    End Interface
End Namespace
