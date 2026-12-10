' ============================================================
' Payroll.Tests/LoanDueRulesTests.vb - D16.1: hulog ng loan kapag inilipat ang Pay Date (weekend/holiday -> Friday)
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class LoanDueRulesTests

    Private Shared Function SemiMonthly() As PayCycleModel
        Dim pc As New PayCycleModel With {.PayCycleType = "SemiMonthly"}
        pc.Periods.Add(New PayCyclePeriodModel With {.PeriodNo = 1, .FromDay = 1, .ToDay = 15, .PayDay = 15})
        pc.Periods.Add(New PayCyclePeriodModel With {.PeriodNo = 2, .FromDay = 16, .ToDay = 31, .PayDay = 31})
        Return pc
    End Function

    Private Shared Function Daily() As PayCycleModel
        Dim pc As New PayCycleModel With {.PayCycleType = "Daily"}
        pc.Periods.Add(New PayCyclePeriodModel With {.PeriodNo = 1, .FromDay = 21, .FromMonthOffset = -1, .ToDay = 5, .PayDay = 15})
        pc.Periods.Add(New PayCyclePeriodModel With {.PeriodNo = 2, .FromDay = 6, .ToDay = 20, .PayDay = 31})
        Return pc
    End Function

    Private Shared Function Cut(id As Integer, fromDate As Date, toDate As Date, payDate As Date, Optional cycle As String = "SemiMonthly") As CutoffModel
        Return New CutoffModel With {.CutoffID = id, .CycleType = cycle, .CutoffStart = fromDate, .CutoffEnd = toDate, .PayDate = payDate}
    End Function

    Private Shared Function JanFeb() As List(Of CutoffModel)
        ' Jan 31, 2027 = Linggo -> binayaran ng Jan 29 (Friday)
        Return New List(Of CutoffModel) From {
            Cut(1, New Date(2027, 1, 1), New Date(2027, 1, 15), New Date(2027, 1, 15)),
            Cut(2, New Date(2027, 1, 16), New Date(2027, 1, 31), New Date(2027, 1, 29)),
            Cut(3, New Date(2027, 2, 1), New Date(2027, 2, 15), New Date(2027, 2, 15))}
    End Function

    <Fact>
    Public Sub MovedPayDate_StillCoversTheRegularPayday()
        Dim all = JanFeb()
        Dim w = LoanDueRules.Window(all(1), all, SemiMonthly())
        Assert.Equal(New Date(2027, 1, 15), w.LowerBound)
        Assert.Equal(New Date(2027, 1, 31), w.UpperBound)
    End Sub

    <Fact>
    Public Sub EveryInstallment_IsCoveredExactlyOnce()
        Dim all = JanFeb()
        For Each due In New Date() {New Date(2027, 1, 31), New Date(2027, 2, 15)}
            Dim dueDate = due
            Dim hits = all.Where(Function(c)
                                     Dim w = LoanDueRules.Window(c, all, SemiMonthly())
                                     Return dueDate > w.LowerBound AndAlso dueDate <= w.UpperBound
                                 End Function).Count()
            Assert.Equal(1, hits)
        Next
    End Sub

    <Fact>
    Public Sub PayDateNotMoved_IsSameAsBefore()
        Dim all = JanFeb()
        all(1).PayDate = New Date(2027, 1, 31)
        Dim w = LoanDueRules.Window(all(2), all, SemiMonthly())
        Assert.Equal(New Date(2027, 1, 31), w.LowerBound)
        Assert.Equal(New Date(2027, 2, 15), w.UpperBound)
    End Sub

    <Fact>
    Public Sub PayDateMovedToNextMonth_OrVeryEarly_StillRegular()
        Dim dec = Cut(9, New Date(2026, 12, 16), New Date(2026, 12, 31), New Date(2027, 1, 1))
        Assert.Equal(New Date(2026, 12, 31), LoanDueRules.RegularPayDate(dec, SemiMonthly()))
        dec.PayDate = New Date(2026, 12, 23)
        Assert.Equal(New Date(2026, 12, 31), LoanDueRules.RegularPayDate(dec, SemiMonthly()))
    End Sub

    <Fact>
    Public Sub DailyCutoff_AcrossMonths()
        Dim c = Cut(5, New Date(2026, 12, 21), New Date(2027, 1, 5), New Date(2027, 1, 14), "Daily")
        Assert.Equal(New Date(2027, 1, 15), LoanDueRules.RegularPayDate(c, Daily()))
    End Sub

    <Fact>
    Public Sub ManualCutoff_NotInPattern_UsesPayDate()
        Dim c = Cut(5, New Date(2027, 1, 3), New Date(2027, 1, 12), New Date(2027, 1, 14))
        Assert.Equal(New Date(2027, 1, 14), LoanDueRules.RegularPayDate(c, SemiMonthly()))
        Assert.Equal(New Date(2027, 1, 14), LoanDueRules.RegularPayDate(c, Nothing))
    End Sub

End Class
