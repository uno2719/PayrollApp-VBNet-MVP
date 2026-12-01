' ============================================================
' Payroll.Tests/VarianceRulesTests.vb - #3 Variance check bago mag-Post
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class VarianceRulesTests

    Private Shared Function Row(recordId As Integer, net As Decimal) As PayrollPayoutRow
        Return New PayrollPayoutRow With {.RecordId = recordId, .EmployeeNo = "E" & recordId, .EmployeeName = "Emp " & recordId, .NetPay = net}
    End Function

    Private Shared Function Cut(id As Integer, cycle As String, start As Date, [end] As Date, period As Integer,
                                status As CutoffStatus) As CutoffModel
        Return New CutoffModel With {.CutoffID = id, .CycleType = cycle, .CutoffStart = start, .CutoffEnd = [end],
                                     .PayDate = [end], .PeriodInMonth = period, .Status = status, .CutoffLabel = "C" & id}
    End Function

    <Fact>
    Public Sub IsBigChange_NeedsBothPercentAndMinimumAmount()
        Assert.True(PayrollVarianceRules.IsBigChange(10000D, 13500D))     ' +35%, 3,500
        Assert.True(PayrollVarianceRules.IsBigChange(10000D, 6000D))      ' -40%
        Assert.False(PayrollVarianceRules.IsBigChange(10000D, 12000D))    ' +20% lang
        Assert.False(PayrollVarianceRules.IsBigChange(1000D, 1400D))      ' +40% pero 400 lang (< 500)
        Assert.True(PayrollVarianceRules.IsBigChange(0D, 600D))           ' mula 0
        Assert.False(PayrollVarianceRules.IsBigChange(0D, 300D))
    End Sub

    <Fact>
    Public Sub PercentChange_NothingWhenPreviousIsZero()
        Assert.Null(PayrollVarianceRules.PercentChange(0D, 100D))
        Assert.Equal(-25D, PayrollVarianceRules.PercentChange(200D, 150D).Value)
        Assert.Equal(33.33D, PayrollVarianceRules.PercentChange(300D, 400D).Value)
    End Sub

    <Fact>
    Public Sub Compare_FlagsBigChangesNewAndMissing()
        Dim previous = {Row(1, 10000D), Row(2, 10000D), Row(3, 8000D)}
        Dim current = {Row(1, 10200D),    ' ok
                       Row(2, 15000D),    ' +50% -> Big change
                       Row(4, 9000D),     ' bago
                       Row(5, 0D)}        ' bago pero 0 -> hindi flag
        ' Row 3 nawala -> Not in this payroll

        Dim r = PayrollVarianceRules.Compare("Nov 2", "Oct 2", current, previous)

        Assert.Equal(3, r.Items.Count)
        Assert.True(r.HasFindings)
        Dim big = r.Items.Single(Function(i) i.EmployeeNo = "E2")
        Assert.Equal(VarianceReason.BigChange, big.Reason)
        Assert.Equal(5000D, big.Change)
        Assert.Equal(50D, big.ChangePercent.Value)
        Assert.Equal(VarianceReason.NewInPayroll, r.Items.Single(Function(i) i.EmployeeNo = "E4").Reason)
        Dim missing = r.Items.Single(Function(i) i.EmployeeNo = "E3")
        Assert.Equal(VarianceReason.NotInPayroll, missing.Reason)
        Assert.Equal(-8000D, missing.Change)
        ' Pinakamalaking pagbabago muna
        Assert.Equal("E4", r.Items(0).EmployeeNo)
    End Sub

    <Fact>
    Public Sub Compare_TotalFlagged_WhenTotalMovesMoreThanLimit()
        Dim previous = {Row(1, 10000D), Row(2, 10000D)}
        Dim current = {Row(1, 11200D), Row(2, 11200D)}     ' bawat isa +12% (hindi flag), total +12% (hindi flag)
        Dim r = PayrollVarianceRules.Compare("B", "A", current, previous)
        Assert.Equal(0, r.Items.Count)
        Assert.False(r.TotalIsFlagged)
        Assert.False(r.HasFindings)

        ' +18% bawat isa: 1,800 (>= 500) pero 18% < 30% -> hindi flag ang employee; pero ang TOTAL ay +18% (> 15%) -> flag
        Dim current2 = {Row(1, 11800D), Row(2, 11800D)}
        Dim r2 = PayrollVarianceRules.Compare("B", "A", current2, previous)
        Assert.Equal(0, r2.Items.Count)
        Assert.True(r2.TotalIsFlagged)
        Assert.True(r2.HasFindings)
    End Sub

    <Fact>
    Public Sub Compare_NoBaseline_NoFindings()
        Dim r = PayrollVarianceRules.Compare("First", Nothing, {Row(1, 10000D)}, Nothing)
        Assert.False(r.HasFindings)
        Assert.Equal(10000D, r.CurrentTotalNet)
    End Sub

    <Fact>
    Public Sub FindBaseline_PrefersSamePeriodOfSameCycle_PostedOnly()
        Dim all = New List(Of CutoffModel) From {
            Cut(1, "SemiMonthly", #10/1/2026#, #10/15/2026#, 1, CutoffStatus.Posted),
            Cut(2, "SemiMonthly", #10/16/2026#, #10/31/2026#, 2, CutoffStatus.Posted),
            Cut(3, "Daily", #11/1/2026#, #11/15/2026#, 1, CutoffStatus.Posted),          ' ibang pay cycle
            Cut(4, "SemiMonthly", #11/1/2026#, #11/15/2026#, 1, CutoffStatus.Closed),     ' hindi Posted
            Cut(5, "SemiMonthly", #11/16/2026#, #11/30/2026#, 2, CutoffStatus.Processed)} ' ang ipo-post

        ' 2nd half ng Nov -> ang 2nd half ng Oct (hindi ang 1st half)
        Assert.Equal(2, PayrollVarianceRules.FindBaseline(all(4), all).CutoffID)

        ' Kung walang kaparehong period, ang pinakahuling Posted ng parehong cycle
        Dim onlyFirst = all.Where(Function(c) c.CutoffID <> 2).ToList()
        Assert.Equal(1, PayrollVarianceRules.FindBaseline(all(4), onlyFirst).CutoffID)

        ' Walang naunang Posted -> Nothing
        Assert.Null(PayrollVarianceRules.FindBaseline(all(0), all))
    End Sub

End Class
