' ============================================================
' Payroll.Tests/WithholdingTaxTests.vb - D15: Withholding Tax on Compensation + Register Taxable/MWE (pure logic)
' ============================================================
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Services
Imports Xunit

Public Class WithholdingTaxTests

    Private Shared Function Ln(resultId As Integer, lineType As String, category As String, code As String, amount As Decimal,
                               taxFlag As Boolean) As PayrollResultLineModel
        Return New PayrollResultLineModel With {.ResultId = resultId, .LineType = lineType, .Category = category, .Code = code,
                                                .Description = code, .Amount = amount, .TaxFlag = taxFlag}
    End Function

    Private Shared Function Month(key As Integer, ParamArray cutoffs As CutoffModel()) As RemittanceMonthModel
        Return New RemittanceMonthModel With {.MonthKey = key, .Cutoffs = cutoffs.ToList()}
    End Function

    Private Shared Function Cut(id As Integer, status As CutoffStatus) As CutoffModel
        Return New CutoffModel With {.CutoffID = id, .CutoffLabel = "C" & id, .CycleType = "SemiMonthly",
                                     .CutoffStart = #12/1/2026#, .CutoffEnd = #12/15/2026#, .PayDate = #12/15/2026#, .Status = status}
    End Function

    ''' <summary>
    ''' Ana (hindi MWE): Basic 15,000 + taxable allowance 1,000 + rice (de minimis) 500 + bonus (non-tax) 2,000, late 200.
    '''   Gross 18,500; contributions 1,200; TaxGross = 16,000 - 200 = 15,800; Taxable = 14,600.
    ''' Ben (MWE): Basic 8,000 + OT 500 + RETRO 100, absent 300. Taxable 0.
    ''' </summary>
    Private Shared Function Sample() As WithholdingTaxSource
        Dim src As New WithholdingTaxSource()
        src.Months.Add(Month(202612, Cut(1, CutoffStatus.Posted)))
        src.DeminimisCodes.Add("RICE")

        src.Headers.Add(New PayrollResultModel With {.ResultId = 1, .CutoffID = 1, .RecordId = 100, .EmployeeNo = "0001",
            .GrossPay = 18500D, .SSSEE = 700D, .PhilHealthEE = 300D, .PagIbigEE = 200D, .TaxableIncome = 14600D, .WithholdingTax = 500D})
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 15000D, True))
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Compensation, "ALLOW", 1000D, True))
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Compensation, "RICE", 500D, False))
        src.Lines.Add(Ln(1, ResultLineType.Earning, ResultCategory.Bonus, "BONUS", 2000D, False))
        src.Lines.Add(Ln(1, ResultLineType.Deduction, ResultCategory.Deduction, "LATE", 200D, True))
        src.Lines.Add(Ln(1, ResultLineType.Deduction, ResultCategory.SSS, "SSS", 700D, False))
        src.Lines.Add(Ln(1, ResultLineType.Deduction, ResultCategory.Loan, "SSSSL", 1000D, False))

        src.Headers.Add(New PayrollResultModel With {.ResultId = 2, .CutoffID = 1, .RecordId = 200, .EmployeeNo = "0002",
            .GrossPay = 8600D, .SSSEE = 400D, .IsMinimumWage = True, .TaxableIncome = 0D, .WithholdingTax = 0D})
        src.Lines.Add(Ln(2, ResultLineType.Earning, ResultCategory.Basic, "BASIC", 8000D, True))
        src.Lines.Add(Ln(2, ResultLineType.Earning, ResultCategory.Overtime, "OTREG", 500D, True))
        src.Lines.Add(Ln(2, ResultLineType.Earning, ResultCategory.Compensation, "RETRO", 100D, True))
        src.Lines.Add(Ln(2, ResultLineType.Deduction, ResultCategory.Deduction, "ABSENT", 300D, True))

        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 100, .LastName = "Cruz", .FirstName = "Ana", .TIN = "123-456-789"})
        src.Employees.Add(New ReportEmployeeInfo With {.RecordId = 200, .LastName = "Bautista", .FirstName = "Ben"})
        Return src
    End Function

    <Fact>
    Public Sub NonMwe_BreakdownBalances()
        Dim rep = WithholdingTaxBuilder.Build(Sample(), New WithholdingTaxOptions())
        Dim ana = rep.Rows.Single(Function(r) r.RecordId = 100)

        Assert.Equal(18300D, ana.Compensation)              ' 18,500 - late 200
        Assert.Equal(2000D, ana.ThirteenthMonthBenefits)
        Assert.Equal(500D, ana.DeMinimis)
        Assert.Equal(1200D, ana.Contributions)
        Assert.Equal(14600D, ana.TaxableCompensation)
        Assert.Equal(0D, ana.Difference)
        Assert.Equal(500D, ana.TaxWithheld)
        Assert.False(ana.MissingTin)
    End Sub

    <Fact>
    Public Sub Mwe_MinimumWageIncludesRetroLessAbsent()
        Dim rep = WithholdingTaxBuilder.Build(Sample(), New WithholdingTaxOptions())
        Dim ben = rep.Rows.Single(Function(r) r.RecordId = 200)

        Assert.Equal(8300D, ben.Compensation)               ' 8,600 - absent 300
        Assert.Equal(7800D, ben.MweBasic)                   ' 8,000 + 100 retro - 300 absent
        Assert.Equal(500D, ben.MweHolidayOvertime)
        Assert.Equal(0D, ben.Contributions)                 ' nasa minimum wage na
        Assert.Equal(0D, ben.Difference)
        Assert.True(ben.MissingTin)
    End Sub

    <Fact>
    Public Sub SortedByName_AndUnpostedExcludedWhenAsked()
        Dim src = Sample()
        src.Months(0).Cutoffs(0).Status = CutoffStatus.Processed
        Dim rep = WithholdingTaxBuilder.Build(src, New WithholdingTaxOptions With {.IncludeUnposted = False})
        Assert.Empty(rep.Rows)
        Assert.Single(rep.ExcludedCutoffs)

        Dim draft = WithholdingTaxBuilder.Build(src, New WithholdingTaxOptions With {.IncludeUnposted = True})
        Assert.Equal("0002", draft.Rows(0).EmployeeNo)        ' Bautista bago ang Cruz
        Assert.True(draft.IsDraft)
    End Sub

    <Fact>
    Public Sub YearToDate_TakesJanuaryUpToSelectedMonth()
        Dim all = New List(Of RemittanceMonthModel) From {
            Month(202612), Month(202611), Month(202601), Month(202512)}
        Dim ytd = WithholdingTaxBuilder.MonthsFor(all, all(1), yearToDate:=True)
        Assert.Equal(New Integer() {202601, 202611}, ytd.Select(Function(m) m.MonthKey).ToArray())
        Assert.Single(WithholdingTaxBuilder.MonthsFor(all, all(1), yearToDate:=False))
    End Sub

    <Fact>
    Public Sub Register_GroupByTaxStatus()
        Dim row As New RegisterRow With {.IsMinimumWage = True}
        Assert.Equal("Minimum Wage Earner (MWE)", PayrollRegisterBuilder.GroupTextOf(row, Nothing, RegisterGroupBy.TaxStatus))
        row.IsMinimumWage = False
        Assert.Equal("Taxable", PayrollRegisterBuilder.GroupTextOf(row, Nothing, RegisterGroupBy.TaxStatus))
    End Sub

End Class
