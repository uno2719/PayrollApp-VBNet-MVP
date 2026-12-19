' ============================================================
' Leave Settings > Holidays (D24): Leave holiday calendar (tblLeaveHoliday).
' Recurring = bawat taon (HolidayMonth + HolidayDay); one-time = HolidayDate lang.
' Walang FK papunta rito (ang pangalan ng holiday ay kinokopya sa Note ng leave day), kaya ligtas burahin.
' ============================================================
Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Models

Namespace LeaveSettings.Data
    Public Class LeaveHolidayRepository
        Inherits BaseRepository(Of LeaveHolidayModel)
        Implements ILeaveHolidayRepository

        Public Shadows Async Function GetAllAsync() As Task(Of List(Of LeaveHolidayModel)) Implements ILeaveHolidayRepository.GetAllAsync
            Const sql As String =
                "SELECT LeaveHolidayId AS Id, HolidayName, HolidayType, IsRecurring,
                        CAST(HolidayMonth AS INT) AS HolidayMonth, CAST(HolidayDay AS INT) AS HolidayDay, HolidayDate,
                        IsActive, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy
                 FROM dbo.tblLeaveHoliday
                 ORDER BY IsRecurring DESC, HolidayDate, HolidayMonth, HolidayDay"
            Return Await MyBase.GetAllAsync(sql)
        End Function

        Public Async Function DuplicateExistsAsync(item As LeaveHolidayModel) As Task(Of Boolean) Implements ILeaveHolidayRepository.DuplicateExistsAsync
            Const sql As String =
                "SELECT COUNT(1) FROM dbo.tblLeaveHoliday
                 WHERE LeaveHolidayId <> @Id
                   AND ((@IsRecurring = 1 AND IsRecurring = 1 AND HolidayMonth = @HolidayMonth AND HolidayDay = @HolidayDay)
                     OR (@IsRecurring = 0 AND IsRecurring = 0 AND HolidayDate = @HolidayDate))"
            Using conn = GetConnection()
                Dim n = Await conn.ExecuteScalarAsync(Of Integer)(sql, Params(item, Nothing))
                Return n > 0
            End Using
        End Function

        Public Async Function InsertAsync(item As LeaveHolidayModel, userName As String) As Task(Of Integer) Implements ILeaveHolidayRepository.InsertAsync
            Const sql As String =
                "INSERT INTO dbo.tblLeaveHoliday (HolidayName, HolidayType, IsRecurring, HolidayMonth, HolidayDay, HolidayDate, IsActive, CreatedAt, CreatedBy)
                 OUTPUT INSERTED.LeaveHolidayId
                 VALUES (@HolidayName, @HolidayType, @IsRecurring, @HolidayMonth, @HolidayDay, @HolidayDate, @IsActive, GETDATE(), @UserName)"
            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of Integer)(sql, Params(item, userName))
            End Using
        End Function

        Public Async Function UpdateAsync(item As LeaveHolidayModel, userName As String) As Task(Of Boolean) Implements ILeaveHolidayRepository.UpdateAsync
            Const sql As String =
                "UPDATE dbo.tblLeaveHoliday
                    SET HolidayName = @HolidayName, HolidayType = @HolidayType, IsRecurring = @IsRecurring,
                        HolidayMonth = @HolidayMonth, HolidayDay = @HolidayDay, HolidayDate = @HolidayDate,
                        IsActive = @IsActive, UpdatedAt = GETDATE(), UpdatedBy = @UserName
                  WHERE LeaveHolidayId = @Id"
            Dim rows = Await MyBase.ExecuteAsync(sql, Params(item, userName))
            Return rows > 0
        End Function

        Public Async Function DeleteAsync(id As Integer) As Task(Of Integer) Implements ILeaveHolidayRepository.DeleteAsync
            Return Await MyBase.ExecuteAsync("DELETE FROM dbo.tblLeaveHoliday WHERE LeaveHolidayId = @id", New With {id})
        End Function

        ''' <summary>Recurring: Month/Day lang (walang petsa). One-time: petsa lang.</summary>
        Private Shared Function Params(item As LeaveHolidayModel, userName As String) As Object
            Return New With {
                item.Id,
                .HolidayName = item.HolidayName.Trim(),
                item.HolidayType,
                item.IsRecurring,
                .HolidayMonth = If(item.IsRecurring, CType(CByte(item.HolidayMonth.Value), Byte?), Nothing),
                .HolidayDay = If(item.IsRecurring, CType(CByte(item.HolidayDay.Value), Byte?), Nothing),
                .HolidayDate = If(item.IsRecurring, CType(Nothing, Date?), item.HolidayDate.Value.Date),
                item.IsActive,
                .UserName = userName}
        End Function

    End Class
End Namespace
