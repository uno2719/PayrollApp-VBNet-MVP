' ============================================================
' Payroll.Tests/DashboardTests.vb - D19: Dashboard (DashboardBuilder + DashboardAccess). Fictional data lang.
' ============================================================
Imports Payroll.Dashboard.Models
Imports Payroll.Dashboard.Services
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class DashboardTests

    Private Shared ReadOnly Today As New Date(2026, 12, 11)

    Private Shared Function AllAccess() As DashboardAccess
        Return New DashboardAccess With {.Employees = True, .Salary = True, .Payroll = True, .PayrollAmounts = True,
                                         .Loans = True, .CanOpenRegister = True, .CanOpenRemittance = True}
    End Function

    Private Shared Function Emp(id As Integer, Optional status As String = "Regular") As DashboardEmployeeRow
        Return New DashboardEmployeeRow With {
            .RecordId = id, .EmployeeNo = $"T{id:000}", .LastName = $"Test{id}", .FirstName = "Juan",
            .EmployeeStatus = status, .DateJoined = New Date(2025, 1, 6), .DepartmentName = "Sales",
            .SSSNo = "34-1234567-8", .PhilHealthNo = "12-345678901-2", .PagIBIGNo = "1234-5678-9012", .TIN = "123-456-789-000",
            .PayCycle = "SemiMonthly"}
    End Function

    Private Shared Function SemiMonthly() As PayCycleModel
        Dim pc As New PayCycleModel With {.PayCycleType = "SemiMonthly"}
        pc.Periods.Add(New PayCyclePeriodModel With {.PeriodNo = 1, .FromDay = 1, .ToDay = 15, .PayDay = 15})
        pc.Periods.Add(New PayCyclePeriodModel With {.PeriodNo = 2, .FromDay = 16, .ToDay = 31, .PayDay = 31})
        Return pc
    End Function

    Private Shared Function Cut(id As Integer, fromDate As Date, toDate As Date, payDate As Date, status As CutoffStatus, label As String) As CutoffModel
        Return New CutoffModel With {.CutoffID = id, .CycleType = "SemiMonthly", .CutoffStart = fromDate, .CutoffEnd = toDate,
                                     .PayDate = payDate, .Status = status, .CutoffLabel = label}
    End Function

    Private Shared Function DecCutoffs() As List(Of CutoffModel)
        Return New List(Of CutoffModel) From {
            Cut(1, New Date(2026, 11, 16), New Date(2026, 11, 30), New Date(2026, 11, 30), CutoffStatus.Posted, "S2 Nov 2026"),
            Cut(2, New Date(2026, 12, 1), New Date(2026, 12, 15), New Date(2026, 12, 15), CutoffStatus.Draft, "S1 Dec 2026"),
            Cut(3, New Date(2026, 12, 16), New Date(2026, 12, 31), New Date(2026, 12, 31), CutoffStatus.Draft, "S2 Dec 2026")}
    End Function

    ' ---------- ACCESS ----------

    <Fact>
    Public Sub Access_NonAdminWithoutAmountsPermission_HidesAmounts()
        Dim allowed As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {ModuleCodes.Main_Employees, ModuleCodes.Main_Payroll}
        Dim a = DashboardAccess.FromPermissions(Function(code) allowed.Contains(code))

        Assert.True(a.Employees)
        Assert.True(a.Payroll)
        Assert.False(a.PayrollAmounts)
        Assert.False(a.Salary)
        Assert.False(a.Loans)
        Assert.True(a.AnySection)
    End Sub

    <Fact>
    Public Sub Access_SalaryNeedsEmployeesToo()
        Dim allowed As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {ModuleCodes.Main_Employees_Salary}
        Dim a = DashboardAccess.FromPermissions(Function(code) allowed.Contains(code))
        Assert.False(a.Salary)
        Assert.False(a.AnySection)
    End Sub

    <Fact>
    Public Sub Build_SectionWithoutAccess_IsNotBuiltEvenIfDataExists()
        Dim src As New DashboardSource With {.Today = Today, .Access = New DashboardAccess With {.Payroll = True}}
        Dim noTin = Emp(1)
        noTin.TIN = Nothing
        src.Employees.Add(noTin)
        src.PayDates.Add(New DashboardPayDateRow With {.PayDate = New Date(2026, 11, 30), .Gross = 1000D})

        Dim snap = DashboardBuilder.Build(src)

        Assert.Null(snap.Employees)
        Assert.Null(snap.LastPayroll)
        Assert.Empty(snap.PayrollCost)
        Assert.DoesNotContain(snap.Attention, Function(i) i.Area = "Employees")
    End Sub

    ' ---------- EMPLOYEES ----------

    <Theory>
    <InlineData(Nothing, True)>
    <InlineData("", True)>
    <InlineData("N/A", True)>
    <InlineData(" - ", True)>
    <InlineData("123-456-789", False)>
    Public Sub IsMissingId_TreatsTextWithoutDigitsAsMissing(value As String, expected As Boolean)
        Assert.Equal(expected, DashboardBuilder.IsMissingId(value))
    End Sub

    <Fact>
    Public Sub Attention_ProbationAndContract_UseSettingAndThirtyDays()
        Dim src As New DashboardSource With {.Today = Today, .Access = AllAccess(), .ProbationMonths = 5}

        Dim dueSoon = Emp(1, "Probationary")
        dueSoon.DateJoined = New Date(2026, 8, 1)          ' + 5 buwan = Jan 1, 2027 (21 araw)
        Dim overdue = Emp(2, "Probationary")
        overdue.DateJoined = New Date(2026, 6, 1)          ' Nov 1, 2026 = lampas na
        Dim fromContract = Emp(3, "Probationary")
        fromContract.DateJoined = New Date(2026, 1, 5)
        fromContract.DateProbationStart = New Date(2026, 10, 1)   ' Mar 1, 2027 = malayo pa
        Dim contractSoon = Emp(4, "Contractual")
        contractSoon.ContractEndDate = New Date(2026, 12, 31)
        Dim contractEnded = Emp(5, "Contractual")
        contractEnded.ContractEndDate = New Date(2026, 12, 1)
        src.Employees.AddRange({dueSoon, overdue, fromContract, contractSoon, contractEnded})

        Dim snap = DashboardBuilder.Build(src)

        Dim soon = snap.Attention.Single(Function(i) i.Text.StartsWith("Probation ends within"))
        Assert.Equal(New List(Of Integer) From {1}, soon.Target.RecordIds)
        Dim late = snap.Attention.Single(Function(i) i.Text.StartsWith("Probation ended"))
        Assert.Equal(New List(Of Integer) From {2}, late.Target.RecordIds)
        Assert.Equal(DashboardSeverity.Critical, late.Severity)

        Assert.Equal(4, snap.Attention.Single(Function(i) i.Text.StartsWith("Contract ends within")).Target.RecordIds.Single())
        Assert.Equal(5, snap.Attention.Single(Function(i) i.Text.StartsWith("Contract already ended")).Target.RecordIds.Single())
        Assert.Equal(DashboardTargetKind.Employees, soon.Target.Kind)
    End Sub

    <Fact>
    Public Sub Attention_MinimumWageCheck_OnlyWithSalaryAccess()
        Dim rates As New List(Of MinimumWageModel) From {
            New MinimumWageModel With {.WageArea = "NCR", .EffectiveDate = New Date(2026, 1, 1), .DailyRate = 695D}}
        Dim flaggedButAbove = Emp(1)
        flaggedButAbove.WageArea = "NCR"
        flaggedButAbove.DailyRate = 800D
        flaggedButAbove.MinimumWage = True

        Dim withSalary As New DashboardSource With {.Today = Today, .Access = AllAccess(), .MinimumWages = rates}
        withSalary.Employees.Add(flaggedButAbove)
        Dim snap = DashboardBuilder.Build(withSalary)
        Assert.Contains(snap.Attention, Function(i) i.Text.StartsWith("Minimum Wage Earner flag"))

        Dim access = AllAccess()
        access.Salary = False
        Dim noSalary As New DashboardSource With {.Today = Today, .Access = access, .MinimumWages = rates}
        noSalary.Employees.Add(flaggedButAbove)
        Dim snap2 = DashboardBuilder.Build(noSalary)
        Assert.DoesNotContain(snap2.Attention, Function(i) i.Text.StartsWith("Minimum Wage Earner flag"))
    End Sub

    <Fact>
    Public Sub Employees_GroupsByStatusAndDepartment()
        Dim rows = New List(Of DashboardEmployeeRow) From {Emp(1), Emp(2), Emp(3, "Probationary")}
        rows(2).DepartmentName = Nothing
        Dim tile = DashboardBuilder.BuildEmployees(rows, Today)

        Assert.Equal(3, tile.ActiveCount)
        Assert.Equal("Regular", tile.ByStatus(0).Name)
        Assert.Equal(2, tile.ByStatus(0).Count)
        Assert.Contains(tile.ByDepartment, Function(d) d.Name = "No department" AndAlso d.RecordIds.Single() = 3)
    End Sub

    ' ---------- CUTOFFS ----------

    <Fact>
    Public Sub Cutoffs_CurrentIsEarliestOpenThatStarted_AndProcessedIsListed()
        Dim list = DecCutoffs()
        list(1).Status = CutoffStatus.Processed
        Dim tile = DashboardBuilder.BuildCutoffs(list, Today)

        Assert.Equal(2, tile.Lines.Single().CutoffId)
        Assert.Equal(2, tile.ProcessedNotPosted.Single().CutoffID)
    End Sub

    <Fact>
    Public Sub Attention_DraftWithPayDateToday_IsCritical()
        Dim src As New DashboardSource With {.Today = New Date(2026, 12, 15), .Access = AllAccess(), .Cutoffs = DecCutoffs()}
        Dim snap = DashboardBuilder.Build(src)

        Dim item = snap.Attention.Single(Function(i) i.Area = "Payroll")
        Assert.Equal(DashboardSeverity.Critical, item.Severity)
        Assert.Equal(DashboardTargetKind.PayrollInput, item.Target.Kind)
    End Sub

    ' ---------- PAYROLL AMOUNTS ----------

    <Fact>
    Public Sub LastPayroll_ComparesWithPreviousPayDate()
        Dim rows As New List(Of DashboardPayDateRow) From {
            New DashboardPayDateRow With {.PayDate = New Date(2026, 11, 13), .Gross = 1000D},
            New DashboardPayDateRow With {.PayDate = New Date(2026, 11, 30), .Gross = 1100D, .SssER = 10D, .PhilHealthER = 5D, .PagIbigER = 2D}}
        Dim posted As New List(Of CutoffModel) From {DecCutoffs()(0)}

        Dim tile = DashboardBuilder.BuildLastPayroll(rows, posted)

        Assert.Equal(New Date(2026, 11, 30), tile.PayDate)
        Assert.Equal(10D, tile.GrossChangePercent.Value)
        Assert.Equal(17D, tile.EmployerShare)
        Assert.Equal(1, tile.CutoffIds.Single())
    End Sub

    <Fact>
    Public Sub ChartMonths_StartAtFirstDataMonth_AndEndAtCurrentMonth()
        Dim keys = DashboardBuilder.ChartMonthKeys({202610}, Today)
        Assert.Equal(New List(Of Integer) From {202610, 202611, 202612}, keys)

        Dim full = DashboardBuilder.ChartMonthKeys({202401, 202612}, Today)
        Assert.Equal(12, full.Count)
        Assert.Equal(202601, full.First())

        Assert.Empty(DashboardBuilder.ChartMonthKeys(New Integer() {}, Today))
    End Sub

    <Fact>
    Public Sub Remittance_AddsThirteenthMonthTaxToItsMonth()
        Dim rows As New List(Of DashboardPayDateRow) From {
            New DashboardPayDateRow With {.PayDate = New Date(2026, 12, 15), .Tax = 100D, .SssEE = 50D, .SssER = 80D}}
        Dim extra As New List(Of DashboardMonthAmountRow) From {New DashboardMonthAmountRow With {.MonthKey = 202612, .Amount = 25D}}

        Dim points = DashboardBuilder.BuildRemittance(rows, extra, Today)

        Assert.Equal(125D, points.Single().Tax)
        Assert.Equal(130D, points.Single().Sss)
    End Sub

    ' ---------- LOANS ----------

    <Fact>
    Public Sub Loans_DueNextUsesLoanWindow_AndOlderUnpaidIsOverdue()
        Dim dues As New List(Of DashboardLoanDueRow) From {
            New DashboardLoanDueRow With {.EmployeeLoanId = 10, .EmployeeRecordId = 1, .PayCycle = "Semi-Monthly", .ScheduledDate = New Date(2026, 12, 15), .Balance = 500D},
            New DashboardLoanDueRow With {.EmployeeLoanId = 11, .EmployeeRecordId = 2, .PayCycle = "SemiMonthly", .ScheduledDate = New Date(2026, 11, 30), .Balance = 300D}}
        Dim totals As New DashboardLoanTotals With {.ActiveLoans = 2, .Employees = 2, .Balance = 9000D}

        Dim tile = DashboardBuilder.BuildLoans(totals, dues, DecCutoffs(), New List(Of PayCycleModel) From {SemiMonthly()}, Today)

        Assert.Equal(500D, tile.DueNext)
        Assert.Equal(1, tile.OverdueLoanCount)
        Assert.Equal(2, tile.OverdueRecordIds.Single())
        Assert.Equal("SemiMonthly Dec 15", tile.DueNextText)
    End Sub

    ' ---------- EMPTY ----------

    <Fact>
    Public Sub Attention_NothingFound_ShowsAllGood()
        Dim src As New DashboardSource With {.Today = Today, .Access = AllAccess()}
        src.Employees.Add(Emp(1))
        Dim snap = DashboardBuilder.Build(src)

        Assert.Equal(DashboardSeverity.Info, snap.Attention.Single().Severity)
    End Sub

End Class
