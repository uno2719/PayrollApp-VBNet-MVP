' ============================================================
' Payroll.Tests/PayrollReportsTests.vb - D12: Payroll Register at Remittance Summary (pure logic)
' ============================================================
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Services
Imports Xunit

Public Class PayrollReportsTests

    ' ---------- sample data ----------

    Private Shared Function Cutoff(id As Integer, label As String, cycle As String, start As Date, [end] As Date,
                                   payDate As Date?, status As CutoffStatus) As CutoffModel
        Return New CutoffModel With {.CutoffID = id, .CutoffLabel = label, .CycleType = cycle, .CutoffStart = start,
                                     .CutoffEnd = [end], .PayDate = payDate, .Status = status}
    End Function

    Private Shared Function Line(resultId As Integer, seq As Integer, lineType As String, category As String, code As String,
                                 desc As String, amount As Decimal, Optional qty As Decimal = 1D, Optional unit As String = "") As PayrollResultLineModel
        Return New PayrollResultLineModel With {.ResultId = resultId, .SeqNo = seq, .LineType = lineType, .Category = category,
                                                .Code = code, .Description = desc, .Amount = amount, .Qty = qty, .Unit = unit}
    End Function

    ''' <summary>2 empleyado sa 1 cutoff. Ana: basic + OT + loan + late. Ben: basic + allowance.</summary>
    Private Shared Function SampleRegister() As RegisterSource
        Dim src As New RegisterSource()
        src.Cutoffs.Add(Cutoff(10, "S1 Dec 2026", "SemiMonthly", #12/1/2026#, #12/15/2026#, #12/15/2026#, CutoffStatus.Processed))

        src.Headers.Add(New PayrollResultModel With {
            .ResultId = 1, .CutoffID = 10, .RecordId = 100, .EmployeeNo = "0001", .EmployeeName = "Cruz, Ana", .PayCycle = "SemiMonthly",
            .BasicPay = 10000D, .GrossPay = 10500D, .PhilHealthEE = 250D, .PagIbigEE = 200D, .WithholdingTax = 0D,
            .LoanDeduction = 1000D, .OtherDeduction = 100D, .TotalDeduction = 1550D, .NetPay = 8950D,
            .PhilHealthER = 250D, .PagIbigER = 200D})
        src.Lines.Add(Line(1, 1, ResultLineType.Earning, ResultCategory.Basic, "BASIC", "Basic Pay", 10000D))
        src.Lines.Add(Line(1, 2, ResultLineType.Earning, ResultCategory.Overtime, "OTREG", "Regular OT", 500D, 4D, "Hours"))
        src.Lines.Add(Line(1, 3, ResultLineType.Deduction, ResultCategory.Deduction, "LATE", "Late", 100D, 60D, "Minutes"))
        src.Lines.Add(Line(1, 4, ResultLineType.Deduction, ResultCategory.PhilHealth, "PHILHEALTH", "PhilHealth", 250D))
        src.Lines.Add(Line(1, 5, ResultLineType.Deduction, ResultCategory.PagIbig, "PAGIBIG", "Pag-IBIG", 200D))
        src.Lines.Add(Line(1, 6, ResultLineType.Deduction, ResultCategory.Loan, "SSSSL", "SSS Salary Loan", 1000D, 1D, "Installment"))
        src.Lines.Add(Line(1, 7, ResultLineType.Employer, ResultCategory.PhilHealth, "PHILHEALTH-ER", "PhilHealth ER", 250D))

        src.Headers.Add(New PayrollResultModel With {
            .ResultId = 2, .CutoffID = 10, .RecordId = 200, .EmployeeNo = "0002", .EmployeeName = "Bautista, Ben", .PayCycle = "SemiMonthly",
            .BasicPay = 8000D, .GrossPay = 8500D, .TotalDeduction = 0D, .NetPay = 8500D})
        src.Lines.Add(Line(2, 1, ResultLineType.Earning, ResultCategory.Basic, "BASIC", "Basic Pay", 8000D))
        src.Lines.Add(Line(2, 2, ResultLineType.Earning, ResultCategory.Compensation, "ALLOW", "Allowance", 500D))

        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 100, .DepartmentName = "Store"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 200, .DepartmentName = "Admin"})
        Return src
    End Function

    ' ---------- Register ----------

    <Fact>
    Public Sub Register_ColumnOrder_EarningsGrossStatutoryLoansDeductionsNet()
        Dim t = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions With {.GroupBy = RegisterGroupBy.None})
        Dim keys = t.Columns.Select(Function(c) c.Key).ToList()
        Assert.Equal(New String() {"E|BASIC|BASIC", "E|OVERTIME|OTREG", "E|COMPENSATION|ALLOW",
                                   PayrollRegisterBuilder.KeyGross, PayrollRegisterBuilder.KeySss, PayrollRegisterBuilder.KeyPhilHealth,
                                   PayrollRegisterBuilder.KeyPagIbig, PayrollRegisterBuilder.KeyTax,
                                   "D|LOAN|SSSSL", "D|DEDUCTION|LATE",
                                   PayrollRegisterBuilder.KeyTotalDeduction, PayrollRegisterBuilder.KeyNet}, keys.ToArray())
    End Sub

    <Fact>
    Public Sub Register_StatutoryComeFromHeader_NotDuplicatedAsDynamicColumns()
        Dim t = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions())
        Assert.DoesNotContain(t.Columns, Function(c) c.Key.StartsWith("D|PHILHEALTH"))
        Assert.DoesNotContain(t.Columns, Function(c) c.Key.Contains("-ER"))     ' EMPLOYER lines: wala sa register columns
        Dim ana = t.Rows.Single(Function(r) r.RecordId = 100)
        Assert.Equal(250D, ana.GetValue(PayrollRegisterBuilder.KeyPhilHealth))
        Assert.Equal(1000D, ana.GetValue("D|LOAN|SSSSL"))
        Assert.Equal(8950D, ana.GetValue(PayrollRegisterBuilder.KeyNet))
    End Sub

    <Fact>
    Public Sub Register_RowsMatchHeader_NoCheckText()
        Dim t = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions())
        Assert.Equal(0, t.MismatchCount)
        Assert.Equal(19000D, t.Total(PayrollRegisterBuilder.KeyGross))
        Assert.Equal(17450D, t.Total(PayrollRegisterBuilder.KeyNet))
    End Sub

    <Fact>
    Public Sub Register_FlagsRowWhenLinesDoNotMatchHeader()
        Dim src = SampleRegister()
        src.Headers(1).GrossPay = 9000D          ' sira: 8,500 lang ang lines
        src.Headers(1).NetPay = 9000D
        Dim t = PayrollRegisterBuilder.Build(src, New RegisterOptions())
        Assert.Equal(1, t.MismatchCount)
        Assert.Contains("Gross", t.Rows.Single(Function(r) r.RecordId = 200).CheckText)
    End Sub

    <Fact>
    Public Sub Register_GroupByDepartment_SortsByGroupThenName()
        Dim t = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions With {.GroupBy = RegisterGroupBy.Department})
        Assert.Equal("Admin", t.Rows(0).GroupText)
        Assert.Equal("Store", t.Rows(1).GroupText)
        Assert.Equal(1, t.Rows(0).No)
        Assert.Equal(2, t.Rows(1).No)
    End Sub

    <Fact>
    Public Sub Register_Quantities_OnlyForCodesWithUnits_AndBeforeAmount()
        Dim t = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions With {.ShowQuantities = True})
        Dim keys = t.Columns.Select(Function(c) c.Key).ToList()
        Dim q = keys.IndexOf(PayrollRegisterBuilder.QtyKey("E|OVERTIME|OTREG"))
        Assert.True(q >= 0)
        Assert.Equal(q + 1, keys.IndexOf("E|OVERTIME|OTREG"))
        Assert.DoesNotContain(PayrollRegisterBuilder.QtyKey("E|BASIC|BASIC"), keys)   ' walang unit
        Assert.DoesNotContain(PayrollRegisterBuilder.QtyKey("D|LOAN|SSSSL"), keys)    ' loan: walang qty column
        Assert.Equal(4D, t.Rows.Single(Function(r) r.RecordId = 100).GetValue(PayrollRegisterBuilder.QtyKey("E|OVERTIME|OTREG")))
    End Sub

    <Fact>
    Public Sub Register_EmployerShare_OptionalColumns()
        Dim without = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions())
        Assert.DoesNotContain(without.Columns, Function(c) c.Section = RegisterSection.Employer)
        Dim withEr = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions With {.ShowEmployerShare = True})
        Assert.Equal(450D, withEr.Total(PayrollRegisterBuilder.KeyTotalER))
    End Sub

    <Fact>
    Public Sub Register_DraftWhenAnyCutoffNotPosted_DetailKeepsEmployerLines()
        Dim t = PayrollRegisterBuilder.Build(SampleRegister(), New RegisterOptions())
        Assert.True(t.IsDraft)
        Assert.Equal(9, t.Lines.Count)
        Assert.Contains(t.Lines, Function(l) l.LineType = ResultLineType.Employer)
    End Sub

    <Fact>
    Public Sub Register_ExcludeAllowance_DropsColumnAndReducesGrossAndNet()
        Dim src = SampleRegister()
        src.AllowanceCodes.Add("ALLOW")
        Dim t = PayrollRegisterBuilder.Build(src, New RegisterOptions With {.IncludeAllowance = False})
        Assert.DoesNotContain(t.Columns, Function(c) c.Key = "E|COMPENSATION|ALLOW")
        Dim ben = t.Rows.Single(Function(r) r.RecordId = 200)
        Assert.Equal(8000D, ben.GetValue(PayrollRegisterBuilder.KeyGross))
        Assert.Equal(8000D, ben.GetValue(PayrollRegisterBuilder.KeyNet))
        Assert.Equal(500D, t.ExcludedAllowance)
        Assert.Equal(0, t.MismatchCount)                 ' check: tugma pa rin sa naka-save na header
        Assert.DoesNotContain(t.Lines, Function(l) l.Code = "ALLOW")
        ' Naka-check (default): kasama pa rin
        Dim withAllow = PayrollRegisterBuilder.Build(src, New RegisterOptions())
        Assert.Equal(8500D, withAllow.Rows.Single(Function(r) r.RecordId = 200).GetValue(PayrollRegisterBuilder.KeyGross))
    End Sub

    ' ---------- Remittance ----------

    Private Shared Function SampleMonth() As RemittanceSource
        Dim s1 = Cutoff(10, "S1 Dec 2026", "SemiMonthly", #12/1/2026#, #12/15/2026#, #12/15/2026#, CutoffStatus.Posted)
        Dim s2 = Cutoff(11, "S2 Dec 2026", "SemiMonthly", #12/16/2026#, #12/31/2026#, #12/31/2026#, CutoffStatus.Processed)
        Dim months = RemittanceBuilder.BuildMonths({s1, s2}, {Cutoff(12, "D2 Dec 2026", "Daily", #12/6/2026#, #12/20/2026#, #12/31/2026#, CutoffStatus.Draft)})
        Dim src As New RemittanceSource With {.Month = months.Single()}
        ' Ana: PhilHealth/Pag-IBIG sa S1, SSS sa S2
        src.Headers.Add(New PayrollResultModel With {.CutoffID = 10, .RecordId = 100, .EmployeeNo = "0001", .GrossPay = 10000D, .TaxableIncome = 9550D,
                                                    .PhilHealthEE = 250D, .PhilHealthER = 250D, .PagIbigEE = 200D, .PagIbigER = 200D,
                                                    .PhilHealthLookupBase = 20000D, .PagIbigLookupBase = 20000D})
        src.Headers.Add(New PayrollResultModel With {.CutoffID = 11, .RecordId = 100, .EmployeeNo = "0001", .GrossPay = 10000D, .TaxableIncome = 9000D,
                                                    .SSSEE = 1000D, .SSSER = 2000D, .ECC = 30D, .SSSLookupBase = 20000D, .WithholdingTax = 50D})
        ' Ben: walang contribution (bagong pasok), may sahod
        src.Headers.Add(New PayrollResultModel With {.CutoffID = 11, .RecordId = 200, .EmployeeNo = "0002", .GrossPay = 4000D, .TaxableIncome = 4000D})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 100, .LastName = "Cruz", .FirstName = "Ana", .MiddleName = "Santos",
                                                       .SSSNo = "34-1234567-8", .PhilHealthNo = "", .PagIBIGNo = "1234-5678-9012", .TIN = "123-456-789"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 200, .LastName = "Bautista", .FirstName = "Ben"})
        Return src
    End Function

    <Fact>
    Public Sub Remittance_Months_ByPayDate_WithDraftWarning()
        Dim m = SampleMonth().Month
        Assert.Equal(202612, m.MonthKey)
        Assert.Equal(2, m.Cutoffs.Count)
        Assert.Single(m.DraftCutoffs)
    End Sub

    <Fact>
    Public Sub Remittance_SumsWholeMonthPerEmployee()
        Dim rep = RemittanceBuilder.Build(SampleMonth(), New RemittanceOptions With {.IncludeUnposted = True})
        Dim sss = rep.Sss.Single()
        Assert.Equal(1000D, sss.EE)
        Assert.Equal(2030D, sss.TotalER)
        Assert.Equal(3030D, sss.Total)
        Assert.Equal(2, sss.CutoffCount)
        Assert.Single(rep.PhilHealth)
        Assert.True(rep.PhilHealth(0).MissingId)       ' walang PhilHealth No.
        Assert.Equal(2, rep.Tax.Count)                  ' lahat ng may sahod
        Dim anaTax = rep.Tax.Single(Function(r) r.RecordId = 100)
        Assert.Equal(20000D, anaTax.GrossPay)
        Assert.Equal(1450D, anaTax.NonTaxable)
        Assert.Equal(50D, anaTax.WithholdingTax)
        Assert.True(rep.IsDraft)
    End Sub

    <Fact>
    Public Sub Remittance_PostedOnly_ExcludesProcessedCutoffs()
        Dim rep = RemittanceBuilder.Build(SampleMonth(), New RemittanceOptions With {.IncludeUnposted = False})
        Assert.Single(rep.IncludedCutoffs)
        Assert.Single(rep.ExcludedCutoffs)
        Assert.Empty(rep.Sss)                           ' SSS ay nasa S2 (Processed pa lang)
        Assert.Single(rep.PhilHealth)
        Assert.False(rep.IsDraft)
    End Sub

    <Fact>
    Public Sub Remittance_FullName_LastFirstMiddleInitial()
        Dim rep = RemittanceBuilder.Build(SampleMonth(), New RemittanceOptions())
        Assert.Equal("Cruz, Ana S.", rep.Sss.Single().FullName)
    End Sub

End Class
