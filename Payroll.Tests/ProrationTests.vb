' ============================================================
' Payroll.Tests/ProrationTests.vb - Delivery 10: proration ng bagong pasok / umalis sa gitna ng cutoff
' ============================================================
' Cutoff 1 = Nov 1-15, 2026 (15 araw). Basic 30,000 SemiMonthly = 15,000 kada cutoff.
'   Pumasok Nov 6  -> Nov 6-15 = 10 araw -> 15,000 x 10/15 = 10,000
'   Umalis Nov 10  -> Nov 1-10 = 10 araw -> 10,000 (kasama ang mismong Separation Date)
' Daily Rate basis: walang proration at walang babala (Days Worked na ang basehan).
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class ProrationTests

    Private Shared ReadOnly S As New Date(2026, 11, 1)
    Private Shared ReadOnly E As New Date(2026, 11, 15)

    <Fact>
    Public Sub EmployedDays_CountsCalendarDaysInclusive()
        Assert.Equal(15, ProrationRules.CutoffDays(S, E))
        Assert.Equal(15, ProrationRules.EmployedDays(S, E, New Date(2020, 1, 6), Nothing))         ' buong cutoff
        Assert.Equal(10, ProrationRules.EmployedDays(S, E, New Date(2026, 11, 6), Nothing))        ' pumasok Nov 6
        Assert.Equal(10, ProrationRules.EmployedDays(S, E, Nothing, New Date(2026, 11, 10)))       ' umalis Nov 10
        Assert.Equal(1, ProrationRules.EmployedDays(S, E, Nothing, New Date(2026, 11, 1)))         ' umalis sa mismong Start
        Assert.Equal(5, ProrationRules.EmployedDays(S, E, New Date(2026, 11, 6), New Date(2026, 11, 10)))
        Assert.Equal(0, ProrationRules.EmployedDays(S, E, New Date(2026, 11, 20), Nothing))        ' hindi pa pumapasok
        Assert.False(ProrationRules.IsPartial(S, E, Nothing, New Date(2026, 11, 15)))              ' umalis sa huling araw = buo
        Assert.Equal(10000D, ProrationRules.ProratedAmount(15000D, 10, 15))
        Assert.Equal(15000D, ProrationRules.ProratedAmount(15000D, 15, 15))
        Assert.Equal(3333.33D, ProrationRules.ProratedAmount(10000D, 5, 15))
    End Sub

    <Fact>
    Public Sub BasicSalary_Joiner_IsProrated_WhenOn()
        Dim emp = TestData.Employee()
        emp.DateJoined = New Date(2026, 11, 6)
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)   ' ProrateMidCutoff = True (default)

        Assert.Equal(10000D, r.Header.BasicPay)
        Assert.False(r.Warnings.Any(Function(w) w.Contains("mid-cutoff")), String.Join(" | ", r.Warnings))
        Dim ln = TestData.LineOf(r, "BASIC")
        Assert.Contains("prorated 10/15 days", ln.Description)
        Assert.Equal(0.6667D, ln.Qty)
        Assert.Equal(15000D, ln.RateUsed)
    End Sub

    <Fact>
    Public Sub BasicSalary_Separated_IsProrated_LastDayIncluded()
        Dim emp = TestData.Employee()
        emp.DateResigned = New Date(2026, 11, 10)
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.Equal(10000D, r.Header.BasicPay)
        Assert.False(r.Warnings.Any(Function(w) w.Contains("Separated")))
    End Sub

    <Fact>
    Public Sub BasicSalary_SeparatedOnCutoffEnd_IsFullPay_NoWarning()
        Dim emp = TestData.Employee()
        emp.DateResigned = New Date(2026, 11, 15)
        Dim ctx = TestData.Context()
        ctx.PayCycle.ProrateMidCutoff = False                                    ' kahit naka-off: buong cutoff naman
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(15000D, r.Header.BasicPay)
        Assert.False(r.Warnings.Any(Function(w) w.Contains("Separated")))
    End Sub

    <Fact>
    Public Sub DailyRate_Joiner_NoWarning_PaidByDaysWorked()
        ' Ang kaso ni Uno: Daily employee na pumasok sa gitna ng cutoff - hindi na dapat haharang sa Post.
        Dim ctx = TestData.Context(periodNo:=1, basis:=PayRateBasis.DailyRate)
        ctx.PayCycle.ProrateMidCutoff = True                                     ' kahit naka-on: walang epekto sa Daily
        Dim emp = TestData.Employee(basicSalary:=Nothing, dailyRate:=600D)
        emp.DateJoined = New Date(2026, 11, 6)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "BASIC", 8D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Equal(4800D, r.Header.BasicPay)                                   ' 8 araw x 600, walang proration
        Assert.False(r.Header.HasWarnings, r.Header.WarningText)
    End Sub

    <Fact>
    Public Sub InputTemplateFileName_UsesCutoffLabel()
        Dim c As New CutoffModel With {.CycleType = "Daily", .CutoffLabel = "D2 Nov 2026",
                                       .CutoffStart = New Date(2026, 10, 21), .CutoffEnd = New Date(2026, 11, 5)}
        Assert.Equal("PayrollInput_D2_Nov2026.xlsx", PayrollFileNames.PayrollInputTemplate(c))

        c.CutoffLabel = "S1 Feb 2026"
        Assert.Equal("PayrollInput_S1_Feb2026.xlsx", PayrollFileNames.PayrollInputTemplate(c))

        c.CutoffLabel = Nothing                                                  ' lumang cutoff na walang label
        Assert.Equal("PayrollInput_Daily_20261021-20261105.xlsx", PayrollFileNames.PayrollInputTemplate(c))
    End Sub

End Class
