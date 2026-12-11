' File: Modules/Reports/PayrollReports/Services/AlphalistBuilder.vb
Imports System.Globalization
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    ''' <summary>
    ''' D18 - PURE LOGIC (walang database, walang UI): Alphalist ng BIR 1604-C para sa isang taon (Enero-Disyembre, ayon sa Pay Date).
    '''   Schedule 1 = Alphalist of Employees (hindi MWE, o MWE na hindi buong taon)
    '''   Schedule 2 = Alphalist of Minimum Wage Earners (MWE sa LAHAT ng cutoff ng taon)
    ''' Batayan: WithholdingTaxBuilder (Year to date ng buong taon), kaya tugma sa Reports > Withholding Tax.
    '''
    '''   7e  Salaries (P250,000 &amp; below): kapag ang kabuuang taxable ng taon ay P250,000 pababa, doon ito inililipat (exempt).
    '''   7g  Basic salary (net of contributions) = taxable BASIC + RETRO - late/absent - SSS/PhilHealth/Pag-IBIG
    '''   7h  13th month / benefits na lampas sa ceiling (taxable Bonus + taxable 13th month)
    '''   7i  ang natitirang taxable (allowance, OT, holiday ng hindi MWE, atbp.)
    '''   14  Tax due = annual tax table (Settings > Income Tax Table > Yearly; kung wala: TRAIN 2023 na naka-built in)
    '''   15b Tax withheld Enero-Nobyembre;  16a/16b = kulang / sobra;  17 = tax withheld as adjusted (= tax due)
    ''' Walang data ng previous employer (blangko ang columns 8-12, 15a).
    ''' </summary>
    Public NotInheritable Class AlphalistBuilder

        Private Sub New()
        End Sub

        ''' <summary>Taxable compensation na P250,000 pababa sa taon = exempt (7e). HULA: TRAIN (2018 pataas).</summary>
        Public Const ExemptThreshold As Decimal = 250000D

        ''' <summary>Annual tax table ng TRAIN (2023 pataas) - gamit lang kapag walang laman ang Yearly table sa Settings.</summary>
        Public Shared Function BuiltInAnnualTable() As List(Of IncomeTaxBracketModel)
            Return New List(Of IncomeTaxBracketModel) From {
                Bracket(0D, 250000D, 0D, 0D),
                Bracket(250000D, 400000D, 15D, 0D),
                Bracket(400000D, 800000D, 20D, 22500D),
                Bracket(800000D, 2000000D, 25D, 102500D),
                Bracket(2000000D, 8000000D, 30D, 402500D),
                Bracket(8000000D, 999999999999D, 35D, 2202500D)}
        End Function

        Private Shared Function Bracket(fromAmt As Decimal, toAmt As Decimal, pct As Decimal, fix As Decimal) As IncomeTaxBracketModel
            Return New IncomeTaxBracketModel With {.EffectiveFrom = #1/1/2023#, .SalaryFrom = fromAmt, .SalaryTo = toAmt,
                                                   .TaxPercentage = pct, .FixTaxAmount = fix, .IsActive = True}
        End Function

        ''' <summary>Tax sa annual table (0 kung walang bracket o 0 pababa ang taxable).</summary>
        Public Shared Function AnnualTax(brackets As IEnumerable(Of IncomeTaxBracketModel), taxable As Decimal) As Decimal
            If taxable <= 0D Then Return 0D
            Dim b = PayrollComputationRules.FindTaxBracket(brackets, taxable)
            Return Math.Max(0D, PayrollComputationRules.TaxFor(b, taxable))
        End Function

        ''' <summary>Employee Status -> code ng 1604-C: R / C / CP / S / P / AL. Blangko kung hindi kilala.</summary>
        Public Shared Function StatusCode(status As String) As String
            Dim s = If(status, "").Trim().ToUpperInvariant()
            If s.Length = 0 Then Return ""
            If s.StartsWith("REGULAR") OrElse s.StartsWith("PERMANENT") Then Return "R"
            If s.StartsWith("PROBATION") Then Return "P"
            If s.StartsWith("CONTRACT") OrElse s.StartsWith("PROJECT") Then Return "CP"
            If s.StartsWith("CASUAL") Then Return "C"
            If s.StartsWith("SEASONAL") Then Return "S"
            If s.StartsWith("APPRENTICE") OrElse s.StartsWith("LEARNER") OrElse s.StartsWith("INTERN") OrElse s.StartsWith("OJT") Then Return "AL"
            Return ""
        End Function

        ''' <summary>
        ''' Petsa at code ng separation sa loob ng taon (Nothing kung nasa trabaho pa sa Dec 31).
        ''' T = resigned / terminated / end of contract; R = retired. Hindi pa naitatala ng app ang TR (transferred) at D (death).
        ''' Ang separation BAGO ang DateJoined (hal. bago ang rehire) ay hindi binibilang.
        ''' </summary>
        Public Shared Function Separation(info As AlphalistEmployeeInfo, year As Integer, ByRef code As String) As Date?
            code = ""
            If info Is Nothing Then Return Nothing
            Dim yStart = New Date(year, 1, 1)
            Dim yEnd = New Date(year, 12, 31)
            Dim joined = If(info.DateJoined, Date.MinValue)
            Dim candidates As New List(Of Tuple(Of Date, String))()
            For Each c In {Tuple.Create(info.DateResigned, "T"), Tuple.Create(info.DateTerminated, "T"),
                           Tuple.Create(info.DateEndOfContract, "T"), Tuple.Create(info.DateRetired, "R")}
                If c.Item1.HasValue AndAlso c.Item1.Value.Date >= yStart AndAlso c.Item1.Value.Date <= yEnd AndAlso
                   c.Item1.Value.Date >= joined.Date Then
                    candidates.Add(Tuple.Create(c.Item1.Value.Date, c.Item2))
                End If
            Next
            If candidates.Count = 0 Then Return Nothing
            Dim first = candidates.OrderBy(Function(x) x.Item1).First()
            code = first.Item2
            Return first.Item1
        End Function

        ''' <summary>Mga pay month ng taon (Enero-Disyembre) mula sa listahan ng Withholding Tax.</summary>
        Public Shared Function MonthsOfYear(all As IEnumerable(Of RemittanceMonthModel), year As Integer) As List(Of RemittanceMonthModel)
            Return If(all, Enumerable.Empty(Of RemittanceMonthModel)()).
                Where(Function(m) m.MonthKey \ 100 = year).OrderBy(Function(m) m.MonthKey).ToList()
        End Function

        Public Shared Function Build(source As AlphalistSource, options As AlphalistOptions) As AlphalistReport
            If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
            If options Is Nothing Then options = New AlphalistOptions With {.Year = source.Year}
            Dim year = If(options.Year > 0, options.Year, source.Year)

            Dim wt = WithholdingTaxBuilder.Build(source.Tax, New WithholdingTaxOptions With {
                .IncludeUnposted = options.IncludeUnposted, .YearToDate = True, .GeneratedBy = options.GeneratedBy})

            Dim report As New AlphalistReport With {
                .Year = year,
                .Company = If(source.Tax.Company, New ReportCompanyInfo()),
                .Options = options,
                .IncludedCutoffs = wt.IncludedCutoffs,
                .ExcludedCutoffs = wt.ExcludedCutoffs}

            ' Tax table: version na umiiral sa Dec 31 ng taon
            Dim table = EffectiveTableRules.RowsFor(If(source.YearlyTaxBrackets, New List(Of IncomeTaxBracketModel)()), New Date(year, 12, 31)).
                Where(Function(b) b.IsActive).ToList()
            If table.Count = 0 Then
                table = BuiltInAnnualTable()
                report.TaxTableSource = "Built-in TRAIN annual table (2023 onwards) - Settings > Income Tax Table > Yearly has no version for " & year
                report.Warnings.Add("No Yearly income tax table effective on Dec 31, " & year & ": used the built-in TRAIN table (2023 onwards). Please check.")
            Else
                report.TaxTableSource = "Settings > Income Tax Table > Yearly (effective " &
                                        table.Max(Function(b) b.EffectiveFrom).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) & ")"
            End If

            ' Mga buwan na walang payroll na isinama
            Dim monthKeys = New HashSet(Of Integer)()
            For Each m In source.Tax.Months
                If m.Cutoffs.Any(Function(c) report.IncludedCutoffs.Any(Function(x) x.CutoffID = c.CutoffID)) Then monthKeys.Add(m.MonthKey)
            Next
            For mo = 1 To 12
                If Not monthKeys.Contains(year * 100 + mo) Then report.MonthsWithoutPayroll.Add(mo)
            Next

            Dim detailById = If(source.Details, New List(Of AlphalistEmployeeInfo)()).
                GroupBy(Function(d) d.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Dim rates = LatestMweRates(source.Tax, New HashSet(Of Integer)(report.IncludedCutoffs.Select(Function(c) c.CutoffID)))

            For Each w In wt.Rows
                Dim info As AlphalistEmployeeInfo = Nothing
                detailById.TryGetValue(w.RecordId, info)
                Dim row = NewRow(w, info, year)
                Dim notes As New List(Of String)()

                If w.IsMweWholePeriod Then
                    FillSchedule2(row, w, rates)
                Else
                    FillSchedule1(row, w)
                    If w.MweCutoffCount > 0 Then notes.Add("MWE in only part of the year (listed in Schedule 1)")
                End If

                row.TaxDue = AnnualTax(table, row.TotalTaxable)
                row.TaxWithheldDecActual = w.TaxInMonth(year * 100 + 12)
                row.TaxWithheldJanNov = w.TaxWithheld - row.TaxWithheldDecActual
                row.SubstitutedFiling = If(Not row.IsMwe AndAlso Not String.IsNullOrEmpty(row.Tin) AndAlso
                                           row.PeriodFrom.HasValue AndAlso row.PeriodFrom.Value = New Date(year, 1, 1) AndAlso
                                           String.IsNullOrEmpty(row.SeparationCode), "Yes", "No")

                If row.MissingTin Then notes.Add("No TIN")
                If String.IsNullOrEmpty(row.StatusCode) Then notes.Add($"Employee status ""{If(info?.EmployeeStatus, "")}"" has no BIR code")
                If Math.Abs(row.GrossCompensation - row.CompensationPerPayroll) >= 0.01D Then
                    notes.Add($"Gross differs from the payroll by {row.CompensationPerPayroll - row.GrossCompensation:N2}")
                End If
                If Math.Abs(row.StillToAdjust) >= 0.01D Then
                    notes.Add(If(row.StillToAdjust > 0D, $"Year-end: {row.StillToAdjust:N2} still to withhold",
                                                         $"Year-end: {-row.StillToAdjust:N2} to refund"))
                End If
                row.Remarks = String.Join("; ", notes)

                If row.IsMwe Then report.Schedule2.Add(row) Else report.Schedule1.Add(row)
            Next

            report.Schedule1 = SortAndNumber(report.Schedule1)
            report.Schedule2 = SortAndNumber(report.Schedule2)

            ' Babala ng buong report
            If report.MonthsWithoutPayroll.Count > 0 Then
                report.Warnings.Add("No payroll included for: " & String.Join(", ", report.MonthsWithoutPayroll.Select(
                    Function(mo) New Date(year, mo, 1).ToString("MMM", CultureInfo.InvariantCulture))) &
                    ". Months before go-live are in C1Pay - add them (as previous employer / opening balance) before filing.")
            End If
            If report.ExcludedCutoffs.Count > 0 Then
                report.Warnings.Add($"{report.ExcludedCutoffs.Count} processed cutoff(s) are not Posted and were not included.")
            End If
            If report.IsDraft Then report.Warnings.Add("Includes cutoffs that are not Posted yet (DRAFT).")
            Dim noTin = report.AllRows.Where(Function(r) r.MissingTin).Count()
            If noTin > 0 Then report.Warnings.Add($"{noTin} employee(s) have no TIN (Employees > Statutory).")
            Dim noStatus = report.AllRows.Where(Function(r) String.IsNullOrEmpty(r.StatusCode)).Count()
            If noStatus > 0 Then report.Warnings.Add($"{noStatus} employee(s) have an Employee Status with no BIR code (R / C / CP / S / P / AL).")
            Dim toAdjust = report.AllRows.Where(Function(r) Math.Abs(r.StillToAdjust) >= 0.01D).Count()
            If toAdjust > 0 Then report.Warnings.Add($"{toAdjust} employee(s) still need a year-end adjustment (see the Year-end Adjustment sheet).")
            Return report
        End Function

        Private Shared Function NewRow(w As WithholdingTaxRow, info As AlphalistEmployeeInfo, year As Integer) As AlphalistRow
            Dim row As New AlphalistRow With {
                .RecordId = w.RecordId,
                .EmployeeNo = w.EmployeeNo,
                .Tin = If(w.Tin, "").Trim(),
                .LastName = w.LastName,
                .FirstName = w.FirstName,
                .MiddleName = w.MiddleName,
                .Suffix = w.Suffix,
                .CompensationPerPayroll = w.Compensation}

            Dim yStart = New Date(year, 1, 1)
            Dim joined = info?.DateJoined
            row.PeriodFrom = If(joined.HasValue AndAlso joined.Value.Date > yStart, joined.Value.Date, yStart)
            Dim code As String = ""
            Dim sep = Separation(info, year, code)
            row.PeriodTo = If(sep.HasValue, sep.Value, New Date(year, 12, 31))
            row.SeparationCode = code
            row.StatusCode = StatusCode(info?.EmployeeStatus)

            Dim citizenship = If(info?.Citizenship, "").Trim()
            If citizenship.Length > 0 AndAlso Not citizenship.StartsWith("FILIPIN", StringComparison.OrdinalIgnoreCase) AndAlso
               Not citizenship.StartsWith("PHILIPPINE", StringComparison.OrdinalIgnoreCase) Then
                row.Nationality = citizenship
            End If
            Return row
        End Function

        ''' <summary>Schedule 1: hindi MWE (o MWE na hindi buong taon - ang MWE na bahagi ay sa 7e).</summary>
        Private Shared Sub FillSchedule1(row As AlphalistRow, w As WithholdingTaxRow)
            row.IsMwe = False
            row.C7b13thMonth = w.ThirteenthMonthBenefits
            row.C7cDeMinimis = w.DeMinimis
            row.C7dContributions = w.Contributions
            row.C7eSalariesAndOther = w.OtherNonTaxable + w.MweBasic + w.MweHolidayOvertime

            Dim taxable = w.TaxableCompensation
            If taxable <= ExemptThreshold Then
                ' P250,000 pababa sa taon: exempt (7e), walang tax due
                row.C7eSalariesAndOther += taxable
                Return
            End If
            Dim bonus = Math.Min(Math.Max(0D, w.TaxableBonus), taxable)
            Dim basic = Math.Min(Math.Max(0D, w.TaxableBasic - w.Contributions), taxable - bonus)
            row.C7h13thMonthExcess = bonus
            row.C7gBasicSalary = basic
            row.C7iSalariesAndOther = taxable - bonus - basic
        End Sub

        ''' <summary>Schedule 2: MWE sa buong taon.</summary>
        Private Shared Sub FillSchedule2(row As AlphalistRow, w As WithholdingTaxRow, rates As Dictionary(Of Integer, PayrollResultModel))
            row.IsMwe = True
            Dim h As PayrollResultModel = Nothing
            If rates.TryGetValue(w.RecordId, h) Then
                Dim factor = CDec(h.DaysInYear.GetValueOrDefault())
                Dim perDay = h.DailyRate.GetValueOrDefault()
                If perDay = 0D AndAlso factor > 0D Then perDay = PayrollComputationRules.Round2(h.BasicSalary.GetValueOrDefault() * 12D / factor)
                row.FactorUsed = factor
                row.SmwPerDay = perDay
                row.SmwPerMonth = If(h.BasicSalary.GetValueOrDefault() > 0D, h.BasicSalary.Value,
                                     If(factor > 0D, PayrollComputationRules.Round2(perDay * factor / 12D), 0D))
                row.SmwPerYear = If(factor > 0D, PayrollComputationRules.Round2(perDay * factor), PayrollComputationRules.Round2(row.SmwPerMonth * 12D))
            End If

            ' 7f: Basic/SMW net of contributions; 7m: contributions
            row.MweContributions = w.ContributionsAll
            row.MweBasic = w.MweBasic - w.ContributionsAll
            row.MweHoliday = w.MweHoliday
            row.MweOvertime = w.MweOvertime
            row.MweNightDiff = w.MweNightDiff
            row.Mwe13thMonth = w.ThirteenthMonthBenefits
            row.MweDeMinimis = w.DeMinimis
            row.MweOtherNonTaxable = w.OtherNonTaxable - w.MweNightDiff + w.Contributions
            Dim taxable = w.TaxableCompensation
            row.Mwe13thMonthExcess = Math.Min(Math.Max(0D, w.TaxableBonus), Math.Max(0D, taxable))
            row.MweTaxableOther = taxable - row.Mwe13thMonthExcess
        End Sub

        ''' <summary>Pinakahuling result (ayon sa Cutoff End) na MWE ng bawat empleyado - pang-SMW per day / month / factor.</summary>
        Private Shared Function LatestMweRates(src As WithholdingTaxSource, includedIds As HashSet(Of Integer)) As Dictionary(Of Integer, PayrollResultModel)
            Dim endOf As New Dictionary(Of Integer, Date)()
            For Each m In src.Months
                For Each c In m.Cutoffs
                    endOf(c.CutoffID) = c.CutoffEnd
                Next
            Next
            Return src.Headers.
                Where(Function(x) x.IsMinimumWage AndAlso includedIds.Contains(x.CutoffID)).
                GroupBy(Function(x) x.RecordId).
                ToDictionary(Function(g) g.Key,
                             Function(g) g.OrderByDescending(Function(x) If(endOf.ContainsKey(x.CutoffID), endOf(x.CutoffID), Date.MinValue)).First())
        End Function

        Private Shared Function SortAndNumber(rows As List(Of AlphalistRow)) As List(Of AlphalistRow)
            Dim sorted = rows.OrderBy(Function(r) If(r.LastName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) If(r.FirstName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) r.EmployeeNo).ToList()
            For i = 0 To sorted.Count - 1
                sorted(i).SeqNo = i + 1
            Next
            Return sorted
        End Function

    End Class

End Namespace
