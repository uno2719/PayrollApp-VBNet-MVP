' ============================================================
' Payroll.Tests/NightDiffRateTests.vb - D22: Rate (multiplier) ng Compensation + Night Diff. mapping
' ============================================================
' Hourly Rate sa lahat ng test = 80.00
'   NDIF 10%:  8 hrs x 80 x 0.10  = 64.00
'   NDOT 12.5%: 2 hrs x 80 x 0.125 = 20.00   (4 decimals - dati nagiging 0.13 sa DECIMAL(18,2))
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class NightDiffRateTests

    Private Shared Function Comp(id As Integer, code As String, unit As PayrollInputUnit, rate As Decimal,
                                 Optional component2316 As String = Nothing) As CompensationModel
        Return New CompensationModel With {
            .Id = id, .Code = code, .Description = code & " desc", .InputUnit = unit, .Rate = rate,
            .TaxFlag = True, .SSSFlag = True, .IsActive = True, .Component2316 = component2316}
    End Function

    ' ---------------------------------------------------------------- engine

    <Fact>
    Public Sub Ndif_IsTenPercentOfHourlyRate()
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NDIF", 8D))

        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Dim ln = TestData.LineOf(r, "NDIF")

        Assert.NotNull(ln)
        Assert.Equal(64D, ln.Amount)        ' 8 x 80 x 0.10 (dati 640 = 100%)
        Assert.Equal(8D, ln.RateUsed)       ' 80 x 0.10 kada oras
        Assert.Equal(8D, ln.Qty)
        Assert.DoesNotContain(r.Warnings, Function(w) w.Contains("night differential"))
    End Sub

    <Fact>
    Public Sub Ndif_MinutesUnit_UsesRateToo()
        ' 90 mins x 80/60 x 0.10 = 12.00
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Compensation, "NDMIN")) =
            CompensationRateRules.ToCatalogItem(Comp(7, "NDMIN", PayrollInputUnit.Minutes, 0.1D), Nothing)
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NDMIN", 90D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(12D, TestData.LineOf(r, "NDMIN").Amount)
    End Sub

    <Fact>
    Public Sub NdOnOvertime_FourDecimalRate()
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Overtime, "NDOT")) = New PayrollCatalogItem With {
            .Category = ResultCategory.Overtime, .Code = "NDOT", .Description = "ND on OT", .InputUnit = PayrollInputUnit.Hours,
            .Multiplier = 0.125D, .TaxFlag = True, .SSSFlag = True, .IsActive = True}
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D)
        emp.Txns.Add(TestData.Txn("OVERTIME", "NDOT", 2D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(20D, TestData.LineOf(r, "NDOT").Amount)   ' 2 x 80 x 0.125 (0.13 sana = 20.80)
        Assert.Equal(10D, TestData.LineOf(r, "NDOT").RateUsed)
    End Sub

    <Fact>
    Public Sub OvertimeRateTypedAsPercent_GivesWarning()
        ' 125 imbes na 1.25 -> 100x ang halaga; dapat may Warning para hindi ma-Post.
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Overtime, "OT")).Multiplier = 125D
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D)
        emp.Txns.Add(TestData.Txn("OVERTIME", "OT", 1D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Contains(r.Warnings, Function(w) w.Contains("looks like a percent"))
    End Sub

    <Fact>
    Public Sub OldNdifAtHundredPercent_GivesWarning()
        ' Lumang setup (Rate 1) - kinukuwenta pa rin, pero may Warning (hinaharang ang Post hanggang maayos).
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Compensation, "NDIF")).Multiplier = 1D
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NDIF", 8D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(640D, TestData.LineOf(r, "NDIF").Amount)
        Assert.Contains(r.Warnings, Function(w) w.Contains("night differential") AndAlso w.Contains("NDIF"))
    End Sub

    <Fact>
    Public Sub MappedNightDiff_IsMweExempt_EvenWithout2316Component()
        ' "NIGHT" code na walang 2316 Component pero naka-map sa General Settings -> exempt sa MWE.
        ' Ang taxable lang ay ang PERF na 12,000 -> 15% x (12,000 - 10,417) = 237.45
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Compensation, "NSD")) =
            CompensationRateRules.ToCatalogItem(Comp(9, "NSD", PayrollInputUnit.Hours, 0.1D), nightDiffCodeId:=9)
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D, minimumWage:=True)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NSD", 40D))            ' 40 x 80 x 0.10 = 320
        emp.Txns.Add(TestData.Txn("COMPENSATION", "PERF", 1D, 12000D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(320D, TestData.LineOf(r, "NSD").Amount)
        Assert.Equal(12000D, r.Header.TaxableIncome)
        Assert.Equal(237.45D, r.Header.WithholdingTax)
    End Sub

    <Fact>
    Public Sub NdifAsAmount_C1PayStyle_PesoAsTyped_NoWarning_MweExempt()
        ' Amount: ang tinype na peso ang halaga (Rate hindi ginagamit). 500 + PERF 12,000 -> taxable 12,000 lang (MWE).
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Compensation, "NDAMT")) =
            CompensationRateRules.ToCatalogItem(Comp(11, "NDAMT", PayrollInputUnit.Amount, 1D), nightDiffCodeId:=11)
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D, minimumWage:=True)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NDAMT", 1D, 500D))
        emp.Txns.Add(TestData.Txn("COMPENSATION", "PERF", 1D, 12000D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(500D, TestData.LineOf(r, "NDAMT").Amount)
        Assert.Equal(12000D, r.Header.TaxableIncome)
        Assert.DoesNotContain(r.Warnings, Function(w) w.Contains("night differential"))
    End Sub

    <Fact>
    Public Sub UnmappedCodeWithout2316_IsTaxableForMwe()
        ' Kontrol: parehong code pero HINDI naka-map -> taxable (320 + 12,000).
        Dim ctx = TestData.Context()
        ctx.Catalog(PayrollComputationRules.CatalogKey(ResultCategory.Compensation, "NSD")) =
            CompensationRateRules.ToCatalogItem(Comp(9, "NSD", PayrollInputUnit.Hours, 0.1D), nightDiffCodeId:=Nothing)
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D, minimumWage:=True)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NSD", 40D))
        emp.Txns.Add(TestData.Txn("COMPENSATION", "PERF", 1D, 12000D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(12320D, r.Header.TaxableIncome)
    End Sub

    ' ---------------------------------------------------------------- CompensationRateRules

    <Fact>
    Public Sub ToCatalogItem_AmountUnit_IgnoresRate()
        Dim item = CompensationRateRules.ToCatalogItem(Comp(1, "ALLOW", PayrollInputUnit.Amount, 0.1D), Nothing)
        Assert.Equal(1D, item.Multiplier)
        Assert.False(item.IsNightDiff)
    End Sub

    <Fact>
    Public Sub ToCatalogItem_CopiesRateAndMapping()
        Dim item = CompensationRateRules.ToCatalogItem(Comp(5, "NDIF", PayrollInputUnit.Hours, 0.1D, "NDIF"), 5)
        Assert.Equal(0.1D, item.Multiplier)
        Assert.True(item.IsNightDiff)
        Assert.Equal(ResultCategory.Compensation, item.Category)
        Assert.Equal("NDIF", item.Component2316)
    End Sub

    <Theory>
    <InlineData(0.0, False)>
    <InlineData(-1.0, False)>
    <InlineData(11.0, False)>
    <InlineData(0.1, True)>
    <InlineData(1.0, True)>
    <InlineData(10.0, True)>
    Public Sub Validate_Range(rate As Double, ok As Boolean)
        Dim err = CompensationRateRules.Validate(PayrollInputUnit.Hours, CDec(rate))
        Assert.Equal(ok, err Is Nothing)
    End Sub

    <Fact>
    Public Sub Validate_AmountUnit_AlwaysOk_AndNormalizesToOne()
        Assert.Null(CompensationRateRules.Validate(PayrollInputUnit.Amount, 0D))
        Assert.Equal(1D, CompensationRateRules.Normalize(PayrollInputUnit.Amount, 0.1D))
        Assert.Equal(0.1235D, CompensationRateRules.Normalize(PayrollInputUnit.Hours, 0.12345D))
    End Sub

    <Fact>
    Public Sub NightDiffMapping_Checks()
        Assert.Null(CompensationRateRules.NightDiffMappingError(Comp(1, "NDIF", PayrollInputUnit.Hours, 0.1D)))
        Assert.Null(CompensationRateRules.NightDiffMappingError(Comp(1, "NDIF", PayrollInputUnit.Minutes, 0.1D)))
        Assert.NotNull(CompensationRateRules.NightDiffMappingError(Comp(1, "NDIF", PayrollInputUnit.Hours, 1D)))     ' 100%
        Assert.Null(CompensationRateRules.NightDiffMappingError(Comp(1, "NDIF", PayrollInputUnit.Amount, 1D)))       ' C1Pay style
        Assert.NotNull(CompensationRateRules.NightDiffMappingError(Comp(1, "NDIF", PayrollInputUnit.Days, 0.1D)))
        Assert.NotNull(CompensationRateRules.NightDiffMappingError(Nothing))
    End Sub

    <Fact>
    Public Sub BasicCode_MustBeRateOne()
        Assert.Null(CompensationRateRules.BasicCodeError(Comp(1, "BASIC", PayrollInputUnit.Days, 1D)))
        Assert.NotNull(CompensationRateRules.BasicCodeError(Comp(1, "BASIC", PayrollInputUnit.Days, 0.5D)))
    End Sub

    <Fact>
    Public Sub CaptionSuffix_OnlyWhenNotOne()
        Assert.Equal(" x0.10", CompensationRateRules.CaptionSuffix(PayrollInputUnit.Hours, 0.1D))
        Assert.Equal(" x0.125", CompensationRateRules.CaptionSuffix(PayrollInputUnit.Hours, 0.125D))
        Assert.Equal("", CompensationRateRules.CaptionSuffix(PayrollInputUnit.Hours, 1D))
        Assert.Equal("", CompensationRateRules.CaptionSuffix(PayrollInputUnit.Amount, 0.1D))
    End Sub

End Class
