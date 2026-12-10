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
    ''' </summary>
    Public NotInheritable Class WithholdingTaxBuilder

        Private Sub New()
        End Sub

        Private Shared ReadOnly NotCompensationDeductions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ResultCategory.SSS, ResultCategory.PhilHealth, ResultCategory.PagIbig, ResultCategory.Tax, ResultCategory.Loan}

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
                row.TaxWithheld += t.Tax
            Next

            Dim sorted = report.Rows.OrderBy(Function(r) If(r.LastName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) If(r.FirstName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) r.EmployeeNo).ToList()
            For i = 0 To sorted.Count - 1
                sorted(i).No = i + 1
            Next
            report.Rows = sorted
            Return report
        End Function

        ''' <summary>Idinadagdag ang isang result (isang cutoff) sa row ng empleyado.</summary>
        Public Shared Sub AddResult(row As WithholdingTaxRow, h As PayrollResultModel, lines As IEnumerable(Of PayrollResultLineModel),
                                    deminimisCodes As HashSet(Of String))
            Dim isMwe = h.IsMinimumWage
            Dim taxableDeductions As Decimal = 0D
            Dim mweBasic As Decimal = 0D, mweHolOt As Decimal = 0D, mweOtherFlagged As Decimal = 0D
            Dim nonTax13th As Decimal = 0D, nonTaxDeMinimis As Decimal = 0D, nonTaxOther As Decimal = 0D

            For Each ln In lines
                Dim cat = If(ln.Category, "").Trim().ToUpperInvariant()
                If String.Equals(ln.LineType, ResultLineType.Deduction, StringComparison.OrdinalIgnoreCase) Then
                    If ln.TaxFlag AndAlso Not NotCompensationDeductions.Contains(cat) Then taxableDeductions += ln.Amount
                    Continue For
                End If
                If Not String.Equals(ln.LineType, ResultLineType.Earning, StringComparison.OrdinalIgnoreCase) Then Continue For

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

            If isMwe Then
                ' Ang late/absent ay bawas sa minimum wage; ang taxable ng MWE ay galing lang sa "ibang" taxable na kita.
                row.MweBasic += mweBasic - taxableDeductions
                row.MweHolidayOvertime += mweHolOt
                row.OtherNonTaxable += Math.Max(0D, mweOtherFlagged - h.TaxableIncome)
            Else
                row.Contributions += h.SSSEE + h.SSSMPFEE + h.PhilHealthEE + h.PagIbigEE
            End If
        End Sub

    End Class

End Namespace
