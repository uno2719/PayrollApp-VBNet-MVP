' ============================================================
' Payroll.Tests/LoanChangeTests.vb - D17: Change deduction (gawa-gawang data lang)
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Models
Imports Payroll.Loans.Services
Imports Xunit

Public Class LoanChangeTests

    Private Shared ReadOnly Today As Date = New Date(2027, 1, 5)

    Private Shared Function NewLoan(Optional principal As Decimal = 10000D, Optional rate As Decimal = 0D) As EmployeeLoanModel
        Return New EmployeeLoanModel With {
            .PrincipalAmount = principal, .TotalAmortization = 1500D, .InterestRate = rate,
            .AmortizationMethod = LoanAmortizationMethod.BasedOnAmort, .InterestMethod = LoanInterestMethod.StraightLine,
            .Frequency = LoanFrequency.EveryCycle, .AmortBasis = LoanAmortBasis.PerDeduction,
            .Status = LoanStatus.Active, .LoanStartDate = New Date(2026, 12, 15)}
    End Function

    ' 1,500 x 6 + 1,000 mula Dec 15; bayad na ang Dec 15 at Dec 31.
    Private Shared Function Schedule(loan As EmployeeLoanModel, Optional paid As Integer = 2) As List(Of EmployeeLoanScheduleModel)
        Dim svc As New EmployeeLoanService(Nothing)
        Assert.True(svc.Compute(loan).IsComplete)
        Dim rows = svc.GenerateSchedule(loan)
        For Each r In rows
            r.Id = r.InstallmentNo + 100
            If r.InstallmentNo <= paid Then
                r.IsPaid = True
                r.AmountPaid = r.AmountDue
                r.PayrollRefNo = "PR-1"
            End If
        Next
        Return rows
    End Function

    Private Shared Function Change(amount As Decimal, fromDate As Date, Optional mode As LoanChangeMode = LoanChangeMode.UntilPaid,
                                   Optional frequency As String = LoanFrequency.EveryCycle, Optional moveOverdue As Boolean = False) As LoanChangeRequest
        Return New LoanChangeRequest With {.Mode = mode, .EffectiveDate = fromDate, .Amount = amount, .Frequency = frequency,
                                           .MoveOverdue = moveOverdue, .Reason = "Employee request"}
    End Function

    Private Shared Function Build(loan As EmployeeLoanModel, rows As List(Of EmployeeLoanScheduleModel), req As LoanChangeRequest,
                                  ParamArray locked As Integer()) As LoanChangePlan
        Return LoanChangeRules.Build(loan, rows, locked.ToList(), req, Today)
    End Function

    Private Shared Function Amounts(plan As LoanChangePlan) As String
        Return String.Join(" ", plan.NewRows.Select(Function(r) r.ScheduledDate.ToString("MMdd") & "=" &
                                                                r.AmountDue.ToString("0.##", Globalization.CultureInfo.InvariantCulture)))
    End Function

    <Fact>
    Public Sub UntilPaid_BiggerAmount_FinishesEarlier()
        Dim loan = NewLoan()
        Dim p = Build(loan, Schedule(loan), Change(3000D, New Date(2027, 1, 15)))
        Assert.True(p.Success)
        Assert.Equal("0115=3000 0131=3000 0215=1000", Amounts(p))
        Assert.Equal(7000D, p.Total)
        Assert.Equal(5, p.RemoveIds.Count)
        Assert.Equal(3, p.NewRows(0).InstallmentNo)
        Assert.Equal(5, p.Terms)
        Assert.Equal(3000D, p.TotalAmortization)
    End Sub

    <Fact>
    Public Sub UntilPaid_LaterPayday_KeepsEarlierOnes()
        Dim loan = NewLoan()
        Dim p = Build(loan, Schedule(loan), Change(2500D, New Date(2027, 1, 31)))
        Assert.Equal("0131=2500 0215=2500 0228=500", Amounts(p))
        Assert.False(p.RemoveIds.Contains(103))
    End Sub

    <Fact>
    Public Sub UntilPaid_FrequencyChange()
        Dim loan = NewLoan()
        Dim p = Build(loan, Schedule(loan), Change(3500D, New Date(2027, 1, 15), frequency:=LoanFrequency.SecondCycleOnly))
        Assert.Equal("0131=3500 0228=3500", Amounts(p))
        Assert.Equal(LoanFrequency.SecondCycleOnly, p.Frequency)
    End Sub

    <Fact>
    Public Sub OneTime_Bigger_ShortensTheEnd()
        Dim loan = NewLoan()
        Dim p = Build(loan, Schedule(loan), Change(4000D, New Date(2027, 1, 15), LoanChangeMode.OneTime))
        Assert.Equal("0115=4000 0131=1500 0215=1500", Amounts(p))
        Assert.Equal(1500D, p.TotalAmortization)
    End Sub

    <Fact>
    Public Sub OneTime_Skip_AddsToTheEnd()
        Dim loan = NewLoan()
        Dim p = Build(loan, Schedule(loan), Change(0D, New Date(2027, 1, 15), LoanChangeMode.OneTime))
        Assert.Equal("0131=1500 0215=1500 0228=1500 0315=1000 0331=1500", Amounts(p))
    End Sub

    <Fact>
    Public Sub OneTime_MoreThanBalance_PaysItOff()
        Dim loan = NewLoan()
        Dim p = Build(loan, Schedule(loan), Change(99999D, New Date(2027, 1, 15), LoanChangeMode.OneTime))
        Assert.Equal("0115=7000", Amounts(p))
    End Sub

    <Fact>
    Public Sub ProcessedCutoff_IsLocked()
        Dim loan = NewLoan()
        Dim rows = Schedule(loan)
        Assert.False(Build(loan, rows, Change(3000D, New Date(2027, 1, 15)), 103).Success)
        Assert.True(Build(loan, rows, Change(3000D, New Date(2027, 1, 31)), 103).Success)
        Assert.Equal(New Date(2027, 1, 31), LoanChangeRules.PaydayChoices(rows, New List(Of Integer) From {103}, LoanChangeMode.UntilPaid, Today)(0))
    End Sub

    <Fact>
    Public Sub PartlyPaid_IsNotTouched()
        Dim loan = NewLoan()
        Dim rows = Schedule(loan)
        rows(2).AmountPaid = 500D
        Assert.False(Build(loan, rows, Change(3000D, New Date(2027, 1, 15))).Success)
    End Sub

    <Fact>
    Public Sub Overdue_StaysUnlessMoved()
        Dim loan = NewLoan()
        Dim rows = Schedule(loan, paid:=0)   ' Dec 15 at Dec 31 ay overdue
        Dim stay = Build(loan, rows, Change(2000D, New Date(2027, 1, 15)))
        Assert.Equal(2, stay.OverdueLeft)
        Assert.Equal(7000D, stay.Total)

        Dim moved = Build(loan, rows, Change(2000D, New Date(2027, 1, 15), moveOverdue:=True))
        Assert.Equal(0, moved.OverdueLeft)
        Assert.Equal(10000D, moved.Total)
        Assert.Equal("0115=2000 0131=2000 0215=2000 0228=2000 0315=2000", Amounts(moved))
    End Sub

    <Fact>
    Public Sub WithInterest_PrincipalAndInterestTotalsStay()
        Dim loan = NewLoan(rate:=10D)
        Dim rows = Schedule(loan)
        Dim p = Build(loan, rows, Change(3000D, New Date(2027, 1, 15)))
        Dim removed = rows.Where(Function(r) p.RemoveIds.Contains(r.Id)).ToList()
        Assert.Equal(removed.Sum(Function(r) r.InterestDue), p.NewRows.Sum(Function(r) r.InterestDue))
        Assert.Equal(removed.Sum(Function(r) r.PrincipalDue), p.NewRows.Sum(Function(r) r.PrincipalDue))
    End Sub

    <Fact>
    Public Sub NotAllowed_Cases()
        Dim loan = NewLoan()
        Dim rows = Schedule(loan)
        Assert.False(Build(loan, rows, Change(1500D, New Date(2027, 1, 15))).Success)   ' walang magbabago
        Assert.False(Build(loan, rows, Change(0D, New Date(2027, 1, 15))).Success)
        Assert.False(Build(loan, rows, Change(1500D, New Date(2027, 1, 20), LoanChangeMode.OneTime)).Success)   ' walang hulog sa araw na iyon
        loan.Status = LoanStatus.Completed
        Assert.False(Build(loan, rows, Change(3000D, New Date(2027, 1, 15))).Success)

        Dim dim1 = NewLoan(rate:=8D)
        dim1.InterestMethod = LoanInterestMethod.Diminishing
        Assert.False(Build(dim1, rows, Change(3000D, New Date(2027, 1, 15))).Success)
    End Sub

End Class
