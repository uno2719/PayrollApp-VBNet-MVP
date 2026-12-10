' File: Modules/Reports/PayrollReports/Services/RemittanceBuilder.vb
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    ''' <summary>
    ''' PURE LOGIC (walang database, walang UI): Remittance Summary ng isang PAY MONTH.
    ''' Pinagsasama ang lahat ng cutoff ng buwan (Semi-Monthly at Daily) kada empleyado:
    '''   SSS        : EE, ER, ECC, MPF EE, MPF ER       (may laman lang)
    '''   PhilHealth : EE, ER
    '''   Pag-IBIG   : EE, ER
    '''   Tax        : Gross, Non-taxable, Taxable, Tax withheld (lahat ng may sahod sa buwan - pang-1601-C)
    ''' Pay month = buwan ng Pay Date (o Cutoff End kung walang Pay Date) - kapareho ng PayrollComputationRules.PayMonthKey,
    ''' kaya tugma sa Deduction Schedule (SSS sa dulo ng buwan, PhilHealth/Pag-IBIG sa 15th).
    ''' </summary>
    Public NotInheritable Class RemittanceBuilder

        Private Sub New()
        End Sub

        ''' <summary>YYYYMM ng pay month (parehong patakaran ng PayrollComputationRules.PayMonthKey).</summary>
        Public Shared Function PayMonthKey(c As CutoffModel) As Integer
            Dim d = If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd)
            Return d.Year * 100 + d.Month
        End Function

        ''' <summary>
        ''' Mga pay month para sa dropdown (pinakabago ang una). withResults = Processed/Posted na may results;
        ''' drafts = Draft na cutoffs (babala lang: "not processed"). Ang buwan na puro Draft ay hindi isinasama.
        ''' </summary>
        Public Shared Function BuildMonths(withResults As IEnumerable(Of CutoffModel), drafts As IEnumerable(Of CutoffModel)) As List(Of RemittanceMonthModel)
            Dim draftList = If(drafts, Enumerable.Empty(Of CutoffModel)()).ToList()
            Return If(withResults, Enumerable.Empty(Of CutoffModel)()).
                GroupBy(Function(c) PayMonthKey(c)).
                OrderByDescending(Function(g) g.Key).
                Select(Function(g) New RemittanceMonthModel With {
                    .MonthKey = g.Key,
                    .Cutoffs = g.OrderBy(Function(c) c.CutoffStart).ThenBy(Function(c) c.CycleType).ToList(),
                    .DraftCutoffs = draftList.Where(Function(d) PayMonthKey(d) = g.Key).
                        OrderBy(Function(d) d.CutoffStart).ThenBy(Function(d) d.CycleType).ToList()}).
                ToList()
        End Function

        Public Shared Function Build(source As RemittanceSource, options As RemittanceOptions) As RemittanceReport
            If source Is Nothing OrElse source.Month Is Nothing Then Throw New ArgumentNullException(NameOf(source))
            If options Is Nothing Then options = New RemittanceOptions()

            Dim report As New RemittanceReport With {
                .Month = source.Month,
                .Company = If(source.Company, New ReportCompanyInfo()),
                .Options = options}

            For Each c In source.Month.Cutoffs
                If options.IncludeUnposted OrElse c.Status = CutoffStatus.Posted Then
                    report.IncludedCutoffs.Add(c)
                Else
                    report.ExcludedCutoffs.Add(c)
                End If
            Next

            Dim includedIds = New HashSet(Of Integer)(report.IncludedCutoffs.Select(Function(c) c.CutoffID))
            Dim empById = source.Employees.GroupBy(Function(e) e.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())

            Dim perEmployee = source.Headers.
                Where(Function(h) includedIds.Contains(h.CutoffID)).
                GroupBy(Function(h) h.RecordId).ToList()

            For Each g In perEmployee
                Dim e As ReportEmployeeInfo = Nothing
                empById.TryGetValue(g.Key, e)
                Dim first = g.First()
                Dim cnt = g.Count()

                ' SSS
                Dim sss = NewRow(g.Key, first, e, cnt, e?.SSSNo)
                sss.Basis = g.Max(Function(h) h.SSSLookupBase)
                sss.EE = g.Sum(Function(h) h.SSSEE)
                sss.ER = g.Sum(Function(h) h.SSSER)
                sss.ECC = g.Sum(Function(h) h.ECC)
                sss.MpfEE = g.Sum(Function(h) h.SSSMPFEE)
                sss.MpfER = g.Sum(Function(h) h.SSSMPFER)
                If sss.Total <> 0D Then report.Sss.Add(sss)

                ' PhilHealth
                Dim ph = NewRow(g.Key, first, e, cnt, e?.PhilHealthNo)
                ph.Basis = g.Max(Function(h) h.PhilHealthLookupBase)
                ph.EE = g.Sum(Function(h) h.PhilHealthEE)
                ph.ER = g.Sum(Function(h) h.PhilHealthER)
                If ph.Total <> 0D Then report.PhilHealth.Add(ph)

                ' Pag-IBIG
                Dim pi = NewRow(g.Key, first, e, cnt, e?.PagIBIGNo)
                pi.Basis = g.Max(Function(h) h.PagIbigLookupBase)
                pi.EE = g.Sum(Function(h) h.PagIbigEE)
                pi.ER = g.Sum(Function(h) h.PagIbigER)
                If pi.Total <> 0D Then report.PagIbig.Add(pi)

                ' Withholding tax (lahat ng may sahod)
                Dim tx = NewRow(g.Key, first, e, cnt, e?.TIN)
                tx.GrossPay = g.Sum(Function(h) h.GrossPay)
                tx.TaxableIncome = g.Sum(Function(h) h.TaxableIncome)
                tx.WithholdingTax = g.Sum(Function(h) h.WithholdingTax)
                tx.IsMinimumWage = g.Any(Function(h) h.IsMinimumWage)
                ' Contributions ng empleyado (para makita sa Tax sheet kung bakit mas mababa ang Taxable)
                tx.EE = g.Sum(Function(h) h.SSSEE + h.SSSMPFEE + h.PhilHealthEE + h.PagIbigEE)
                If tx.GrossPay <> 0D OrElse tx.WithholdingTax <> 0D Then report.Tax.Add(tx)
            Next

            ' D14: Posted na 13th month -> Tax lang
            For Each t In source.ThirteenthMonth
                Dim id = t.RecordId
                Dim tx = report.Tax.FirstOrDefault(Function(x) x.RecordId = id)
                If tx Is Nothing Then
                    Dim e As ReportEmployeeInfo = Nothing
                    empById.TryGetValue(id, e)
                    tx = NewRow(id, New PayrollResultModel With {.EmployeeNo = t.EmployeeNo, .EmployeeName = t.EmployeeName}, e, 0, e?.TIN)
                    tx.IsMinimumWage = t.IsMinimumWage
                    report.Tax.Add(tx)
                End If
                tx.GrossPay += t.Amount
                tx.TaxableIncome += t.Taxable
                tx.WithholdingTax += t.Tax
            Next

            Sort(report.Sss) : Sort(report.PhilHealth) : Sort(report.PagIbig) : Sort(report.Tax)
            Return report
        End Function

        Private Shared Function NewRow(recordId As Integer, h As PayrollResultModel, e As ReportEmployeeInfo,
                                       cutoffCount As Integer, idNumber As String) As RemittanceRow
            Dim r As New RemittanceRow With {
                .RecordId = recordId,
                .EmployeeNo = h.EmployeeNo,
                .IdNumber = If(idNumber, "").Trim(),
                .CutoffCount = cutoffCount}
            If e IsNot Nothing Then
                r.LastName = e.LastName
                r.FirstName = e.FirstName
                r.MiddleName = e.MiddleName
                r.Suffix = e.Suffix
                r.DepartmentName = e.DepartmentName
            Else
                ' Walang live record (hal. na-delete): gamitin ang snapshot na pangalan sa result
                r.LastName = h.EmployeeName
            End If
            Return r
        End Function

        Private Shared Sub Sort(rows As List(Of RemittanceRow))
            Dim sorted = rows.OrderBy(Function(r) If(r.LastName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) If(r.FirstName, ""), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) r.EmployeeNo).ToList()
            rows.Clear()
            rows.AddRange(sorted)
            For i = 0 To rows.Count - 1
                rows(i).No = i + 1
            Next
        End Sub

    End Class

End Namespace
