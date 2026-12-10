' ============================================================
' Payroll.Tests/ThirteenthMonthTests.vb - D14: 13th Month Pay (pure logic)
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollProcessing.Services
Imports Payroll.PayrollReports.Services
Imports Xunit

Public Class ThirteenthMonthTests

    Private Shared Function Rel(Optional pct As Decimal = 100D) As ThirteenthMonthRelease
        Return New ThirteenthMonthRelease With {.ReleaseId = 1, .PayYear = 2027, .PayDate = #12/10/2027#, .CoverTo = #12/31/2027#,
                                                .PercentToDate = pct, .Ceiling = 90000D, .DeductLwop = True}
    End Function

    Private Shared Function Emp(cycle As String, basic As Decimal, daily As Decimal, joined As Date) As ThirteenthMonthEmployee
        Return New ThirteenthMonthEmployee With {.RecordId = 1, .EmployeeNo = "0001", .EmployeeName = "Cruz, Ana", .PayCycle = cycle,
                                                 .BasicSalary = basic, .DailyRate = daily, .DateJoined = joined}
    End Function

    Private Shared Function Hist(id As Integer, eff As Date, cycle As String, basic As Decimal, daily As Decimal, Optional source As String = "Action") As RateHistoryRow
        Return New RateHistoryRow With {.RateHistoryId = id, .RecordId = 1, .EffectiveDate = eff, .PayCycle = cycle,
                                        .BasicSalary = basic, .DailyRate = daily, .Source = source}
    End Function

    Private Shared Function Pay(payDate As Date, basis As PayRateBasis, basic As Decimal) As ThirteenthMonthPayrollRow
        Return New ThirteenthMonthPayrollRow With {.RecordId = 1, .PayDate = payDate, .CutoffStart = payDate.AddDays(-20),
            .RateBasis = CByte(basis), .BasicPay = basic, .PayCycle = If(basis = PayRateBasis.DailyRate, "Daily", "SemiMonthly"), .DaysWorked = 12D}
    End Function

    Private Shared Function Src(e As ThirteenthMonthEmployee) As ThirteenthMonthSource
        Dim s As New ThirteenthMonthSource With {.Today = #12/1/2027#}
        s.DailyCycles.Add("Daily")
        s.Employees.Add(e)
        s.TaxBrackets("SemiMonthly") = New List(Of IncomeTaxBracketModel) From {
            New IncomeTaxBracketModel With {.SalaryFrom = 0D, .SalaryTo = 10417D},
            New IncomeTaxBracketModel With {.SalaryFrom = 10417.01D, .SalaryTo = 16666D, .TaxPercentage = 15D},
            New IncomeTaxBracketModel With {.SalaryFrom = 16667D, .SalaryTo = 33332D, .TaxPercentage = 20D, .FixTaxAmount = 937.5D},
            New IncomeTaxBracketModel With {.SalaryFrom = 33333D, .SalaryTo = 9999999D, .TaxPercentage = 25D, .FixTaxAmount = 4270.7D}}
        Return s
    End Function

    Private Shared Function One(s As ThirteenthMonthSource, Optional r As ThirteenthMonthRelease = Nothing,
                                Optional st As ThirteenthMonthSettings = Nothing) As ThirteenthMonthPayRow
        Return ThirteenthMonthRules.Build(s, If(r, Rel()), If(st, New ThirteenthMonthSettings())).Single()
    End Function

    ' ---------------- Buwan ----------------
    <Fact>
    Public Sub Months_FullYearAndPartial()
        Assert.Equal(12D, ThirteenthMonthRules.MonthsBetween(#1/1/2027#, #12/31/2027#))
        Assert.Equal(8.5D, ThirteenthMonthRules.MonthsBetween(#4/16/2027#, #12/31/2027#))
    End Sub

    ' ---------------- Monthly ----------------
    <Fact>
    Public Sub Monthly_FullYear_IsOneMonth_LatestBasic()
        Dim s = Src(Emp("SemiMonthly", 26000D, 0D, #1/5/2020#))
        s.RateHistory.Add(Hist(1, #1/5/2020#, "SemiMonthly", 24000D, 0D, "Seed"))
        s.RateHistory.Add(Hist(2, #7/1/2027#, "SemiMonthly", 26000D, 0D))
        Dim r = One(s)
        Assert.Equal(ThirteenthMonthRateType.Monthly, r.RateType)
        Assert.Equal(26000D, r.Gross)
        Assert.Equal(26000D, r.NetPay)
        Assert.Equal("OK", r.StatusText)
    End Sub

    <Fact>
    Public Sub Monthly_HiredApril16_Prorated()
        Assert.Equal(17000D, One(Src(Emp("SemiMonthly", 24000D, 0D, #4/16/2027#))).Gross)
    End Sub

    <Fact>
    Public Sub Monthly_RaiseAfterCoverTo_NotUsed()
        Dim s = Src(Emp("SemiMonthly", 30000D, 0D, #1/1/2020#))
        s.RateHistory.Add(Hist(1, #1/1/2020#, "SemiMonthly", 24000D, 0D, "Seed"))
        s.RateHistory.Add(Hist(2, #1/1/2028#, "SemiMonthly", 30000D, 0D))
        Assert.Equal(24000D, One(s).Gross)
    End Sub

    <Fact>
    Public Sub Monthly_RetroIsNotAdded_LwopIsDividedBy12_LateIsOffByDefault()
        Dim s = Src(Emp("SemiMonthly", 24000D, 0D, #1/1/2020#))
        Dim p = Pay(#6/15/2027#, PayRateBasis.BasicSalary, 12000D)
        p.RetroPay = 500D
        p.Lwop = 1200D
        p.Late = 600D
        s.Payroll.Add(p)
        Dim r = One(s)
        Assert.Equal(24000D, r.Gross)
        Assert.Equal(100D, r.Lwop)
        Assert.Equal(0D, r.Late)
        Assert.Equal(23900D, r.NetPay)
        Assert.Equal(12500D, r.M06)

        Dim rl = Rel()
        rl.DeductLate = True
        Assert.Equal(50D, One(s, rl).Late)
    End Sub

    ' ---------------- Daily ----------------
    <Fact>
    Public Sub Daily_BasicPlusRetroOver12_LwopIgnored()
        Dim s = Src(Emp("Daily", 0D, 600D, #1/1/2020#))
        Dim p = Pay(#6/15/2027#, PayRateBasis.DailyRate, 149000D)
        p.RetroPay = 1000D
        p.Lwop = 5000D
        s.Payroll.Add(p)
        Dim r = One(s)
        Assert.Equal(ThirteenthMonthRateType.Daily, r.RateType)
        Assert.Equal(12500D, r.Gross)
        Assert.Equal(0D, r.Lwop)
    End Sub

    <Fact>
    Public Sub Daily_OnlyPayDatesInTheYear()
        Dim s = Src(Emp("Daily", 0D, 600D, #1/1/2020#))
        s.Payroll.Add(Pay(#12/31/2027#, PayRateBasis.DailyRate, 12000D))
        s.Payroll.Add(Pay(#1/15/2028#, PayRateBasis.DailyRate, 12000D))
        Assert.Equal(1000D, One(s).Gross)
    End Sub

    <Fact>
    Public Sub Daily_PendingCutoffsAreEstimated_AndCanBeOverridden()
        Dim s = Src(Emp("Daily", 0D, 600D, #1/1/2020#))
        s.Payroll.Add(Pay(#11/15/2027#, PayRateBasis.DailyRate, 7000D))
        s.Payroll.Add(Pay(#11/30/2027#, PayRateBasis.DailyRate, 8000D))
        s.Cutoffs.Add(New CutoffModel With {.CutoffID = 1, .CycleType = "Daily", .CutoffStart = #1/6/2027#, .CutoffEnd = #1/20/2027#, .PayDate = #1/31/2027#, .Status = CutoffStatus.Draft})
        s.Cutoffs.Add(New CutoffModel With {.CutoffID = 2, .CycleType = "Daily", .CutoffStart = #11/6/2027#, .CutoffEnd = #11/20/2027#, .PayDate = #11/30/2027#, .Status = CutoffStatus.Posted})
        s.Cutoffs.Add(New CutoffModel With {.CutoffID = 3, .CycleType = "Daily", .CutoffStart = #11/21/2027#, .CutoffEnd = #12/5/2027#, .PayDate = #12/15/2027#, .Status = CutoffStatus.Draft})
        s.Cutoffs.Add(New CutoffModel With {.CutoffID = 4, .CycleType = "Daily", .CutoffStart = #12/6/2027#, .CutoffEnd = #12/20/2027#, .PayDate = #12/31/2027#, .Status = CutoffStatus.Draft})
        s.Cutoffs.Add(New CutoffModel With {.CutoffID = 5, .CycleType = "Daily", .CutoffStart = #12/21/2027#, .CutoffEnd = #1/5/2028#, .PayDate = #1/15/2028#, .Status = CutoffStatus.Draft})
        Dim r = One(s)
        Assert.Equal(2, r.EstimateCount)
        Assert.Equal(15000D, r.DailyEstimateAuto)
        Assert.Equal(2500D, r.Gross)              ' (15,000 + 15,000) / 12

        r.DailyEstimateOverride = 9000D
        ThirteenthMonthRules.Compute(r, Rel(), s.TaxBrackets)
        Assert.Equal(2000D, r.Gross)

        ' Recompute: nananatili ang in-edit ng user
        s.Existing.Add(r)
        Assert.Equal(2000D, One(s).Gross)
    End Sub

    ' ---------------- Lumipat ng cycle ----------------
    <Fact>
    Public Sub Mixed_MonthlyStartsAfterTheOpenDailyCutoff()
        Dim s = Src(Emp("SemiMonthly", 24000D, 0D, #1/1/2027#))
        s.RateHistory.Add(Hist(1, #1/1/2027#, "Daily", 0D, 600D, "Seed"))
        s.RateHistory.Add(Hist(2, #6/10/2027#, "SemiMonthly", 24000D, 0D))
        s.Cutoffs.Add(New CutoffModel With {.CutoffID = 1, .CycleType = "Daily", .CutoffStart = #6/6/2027#, .CutoffEnd = #6/20/2027#, .PayDate = #6/30/2027#, .Status = CutoffStatus.Posted})
        s.Payroll.Add(Pay(#6/30/2027#, PayRateBasis.DailyRate, 60000D))
        Dim r = One(s)
        Assert.Equal(ThirteenthMonthRateType.Mixed, r.RateType)
        Assert.Equal(#6/21/2027#, r.MonthlyFrom.Value)
        Assert.Equal(5000D, r.DailyPart)
        Assert.Equal(12666.67D, r.MonthlyPart)    ' 6 1/3 buwan x 2,000
    End Sub

    <Fact>
    Public Sub Mixed_FromOpening()
        Dim s = Src(Emp("SemiMonthly", 24000D, 0D, #1/1/2020#))
        s.Openings.Add(New ThirteenthMonthOpening With {.PayYear = 2027, .RecordId = 1, .DailyBasic = 60000D, .MonthlySince = #7/1/2027#})
        Assert.Equal(17000D, One(s).Gross)
    End Sub

    ' ---------------- Sino ang kasama ----------------
    <Fact>
    Public Sub MinimumService_IsASetting_AndCanBeOverridden()
        Dim s = Src(Emp("SemiMonthly", 24000D, 0D, #11/16/2027#))      ' 1.5 buwan
        Assert.True(One(s).IsIncluded)
        Dim r = One(s, st:=New ThirteenthMonthSettings With {.MinServiceMonths = 2D})
        Assert.False(r.IsIncluded)
        Assert.Equal(0D, r.NetPay)
        r.IncludeOverride = True
        ThirteenthMonthRules.Compute(r, Rel(), s.TaxBrackets)
        Assert.Equal(3000D, r.Gross)
    End Sub

    <Fact>
    Public Sub Separated_IsComputedButNotIncluded()
        Dim e = Emp("SemiMonthly", 24000D, 0D, #1/1/2020#)
        e.DateResigned = #6/30/2027#
        Dim r = One(Src(e))
        Assert.False(r.IsIncluded)
        Assert.Equal(12000D, r.FullAmount)
    End Sub

    ' ---------------- 90k ----------------
    <Fact>
    Public Sub Ceiling_OnlyTheExcessIsTaxed_OnTopOfLastTaxable()
        Dim s = Src(Emp("SemiMonthly", 100000D, 0D, #1/1/2020#))
        Dim p = Pay(#11/30/2027#, PayRateBasis.BasicSalary, 50000D)
        p.TaxableIncome = 40000D
        s.Payroll.Add(p)
        Dim r = One(s)
        Assert.Equal(10000D, r.Taxable)
        Assert.Equal(90000D, r.NonTaxable)
        Assert.Equal(2500D, r.Tax)                ' 25% ng 10,000
        Assert.Equal(97500D, r.NetPay)

        r.TaxOverride = 2000D
        ThirteenthMonthRules.Compute(r, Rel(), s.TaxBrackets)
        Assert.Equal(98000D, r.NetPay)
    End Sub

    <Fact>
    Public Sub Ceiling_FlaggedBonusUsesItUpFirst()
        Dim s = Src(Emp("SemiMonthly", 60000D, 0D, #1/1/2020#))
        Dim p = Pay(#11/30/2027#, PayRateBasis.BasicSalary, 30000D)
        p.Benefits = 40000D
        s.Payroll.Add(p)
        Assert.Equal(10000D, One(s).Taxable)
    End Sub

    ' ---------------- Maraming release ----------------
    <Fact>
    Public Sub TwoReleases_SecondPaysTheBalance()
        Dim s = Src(Emp("SemiMonthly", 24000D, 0D, #1/1/2020#))
        Assert.Equal(12000D, One(s, Rel(50D)).Gross)
        s.Priors.Add(New ThirteenthMonthPrior With {.RecordId = 1, .Gross = 12000D})
        Assert.Equal(12000D, One(s, Rel(100D)).Gross)
    End Sub

    <Fact>
    Public Sub TwoReleases_SecondOnlyTaxesNewExcess()
        Dim s = Src(Emp("SemiMonthly", 200000D, 0D, #1/1/2020#))
        s.Priors.Add(New ThirteenthMonthPrior With {.RecordId = 1, .Gross = 100000D})
        Dim r = One(s)
        Assert.Equal(100000D, r.Gross)
        Assert.Equal(100000D, r.Taxable)          ' 110,000 ang kabuuang lampas, 10,000 ang na-tax na
    End Sub

    ' ---------------- Compare ----------------
    <Fact>
    Public Sub Compare_ExplainsTheDifference()
        Dim m = One(Src(Emp("SemiMonthly", 24000D, 0D, #1/1/2020#)))
        m.RefGross = 22000D
        Assert.Equal("Excel = 11 months, app = 12", ThirteenthMonthRules.CompareText(m))
        m.RefGross = 24000.4D
        Assert.Equal("Match", ThirteenthMonthRules.CompareText(m))

        Dim d = One(Src(Emp("Daily", 0D, 600D, #1/1/2020#)))
        d.RefGross = 14350D
        Assert.Equal("Excel = 287 days worked", ThirteenthMonthRules.CompareText(d))
        d.RefGross = 18000D
        Assert.Contains("too many", ThirteenthMonthRules.CompareText(d))
    End Sub

    ' ---------------- Lumipat ng cycle: puwang / doble sa payroll (babala sa Process) ----------------
    Private Shared Function JanCutoffs() As List(Of CutoffModel)
        Return New List(Of CutoffModel) From {
            New CutoffModel With {.CutoffID = 1, .CycleType = "Daily", .CutoffStart = #12/21/2026#, .CutoffEnd = #1/5/2027#},
            New CutoffModel With {.CutoffID = 2, .CycleType = "Daily", .CutoffStart = #1/6/2027#, .CutoffEnd = #1/20/2027#},
            New CutoffModel With {.CutoffID = 3, .CycleType = "Daily", .CutoffStart = #1/21/2027#, .CutoffEnd = #2/5/2027#},
            New CutoffModel With {.CutoffID = 4, .CycleType = "SemiMonthly", .CutoffStart = #1/1/2027#, .CutoffEnd = #1/15/2027#},
            New CutoffModel With {.CutoffID = 5, .CycleType = "SemiMonthly", .CutoffStart = #1/16/2027#, .CutoffEnd = #1/31/2027#},
            New CutoffModel With {.CutoffID = 6, .CycleType = "SemiMonthly", .CutoffStart = #2/1/2027#, .CutoffEnd = #2/15/2027#}}
    End Function

    Private Shared Function Switched(eff As Date, current As Integer) As String
        Dim list = JanCutoffs()
        Return PayCycleSwitchRules.Check({Hist(1, #1/1/2026#, "Daily", 0D, 600D, "Seed"), Hist(2, eff, "SemiMonthly", 24000D, 0D)},
                                         list, list.Single(Function(x) x.CutoffID = current))
    End Function

    <Fact>
    Public Sub Switch_Gap_Jan6()
        Assert.Contains("01/06/2027 - 01/15/2027", Switched(#1/6/2027#, 5))
        Assert.Contains("NOT paid", Switched(#1/6/2027#, 1))
    End Sub

    <Fact>
    Public Sub Switch_Overlap_Jan10()
        Assert.Contains("01/16/2027 - 01/20/2027", Switched(#1/10/2027#, 2))
        Assert.Contains("both", Switched(#1/10/2027#, 5))
    End Sub

    <Fact>
    Public Sub Switch_NoNoticeInOtherCutoffs()
        Assert.Equal("", Switched(#1/10/2027#, 6))
    End Sub

    ' ---------------- Bank file kasama ang payroll ----------------
    <Fact>
    Public Sub MergeWithPayroll_AddsOnce_NewRowOnlyWhenWholePayDate()
        Dim payroll As New List(Of PayrollPayoutRow) From {
            New PayrollPayoutRow With {.RecordId = 1, .CutoffID = 7, .NetPay = 10000D}}
        Dim extra As New List(Of ThirteenthMonthPayoutRow) From {
            New ThirteenthMonthPayoutRow With {.RecordId = 1, .NetPay = 24000D},
            New ThirteenthMonthPayoutRow With {.RecordId = 2, .NetPay = 5000D}}

        Dim partial1 = payroll.Select(Function(x) New PayrollPayoutRow With {.RecordId = x.RecordId, .CutoffID = x.CutoffID, .NetPay = x.NetPay}).ToList()
        Dim left = PayrollExportBuilder.MergeThirteenthMonth(partial1, extra, 7, False)
        Assert.Equal(34000D, partial1.Single().NetPay)
        Assert.Equal(2, left.Single().RecordId)

        left = PayrollExportBuilder.MergeThirteenthMonth(payroll, extra, 7, True)
        Assert.Empty(left)
        Assert.Equal(39000D, payroll.Sum(Function(x) x.NetPay))
        Assert.True(payroll.All(Function(x) x.CutoffID = 7))
    End Sub

    ' ---------------- 1601-C ----------------
    <Fact>
    Public Sub WithholdingTaxReport_IncludesPosted13thMonth_AndBalances()
        Dim s As New WithholdingTaxSource()
        s.Months.Add(New RemittanceMonthModel With {.MonthKey = 202712})
        s.ThirteenthMonth.Add(New ThirteenthMonthTaxRow With {.RecordId = 9, .EmployeeNo = "0009", .EmployeeName = "Reyes, Leo",
                                                              .Amount = 100000D, .NonTaxable = 90000D, .Taxable = 10000D, .Tax = 2500D})
        Dim row = WithholdingTaxBuilder.Build(s, New WithholdingTaxOptions()).Rows.Single()
        Assert.Equal(100000D, row.Compensation)
        Assert.Equal(90000D, row.ThirteenthMonthBenefits)
        Assert.Equal(2500D, row.TaxWithheld)
        Assert.Equal(0D, row.Difference)
    End Sub

    <Fact>
    Public Sub Remittance_TaxIncludesPosted13thMonth()
        Dim s As New RemittanceSource With {.Month = New RemittanceMonthModel With {.MonthKey = 202712}}
        s.ThirteenthMonth.Add(New ThirteenthMonthTaxRow With {.RecordId = 9, .EmployeeNo = "0009", .Amount = 100000D, .Taxable = 10000D, .Tax = 2500D})
        Assert.Equal(2500D, RemittanceBuilder.Build(s, New RemittanceOptions()).Tax.Single().WithholdingTax)
    End Sub

End Class
