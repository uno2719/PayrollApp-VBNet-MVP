' ============================================================
' Payroll.Tests/RetroPayTests.vb - D13 Retro Pay (RetroPayRules + engine)
' ============================================================
' Cutoff 1 = Nov 1-15, 2026 (15 araw), Cutoff 2 = Nov 16-30 (15 araw). SemiMonthly.
' Halimbawa ng Accounting: 25,000 -> 27,000 effective Nov 10 (6 na araw: Nov 10-15)
'   (27,000 - 25,000) / 2 x 6/15 = 1,000 x 6/15 = 400
'   Sa paraan ng engine: Nov 1-9 = 12,500 x 9/15 = 7,500; Nov 10-15 = 13,500 x 6/15 = 5,400; 12,900 - 12,500 = 400
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class RetroPayTests

    Private Shared ReadOnly Joined As New Date(2020, 1, 6)

    Private Shared Function Hist(id As Integer, effective As Date, Optional basic As Decimal? = Nothing,
                                 Optional daily As Decimal? = Nothing, Optional cycle As String = TestData.Cycle,
                                 Optional source As String = "Salary adjustment") As RateHistoryRow
        Return New RateHistoryRow With {
            .RateHistoryId = id, .RecordId = 100, .EffectiveDate = effective, .PayCycle = cycle,
            .BasicSalary = basic, .DailyRate = daily, .Source = source}
    End Function

    Private Shared Function WithRetroCode(ctx As PayrollComputationContext) As PayrollComputationContext
        ctx.RetroCode = New CompensationModel With {
            .Code = RetroPayRules.Code, .Description = "Retro Pay", .TaxFlag = True, .SSSFlag = True, .IsActive = True}
        Return ctx
    End Function

    Private Shared Function RetroLines(r As PayrollEmployeeResult) As List(Of PayrollResultLineModel)
        Return r.Lines.Where(Function(l) RetroPayRules.IsRetroCode(l.Code)).ToList()
    End Function

    <Fact>
    Public Sub ExpectedBasic_SingleRate_EqualsEngineBasic()
        Dim rows = New List(Of RateHistoryRow) From {Hist(1, Joined, basic:=30000D, source:=RateHistorySource.Seed)}
        Dim segs As List(Of RetroPayRules.BasicSegment) = Nothing
        Dim amount = RetroPayRules.ExpectedBasic(rows, 2, New Date(2026, 11, 1), New Date(2026, 11, 15), Joined, Nothing, segs)
        Assert.Equal(15000D, amount)
        Assert.Single(segs)
    End Sub

    <Fact>
    Public Sub MidCutoffRaise_SemiMonthly_Gives400()
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=1))
        Dim emp = TestData.Employee(basicSalary:=25000D)     ' rate sa SIMULA ng cutoff
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, basic:=25000D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=27000D)}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Equal(12500D, r.Header.BasicPay)
        Dim retro = Assert.Single(RetroLines(r))
        Assert.Equal(400D, retro.Amount)
        Assert.True(retro.TaxFlag)
        Assert.Equal(12900D, r.Header.GrossPay)
        Dim entry = Assert.Single(r.RetroEntries)
        Assert.Equal(1, entry.SourceCutoffId)     ' ang cutoff mismo
        Assert.Equal(2, entry.RateHistoryId)
        Assert.DoesNotContain(r.Warnings, Function(w) w.Contains("RETRO"))
    End Sub

    <Fact>
    Public Sub BackdatedIntoPostedCutoff_PaidInCurrentCutoff()
        ' Inilagay ang adjustment pagkatapos ma-Post ang Nov 1-15 (binayaran sa 25,000). Pinoproseso ngayon ang Nov 16-30.
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=2))
        Dim emp = TestData.Employee(basicSalary:=27000D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, basic:=25000D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=27000D)}
        emp.PostedBasics = New List(Of PostedBasicRow) From {
            New PostedBasicRow With {.CutoffID = 1, .RecordId = 100, .CycleType = TestData.Cycle, .CutoffLabel = "S1 Nov 2026",
                                     .CutoffStart = New Date(2026, 11, 1), .CutoffEnd = New Date(2026, 11, 15),
                                     .BasicPay = 12500D, .BasicSalary = 25000D}}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Equal(13500D, r.Header.BasicPay)
        Dim retro = Assert.Single(RetroLines(r))
        Assert.Equal(400D, retro.Amount)
        Assert.Equal(1, Assert.Single(r.RetroEntries).SourceCutoffId)
    End Sub

    <Fact>
    Public Sub AlreadyPaidRetro_IsNotPaidAgain()
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=2))
        Dim emp = TestData.Employee(basicSalary:=27000D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, basic:=25000D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=27000D)}
        emp.PostedBasics = New List(Of PostedBasicRow) From {
            New PostedBasicRow With {.CutoffID = 1, .RecordId = 100, .CycleType = TestData.Cycle, .CutoffLabel = "S1 Nov 2026",
                                     .CutoffStart = New Date(2026, 11, 1), .CutoffEnd = New Date(2026, 11, 15),
                                     .BasicPay = 12500D, .BasicSalary = 25000D}}
        emp.RetroPaid = New List(Of RetroPaidRow) From {
            New RetroPaidRow With {.RecordId = 100, .SourceCutoffId = 1, .RateHistoryId = 2, .Amount = 400D}}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Empty(RetroLines(r))
        Assert.Empty(r.RetroEntries)
    End Sub

    <Fact>
    Public Sub Decrease_NoNegativeRetro()
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=1))
        Dim emp = TestData.Employee(basicSalary:=27000D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, basic:=27000D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=25000D)}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Equal(13500D, r.Header.BasicPay)
        Assert.Empty(RetroLines(r))
    End Sub

    <Fact>
    Public Sub SeedOnly_NoRetro()
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=1))
        Dim emp = TestData.Employee(basicSalary:=30000D)
        emp.RateHistory = New List(Of RateHistoryRow) From {Hist(1, Joined, basic:=30000D, source:=RateHistorySource.Seed)}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Empty(RetroLines(r))
        Assert.Empty(r.Notices)
    End Sub

    <Fact>
    Public Sub MissingRetroCode_IsAWarning()
        Dim ctx = TestData.Context(periodNo:=1)        ' walang RetroCode (hindi pa napatakbo ang SQL)
        Dim emp = TestData.Employee(basicSalary:=25000D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, basic:=25000D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=27000D)}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Empty(RetroLines(r))
        Assert.Contains(r.Warnings, Function(w) w.Contains("RETRO"))
    End Sub

    <Fact>
    Public Sub DailyRetroDays_TimesRateDifference()
        ' Daily Rate 600 -> 650 effective Nov 5; 3 Retro days -> 3 x 50 = 150
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=1, basis:=PayRateBasis.DailyRate))
        Dim emp = TestData.Employee(basicSalary:=Nothing, dailyRate:=650D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, daily:=600D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 5), daily:=650D)}
        emp.Txns.Add(TestData.Txn(ResultCategory.Compensation, "BASIC", 10D))
        emp.Txns.Add(TestData.Txn(ResultCategory.Compensation, RetroPayRules.Code, 3D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Equal(6500D, r.Header.BasicPay)
        Dim retro = Assert.Single(RetroLines(r))
        Assert.Equal(150D, retro.Amount)
        Assert.Equal(3D, retro.Qty)
        Assert.Equal(3D, Assert.Single(r.RetroEntries).RetroDays)
    End Sub

    <Fact>
    Public Sub DailyIncreaseWithoutRetroDays_IsANoticeNotAWarning()
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=1, basis:=PayRateBasis.DailyRate))
        Dim emp = TestData.Employee(basicSalary:=Nothing, dailyRate:=650D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, daily:=600D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 5), daily:=650D)}
        emp.Txns.Add(TestData.Txn(ResultCategory.Compensation, "BASIC", 10D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Empty(RetroLines(r))
        Assert.Single(r.Notices)
        Assert.False(r.Header.HasWarnings)      ' hindi haharang sa Post
    End Sub

    <Fact>
    Public Sub PayCycleAtCutoffStart_DecidesEligibility()
        ' Regularized Dec 16: Daily 600 -> SemiMonthly 20,000. Ang Earnings ngayon = SemiMonthly.
        Dim rows = New List(Of RateHistoryRow) From {
            Hist(1, Joined, daily:=600D, cycle:="Daily", source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 12, 16), basic:=20000D, cycle:="SemiMonthly", source:="Pay cycle change")}

        ' Daily cutoff Dec 6-20: nagsimula BAGO ang Dec 16 -> Daily pa (lumang rate)
        Dim c1 As New EligibilityCandidate With {.RecordId = 100, .PayCycle = "SemiMonthly", .BasicSalary = 20000D}
        RetroPayRules.ApplyAsOf(c1, rows, New Date(2026, 12, 6))
        Assert.Equal("Daily", c1.PayCycle)
        Assert.Equal(600D, c1.DailyRate)

        ' SemiMonthly cutoff Dec 16-31: walang mas bagong change -> ang Earnings ngayon
        Dim c2 As New EligibilityCandidate With {.RecordId = 100, .PayCycle = "SemiMonthly", .BasicSalary = 20000D}
        RetroPayRules.ApplyAsOf(c2, rows, New Date(2026, 12, 16))
        Assert.Equal("SemiMonthly", c2.PayCycle)
        Assert.Equal(20000D, c2.BasicSalary)
    End Sub

    <Fact>
    Public Sub FirstRowOfNewCycle_IsNotARetroChange()
        ' Unang SemiMonthly cutoff pagkatapos ma-regularize: walang retro at walang paalala.
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=2))
        Dim emp = TestData.Employee(basicSalary:=20000D)
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, daily:=600D, cycle:="Daily", source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=20000D, cycle:=TestData.Cycle, source:="Pay cycle change")}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Empty(RetroLines(r))
        Assert.Empty(r.Notices)
    End Sub

    <Fact>
    Public Sub CapToMonth_StatutoryOnlyOncePerMonthAcrossPayCycles()
        ' Wala pang nakaltas sa ibang cycle: ang naka-schedule
        Assert.Equal(250D, PayrollComputationRules.CapToMonth(250D, 500D, 0D))
        ' Nakaltas na ang buo sa Daily cutoff: wala na rito
        Assert.Equal(0D, PayrollComputationRules.CapToMonth(500D, 500D, 500D))
        ' Kalahati pa lang ang nakaltas: ang natitira lang
        Assert.Equal(250D, PayrollComputationRules.CapToMonth(500D, 500D, 250D))
    End Sub

    <Fact>
    Public Sub MweRetro_IsNotTaxable()
        Dim ctx = WithRetroCode(TestData.Context(periodNo:=1))
        Dim emp = TestData.Employee(basicSalary:=15000D)
        emp.MinimumWage = True
        emp.RateHistory = New List(Of RateHistoryRow) From {
            Hist(1, Joined, basic:=15000D, source:=RateHistorySource.Seed),
            Hist(2, New Date(2026, 11, 10), basic:=16000D)}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)

        Assert.Single(RetroLines(r))
        Assert.Equal(0D, r.Header.TaxableIncome)
        Assert.Equal(0D, r.Header.WithholdingTax)
    End Sub

End Class
