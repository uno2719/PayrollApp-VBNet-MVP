' ============================================================
' Payroll.Tests/LeaveApplicationTests.vb - Delivery 24: Leave L2 (applications)
' ============================================================
' Sinusubok ang LeaveApplicationRules (pure): pagbuo ng per-date rows (holiday auto-uncheck, recurring vs one-time),
' half-day, Paid/LWOP split (auto-split on/off, Without Pay, Unpaid type, walang balance), overlap (WHOLE vs AM/PM),
' validation (year boundary, reason / Form pending), Pending sa Balances, AppNo at petsa sa remarks.
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class LeaveApplicationTests

    Private Shared Function Holidays() As List(Of LeaveHolidayModel)
        Return New List(Of LeaveHolidayModel) From {
            New LeaveHolidayModel With {.Id = 1, .HolidayName = "Christmas Day", .IsRecurring = True, .HolidayMonth = 12, .HolidayDay = 25},
            New LeaveHolidayModel With {.Id = 2, .HolidayName = "Rizal Day", .IsRecurring = True, .HolidayMonth = 12, .HolidayDay = 30},
            New LeaveHolidayModel With {.Id = 3, .HolidayName = "Special Day", .IsRecurring = False, .HolidayDate = New Date(2026, 12, 24)},
            New LeaveHolidayModel With {.Id = 4, .HolidayName = "Old Holiday", .IsRecurring = True, .HolidayMonth = 12, .HolidayDay = 28, .IsActive = False}}
    End Function

    Private Shared Function Days(from As Date, [to] As Date, Optional portion As String = LeaveDayPortion.Whole) As List(Of LeaveApplicationDay)
        Return LeaveApplicationRules.BuildDays(from, [to], portion, Nothing)
    End Function

    Private Shared Function Input(from As Date, [to] As Date) As LeaveApplicationInput
        Return New LeaveApplicationInput With {
            .RecordId = 1, .LeaveTypeId = 1, .DateFrom = from, .DateTo = [to], .DateFiled = from.AddDays(-7),
            .Reason = "Christmas Vacation", .FormReceived = True, .Days = Days(from, [to])}
    End Function

    ' ---------------- per-date rows ----------------

    <Fact>
    Public Sub BuildDays_OneRowPerDate_HolidaysUnchecked()
        Dim rows = LeaveApplicationRules.BuildDays(New Date(2026, 12, 23), New Date(2026, 12, 26), LeaveDayPortion.Whole, Holidays())
        Assert.Equal(4, rows.Count)
        Assert.True(rows(0).IsCounted)                                ' Dec 23
        Assert.False(rows(1).IsCounted)                               ' Dec 24 one-time
        Assert.Equal("Holiday: Special Day", rows(1).Note)
        Assert.False(rows(2).IsCounted)                               ' Dec 25 recurring
        Assert.Equal("Holiday: Christmas Day", rows(2).Note)
        Assert.True(rows(3).IsCounted)
        Assert.Equal(2D, LeaveApplicationRules.CountedDays(rows))
    End Sub

    <Fact>
    Public Sub BuildDays_RecurringHolidayAppliesEveryYear_InactiveIgnored_OneTimeOnlyThatYear()
        Assert.Equal("Christmas Day", LeaveApplicationRules.HolidayNames(New Date(2031, 12, 25), Holidays()))
        Assert.Null(LeaveApplicationRules.HolidayNames(New Date(2027, 12, 24), Holidays()))   ' one-time 2026 lang
        Assert.Null(LeaveApplicationRules.HolidayNames(New Date(2026, 12, 28), Holidays()))   ' inactive
    End Sub

    <Fact>
    Public Sub BuildDays_KeepsUserChangesForDatesStillInRange()
        Dim first = Days(New Date(2026, 12, 28), New Date(2026, 12, 29))
        first(1).IsCounted = False
        first(1).Note = "Rest day"
        first(0).Portion = LeaveDayPortion.PM

        Dim rebuilt = LeaveApplicationRules.BuildDays(New Date(2026, 12, 28), New Date(2026, 12, 31), LeaveDayPortion.Whole, Holidays(), first)
        Assert.Equal(4, rebuilt.Count)
        Assert.Equal(LeaveDayPortion.PM, rebuilt(0).Portion)
        Assert.False(rebuilt(1).IsCounted)
        Assert.Equal("Rest day", rebuilt(1).Note)
        Assert.False(rebuilt(2).IsCounted)                            ' Dec 30 Rizal Day (bago)
        Assert.True(rebuilt(3).IsCounted)
        Assert.Equal(1.5D, LeaveApplicationRules.CountedDays(rebuilt))
    End Sub

    <Fact>
    Public Sub BuildDays_EmptyWhenToBeforeFromOrTooLong()
        Assert.Empty(Days(New Date(2026, 12, 5), New Date(2026, 12, 4)))
        Assert.Empty(Days(New Date(2026, 1, 1), New Date(2026, 12, 31)))
    End Sub

    <Fact>
    Public Sub HalfDay_CountsHalf()
        Dim rows = Days(New Date(2026, 12, 28), New Date(2026, 12, 28), LeaveDayPortion.AM)
        Assert.Equal(0.5D, rows(0).Days)
        rows(0).IsCounted = False
        Assert.Equal(0D, rows(0).Days)
    End Sub

    ' ---------------- paid / LWOP ----------------

    <Fact>
    Public Sub Split_EnoughBalance_AllPaid()
        Dim rows = Days(New Date(2026, 12, 28), New Date(2026, 12, 29))
        Dim r = LeaveApplicationRules.ComputeSplit(rows, 15D, True, True, True)
        Assert.Equal(2D, r.TotalDays)
        Assert.Equal(2D, r.PaidDays)
        Assert.Equal(0D, r.LwopDays)
        Assert.False(r.Blocked)
        Assert.All(rows, Sub(x) Assert.Equal("Paid", x.PayDisplay))
    End Sub

    <Fact>
    Public Sub Split_ShortBalance_AutoSplit_LastDaysLwop_HalfSplitWithinDay()
        Dim rows = Days(New Date(2026, 12, 28), New Date(2026, 12, 30))     ' 3 araw
        Dim r = LeaveApplicationRules.ComputeSplit(rows, 1.5D, True, True, True)
        Assert.Equal(1.5D, r.PaidDays)
        Assert.Equal(1.5D, r.LwopDays)
        Assert.Equal(1.5D, r.ShortDays)
        Assert.False(r.Blocked)
        Assert.Equal(1D, rows(0).PaidDays)
        Assert.Equal(0.5D, rows(1).PaidDays)
        Assert.Equal(0.5D, rows(1).LwopDays)
        Assert.Equal(1D, rows(2).LwopDays)
    End Sub

    <Fact>
    Public Sub Split_ShortBalance_AutoSplitOff_Blocked()
        Dim r = LeaveApplicationRules.ComputeSplit(Days(New Date(2026, 12, 28), New Date(2026, 12, 29)), 1D, True, True, False)
        Assert.True(r.Blocked)
        Assert.Equal(1D, r.ShortDays)
    End Sub

    <Fact>
    Public Sub Split_WithoutPay_Or_UnpaidType_AllLwop_NotBlocked()
        Dim a = LeaveApplicationRules.ComputeSplit(Days(New Date(2026, 12, 28), New Date(2026, 12, 29)), 15D, True, False, False)
        Assert.Equal(2D, a.LwopDays)
        Assert.Equal(0D, a.ShortDays)
        Assert.False(a.Blocked)

        Dim b = LeaveApplicationRules.ComputeSplit(Days(New Date(2026, 12, 28), New Date(2026, 12, 29)), 15D, False, True, False)
        Assert.Equal(2D, b.LwopDays)
        Assert.False(b.Blocked)
    End Sub

    <Fact>
    Public Sub Split_NoBalance_NonRegular_AllLwop()
        Dim r = LeaveApplicationRules.ComputeSplit(Days(New Date(2026, 12, 28), New Date(2026, 12, 28)), -2D, True, True, True)
        Assert.Equal(0D, r.PaidDays)
        Assert.Equal(1D, r.LwopDays)
    End Sub

    <Fact>
    Public Sub Split_UncheckedDaysAreZero_AmBeforePm()
        Dim rows = Days(New Date(2026, 12, 28), New Date(2026, 12, 29))
        rows(0).IsCounted = False
        rows(1).Portion = LeaveDayPortion.PM
        Dim r = LeaveApplicationRules.ComputeSplit(rows, 0.5D, True, True, True)
        Assert.Equal(0.5D, r.TotalDays)
        Assert.Equal(0D, rows(0).PaidDays + rows(0).LwopDays)
        Assert.Equal(0.5D, rows(1).PaidDays)
    End Sub

    <Fact>
    Public Sub Availability_IncludesReviseCredit_MinusOtherPending()
        Dim a As New LeaveAvailability With {.Remaining = 10D, .PendingOthers = 3D, .ReviseCredit = 2D}
        Assert.Equal(9D, a.Available)
    End Sub

    ' ---------------- overlap ----------------

    <Fact>
    Public Sub Overlap_WholeVsHalf_Conflicts_AmVsPm_Ok()
        Assert.True(LeaveApplicationRules.PortionsConflict(LeaveDayPortion.Whole, LeaveDayPortion.PM))
        Assert.True(LeaveApplicationRules.PortionsConflict(LeaveDayPortion.AM, LeaveDayPortion.AM))
        Assert.False(LeaveApplicationRules.PortionsConflict(LeaveDayPortion.AM, LeaveDayPortion.PM))
    End Sub

    <Fact>
    Public Sub FindOverlap_ReportsAppNo_IgnoresInactiveAndUnchecked()
        Dim existing = New List(Of LeaveExistingDay) From {
            New LeaveExistingDay With {.AppNo = "LA-2026-00001", .Status = LeaveAppStatus.Approved, .LeaveDate = New Date(2026, 12, 29), .Portion = LeaveDayPortion.AM},
            New LeaveExistingDay With {.AppNo = "LA-2026-00002", .Status = LeaveAppStatus.Cancelled, .LeaveDate = New Date(2026, 12, 28), .Portion = LeaveDayPortion.Whole}}

        Dim rows = Days(New Date(2026, 12, 28), New Date(2026, 12, 29))
        Dim msg = LeaveApplicationRules.FindOverlap(rows, existing)
        Assert.NotNull(msg)
        Assert.Contains("LA-2026-00001", msg)

        rows(1).Portion = LeaveDayPortion.PM
        Assert.Null(LeaveApplicationRules.FindOverlap(rows, existing))       ' AM vs PM

        rows(1).Portion = LeaveDayPortion.Whole
        rows(1).IsCounted = False
        Assert.Null(LeaveApplicationRules.FindOverlap(rows, existing))       ' naka-uncheck
    End Sub

    ' ---------------- validation ----------------

    <Fact>
    Public Sub Validate_OkInput()
        Assert.Null(LeaveApplicationRules.ValidateInput(Input(New Date(2026, 12, 28), New Date(2026, 12, 29))))
    End Sub

    <Fact>
    Public Sub Validate_CrossYear_Rejected()
        Dim i = Input(New Date(2026, 12, 31), New Date(2027, 1, 2))
        Assert.Contains("cross the year", LeaveApplicationRules.ValidateInput(i))
    End Sub

    <Fact>
    Public Sub Validate_ReasonRequired_UnlessFormPending()
        Dim i = Input(New Date(2026, 12, 28), New Date(2026, 12, 29))
        i.Reason = "  "
        Assert.Contains("Reason is required", LeaveApplicationRules.ValidateInput(i))
        i.FormReceived = False
        Assert.Null(LeaveApplicationRules.ValidateInput(i))
    End Sub

    <Fact>
    Public Sub Validate_AllUnchecked_Or_StaleDateList_Rejected()
        Dim i = Input(New Date(2026, 12, 28), New Date(2026, 12, 29))
        For Each d In i.Days
            d.IsCounted = False
        Next
        Assert.Contains("No leave day", LeaveApplicationRules.ValidateInput(i))

        Dim j = Input(New Date(2026, 12, 28), New Date(2026, 12, 29))
        j.DateTo = New Date(2026, 12, 30)                                     ' hindi na-rebuild ang listahan
        Assert.Contains("doesn't match", LeaveApplicationRules.ValidateInput(j))
    End Sub

    <Fact>
    Public Sub ValidateHoliday_Rules()
        Assert.Null(LeaveApplicationRules.ValidateHoliday(New LeaveHolidayModel With {.HolidayName = "X", .IsRecurring = True, .HolidayMonth = 2, .HolidayDay = 29}))
        Assert.NotNull(LeaveApplicationRules.ValidateHoliday(New LeaveHolidayModel With {.HolidayName = "X", .IsRecurring = True, .HolidayMonth = 2, .HolidayDay = 30}))
        Assert.NotNull(LeaveApplicationRules.ValidateHoliday(New LeaveHolidayModel With {.HolidayName = "X", .IsRecurring = False}))
        Assert.NotNull(LeaveApplicationRules.ValidateHoliday(New LeaveHolidayModel With {.HolidayName = " ", .IsRecurring = False, .HolidayDate = New Date(2027, 4, 2)}))
    End Sub

    ' ---------------- status actions ----------------

    <Fact>
    Public Sub StatusActions()
        Dim p As New LeaveApplicationRow With {.Status = LeaveAppStatus.Pending, .FormReceived = False}
        Dim a As New LeaveApplicationRow With {.Status = LeaveAppStatus.Approved, .FormReceived = True}
        Dim c As New LeaveApplicationRow With {.Status = LeaveAppStatus.Cancelled, .FormReceived = False}

        Assert.True(LeaveApplicationRules.CanApprove(p))
        Assert.True(LeaveApplicationRules.CanEditPending(p))
        Assert.False(LeaveApplicationRules.CanRevise(p))
        Assert.True(LeaveApplicationRules.CanMarkFormReceived(p))

        Assert.False(LeaveApplicationRules.CanApprove(a))
        Assert.True(LeaveApplicationRules.CanRevise(a))
        Assert.True(LeaveApplicationRules.CanCancel(a))
        Assert.False(LeaveApplicationRules.CanMarkFormReceived(a))

        Assert.False(LeaveApplicationRules.CanCancel(c))
        Assert.False(LeaveApplicationRules.CanMarkFormReceived(c))
    End Sub

    ' ---------------- balances / display ----------------

    <Fact>
    Public Sub ApplyPending_SetsPendingAndAvailable()
        Dim balances = New List(Of LeaveBalanceRow) From {
            New LeaveBalanceRow With {.RecordId = 1, .LeaveTypeId = 1, .Remaining = 15D},
            New LeaveBalanceRow With {.RecordId = 1, .LeaveTypeId = 2, .Remaining = 15D}}
        Dim pending = New List(Of LeavePendingRow) From {
            New LeavePendingRow With {.RecordId = 1, .LeaveTypeId = 1, .PaidDays = 2D},
            New LeavePendingRow With {.RecordId = 1, .LeaveTypeId = 1, .PaidDays = 0.5D}}
        LeaveApplicationRules.ApplyPending(balances, pending)
        Assert.Equal(2.5D, balances(0).Pending)
        Assert.Equal(12.5D, balances(0).Available)
        Assert.Equal(0D, balances(1).Pending)
    End Sub

    <Fact>
    Public Sub AppNo_And_Dates()
        Assert.Equal("LA-2026-00007", LeaveApplicationRules.FormatAppNo(2026, 7))
        Assert.Equal("Dec 28 - 29, 2026", LeaveApplicationRules.DescribeDates(New Date(2026, 12, 28), New Date(2026, 12, 29)))
        Assert.Equal("Dec 28, 2026", LeaveApplicationRules.DescribeDates(New Date(2026, 12, 28), New Date(2026, 12, 28)))
        Assert.Equal("Nov 30 - Dec 2, 2026", LeaveApplicationRules.DescribeDates(New Date(2026, 11, 30), New Date(2026, 12, 2)))
        Assert.Equal("LA-2026-00001 Dec 28, 2026 - Checkup",
                     LeaveApplicationRules.LedgerRemarks("LA-2026-00001", New Date(2026, 12, 28), New Date(2026, 12, 28), " Checkup "))
    End Sub

End Class
