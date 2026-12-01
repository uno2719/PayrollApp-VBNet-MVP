' ============================================================
' Payroll.Tests/HelperRulesTests.vb - maliliit na helper ng PayrollComputationRules / StatutoryScheduleRules
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class HelperRulesTests

    <Fact>
    Public Sub Round2_RoundsHalfAwayFromZero()
        Assert.Equal(1.01D, PayrollComputationRules.Round2(1.005D))
        Assert.Equal(2.68D, PayrollComputationRules.Round2(2.675D))
        Assert.Equal(-1.01D, PayrollComputationRules.Round2(-1.005D))
        Assert.Equal(10.0D, PayrollComputationRules.Round2(9.999D))
    End Sub

    <Fact>
    Public Sub FindStatutoryBracket_PicksRangeAndHandlesGapsAndInactive()
        Dim rows = New List(Of StatutoryBracketModel) From {
            TestData.Bracket(1, 0D, 3249.99D, "Amount", 1D, 1D),
            TestData.Bracket(2, 3250D, 3749.99D, "Amount", 2D, 2D),
            TestData.Bracket(3, 3750D, 4249.99D, "Amount", 3D, 3D)}

        Assert.Equal(2, PayrollComputationRules.FindStatutoryBracket(rows, 3500D).Id)
        ' Puwang sa pagitan ng 3249.99 at 3250.00 -> ang mas mababang bracket
        Assert.Equal(1, PayrollComputationRules.FindStatutoryBracket(rows, 3249.995D).Id)
        ' Lampas sa pinakamataas -> ang huling bracket
        Assert.Equal(3, PayrollComputationRules.FindStatutoryBracket(rows, 99999D).Id)
        ' Mas mababa sa lahat -> wala
        Assert.Null(PayrollComputationRules.FindStatutoryBracket(rows, -1D))

        ' Inactive na bracket ay hindi ginagamit
        rows(1).IsActive = False
        Assert.Equal(1, PayrollComputationRules.FindStatutoryBracket(rows, 3500D).Id)
    End Sub

    <Fact>
    Public Sub FindTaxBracket_UsesSemiMonthlyTable()
        Dim t = TestData.SemiMonthlyTax()
        Assert.Equal(1, PayrollComputationRules.FindTaxBracket(t, 10416.99D).Id)
        Assert.Equal(2, PayrollComputationRules.FindTaxBracket(t, 10417D).Id)
        Assert.Equal(3, PayrollComputationRules.FindTaxBracket(t, 20000D).Id)
    End Sub

    <Fact>
    Public Sub TaxFor_IsFixPlusPercentOfExcess()
        Dim b = TestData.Tax(3, 16667D, 33332.99D, 20D, 937.5D)
        ' 937.50 + 20% x (20000 - 16667) = 937.50 + 666.60
        Assert.Equal(1604.1D, PayrollComputationRules.TaxFor(b, 20000D))
        Assert.Equal(0D, PayrollComputationRules.TaxFor(Nothing, 20000D))
    End Sub

    <Fact>
    Public Sub ContributionAmount_PercentageOrFixedAmount()
        Assert.Equal(50D, PayrollComputationRules.ContributionAmount("Percentage", 5D, 1000D))
        Assert.Equal(50D, PayrollComputationRules.ContributionAmount(" percentage ", 5D, 1000D))
        Assert.Equal(450D, PayrollComputationRules.ContributionAmount("Amount", 450D, 99999D))
        Assert.Equal(12.35D, PayrollComputationRules.ContributionAmount("Percentage", 2.5D, 494D))
    End Sub

    <Fact>
    Public Sub PagIbigEmployeeMonthly_VoluntaryModes()
        Assert.Equal(200D, PayrollComputationRules.PagIbigEmployeeMonthly(200D, Nothing, PagIbigVoluntaryMode.ReplaceTable))
        Assert.Equal(200D, PayrollComputationRules.PagIbigEmployeeMonthly(200D, 0D, PagIbigVoluntaryMode.AddOnTop))
        Assert.Equal(500D, PayrollComputationRules.PagIbigEmployeeMonthly(200D, 500D, PagIbigVoluntaryMode.ReplaceTable))
        Assert.Equal(700D, PayrollComputationRules.PagIbigEmployeeMonthly(200D, 500D, PagIbigVoluntaryMode.AddOnTop))
        Assert.Equal(200D, PayrollComputationRules.PagIbigEmployeeMonthly(200D, 150D, PagIbigVoluntaryMode.HigherOfTableOrVoluntary))
        Assert.Equal(500D, PayrollComputationRules.PagIbigEmployeeMonthly(200D, 500D, PagIbigVoluntaryMode.HigherOfTableOrVoluntary))
    End Sub

    <Fact>
    Public Sub AmountForPeriod_LastDeductingPeriodTakesTheRemainder()
        Dim halves = New List(Of Decimal) From {50D, 50D}
        Dim p1 = StatutoryScheduleRules.AmountForPeriod(100.01D, halves, 1)
        Dim p2 = StatutoryScheduleRules.AmountForPeriod(100.01D, halves, 2)
        Assert.Equal(50.01D, p1)
        Assert.Equal(50D, p2)
        Assert.Equal(100.01D, p1 + p2)      ' walang nawawala o sumosobrang sentimo

        Dim secondOnly = New List(Of Decimal) From {0D, 100D}
        Assert.Equal(0D, StatutoryScheduleRules.AmountForPeriod(900D, secondOnly, 1))
        Assert.Equal(900D, StatutoryScheduleRules.AmountForPeriod(900D, secondOnly, 2))
        Assert.Equal(0D, StatutoryScheduleRules.AmountForPeriod(900D, secondOnly, 3))   ' walang ganoong period
    End Sub

    <Fact>
    Public Sub PayMonthKey_UsesPayDateThenCutoffEnd()
        Dim c = TestData.Cutoff(2)
        c.PayDate = New Date(2026, 12, 5)
        Assert.Equal(202612, PayrollComputationRules.PayMonthKey(c))
        c.PayDate = Nothing
        Assert.Equal(202611, PayrollComputationRules.PayMonthKey(c))
    End Sub

    <Fact>
    Public Sub SeparationDateOf_ReturnsEarliestDate()
        Dim e = TestData.Employee()
        Assert.Null(PayrollComputationRules.SeparationDateOf(e))
        e.DateEndOfContract = New Date(2026, 12, 31)
        e.DateResigned = New Date(2026, 11, 20)
        Assert.Equal(New Date(2026, 11, 20), PayrollComputationRules.SeparationDateOf(e).Value)
    End Sub

    <Fact>
    Public Sub QuantityValue_MinutesDivideAtTheEnd()
        Dim e = TestData.Employee(hourlyRate:=100D, dailyRate:=800D)
        ' 30 min x 100/hr x 1.5 / 60 = 75.00
        Assert.Equal(75D, PayrollComputationRules.QuantityValue(PayrollInputUnit.Minutes, 30D, 1.5D, e).Value)
        Assert.Equal(1250D, PayrollComputationRules.QuantityValue(PayrollInputUnit.Hours, 10D, 1.25D, e).Value)
        Assert.Equal(1600D, PayrollComputationRules.QuantityValue(PayrollInputUnit.Days, 2D, 1D, e).Value)
        ' Walang hourly rate -> Nothing (hindi 0)
        Assert.Null(PayrollComputationRules.QuantityValue(PayrollInputUnit.Hours, 1D, 1D, TestData.Employee()))
    End Sub

    <Fact>
    Public Sub TaxTableNameFor_NormalizesCycleName()
        Assert.Equal("tblIncomeTaxSemiMonthly", PayrollComputationRules.TaxTableNameFor("Semi-Monthly"))
        Assert.Equal("tblIncomeTaxMonthly", PayrollComputationRules.TaxTableNameFor("monthly"))
        Assert.Null(PayrollComputationRules.TaxTableNameFor("Biweekly"))
    End Sub

    <Fact>
    Public Sub MweExemptions_FollowRR11_2018()
        Assert.True(PayrollComputationRules.IsMweExemptCategory("BASIC"))
        Assert.True(PayrollComputationRules.IsMweExemptCategory("overtime"))
        Assert.True(PayrollComputationRules.IsMweExemptCategory("HOLIDAY"))
        Assert.False(PayrollComputationRules.IsMweExemptCategory("COMPENSATION"))
        Assert.True(PayrollComputationRules.IsMweExemptComponent("NDIF"))
        Assert.False(PayrollComputationRules.IsMweExemptComponent("BASIC"))
    End Sub

End Class
