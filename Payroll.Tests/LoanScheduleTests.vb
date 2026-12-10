' ============================================================
' Payroll.Tests/LoanScheduleTests.vb - D16: hulog ng loan (Straight Line + Based on Amort)
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Services
Imports Xunit

Public Class LoanScheduleTests

    ' Compute/GenerateSchedule ay hindi gumagamit ng database, kaya Nothing ang repository.
    Private Shared Function Build(loan As EmployeeLoanModel) As List(Of EmployeeLoanScheduleModel)
        Dim svc As New EmployeeLoanService(Nothing)
        Assert.True(svc.Compute(loan).IsComplete)
        Return svc.GenerateSchedule(loan)
    End Function

    Private Shared Function AmortLoan(principal As Decimal, amort As Decimal, Optional rate As Decimal = 0D) As EmployeeLoanModel
        Return New EmployeeLoanModel With {
            .PrincipalAmount = principal, .TotalAmortization = amort, .InterestRate = rate,
            .AmortizationMethod = LoanAmortizationMethod.BasedOnAmort, .InterestMethod = LoanInterestMethod.StraightLine,
            .Frequency = LoanFrequency.EveryCycle, .AmortBasis = LoanAmortBasis.PerDeduction,
            .LoanStartDate = New Date(2026, 12, 15)}
    End Function

    Private Shared Function Amounts(rows As List(Of EmployeeLoanScheduleModel)) As String
        Return String.Join(" ", rows.Select(Function(r) r.AmountDue.ToString("0.##", Globalization.CultureInfo.InvariantCulture)))
    End Function

    <Fact>
    Public Sub BasedOnAmort_UsesTheAmortization_AndLastIsSmaller()
        Dim loan = AmortLoan(10000D, 1500D)
        Dim rows = Build(loan)
        Assert.Equal("1500 1500 1500 1500 1500 1500 1000", Amounts(rows))
        Assert.Equal(7, loan.Terms)
        Assert.Equal(1500D, loan.PrincipalAmortization)
        Assert.Equal(0D, loan.InterestAmortization)
        Assert.Equal(New Date(2026, 12, 15), rows(0).ScheduledDate)
        Assert.Equal(New Date(2026, 12, 31), rows(1).ScheduledDate)
        Assert.Equal(New Date(2027, 1, 15), rows(2).ScheduledDate)
    End Sub

    <Fact>
    Public Sub BasedOnAmort_ExactDivision_AllEqual()
        Dim rows = Build(AmortLoan(6000D, 1500D))
        Assert.Equal("1500 1500 1500 1500", Amounts(rows))
    End Sub

    <Fact>
    Public Sub BasedOnAmort_AmortBiggerThanLoan_OneInstallment()
        Dim loan = AmortLoan(800D, 1500D)
        Assert.Equal("800", Amounts(Build(loan)))
        Assert.Equal(800D, loan.PrincipalAmortization)
    End Sub

    <Fact>
    Public Sub BasedOnAmort_WithInterest_PartsAddUp()
        ' 10,000 + 10% = 11,000; 1,500 x 7 + 500
        Dim rows = Build(AmortLoan(10000D, 1500D, 10D))
        Assert.Equal("1500 1500 1500 1500 1500 1500 1500 500", Amounts(rows))
        Assert.Equal(10000D, rows.Sum(Function(r) r.PrincipalDue))
        Assert.Equal(1000D, rows.Sum(Function(r) r.InterestDue))
        For Each r In rows
            Assert.True(r.PrincipalDue >= 0D AndAlso r.InterestDue >= 0D AndAlso r.AmountDue = r.PrincipalDue + r.InterestDue)
        Next
    End Sub

    <Fact>
    Public Sub BasedOnAmort_PerMonth_IsSplitInTwo()
        Dim loan = AmortLoan(10000D, 3000D)
        loan.AmortBasis = LoanAmortBasis.PerMonth
        Assert.Equal("1500 1500 1500 1500 1500 1500 500 500", Amounts(Build(loan)))
    End Sub

    <Fact>
    Public Sub BasedOnAmort_SecondCycleOnly_EndOfMonth()
        Dim loan = AmortLoan(3000D, 1500D)
        loan.Frequency = LoanFrequency.SecondCycleOnly
        Dim rows = Build(loan)
        Assert.Equal(New Date(2026, 12, 31), rows(0).ScheduledDate)
        Assert.Equal(New Date(2027, 1, 31), rows(1).ScheduledDate)
    End Sub

    <Fact>
    Public Sub BasedOnTerm_IsUnchanged()
        ' Walang dapat magbago sa Based on Term: pantay ang hulog, rounding sa huli.
        Dim loan = AmortLoan(16885.8D, 0D)
        loan.AmortizationMethod = LoanAmortizationMethod.BasedOnTerm
        loan.Terms = 24
        Dim rows = Build(loan)
        Assert.Equal(24, rows.Count)
        Assert.Equal(703.58D, rows(0).AmountDue)
        Assert.Equal(703.46D, rows(23).AmountDue)
        Assert.Equal(16885.8D, rows.Sum(Function(r) r.AmountDue))
    End Sub

    <Fact>
    Public Sub Diminishing_IsUnchanged()
        ' SSS statement: 40,000, 8% per year, 1,809.09 kada buwan = 24 hulog, 43,418.16 ang kabuuan.
        Dim loan = AmortLoan(40000D, 1809.09D, 8D)
        loan.InterestMethod = LoanInterestMethod.Diminishing
        loan.RatePeriod = LoanRatePeriod.PerYear
        loan.Frequency = LoanFrequency.Monthly
        Dim rows = Build(loan)
        Assert.Equal(24, rows.Count)
        Assert.Equal(43418.16D, rows.Sum(Function(r) r.AmountDue))
    End Sub

End Class
