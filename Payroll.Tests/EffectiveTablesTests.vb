' ============================================================
' Payroll.Tests/EffectiveTablesTests.vb - #6 (Delivery 9) effective-dated statutory/tax tables
' ============================================================
' Patakaran: ang compute ay gumagamit ng table version na may pinakahuling EffectiveFrom na <= Pay Date
' (kung walang Pay Date: Cutoff End). Hindi naghahalo ng version. Naka-snapshot ang EffectiveFrom sa result.
'
' Base: MonthlyEmployee_FirstHalf (Basic 30,000, 1st half):
'   PhilHealth (lumang version 2.5%) = 30,000 x 2.5% = 750/buwan x 50% = 375
'   Tax (lumang table) = 15% x (14,425 - 10,417) = 601.20
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class EffectiveTablesTests

    Private Shared ReadOnly Dec2026 As New Date(2026, 12, 1)

    ''' <summary>Dagdag na PhilHealth version simula Dec 1, 2026: 5% EE (para madaling makita kung alin ang ginamit).</summary>
    Private Shared Sub AddPhilHealthDec2026(ctx As PayrollComputationContext)
        ctx.PhilHealthBrackets.Add(TestData.Bracket(12, 0D, 99999999D, "Percentage", 5D, 5D, effectiveFrom:=Dec2026))
    End Sub

    Private Shared Function PhilHealthSnap(r As PayrollEmployeeResult) As PayrollResultBracketModel
        Return r.Brackets.FirstOrDefault(Function(b) b.Agency = StatutoryAgency.PhilHealth)
    End Function

    ' ---------------------------------------------------------------- EffectiveTableRules

    <Fact>
    Public Sub VersionFor_PicksLatestOnOrBeforeAsOf()
        Dim rows = New List(Of StatutoryBracketModel) From {
            TestData.Bracket(1, 0D, 1D, "Amount", 1D, 1D, effectiveFrom:=New Date(2024, 1, 1)),
            TestData.Bracket(2, 0D, 1D, "Amount", 1D, 1D, effectiveFrom:=New Date(2025, 1, 1)),
            TestData.Bracket(3, 1.01D, 2D, "Amount", 1D, 1D, effectiveFrom:=New Date(2025, 1, 1)),
            TestData.Bracket(4, 0D, 1D, "Amount", 1D, 1D, effectiveFrom:=New Date(2027, 1, 1))}

        Assert.Equal(New Date(2025, 1, 1), EffectiveTableRules.VersionFor(rows, New Date(2026, 6, 30)).Value)
        Assert.Equal(New Date(2025, 1, 1), EffectiveTableRules.VersionFor(rows, New Date(2025, 1, 1)).Value)   ' kasama ang mismong araw
        Assert.Equal(New Date(2024, 1, 1), EffectiveTableRules.VersionFor(rows, New Date(2024, 12, 31)).Value)
        Assert.Null(EffectiveTableRules.VersionFor(rows, New Date(2023, 12, 31)))                             ' wala pang version noon
        Assert.Equal(2, EffectiveTableRules.RowsFor(rows, New Date(2026, 6, 30)).Count)
        Assert.Equal(0, EffectiveTableRules.RowsFor(rows, New Date(2023, 12, 31)).Count)
        Assert.Equal(3, EffectiveTableRules.Versions(rows).Count)
        Assert.Equal(New Date(2027, 1, 1), EffectiveTableRules.Versions(rows)(0))                              ' pinakabago muna
    End Sub

    <Fact>
    Public Sub AsOfDate_UsesPayDateThenCutoffEnd()
        Dim c = TestData.Cutoff(1)
        c.PayDate = New Date(2026, 11, 20)
        Assert.Equal(New Date(2026, 11, 20), EffectiveTableRules.AsOfDate(c))
        c.PayDate = Nothing
        Assert.Equal(New Date(2026, 11, 15), EffectiveTableRules.AsOfDate(c))
    End Sub

    ' ---------------------------------------------------------------- Compute

    <Fact>
    Public Sub Compute_UsesOldVersion_WhenPayDateIsBeforeNewVersion()
        ' Pay Date Nov 15, 2026 < Dec 1, 2026 -> lumang PhilHealth (2.5%) -> 375
        Dim ctx = TestData.Context(periodNo:=1)
        AddPhilHealthDec2026(ctx)
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))

        Assert.Equal(375D, r.Header.PhilHealthEE)
        Assert.Equal(13823.8D, r.Header.NetPay)                     ' kapareho ng MonthlyEmployee_FirstHalf
        Assert.Equal(TestData.BaseVersion, PhilHealthSnap(r).EffectiveFrom.Value)
        Assert.False(r.Header.HasWarnings, r.Header.WarningText)
    End Sub

    <Fact>
    Public Sub Compute_UsesNewVersion_WhenPayDateIsOnOrAfterIt()
        ' Pay Date Dec 1, 2026 -> bagong PhilHealth (5%) -> 30,000 x 5% = 1,500/buwan x 50% = 750
        ' Taxable = 15,000 - (750 + 200) = 14,050 -> 15% x (14,050 - 10,417) = 544.95
        Dim ctx = TestData.Context(periodNo:=1)
        ctx.Cutoff.PayDate = Dec2026
        AddPhilHealthDec2026(ctx)
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))

        Assert.Equal(750D, r.Header.PhilHealthEE)
        Assert.Equal(750D, r.Header.PhilHealthER)
        Assert.Equal(14050D, r.Header.TaxableIncome)
        Assert.Equal(544.95D, r.Header.WithholdingTax)
        Assert.Equal(Dec2026, PhilHealthSnap(r).EffectiveFrom.Value)
        Assert.Equal(12, PhilHealthSnap(r).SourceId.Value)
    End Sub

    <Fact>
    Public Sub Compute_WithoutPayDate_UsesCutoffEnd()
        ' Walang Pay Date, Cutoff End = Nov 15 -> luma pa rin
        Dim ctx = TestData.Context(periodNo:=1)
        ctx.Cutoff.PayDate = Nothing
        AddPhilHealthDec2026(ctx)
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))
        Assert.Equal(375D, r.Header.PhilHealthEE)
    End Sub

    <Fact>
    Public Sub Compute_TaxTableVersion_FollowsPayDate_AndIsSnapshotted()
        ' Bagong tax version (Dec 1, 2026): walang buwis hanggang 20,000 -> 0 tax sa taxable 14,425
        Dim ctx = TestData.Context(periodNo:=1)
        ctx.TaxBrackets.Add(TestData.Tax(101, 0D, 19999.99D, 0D, 0D, effectiveFrom:=Dec2026))
        ctx.TaxBrackets.Add(TestData.Tax(102, 20000D, 999999999D, 10D, 0D, effectiveFrom:=Dec2026))

        Dim oldR = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))
        Assert.Equal(601.2D, oldR.Header.WithholdingTax)

        ctx.Cutoff.PayDate = New Date(2026, 12, 15)
        Dim newR = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))
        Assert.Equal(0D, newR.Header.WithholdingTax)
        Dim taxSnap = newR.Brackets.First(Function(b) b.Agency = ResultCategory.Tax)
        Assert.Equal(Dec2026, taxSnap.EffectiveFrom.Value)
        Assert.Equal(101, taxSnap.SourceId.Value)
    End Sub

    <Fact>
    Public Sub Compute_VersionsAreNeverMixed()
        ' Ang bagong version ay may bracket LANG para sa 0 - 9,999.99. Kahit walang tumatama doon para sa 30,000,
        ' HINDI ito kukuha sa lumang version - babala ang lalabas (setup error).
        Dim ctx = TestData.Context(periodNo:=1)
        ctx.Cutoff.PayDate = Dec2026
        ctx.PhilHealthBrackets.Add(TestData.Bracket(13, 50000D, 99999999D, "Percentage", 5D, 5D, effectiveFrom:=Dec2026))
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))

        Assert.Equal(0D, r.Header.PhilHealthEE)
        Assert.True(r.Header.HasWarnings)
        Assert.Contains("PhilHealth", r.Header.WarningText)
    End Sub

    <Fact>
    Public Sub ComputeAll_PicksVersionOnceForTheWholeCutoff()
        Dim ctx = TestData.Context(periodNo:=1)
        ctx.Cutoff.PayDate = Dec2026
        AddPhilHealthDec2026(ctx)
        Dim e2 = TestData.Employee(basicSalary:=20000D)
        e2.RecordId = 101 : e2.EmployeeNo = "E101" : e2.EmployeeName = "Abad, Ana"
        ctx.Employees.Add(TestData.Employee(basicSalary:=30000D))
        ctx.Employees.Add(e2)

        Dim results = PayrollComputationRules.ComputeAll(ctx)

        ' 20,000 x 5% x 50% = 500 ; 30,000 x 5% x 50% = 750
        Assert.Equal(500D, results(0).Header.PhilHealthEE)
        Assert.Equal(750D, results(1).Header.PhilHealthEE)
        ' Hindi ginalaw ang orihinal na context (2 version pa rin)
        Assert.Equal(2, EffectiveTableRules.Versions(ctx.PhilHealthBrackets).Count)
    End Sub

    ' ---------------------------------------------------------------- Maintenance screen helpers

    <Fact>
    Public Sub VersionState_SelectsCurrent_AndLabelsVersions()
        Dim rows = New List(Of IncomeTaxBracketModel) From {
            TestData.Tax(1, 0D, 1D, 0D, 0D, effectiveFrom:=New Date(2018, 1, 1)),
            TestData.Tax(2, 0D, 1D, 0D, 0D, effectiveFrom:=New Date(2023, 1, 1)),
            TestData.Tax(3, 1.01D, 2D, 0D, 0D, effectiveFrom:=New Date(2023, 1, 1)),
            TestData.Tax(4, 0D, 1D, 0D, 0D, effectiveFrom:=New Date(2027, 1, 1))}
        rows(2).IsActive = False

        Dim st As New EffectiveVersionState(Of IncomeTaxBracketModel)()
        st.Load(rows, New Date(2026, 12, 1))

        Assert.Equal(New Date(2023, 1, 1), st.Selected.Value)
        Assert.Equal(2, st.RowsOfSelected.Count)
        Dim items = st.Items
        Assert.Equal(3, items.Count)
        Assert.StartsWith("2027-01-01   (future", items(0).Label)
        Assert.Equal("2023-01-01   (current, 1 active row, 1 inactive)", items(1).Label)
        Assert.StartsWith("2018-01-01   (previous", items(2).Label)

        ' Pinapanatili ang napili pagkatapos ng Load
        Assert.True(st.Select(New Date(2027, 1, 1)))
        st.Load(rows, New Date(2026, 12, 1))
        Assert.Equal(New Date(2027, 1, 1), st.Selected.Value)
        Assert.False(st.Select(New Date(2020, 1, 1)))

        ' Jan 1 2027 ay may version na -> susunod na libreng araw
        Assert.Equal(New Date(2027, 1, 2), st.SuggestNewVersionDate())
    End Sub

    <Fact>
    Public Sub VersionState_PendingFirstVersion_BecomesRealAfterSave()
        Dim st As New EffectiveVersionState(Of StatutoryBracketModel)()
        st.Load(New List(Of StatutoryBracketModel)(), New Date(2026, 12, 1))
        Assert.False(st.HasAnyVersion)
        Assert.Null(st.Selected)

        Assert.Null(st.StartPending(New Date(2025, 1, 1)))
        Assert.True(st.IsSelectedPending)
        Assert.Equal(1, st.Items.Count)
        Assert.Contains("not saved yet", st.Items(0).Label)

        ' Refresh na wala pang na-save: nananatili ang pending
        st.Load(New List(Of StatutoryBracketModel)(), New Date(2026, 12, 1))
        Assert.True(st.IsSelectedPending)

        ' Na-save ang unang bracket -> totoong version na
        st.Load(New List(Of StatutoryBracketModel) From {
            TestData.Bracket(1, 0D, 1D, "Amount", 1D, 1D, effectiveFrom:=New Date(2025, 1, 1))}, New Date(2026, 12, 1))
        Assert.False(st.IsSelectedPending)
        Assert.Equal(New Date(2025, 1, 1), st.Selected.Value)
        Assert.Contains("current", st.Items(0).Label)
    End Sub

    <Fact>
    Public Sub ValidateNewVersionDate_RejectsDuplicatesAndOddDates()
        Dim existing = New List(Of Date) From {New Date(2025, 1, 1)}
        Assert.Null(EffectiveTableRules.ValidateNewVersionDate(existing, New Date(2026, 1, 1)))
        Assert.Contains("already exists", EffectiveTableRules.ValidateNewVersionDate(existing, New Date(2025, 1, 1)))
        Assert.NotNull(EffectiveTableRules.ValidateNewVersionDate(existing, Date.MinValue))
        Assert.NotNull(EffectiveTableRules.ValidateNewVersionDate(existing, New Date(2205, 1, 1)))
    End Sub

    <Fact>
    Public Sub TryParseEffectiveFrom_ReadsIsoAndExcelSerial()
        Dim d As Date
        Assert.True(EffectiveTableRules.TryParseEffectiveFrom("2025-01-01", d))
        Assert.Equal(New Date(2025, 1, 1), d)
        Assert.True(EffectiveTableRules.TryParseEffectiveFrom("45658", d))          ' Excel serial ng 2025-01-01
        Assert.Equal(New Date(2025, 1, 1), d)
        Assert.False(EffectiveTableRules.TryParseEffectiveFrom("", d))
        Assert.False(EffectiveTableRules.TryParseEffectiveFrom("abc", d))
        Assert.False(EffectiveTableRules.TryParseEffectiveFrom("12", d))
    End Sub

End Class
