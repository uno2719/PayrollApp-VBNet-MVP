' ============================================================
' Payroll.Tests/D18ReportsTests.vb - D18: Remittance (By Cutoff / By Department / Variance),
' Withholding Tax (1601-C items, tax per month) at Alphalist 1604-C (pure logic, walang database)
' ============================================================
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Services
Imports Xunit

Public Class D18ReportsTests

    ' ---------- sample data (gawa-gawang pangalan lang) ----------

    Private Shared Function Cut(id As Integer, payDate As Date, Optional status As CutoffStatus = CutoffStatus.Posted,
                                Optional label As String = Nothing) As CutoffModel
        Return New CutoffModel With {.CutoffID = id, .CutoffLabel = If(label, "C" & id), .CycleType = "SemiMonthly",
                                     .CutoffStart = payDate.AddDays(-14), .CutoffEnd = payDate, .PayDate = payDate, .Status = status}
    End Function

    Private Shared Function Month(key As Integer, ParamArray cutoffs As CutoffModel()) As RemittanceMonthModel
        Return New RemittanceMonthModel With {.MonthKey = key, .Cutoffs = cutoffs.ToList()}
    End Function

    Private Shared Function Ln(resultId As Integer, lineType As String, category As String, code As String, amount As Decimal,
                               taxFlag As Boolean, Optional desc As String = Nothing) As PayrollResultLineModel
        Return New PayrollResultLineModel With {.ResultId = resultId, .LineType = lineType, .Category = category, .Code = code,
                                                .Description = If(desc, code), .Amount = amount, .TaxFlag = taxFlag}
    End Function

    Private Shared Function Hdr(resultId As Integer, cutoffId As Integer, recordId As Integer, empNo As String,
                                Optional sssEE As Decimal = 0D, Optional sssER As Decimal = 0D, Optional ecc As Decimal = 0D,
                                Optional phEE As Decimal = 0D, Optional phER As Decimal = 0D,
                                Optional piEE As Decimal = 0D, Optional piER As Decimal = 0D,
                                Optional tax As Decimal = 0D, Optional gross As Decimal = 0D, Optional taxable As Decimal = 0D) As PayrollResultModel
        Return New PayrollResultModel With {.ResultId = resultId, .CutoffID = cutoffId, .RecordId = recordId, .EmployeeNo = empNo,
            .SSSEE = sssEE, .SSSER = sssER, .ECC = ecc, .PhilHealthEE = phEE, .PhilHealthER = phER, .PagIbigEE = piEE, .PagIbigER = piER,
            .WithholdingTax = tax, .GrossPay = gross, .TaxableIncome = taxable}
    End Function

    ''' <summary>Dec 2027: 2 cutoff; Nov 2027: 1 cutoff. Ana (Store), Ben (Admin), Carl (Store, bago sa Dec), Dina (Nov lang).</summary>
    Private Shared Function RemitSample() As RemittanceSource
        Dim dec = Month(202712, Cut(21, #12/15/2027#, label:="S1 Dec"), Cut(22, #12/29/2027#, label:="S2 Dec"))
        Dim nov = Month(202711, Cut(11, #11/27/2027#))
        Dim src As New RemittanceSource With {.Month = dec, .PreviousMonth = nov}
        ' December
        src.Headers.Add(Hdr(1, 21, 100, "0001", phEE:=250D, phER:=250D, piEE:=200D, piER:=200D, tax:=500D))
        src.Headers.Add(Hdr(2, 22, 100, "0001", sssEE:=750D, sssER:=1530D, ecc:=30D, tax:=500D))
        src.Headers.Add(Hdr(3, 21, 200, "0002", phEE:=200D, phER:=200D, piEE:=200D, piER:=200D))
        src.Headers.Add(Hdr(4, 22, 200, "0002", sssEE:=600D, sssER:=1230D, ecc:=10D))
        src.Headers.Add(Hdr(5, 22, 300, "0003", sssEE:=500D, sssER:=1000D, ecc:=10D))
        ' November (naunang buwan)
        src.PreviousHeaders.Add(Hdr(91, 11, 100, "0001", sssEE:=750D, sssER:=1530D, ecc:=30D, phEE:=250D, phER:=250D, piEE:=200D, piER:=200D, tax:=1000D))
        src.PreviousHeaders.Add(Hdr(92, 11, 200, "0002", sssEE:=500D, sssER:=1000D, ecc:=10D, phEE:=200D, phER:=200D, piEE:=200D, piER:=200D))
        src.PreviousHeaders.Add(Hdr(93, 11, 400, "0004", sssEE:=500D, sssER:=1000D, ecc:=10D))

        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 100, .LastName = "Alpha", .FirstName = "Ana", .DepartmentName = "Store", .SSSNo = "00-0000001-1"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 200, .LastName = "Bravo", .FirstName = "Ben", .DepartmentName = "Admin"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 300, .LastName = "Charlie", .FirstName = "Carl", .DepartmentName = "Store"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 400, .LastName = "Delta", .FirstName = "Dina"})
        src.ThirteenthMonth.Add(New ThirteenthMonthTaxRow With {.RecordId = 100, .EmployeeNo = "0001", .MonthKey = 202712, .Amount = 30000D, .Tax = 300D})
        Return src
    End Function

    ' ---------- Remittance ----------

    <Fact>
    Public Sub Remittance_ByCutoff_TotalsMatchAgencySheets()
        Dim rep = RemittanceBuilder.Build(RemitSample(), New RemittanceOptions())
        Assert.Equal(3, rep.ByCutoff.Count)                        ' 2 cutoff + 13th month
        Dim s1 = rep.ByCutoff.Single(Function(x) x.CutoffID = 21)
        Assert.Equal(900D, s1.PhilHealthTotal)
        Assert.Equal(rep.AmountToRemit(RemittanceAgency.SSS), rep.ByCutoff.Sum(Function(x) x.SssTotal))
        Assert.Equal(rep.AmountToRemit(RemittanceAgency.PhilHealth), rep.ByCutoff.Sum(Function(x) x.PhilHealthTotal))
        Assert.Equal(rep.AmountToRemit(RemittanceAgency.PagIbig), rep.ByCutoff.Sum(Function(x) x.PagIbigTotal))
        Assert.Equal(rep.AmountToRemit(RemittanceAgency.Tax), rep.ByCutoff.Sum(Function(x) x.Tax))
        Assert.Equal(1300D, rep.AmountToRemit(RemittanceAgency.Tax))  ' 500 + 500 + 13th 300
    End Sub

    <Fact>
    Public Sub Remittance_ByDepartment_EmployerShareIsExpense()
        Dim rep = RemittanceBuilder.Build(RemitSample(), New RemittanceOptions())
        Dim store = rep.ByDepartment.Single(Function(x) x.DepartmentName = "Store")
        Assert.Equal(2, store.Employees)
        Assert.Equal(1530D + 30D + 250D + 200D + 1000D + 10D, store.TotalER)
        Assert.Equal(rep.ByDepartment.Sum(Function(x) x.TotalER + x.TotalEE),
                     rep.AmountToRemit(RemittanceAgency.SSS) + rep.AmountToRemit(RemittanceAgency.PhilHealth) + rep.AmountToRemit(RemittanceAgency.PagIbig))
    End Sub

    <Fact>
    Public Sub Remittance_Variance_NewDroppedChanged_UnchangedNotListed()
        Dim rep = RemittanceBuilder.Build(RemitSample(), New RemittanceOptions())
        Dim sss = rep.Variance.Where(Function(x) x.Agency = RemittanceAgency.SSS).ToList()
        Assert.DoesNotContain(sss, Function(x) x.RecordId = 100)    ' Ana: parehong 2,310
        Assert.Equal("Changed", sss.Single(Function(x) x.RecordId = 200).Remark)
        Assert.Equal(330D, sss.Single(Function(x) x.RecordId = 200).Difference)
        Assert.Equal("New", sss.Single(Function(x) x.RecordId = 300).Remark)
        Assert.Equal("Not in this month", sss.Single(Function(x) x.RecordId = 400).Remark)
        Assert.Equal("Delta, Dina", sss.Single(Function(x) x.RecordId = 400).EmployeeName)
        Assert.Equal(5330D, rep.PreviousTotals(RemittanceAgency.SSS))   ' Ana 2,310 + Ben 1,510 + Dina 1,510
        Assert.Equal(300D, rep.Variance.Single(Function(x) x.Agency = RemittanceAgency.Tax AndAlso x.RecordId = 100).Difference)   ' 1,300 - 1,000
    End Sub

    <Fact>
    Public Sub Remittance_PreviousMonth_AndPeriodCovered()
        Dim months = New List(Of RemittanceMonthModel) From {Month(202712), Month(202710), Month(202711)}
        Assert.Equal(202711, RemittanceBuilder.PreviousMonth(months, months(0)).MonthKey)
        Assert.Null(RemittanceBuilder.PreviousMonth(months, months(1)))
        Dim rep = RemittanceBuilder.Build(RemitSample(), New RemittanceOptions())
        Assert.True(rep.PagIbig.All(Function(x) x.PeriodCovered = "202712"))
    End Sub

    <Fact>
    Public Sub Remittance_NoPreviousMonth_NoVariance()
        Dim src = RemitSample()
        src.PreviousMonth = Nothing
        Dim rep = RemittanceBuilder.Build(src, New RemittanceOptions())
        Assert.Empty(rep.Variance)
        Assert.Null(rep.PreviousMonth)
    End Sub

    ' ---------- Withholding Tax ----------

    Private Shared Function WtaxTwoMonths() As WithholdingTaxSource
        Dim src As New WithholdingTaxSource()
        src.Months.Add(Month(202711, Cut(11, #11/27/2027#)))
        src.Months.Add(Month(202712, Cut(21, #12/15/2027#)))
        ' Ana: may tax; Ben: taxable pero walang tax (item 23); Mina: MWE na may holiday, OT at night diff
        src.Headers.Add(New PayrollResultModel With {.ResultId = 1, .CutoffID = 11, .RecordId = 100, .GrossPay = 30000D, .TaxableIncome = 28000D, .WithholdingTax = 2000D, .SSSEE = 1000D, .PhilHealthEE = 750D, .PagIbigEE = 250D})
        src.Headers.Add(New PayrollResultModel With {.ResultId = 2, .CutoffID = 21, .RecordId = 100, .GrossPay = 30000D, .TaxableIncome = 28000D, .WithholdingTax = 2500D, .SSSEE = 1000D, .PhilHealthEE = 750D, .PagIbigEE = 250D})
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 30000D, True))
        src.Lines.Add(Ln(2, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 30000D, True))
        src.Headers.Add(New PayrollResultModel With {.ResultId = 3, .CutoffID = 21, .RecordId = 200, .GrossPay = 9000D, .TaxableIncome = 8500D, .WithholdingTax = 0D, .SSSEE = 500D})
        src.Lines.Add(Ln(3, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 9000D, True))
        src.Headers.Add(New PayrollResultModel With {.ResultId = 4, .CutoffID = 21, .RecordId = 300, .IsMinimumWage = True, .GrossPay = 9100D, .TaxableIncome = 0D, .SSSEE = 300D})
        src.Lines.Add(Ln(4, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 8000D, True))
        src.Lines.Add(Ln(4, ResultLineType.Earning, ResultCategory.Holiday, "REGHOL", 600D, True))
        src.Lines.Add(Ln(4, ResultLineType.Earning, ResultCategory.Overtime, "OTREG", 300D, True))
        src.Lines.Add(Ln(4, ResultLineType.Earning, ResultCategory.Compensation, "ND", 200D, True, "Night Differential"))
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 100, .LastName = "Alpha", .FirstName = "Ana", .TIN = "111-111-111"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 200, .LastName = "Bravo", .FirstName = "Ben", .TIN = "222-222-222"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 300, .LastName = "Mike", .FirstName = "Mina"})
        src.ThirteenthMonth.Add(New ThirteenthMonthTaxRow With {.RecordId = 100, .MonthKey = 202712, .Amount = 100000D, .NonTaxable = 90000D, .Taxable = 10000D, .Tax = 2500D})
        Return src
    End Function

    <Fact>
    Public Sub Wtax_TaxByMonth_IncludesThirteenthMonthInItsMonth()
        Dim rep = WithholdingTaxBuilder.Build(WtaxTwoMonths(), New WithholdingTaxOptions With {.YearToDate = True})
        Dim ana = rep.Rows.Single(Function(r) r.RecordId = 100)
        Assert.Equal(2000D, ana.TaxInMonth(202711))
        Assert.Equal(5000D, ana.TaxInMonth(202712))
        Assert.Equal(ana.TaxWithheld, ana.TaxByMonth.Values.Sum())
        Assert.Equal(10000D, ana.TaxableBonus)
        Assert.Equal(60000D, ana.TaxableBasic)
    End Sub

    <Fact>
    Public Sub Wtax_Item23_OnlyNonMweWithoutTax()
        Dim rep = WithholdingTaxBuilder.Build(WtaxTwoMonths(), New WithholdingTaxOptions With {.YearToDate = True})
        Assert.Equal(8500D, rep.Rows.Single(Function(r) r.RecordId = 200).NotSubjectToWithholding)
        Assert.Equal(0D, rep.Rows.Single(Function(r) r.RecordId = 100).NotSubjectToWithholding)
        Assert.Equal(0D, rep.Rows.Single(Function(r) r.RecordId = 300).NotSubjectToWithholding)
    End Sub

    <Fact>
    Public Sub Wtax_Form1601C_ItemsFollowTheForm()
        Dim rep = WithholdingTaxBuilder.Build(WtaxTwoMonths(), New WithholdingTaxOptions With {.YearToDate = True})
        Dim lines = PayrollReportsExcel.Form1601CLines(rep).ToDictionary(Function(x) x.Item)
        Assert.Equal(New String() {"14", "15", "16", "17", "18", "19", "20", "21", "22", "23", "24", "25", "26", "27"}, lines.Keys.ToArray())
        Assert.Equal(lines("14").Amount.Value - lines("21").Amount.Value, lines("22").Amount.Value)
        Assert.Equal(lines("22").Amount.Value - lines("23").Amount.Value, lines("24").Amount.Value)
        Assert.Equal(8500D, lines("23").Amount.Value)
        Assert.Null(lines("26").Amount)
        Assert.Equal(lines("25").Amount, lines("27").Amount)
        Assert.Equal(7000D, lines("25").Amount.Value)
    End Sub

    <Fact>
    Public Sub Wtax_Mwe_SplitsHolidayOvertimeNightDiff_TotalsUnchanged()
        Dim rep = WithholdingTaxBuilder.Build(WtaxTwoMonths(), New WithholdingTaxOptions())
        Dim mina = rep.Rows.Single(Function(r) r.RecordId = 300)
        Assert.Equal(600D, mina.MweHoliday)
        Assert.Equal(300D, mina.MweOvertime)
        Assert.Equal(mina.MweHolidayOvertime, mina.MweHoliday + mina.MweOvertime)
        Assert.Equal(200D, mina.MweNightDiff)
        Assert.Equal(200D, mina.OtherNonTaxable)
        Assert.Equal(300D, mina.ContributionsAll)
        Assert.Equal(0D, mina.Difference)
        Assert.True(mina.IsMweWholePeriod)
    End Sub

    <Fact>
    Public Sub Wtax_ByCutoff_TotalEqualsItem25()
        Dim rep = WithholdingTaxBuilder.Build(WtaxTwoMonths(), New WithholdingTaxOptions With {.YearToDate = True})
        Assert.Equal(3, rep.ByCutoff.Count)        ' 2 cutoff + 13th month (Dec)
        Assert.Equal(rep.Total(Function(x) x.TaxWithheld), rep.ByCutoff.Sum(Function(x) x.TaxWithheld))
        Assert.Contains("Dec 2027", rep.ByCutoff.Last().Label)
    End Sub

    ' ---------- Alphalist ----------

    <Fact>
    Public Sub Alphalist_StatusCodes()
        Assert.Equal("R", AlphalistBuilder.StatusCode("Regular"))
        Assert.Equal("R", AlphalistBuilder.StatusCode("Permanent"))
        Assert.Equal("P", AlphalistBuilder.StatusCode("Probationary"))
        Assert.Equal("CP", AlphalistBuilder.StatusCode("Contractual"))
        Assert.Equal("CP", AlphalistBuilder.StatusCode("Project-based"))
        Assert.Equal("C", AlphalistBuilder.StatusCode("casual"))
        Assert.Equal("S", AlphalistBuilder.StatusCode("Seasonal"))
        Assert.Equal("", AlphalistBuilder.StatusCode("Consultant"))
        Assert.Equal("", AlphalistBuilder.StatusCode(Nothing))
    End Sub

    <Fact>
    Public Sub Alphalist_Separation_InYearOnly_AfterRehire()
        Dim code As String = Nothing
        Dim resigned = New AlphalistEmployeeInfo With {.DateJoined = #3/1/2020#, .DateResigned = #6/30/2027#}
        Assert.Equal(#6/30/2027#, AlphalistBuilder.Separation(resigned, 2027, code).Value)
        Assert.Equal("T", code)
        Dim retired = New AlphalistEmployeeInfo With {.DateJoined = #3/1/1990#, .DateRetired = #10/15/2027#}
        Assert.Equal(#10/15/2027#, AlphalistBuilder.Separation(retired, 2027, code).Value)
        Assert.Equal("R", code)
        ' Rehired Aug 1 pagkatapos mag-resign noong Mar: hindi na separated
        Dim rehired = New AlphalistEmployeeInfo With {.DateJoined = #8/1/2027#, .DateResigned = #3/31/2027#}
        Assert.False(AlphalistBuilder.Separation(rehired, 2027, code).HasValue)
        Assert.Equal("", code)
        Dim lastYear = New AlphalistEmployeeInfo With {.DateJoined = #1/1/2020#, .DateTerminated = #12/31/2026#}
        Assert.False(AlphalistBuilder.Separation(lastYear, 2027, code).HasValue)
    End Sub

    <Fact>
    Public Sub Alphalist_BuiltInAnnualTax_Train2023()
        Dim t = AlphalistBuilder.BuiltInAnnualTable()
        Assert.Equal(0D, AlphalistBuilder.AnnualTax(t, 250000D))
        Assert.Equal(22500D, AlphalistBuilder.AnnualTax(t, 400000D))
        Assert.Equal(7500D, AlphalistBuilder.AnnualTax(t, 300000D))
        Assert.Equal(152500D, AlphalistBuilder.AnnualTax(t, 1000000D))
        Assert.Equal(0D, AlphalistBuilder.AnnualTax(t, -5D))
    End Sub

    ''' <summary>
    ''' 2027: 12 buwan na tig-isang cutoff (Pay Date = ika-28).
    '''   Ana (Regular, buong taon): 40,000/buwan, contributions 2,000, taxable 38,000/buwan; tax 5,000 Jan-Nov at 2,500 sa Dec.
    '''   Ben (Probationary, pumasok Jul 1): 15,000/buwan, taxable 14,000; tax 0 maliban sa 200 noong Aug.
    '''   Mina (MWE buong taon): 12,000/buwan, contributions 600.
    '''   Mixo (MWE Jan-Jun, hindi MWE Jul-Dec): 20,000/buwan.
    ''' </summary>
    Private Shared Function AlphaSample(Optional yearly As List(Of IncomeTaxBracketModel) = Nothing) As AlphalistSource
        Dim src As New AlphalistSource With {.Year = 2027}
        Dim rid = 1
        For mo = 1 To 12
            Dim cid = 1000 + mo
            src.Tax.Months.Add(Month(202700 + mo, Cut(cid, New Date(2027, mo, 28))))
            ' Ana
            src.Tax.Headers.Add(New PayrollResultModel With {.ResultId = rid, .CutoffID = cid, .RecordId = 1, .EmployeeNo = "A1",
                .GrossPay = 40000D, .TaxableIncome = 38000D, .WithholdingTax = If(mo = 12, 2500D, 5000D), .SSSEE = 1000D, .PhilHealthEE = 800D, .PagIbigEE = 200D})
            src.Tax.Lines.Add(Ln(rid, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 40000D, True))
            rid += 1
            ' Ben
            If mo >= 7 Then
                src.Tax.Headers.Add(New PayrollResultModel With {.ResultId = rid, .CutoffID = cid, .RecordId = 2, .EmployeeNo = "B2",
                    .GrossPay = 15000D, .TaxableIncome = 14000D, .WithholdingTax = If(mo = 8, 200D, 0D), .SSSEE = 1000D})
                src.Tax.Lines.Add(Ln(rid, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 15000D, True))
                rid += 1
            End If
            ' Mina (MWE)
            src.Tax.Headers.Add(New PayrollResultModel With {.ResultId = rid, .CutoffID = cid, .RecordId = 3, .EmployeeNo = "M3", .IsMinimumWage = True,
                .GrossPay = 12000D, .TaxableIncome = 0D, .SSSEE = 600D, .DailyRate = 600D, .BasicSalary = 13000D, .DaysInYear = 261})
            src.Tax.Lines.Add(Ln(rid, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 12000D, True))
            rid += 1
            ' Mixo
            src.Tax.Headers.Add(New PayrollResultModel With {.ResultId = rid, .CutoffID = cid, .RecordId = 4, .EmployeeNo = "X4", .IsMinimumWage = mo <= 6,
                .GrossPay = 20000D, .TaxableIncome = If(mo <= 6, 0D, 19000D), .SSSEE = 1000D})
            src.Tax.Lines.Add(Ln(rid, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 20000D, True))
            rid += 1
        Next
        src.Tax.Employees.Add(New ReportEmployeeInfo With {.RecordId = 1, .LastName = "Alpha", .FirstName = "Ana", .TIN = "111-111-111-000"})
        src.Tax.Employees.Add(New ReportEmployeeInfo With {.RecordId = 2, .LastName = "Bravo", .FirstName = "Ben", .TIN = "222-222-222-000"})
        src.Tax.Employees.Add(New ReportEmployeeInfo With {.RecordId = 3, .LastName = "Mike", .FirstName = "Mina"})
        src.Tax.Employees.Add(New ReportEmployeeInfo With {.RecordId = 4, .LastName = "Xray", .FirstName = "Mixo", .TIN = "444-444-444-000"})
        src.Details.Add(New AlphalistEmployeeInfo With {.RecordId = 1, .EmployeeStatus = "Regular", .DateJoined = #5/1/2015#, .Citizenship = "Filipino"})
        src.Details.Add(New AlphalistEmployeeInfo With {.RecordId = 2, .EmployeeStatus = "Probationary", .DateJoined = #7/1/2027#})
        src.Details.Add(New AlphalistEmployeeInfo With {.RecordId = 3, .EmployeeStatus = "Contractual", .DateJoined = #1/1/2026#, .DateEndOfContract = #12/31/2027#})
        src.Details.Add(New AlphalistEmployeeInfo With {.RecordId = 4, .EmployeeStatus = "Regular", .DateJoined = #1/1/2010#, .Citizenship = "Japanese"})
        ' 13th month ni Ana (Dec): 40,000 lahat non-taxable
        src.Tax.ThirteenthMonth.Add(New ThirteenthMonthTaxRow With {.RecordId = 1, .EmployeeNo = "A1", .MonthKey = 202712, .Amount = 40000D, .NonTaxable = 40000D})
        If yearly IsNot Nothing Then src.YearlyTaxBrackets = yearly
        Return src
    End Function

    <Fact>
    Public Sub Alphalist_Schedule1_TaxableSplit_TaxDue_YearEnd()
        Dim rep = AlphalistBuilder.Build(AlphaSample(), New AlphalistOptions With {.Year = 2027})
        Dim ana = rep.Schedule1.Single(Function(r) r.RecordId = 1)
        Assert.Equal(520000D, ana.GrossCompensation)                   ' 12 x 40,000 + 13th 40,000
        Assert.Equal(ana.CompensationPerPayroll, ana.GrossCompensation)
        Assert.Equal(40000D, ana.C7b13thMonth)
        Assert.Equal(24000D, ana.C7dContributions)
        Assert.Equal(456000D, ana.C7jTotalTaxable)
        Assert.Equal(456000D, ana.C7gBasicSalary)                     ' basic 480,000 - contributions 24,000
        Assert.Equal(0D, ana.C7iSalariesAndOther)
        Assert.Equal(33700D, ana.TaxDue)                              ' 22,500 + 20% x 56,000
        Assert.Equal(55000D, ana.TaxWithheldJanNov)
        Assert.Equal(2500D, ana.TaxWithheldDecActual)
        Assert.Equal(21300D, ana.YearEndRefund)
        Assert.Equal(0D, ana.YearEndWithheld)
        Assert.Equal(33700D, ana.TaxWithheldAsAdjusted)
        Assert.Equal(-23800D, ana.StillToAdjust)
        Assert.Equal("R", ana.StatusCode)
        Assert.Equal("Yes", ana.SubstitutedFiling)
        Assert.Equal(#1/1/2027#, ana.PeriodFrom.Value)
        Assert.Equal(#12/31/2027#, ana.PeriodTo.Value)
        Assert.Contains("to refund", ana.Remarks)
    End Sub

    <Fact>
    Public Sub Alphalist_Schedule1_250kAndBelow_GoesTo7e_RefundsTax()
        Dim rep = AlphalistBuilder.Build(AlphaSample(), New AlphalistOptions With {.Year = 2027})
        Dim ben = rep.Schedule1.Single(Function(r) r.RecordId = 2)
        Assert.Equal(0D, ben.C7jTotalTaxable)
        Assert.Equal(84000D + 0D, ben.C7eSalariesAndOther)            ' 6 x 14,000 taxable -> exempt
        Assert.Equal(0D, ben.TaxDue)
        Assert.Equal(200D, ben.YearEndRefund)
        Assert.Equal("P", ben.StatusCode)
        Assert.Equal(#7/1/2027#, ben.PeriodFrom.Value)
        Assert.Equal("No", ben.SubstitutedFiling)
        Assert.Equal(ben.CompensationPerPayroll, ben.GrossCompensation)
    End Sub

    <Fact>
    Public Sub Alphalist_Schedule2_MweWholeYear()
        Dim rep = AlphalistBuilder.Build(AlphaSample(), New AlphalistOptions With {.Year = 2027})
        Dim mina = rep.Schedule2.Single()
        Assert.True(mina.IsMwe)
        Assert.Equal(600D, mina.SmwPerDay)
        Assert.Equal(13000D, mina.SmwPerMonth)
        Assert.Equal(156600D, mina.SmwPerYear)
        Assert.Equal(261D, mina.FactorUsed)
        Assert.Equal(7200D, mina.MweContributions)
        Assert.Equal(144000D - 7200D, mina.MweBasic)
        Assert.Equal(144000D, mina.GrossCompensation)
        Assert.Equal(0D, mina.TaxDue)
        Assert.Equal("CP", mina.StatusCode)
        Assert.Equal("T", mina.SeparationCode)                       ' End of contract Dec 31
        Assert.Contains("No TIN", mina.Remarks)
    End Sub

    <Fact>
    Public Sub Alphalist_PartlyMwe_InSchedule1_WithRemark_Foreigner()
        Dim rep = AlphalistBuilder.Build(AlphaSample(), New AlphalistOptions With {.Year = 2027})
        Dim mixo = rep.Schedule1.Single(Function(r) r.RecordId = 4)
        Assert.False(mixo.IsMwe)
        Assert.Contains("MWE in only part of the year", mixo.Remarks)
        Assert.Equal("Japanese", mixo.Nationality)
        Assert.Equal(mixo.CompensationPerPayroll, mixo.GrossCompensation)
        ' Taxable 6 x 19,000 = 114,000 (P250,000 pababa) -> exempt: 7e = MWE pay 120,000 + 114,000; 7d = contributions Jul-Dec
        Assert.Equal(0D, mixo.C7jTotalTaxable)
        Assert.Equal(234000D, mixo.C7eSalariesAndOther)
        Assert.Equal(6000D, mixo.C7dContributions)
    End Sub

    <Fact>
    Public Sub Alphalist_UsesYearlyTableFromSettings_ElseBuiltInWithWarning()
        ' Gawa-gawang table: 10% lahat
        Dim flat = New List(Of IncomeTaxBracketModel) From {
            New IncomeTaxBracketModel With {.EffectiveFrom = #1/1/2027#, .SalaryFrom = 0D, .SalaryTo = 99999999D, .TaxPercentage = 10D, .IsActive = True}}
        Dim rep = AlphalistBuilder.Build(AlphaSample(flat), New AlphalistOptions With {.Year = 2027})
        Assert.Equal(45600D, rep.Schedule1.Single(Function(r) r.RecordId = 1).TaxDue)
        Assert.StartsWith("Settings > Income Tax Table > Yearly", rep.TaxTableSource)
        Dim rep2 = AlphalistBuilder.Build(AlphaSample(), New AlphalistOptions With {.Year = 2027})
        Assert.StartsWith("Built-in", rep2.TaxTableSource)
        Assert.Contains(rep2.Warnings, Function(w) w.Contains("built-in TRAIN"))
    End Sub

    <Fact>
    Public Sub Alphalist_MonthsWithoutPayroll_AndNumbering()
        Dim src = AlphaSample()
        src.Tax.Months.RemoveAll(Function(m) m.MonthKey <= 202702)
        Dim rep = AlphalistBuilder.Build(src, New AlphalistOptions With {.Year = 2027})
        Assert.Equal(New Integer() {1, 2}, rep.MonthsWithoutPayroll.ToArray())
        Assert.Contains(rep.Warnings, Function(w) w.Contains("Jan, Feb"))
        Assert.Equal(Enumerable.Range(1, rep.Schedule1.Count).ToArray(), rep.Schedule1.Select(Function(r) r.SeqNo).ToArray())
    End Sub

    ''' <summary>
    ''' D18.1: MWE na may RETRO na tinaxan ng lumang build (Posted bago ang D15): TaxableIncome 315 pero RETRO lang ang
    ''' "ibang" kita. Dapat sundin ng report ang snapshot: 315 taxable, ibinawas sa minimum wage, Difference = 0.
    ''' </summary>
    <Fact>
    Public Sub Wtax_MweRetroTaxedByOldBuild_StillBalances()
        Dim src As New WithholdingTaxSource()
        src.Months.Add(Month(202611, Cut(1, #11/15/2026#)))
        src.Headers.Add(New PayrollResultModel With {.ResultId = 1, .CutoffID = 1, .RecordId = 9, .EmployeeNo = "0009", .IsMinimumWage = True,
            .GrossPay = 8055D, .TaxableIncome = 315D, .PhilHealthEE = 483.75D, .PagIbigEE = 200D})
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 7740D, True))
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Compensation, "RETRO", 315D, True))
        src.Lines.Add(Ln(1, ResultLineType.Deduction, ResultCategory.PhilHealth, "PHIC", 483.75D, False))
        src.Lines.Add(Ln(1, ResultLineType.Deduction, ResultCategory.PagIbig, "PAGIBIG", 200D, False))
        Dim row = WithholdingTaxBuilder.Build(src, New WithholdingTaxOptions()).Rows.Single()
        Assert.Equal(8055D, row.Compensation)
        Assert.Equal(7740D, row.MweBasic)
        Assert.Equal(315D, row.TaxableCompensation)
        Assert.Equal(0D, row.Difference)
    End Sub

End Class
