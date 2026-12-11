' File: Modules/Reports/PayrollReports/Services/WithholdingTaxBuilder.vb
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    ''' <summary>
    ''' D15 - PURE LOGIC (walang database, walang UI): Withholding Tax on Compensation kada empleyado,
    ''' para sa isang pay month (BIR 1601-C) o Year to date. Hinahati ang compensation ayon sa linya ng 1601-C:
    '''
    '''   Compensation        = Gross pay - taxable na kaltas (late / absent / LWOP)
    '''   Non-taxable:
    '''     MWE basic         = (MWE) BASIC + RETRO, bawas ang late/absent
    '''     MWE holiday/OT    = (MWE) Overtime + Holiday
    '''     13th month/benefits = Bonus na hindi taxable
    '''     De minimis        = Compensation na hindi taxable at naka-check ang "De minimis"
    '''     Contributions     = SSS (EE + MPF) + PhilHealth + Pag-IBIG ng empleyado (hindi MWE - nasa minimum wage na ito)
    '''     Other non-taxable = iba pang hindi taxable (+ MWE na exempt na Compensation hal. NDIF/COLA)
    '''   Taxable             = tblPayrollResult.TaxableIncome (ang ginamit sa tax)
    '''   Tax withheld        = tblPayrollResult.WithholdingTax
    ''' Ang Difference (Compensation - Non-taxable - Taxable) ay dapat 0; may laman = i-check.
    ''' D14: kasama ang Posted na 13th month (hanggang sa ceiling = non-taxable; ang lampas = taxable).
    ''' D18: + tax kada pay month (TaxByMonth), kabuuan kada cutoff (ByCutoff), 1601-C item 23 (NotSubjectToWithholding)
    '''      at ang mga hati na kailangan ng Alphalist (TaxableBasic, TaxableBonus, MWE Holiday / OT / Night diff).
    ''' </summary>
    Public NotInheritable Class WithholdingTaxBuilder

        Private Sub New()
        End Sub

        Private Shared ReadOnly NotCompensationDeductions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ResultCategory.SSS, ResultCategory.PhilHealth, ResultCategory.PagIbig, ResultCategory.Tax, ResultCategory.Loan}

        ''' <summary>D18 HULA: mga code ng Night Shift Differential (bukod sa may "NIGHT" sa code o description).</summary>
        Private Shared ReadOnly NightDiffCodes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "ND", "NSD", "NDIF", "NDIFF", "NIGHTDIFF"}

        Public Shared Function IsNightDiff(ln As PayrollResultLineModel) As Boolean
            If ln Is Nothing Then Return False
            Dim code = If(ln.Code, "").Trim()
            If NightDiffCodes.Contains(code) Then Return True
            Return code.IndexOf("NIGHT", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   If(ln.Description, "").IndexOf("NIGHT", StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        ''' <summary>Mga pay month na sakop: ang napili lang, o Enero hanggang sa napili (parehong taon) kapag Year to date.</summary>
        Public Shared Function MonthsFor(all As IEnumerable(Of RemittanceMonthModel), selected As RemittanceMonthModel,
                                         yearToDate As Boolean) As List(Of RemittanceMonthModel)
            If selected Is Nothing Then Return New List(Of RemittanceMonthModel)()
            If Not yearToDate Then Return New List(Of RemittanceMonthModel) From {selected}
            Dim year = selected.MonthKey \ 100
            Return If(all, Enumerable.Empty(Of RemittanceMonthModel)()).
                Where(Function(m) m.MonthKey \ 100 = year AndAlso m.MonthKey <= selected.MonthKey).
                OrderBy(Function(m) m.MonthKey).ToList()
        End Function

        Public Shared Function Build(source As WithholdingTaxSource, options As WithholdingTaxOptions) As WithholdingTaxReport
            If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
            If options Is Nothing Then options = New WithholdingTaxOptions()

            Dim report As New WithholdingTaxReport With {
                .Months = source.Months.OrderBy(Function(m) m.MonthKey).ToList(),
                .Company = If(source.Company, New ReportCompanyInfo()),
                .Options = options}

            For Each c In source.Months.SelectMany(Function(m) m.Cutoffs).OrderBy(Function(x) x.CutoffStart).ThenBy(Function(x) x.CycleType)
                If options.IncludeUnposted OrElse c.Status = CutoffStatus.Posted Then
                    report.IncludedCutoffs.Add(c)
                Else
                    report.ExcludedCutoffs.Add(c)
                End If
            Next

            Dim includedIds = New HashSet(Of Integer)(report.IncludedCutoffs.Select(Function(c) c.CutoffID))
            ' D18: cutoff -> pay month (YYYYMM)
            Dim monthOfCutoff As New Dictionary(Of Integer, Integer)()
            For Each m In source.Months
                For Each c In m.Cutoffs
                    monthOfCutoff(c.CutoffID) = m.MonthKey
                Next
            Next
            Dim empById = source.Employees.GroupBy(Function(e) e.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Dim linesByResult = source.Lines.GroupBy(Function(l) l.ResultId).ToDictionary(Function(g) g.Key, Function(g) g.ToList())
            Dim deminimis = If(source.DeminimisCodes, New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))

            For Each g In source.Headers.Where(Function(h) includedIds.Contains(h.CutoffID)).GroupBy(Function(h) h.RecordId)
                Dim first = g.First()
                Dim e As ReportEmployeeInfo = Nothing
                empById.TryGetValue(g.Key, e)

                Dim row As New WithholdingTaxRow With {
                    .RecordId = g.Key,
                    .EmployeeNo = first.EmployeeNo,
                    .CutoffCount = g.Count(),
                    .IsMinimumWage = g.Any(Function(h) h.IsMinimumWage)}
                If e IsNot Nothing Then
                    row.LastName = e.LastName
                    row.FirstName = e.FirstName
                    row.MiddleName = e.MiddleName
                    row.Suffix = e.Suffix
                    row.Tin = If(e.TIN, "").Trim()
                    row.DepartmentName = e.DepartmentName
                Else
                    row.LastName = first.EmployeeName
                End If

                For Each h In g
                    Dim lines As List(Of PayrollResultLineModel) = Nothing
                    If Not linesByResult.TryGetValue(h.ResultId, lines) Then lines = New List(Of PayrollResultLineModel)()
                    AddResult(row, h, lines, deminimis)
                    If h.IsMinimumWage Then row.MweCutoffCount += 1
                    Dim monthKey As Integer = 0
                    monthOfCutoff.TryGetValue(h.CutoffID, monthKey)
                    row.AddTaxInMonth(monthKey, h.WithholdingTax)
                Next

                If row.Compensation <> 0D OrElse row.TaxWithheld <> 0D Then report.Rows.Add(row)
            Next

            ' D14: Posted na 13th month (may sariling Pay Date, hindi bahagi ng cutoff)
            For Each t In source.ThirteenthMonth
                Dim id = t.RecordId
                Dim row = report.Rows.FirstOrDefault(Function(x) x.RecordId = id)
                If row Is Nothing Then
                    Dim e As ReportEmployeeInfo = Nothing
                    empById.TryGetValue(id, e)
                    row = New WithholdingTaxRow With {.RecordId = id, .EmployeeNo = t.EmployeeNo, .IsMinimumWage = t.IsMinimumWage,
                                                      .LastName = If(e Is Nothing, t.EmployeeName, e.LastName),
                                                      .FirstName = e?.FirstName, .MiddleName = e?.MiddleName, .Suffix = e?.Suffix,
                                                      .Tin = If(e?.TIN, "").Trim(), .DepartmentName = e?.DepartmentName}
                    report.Rows.Add(row)
                End If
                row.Compensation += t.Amount
                row.ThirteenthMonthBenefits += t.NonTaxable
                row.TaxableCompensation += t.Taxable
                row.TaxableBonus += t.Taxable
                row.TaxWithheld += t.Tax
                row.AddTaxInMonth(t.MonthKey, t.Tax)
            Next

            ' D18: 1601-C item 23 - taxable ng hindi MWE na walang tax na kinaltas sa period (HULA: P250,000 pababa sa taon)
            For Each r In report.Rows
                r.NotSubjectToWithholding = If(Not r.IsMinimumWage AndAlso r.TaxWithheld = 0D AndAlso r.TaxableCompensation > 0D,
                                               r.TaxableCompensation, 0D)
            Next

            BuildByCutoff(report, source.Headers.Where(Function(h) includedIds.Contains(h.CutoffID)).ToList(), source.ThirteenthMonth)

            Dim sorted = report.Rows.OrderBy(Function(r) If(r.LastName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) If(r.FirstName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) r.EmployeeNo).ToList()
            For i = 0 To sorted.Count - 1
                sorted(i).No = i + 1
            Next
            report.Rows = sorted
            Return report
        End Function

        ''' <summary>D18: tax kada cutoff + isang row kada buwan ng 13th month release.</summary>
        Private Shared Sub BuildByCutoff(report As WithholdingTaxReport, included As List(Of PayrollResultModel),
                                         thirteenth As List(Of ThirteenthMonthTaxRow))
            For Each c In report.IncludedCutoffs
                Dim id = c.CutoffID
                Dim hs = included.Where(Function(h) h.CutoffID = id).ToList()
                report.ByCutoff.Add(New WithholdingTaxCutoffRow With {
                    .Label = If(String.IsNullOrWhiteSpace(c.CutoffLabel), c.CycleType, c.CutoffLabel),
                    .PayDate = If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd),
                    .StatusText = c.Status.ToString(),
                    .Employees = hs.Select(Function(h) h.RecordId).Distinct().Count(),
                    .GrossPay = hs.Sum(Function(h) h.GrossPay),
                    .TaxableCompensation = hs.Sum(Function(h) h.TaxableIncome),
                    .TaxWithheld = hs.Sum(Function(h) h.WithholdingTax)})
            Next
            If thirteenth Is Nothing Then Return
            For Each g In thirteenth.GroupBy(Function(t) t.MonthKey).OrderBy(Function(x) x.Key)
                Dim label = "13th Month (Posted release)"
                If g.Key > 0 Then label &= " - " & New Date(g.Key \ 100, g.Key Mod 100, 1).ToString("MMM yyyy", Globalization.CultureInfo.InvariantCulture)
                report.ByCutoff.Add(New WithholdingTaxCutoffRow With {
                    .Label = label,
                    .StatusText = "Posted",
                    .Employees = g.Select(Function(t) t.RecordId).Distinct().Count(),
                    .GrossPay = g.Sum(Function(t) t.Amount),
                    .TaxableCompensation = g.Sum(Function(t) t.Taxable),
                    .TaxWithheld = g.Sum(Function(t) t.Tax)})
            Next
        End Sub

        ''' <summary>Idinadagdag ang isang result (isang cutoff) sa row ng empleyado.</summary>
        Public Shared Sub AddResult(row As WithholdingTaxRow, h As PayrollResultModel, lines As IEnumerable(Of PayrollResultLineModel),
                                    deminimisCodes As HashSet(Of String))
            Dim isMwe = h.IsMinimumWage
            Dim taxableDeductions As Decimal = 0D
            Dim mweBasic As Decimal = 0D, mweHolOt As Decimal = 0D, mweOtherFlagged As Decimal = 0D
            Dim nonTax13th As Decimal = 0D, nonTaxDeMinimis As Decimal = 0D, nonTaxOther As Decimal = 0D
            ' D18
            Dim mweHoliday As Decimal = 0D, mweNightDiff As Decimal = 0D
            Dim taxableBasic As Decimal = 0D, taxableBonus As Decimal = 0D

            For Each ln In lines
                Dim cat = If(ln.Category, "").Trim().ToUpperInvariant()
                If String.Equals(ln.LineType, ResultLineType.Deduction, StringComparison.OrdinalIgnoreCase) Then
                    If ln.TaxFlag AndAlso Not NotCompensationDeductions.Contains(cat) Then taxableDeductions += ln.Amount
                    Continue For
                End If
                If Not String.Equals(ln.LineType, ResultLineType.Earning, StringComparison.OrdinalIgnoreCase) Then Continue For

                ' D18: hati para sa Alphalist (hindi binabago ang mga dating kabuuan)
                If ln.TaxFlag Then
                    If cat = ResultCategory.Bonus Then taxableBonus += ln.Amount
                    If Not isMwe AndAlso (cat = ResultCategory.Basic OrElse RetroPayRules.IsRetroCode(ln.Code)) Then taxableBasic += ln.Amount
                    If isMwe AndAlso cat = ResultCategory.Holiday Then mweHoliday += ln.Amount
                    If isMwe AndAlso cat <> ResultCategory.Basic AndAlso cat <> ResultCategory.Overtime AndAlso cat <> ResultCategory.Holiday AndAlso
                       Not RetroPayRules.IsRetroCode(ln.Code) AndAlso IsNightDiff(ln) Then mweNightDiff += ln.Amount
                End If

                If Not ln.TaxFlag Then
                    If cat = ResultCategory.Bonus Then
                        nonTax13th += ln.Amount
                    ElseIf cat = ResultCategory.Compensation AndAlso deminimisCodes IsNot Nothing AndAlso
                           Not String.IsNullOrWhiteSpace(ln.Code) AndAlso deminimisCodes.Contains(ln.Code.Trim()) Then
                        nonTaxDeMinimis += ln.Amount
                    Else
                        nonTaxOther += ln.Amount
                    End If
                ElseIf isMwe Then
                    If cat = ResultCategory.Basic OrElse RetroPayRules.IsRetroCode(ln.Code) Then
                        mweBasic += ln.Amount
                    ElseIf cat = ResultCategory.Overtime OrElse cat = ResultCategory.Holiday Then
                        mweHolOt += ln.Amount
                    Else
                        mweOtherFlagged += ln.Amount
                    End If
                End If
            Next

            row.Compensation += h.GrossPay - taxableDeductions
            row.ThirteenthMonthBenefits += nonTax13th
            row.DeMinimis += nonTaxDeMinimis
            row.OtherNonTaxable += nonTaxOther
            row.TaxableCompensation += h.TaxableIncome
            row.TaxWithheld += h.WithholdingTax
            row.ContributionsAll += h.SSSEE + h.SSSMPFEE + h.PhilHealthEE + h.PagIbigEE
            row.TaxableBonus += taxableBonus

            If isMwe Then
                ' Ang late/absent ay bawas sa minimum wage; ang taxable ng MWE ay galing lang sa "ibang" taxable na kita.
                ' D18.1: kung mas malaki ang TaxableIncome ng snapshot kaysa sa "ibang" taxable na kita (hal. RETRO na tinaxan
                ' ng lumang build bago ang D15), ang sobra ay galing sa minimum wage / retro: ibawas doon para sundin ang
                ' aktwal na ginawa ng payroll (Difference = 0).
                Dim taxedFromMinimumWage = Math.Max(0D, h.TaxableIncome - mweOtherFlagged)
                row.MweBasic += mweBasic - taxableDeductions - taxedFromMinimumWage
                row.MweHolidayOvertime += mweHolOt
                row.MweHoliday += mweHoliday
                row.MweOvertime += mweHolOt - mweHoliday
                Dim exemptOther = Math.Max(0D, mweOtherFlagged - h.TaxableIncome)
                row.OtherNonTaxable += exemptOther
                row.MweNightDiff += Math.Min(mweNightDiff, exemptOther)
            Else
                row.Contributions += h.SSSEE + h.SSSMPFEE + h.PhilHealthEE + h.PagIbigEE
                row.TaxableBasic += taxableBasic - taxableDeductions
            End If
        End Sub

    End Class

End Namespace
