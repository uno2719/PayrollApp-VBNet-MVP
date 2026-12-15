' ============================================================
' Payroll.Tests/ComputeEmployeeTests.vb - buong computation ng isang employee (ComputeEmployee)
' ============================================================
' Bawat test ay may kuwenta sa comment para makita kung saan galing ang expected na numero.
' Kung babaguhin ang patakaran ng engine (hal. #6 effective-dated tables), dito unang makikita kung may nasira.
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class ComputeEmployeeTests

    ''' <summary>Laging totoo: Net = Gross - Total deduction, at Total = manual + EE contributions + tax + loans.</summary>
    Private Shared Sub AssertTotalsConsistent(r As PayrollEmployeeResult)
        Dim h = r.Header
        Dim ee = h.SSSEE + h.SSSMPFEE + h.PhilHealthEE + h.PagIbigEE
        Assert.Equal(h.OtherDeduction + ee + h.WithholdingTax + h.LoanDeduction, h.TotalDeduction)
        Assert.Equal(h.GrossPay - h.TotalDeduction, h.NetPay)
        Assert.Equal(r.Lines.Where(Function(l) l.LineType = ResultLineType.Earning).Sum(Function(l) l.Amount), h.GrossPay)
        ' Ang employer share ay hindi bahagi ng net pay
        Dim deductionLines = r.Lines.Where(Function(l) l.LineType = ResultLineType.Deduction).Sum(Function(l) l.Amount)
        Assert.Equal(h.TotalDeduction, deductionLines)
    End Sub

    <Fact>
    Public Sub MonthlyEmployee_FirstHalf()
        ' Basic 30,000 / 2 = 15,000
        ' SSS: 0% sa 1st half (lookup base = 15,000 lang ang naitatala)
        ' PhilHealth (Fixed Basic 30,000 x 2.5% = 750/buwan) x 50% = 375
        ' Pag-IBIG: 30,000 > 1,500 -> 200/buwan x 100% = 200
        ' Taxable = 15,000 - 575 = 14,425 -> 15% x (14,425 - 10,417) = 601.20
        ' Net = 15,000 - (575 + 601.20) = 13,823.80
        Dim ctx = TestData.Context(periodNo:=1)
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=30000D))
        Dim h = r.Header

        Assert.Equal(15000D, h.BasicPay)
        Assert.Equal(15000D, h.GrossPay)
        Assert.Equal(0D, h.SSSEE)
        Assert.Equal(15000D, h.SSSLookupBase)
        Assert.Equal(30000D, h.PhilHealthLookupBase)
        Assert.Equal(375D, h.PhilHealthEE)
        Assert.Equal(375D, h.PhilHealthER)
        Assert.Equal(200D, h.PagIbigEE)
        Assert.Equal(14425D, h.TaxableIncome)
        Assert.Equal(601.2D, h.WithholdingTax)
        Assert.Equal(13823.8D, h.NetPay)
        Assert.False(h.HasWarnings, h.WarningText)
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub MonthlyEmployee_SecondHalf_SssUsesWholeMonthBase()
        ' SSS lookup = 15,000 (1st half) + 15,000 (ngayon) = 30,000 -> bracket 3: EE 1,000 + MPF 500, ER 2,000 + MPF 1,000, ECC 30
        ' PhilHealth 2nd half = 750 - 375 = 375;  Pag-IBIG 0% sa 2nd half
        ' Taxable = 15,000 - (1,000 + 500 + 375) = 13,125 -> 15% x (13,125 - 10,417) = 406.20
        ' Net = 15,000 - (1,875 + 406.20) = 12,718.80
        Dim ctx = TestData.Context(periodNo:=2)
        Dim emp = TestData.Employee(basicSalary:=30000D)
        emp.Prior = New PayrollPriorBases With {.RecordId = 100, .SSSBase = 15000D, .PhilHealthBase = 15000D, .PagIbigBase = 15000D}

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Dim h = r.Header

        Assert.Equal(30000D, h.SSSLookupBase)
        Assert.Equal(1000D, h.SSSEE)
        Assert.Equal(500D, h.SSSMPFEE)
        Assert.Equal(2000D, h.SSSER)
        Assert.Equal(1000D, h.SSSMPFER)
        Assert.Equal(30D, h.ECC)
        Assert.Equal(375D, h.PhilHealthEE)
        Assert.Equal(0D, h.PagIbigEE)
        Assert.Equal(13125D, h.TaxableIncome)
        Assert.Equal(406.2D, h.WithholdingTax)
        Assert.Equal(12718.8D, h.NetPay)
        Assert.False(h.HasWarnings, h.WarningText)
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub SecondHalf_WithoutPriorBase_Warns()
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(periodNo:=2), TestData.Employee())
        Assert.True(r.Warnings.Any(Function(w) w.Contains("No SSS base from earlier cutoff")))
        Assert.Equal(15000D, r.Header.SSSLookupBase)
    End Sub

    <Fact>
    Public Sub DailyRateEmployee_BasicIsDaysWorkedTimesRate()
        ' Basic = 11 araw x 600 = 6,600 (galing sa BASIC input)
        ' Fixed Basic para sa PhilHealth/Pag-IBIG = 600 x 30 = 18,000 -> PhilHealth 450 x 50% = 225; Pag-IBIG 200
        ' Taxable = 6,600 - 425 = 6,175 -> 0 tax;  Net = 6,600 - 425 = 6,175
        Dim ctx = TestData.Context(periodNo:=1, basis:=PayRateBasis.DailyRate)
        Dim emp = TestData.Employee(basicSalary:=Nothing, dailyRate:=600D)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "BASIC", 11D))

        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Dim h = r.Header

        Assert.Equal(11D, h.DaysWorked.Value)
        Assert.Equal(6600D, h.BasicPay)
        Assert.Equal(18000D, h.PhilHealthLookupBase)
        Assert.Equal(225D, h.PhilHealthEE)
        Assert.Equal(200D, h.PagIbigEE)
        Assert.Equal(0D, h.WithholdingTax)
        Assert.Equal(6175D, h.NetPay)
        Assert.Equal("Days", TestData.LineOf(r, "BASIC").Unit)
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub DailyRateEmployee_NoDaysWorked_Warns()
        Dim ctx = TestData.Context(periodNo:=1, basis:=PayRateBasis.DailyRate)
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee(basicSalary:=Nothing, dailyRate:=600D))
        Assert.Equal(0D, r.Header.BasicPay)
        Assert.True(r.Warnings.Any(Function(w) w.Contains("No Days Worked")))
        Assert.Null(TestData.LineOf(r, "BASIC"))
    End Sub

    <Fact>
    Public Sub Overtime_Allowance_Absent_AffectTheRightBases()
        ' OT: 10 oras x 150 x 1.25 = 1,875 (Tax + SSS)
        ' Allowance: 2,000 (hindi taxable)
        ' Absent: 1 araw x 1,000 = 1,000 na kaltas (binabawas sa Tax, SSS at PhilHealth base)
        ' Gross = 15,000 + 1,875 + 2,000 = 18,875
        ' Tax gross = 15,000 + 1,875 - 1,000 = 15,875;  Taxable = 15,875 - 575 = 15,300
        ' Tax = 15% x (15,300 - 10,417) = 732.45
        ' Net = 18,875 - (1,000 + 575 + 732.45) = 16,567.55
        Dim emp = TestData.Employee(basicSalary:=30000D, dailyRate:=1000D, hourlyRate:=150D)
        emp.Txns.Add(TestData.Txn("OVERTIME", "OT", 10D))
        emp.Txns.Add(TestData.Txn("COMPENSATION", "ALLOW", 1D, 2000D))
        emp.Txns.Add(TestData.Txn("DEDUCTION", "ABSENT", 1D))

        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Dim h = r.Header

        Assert.Equal(1875D, TestData.LineOf(r, "OT").Amount)
        Assert.Equal(187.5D, TestData.LineOf(r, "OT").RateUsed)
        Assert.Equal(18875D, h.GrossPay)
        Assert.Equal(1000D, h.OtherDeduction)
        Assert.Equal(15875D, h.TaxGross)
        Assert.Equal(15875D, h.SSSBase)
        Assert.Equal(14000D, h.PhilHealthBase)
        Assert.Equal(15300D, h.TaxableIncome)
        Assert.Equal(732.45D, h.WithholdingTax)
        Assert.Equal(16567.55D, h.NetPay)
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub MinimumWageEarner_OnlyNonExemptPayIsTaxed()
        ' MWE: exempt ang Basic, OT at NDIF. Ang taxable lang ay ang PERF na 12,000.
        ' Tax = 15% x (12,000 - 10,417) = 237.45  (hindi ibinabawas ang EE contributions sa MWE)
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D, minimumWage:=True)
        emp.Txns.Add(TestData.Txn("OVERTIME", "OT", 10D))            ' 10 x 80 x 1.25 = 1,000
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NDIF", 5D))       ' 5 x 80 x 0.10 = 40 (D22)
        emp.Txns.Add(TestData.Txn("COMPENSATION", "PERF", 1D, 12000D))

        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Dim h = r.Header

        Assert.True(h.IsMinimumWage)
        Assert.Equal(12000D, h.TaxableIncome)
        Assert.Equal(237.45D, h.WithholdingTax)
        Assert.StartsWith("MWE:", TestData.LineOf(r, "TAX").Remark)
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub MinimumWageEarner_WithOnlyExemptPay_HasNoTax()
        Dim emp = TestData.Employee(basicSalary:=15000D, hourlyRate:=80D, minimumWage:=True)
        emp.Txns.Add(TestData.Txn("OVERTIME", "OT", 10D))
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.Equal(0D, r.Header.TaxableIncome)
        Assert.Equal(0D, r.Header.WithholdingTax)
        Assert.Null(TestData.LineOf(r, "TAX"))
    End Sub

    <Fact>
    Public Sub FixTransaction_IsAdded_WhenNoInputEntry()
        Dim emp = TestData.Employee()
        emp.FixTxns.Add(FixAllowance(1500D))

        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Dim ln = TestData.LineOf(r, "ALLOW")

        Assert.NotNull(ln)
        Assert.Equal(1500D, ln.Amount)
        Assert.Equal(7, ln.RefId.Value)
        Assert.Equal(Global.Payroll.GlobalShared.Constants.FixTxnType.ResultRemark, ln.Remark)
        Assert.Equal(16500D, r.Header.GrossPay)
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub InputEntry_OverridesFixTransaction_ZeroMeansSkip()
        Dim emp = TestData.Employee()
        emp.FixTxns.Add(FixAllowance(1500D))
        emp.Txns.Add(TestData.Txn("COMPENSATION", "ALLOW", 1D, 0D))   ' 0 sa Input Entry = huwag ibigay ngayong cutoff

        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.Null(TestData.LineOf(r, "ALLOW"))
        Assert.Equal(15000D, r.Header.GrossPay)
    End Sub

    <Fact>
    Public Sub FixTransaction_OutsideItsPeriod_IsIgnored()
        Dim emp = TestData.Employee()
        Dim fx = FixAllowance(1500D)
        fx.EndYear = 2026 : fx.EndMonth = 10              ' natapos noong Oktubre; Nobyembre ang cutoff
        emp.FixTxns.Add(fx)
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.Null(TestData.LineOf(r, "ALLOW"))
    End Sub

    <Fact>
    Public Sub Loans_DueIsDeducted_OverdueIsSkippedWithWarning()
        Dim emp = TestData.Employee()
        emp.Loans.Add(New PayrollLoanDue With {.RecordId = 100, .ScheduleId = 501, .EmployeeLoanId = 50, .LoanCode = "SSSLOAN",
                                               .InstallmentNo = 3, .ScheduledDate = New Date(2026, 11, 15), .BalanceDue = 500D})
        emp.Loans.Add(New PayrollLoanDue With {.RecordId = 100, .ScheduleId = 401, .EmployeeLoanId = 40, .LoanCode = "CASHLN",
                                               .InstallmentNo = 1, .ScheduledDate = New Date(2026, 9, 15), .BalanceDue = 800D,
                                               .IsOverdue = True})

        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.Equal(500D, r.Header.LoanDeduction)
        Assert.Equal(501, TestData.LineOf(r, "SSSLOAN").RefId.Value)
        Assert.Null(TestData.LineOf(r, "CASHLN"))
        Assert.True(r.Warnings.Any(Function(w) w.Contains("overdue loan installment")))
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub NoTaxTable_WarnsAndDoesNotComputeTax()
        Dim ctx = TestData.Context()
        ctx.TaxBrackets = New List(Of IncomeTaxBracketModel)()
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, TestData.Employee())
        Assert.Equal(0D, r.Header.WithholdingTax)
        Assert.True(r.Warnings.Any(Function(w) w.Contains("No income tax table rows")))
        Assert.True(r.Header.HasWarnings)
    End Sub

    <Fact>
    Public Sub NegativeNet_IsWarned()
        Dim emp = TestData.Employee()
        emp.Txns.Add(TestData.Txn("DEDUCTION", "CASHADV", 1D, 20000D))
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.True(r.Header.NetPay < 0D)
        Assert.True(r.Warnings.Any(Function(w) w.Contains("Net pay is negative")))
        AssertTotalsConsistent(r)
    End Sub

    <Fact>
    Public Sub UnknownCode_IsSkippedWithWarning()
        Dim emp = TestData.Employee()
        emp.Txns.Add(TestData.Txn("COMPENSATION", "NOPE", 1D, 999D))
        Dim r = PayrollComputationRules.ComputeEmployee(TestData.Context(), emp)
        Assert.Null(TestData.LineOf(r, "NOPE"))
        Assert.True(r.Warnings.Any(Function(w) w.Contains("not in the catalog")))
    End Sub

    <Fact>
    Public Sub MidCutoffJoiner_IsWarned_NoProration()
        ' Delivery 10: ito na ang kaso kapag NAKA-OFF ang proration sa Pay Cycle
        Dim emp = TestData.Employee()
        emp.DateJoined = New Date(2026, 11, 10)
        Dim ctx = TestData.Context()
        ctx.PayCycle.ProrateMidCutoff = False
        Dim r = PayrollComputationRules.ComputeEmployee(ctx, emp)
        Assert.Equal(15000D, r.Header.BasicPay)
        Assert.True(r.Warnings.Any(Function(w) w.Contains("mid-cutoff")))
    End Sub

    <Fact>
    Public Sub ComputeAll_OrdersByEmployeeName()
        Dim ctx = TestData.Context()
        Dim b = TestData.Employee() : b.RecordId = 2 : b.EmployeeName = "Santos, Maria"
        Dim a = TestData.Employee() : a.RecordId = 1 : a.EmployeeName = "Abad, Pedro"
        ctx.Employees.Add(b)
        ctx.Employees.Add(a)
        Dim results = PayrollComputationRules.ComputeAll(ctx)
        Assert.Equal(2, results.Count)
        Assert.Equal("Abad, Pedro", results(0).Header.EmployeeName)
    End Sub

    Private Shared Function FixAllowance(amount As Decimal) As EmployeeFixTxnModel
        Return New EmployeeFixTxnModel With {
            .FixTxnId = 7, .RecordId = 100, .TxnCategory = "COMPENSATION", .TxnCode = "ALLOW", .Amount = amount,
            .StartYear = 2026, .StartMonth = 1, .IsActive = True, .InputUnit = PayrollInputUnit.Amount}
    End Function

End Class
