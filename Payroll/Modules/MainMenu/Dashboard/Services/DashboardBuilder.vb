' ============================================================
' Modules/MainMenu/Dashboard/Services/DashboardBuilder.vb   (D19 Dashboard)
' ============================================================
' PURE LOGIC (walang database, walang UI) - may DashboardTests sa Payroll.Tests.
' Ginagawang handa-nang-ipakita (DashboardSnapshot) ang hilaw na data (DashboardSource).
'
' Ang section na walang access ay hindi binubuo (Nothing / blangko), kahit may laman pa ang source.
' ============================================================
Imports System.Globalization
Imports Payroll.Dashboard.Models
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Namespace Dashboard.Services

    Public NotInheritable Class DashboardBuilder

        Private Sub New()
        End Sub

        ''' <summary>Ilang araw bago ang katapusan ng kontrata / probation para lumabas sa "Needs attention".</summary>
        Public Const SoonDays As Integer = 30

        ''' <summary>Kapareho ng EmployeeHeaderPresentation.DefaultProbationMonths (General Settings ang masusunod kapag may laman).</summary>
        Public Const DefaultProbationMonths As Integer = 5

        ''' <summary>Ilang buwan ang chart (kasama ang kasalukuyang buwan).</summary>
        Public Const ChartMonths As Integer = 12

        ' =============================================
        ' BUILD
        ' =============================================

        Public Shared Function Build(src As DashboardSource) As DashboardSnapshot
            Dim access = If(src.Access, New DashboardAccess())
            Dim today = src.Today.Date
            Dim snap As New DashboardSnapshot With {.Access = access}

            For Each kv As KeyValuePair(Of String, String) In src.Errors
                snap.Errors(kv.Key) = kv.Value
            Next

            If access.Employees AndAlso Not snap.Errors.ContainsKey(DashboardSections.Employees) Then
                snap.Employees = BuildEmployees(src.Employees, today)
            End If

            If access.Payroll AndAlso Not snap.Errors.ContainsKey(DashboardSections.Payroll) Then
                snap.Cutoffs = BuildCutoffs(src.Cutoffs, today)
            End If

            If access.PayrollAmounts AndAlso Not snap.Errors.ContainsKey(DashboardSections.PayrollAmounts) Then
                snap.LastPayroll = BuildLastPayroll(src.PayDates, src.PostedCutoffs)
                snap.PayrollCost = BuildPayrollCost(src.PayDates, src.PostedCutoffs, today)
                snap.Remittance = BuildRemittance(src.PayDates, src.ThirteenthMonthTax, today)
            End If

            If access.Loans AndAlso Not snap.Errors.ContainsKey(DashboardSections.Loans) Then
                snap.Loans = BuildLoans(src.LoanTotals, src.LoanDues, src.Cutoffs, src.PayCycles, today)
            End If

            snap.Attention = BuildAttention(src, snap, today)
            Return snap
        End Function

        ' =============================================
        ' EMPLOYEES
        ' =============================================

        Public Shared Function BuildEmployees(rows As IEnumerable(Of DashboardEmployeeRow), today As Date) As DashboardEmployeesTile
            Dim list = If(rows, Enumerable.Empty(Of DashboardEmployeeRow)()).ToList()
            Dim tile As New DashboardEmployeesTile With {
                .ActiveCount = list.Count,
                .NewThisMonth = list.Where(Function(r) r.DateJoined.HasValue AndAlso
                                                       r.DateJoined.Value.Year = today.Year AndAlso
                                                       r.DateJoined.Value.Month = today.Month).Count()
            }
            tile.ByStatus = GroupCount(list, Function(r) Clean(r.EmployeeStatus, "Not set"))
            tile.ByDepartment = GroupCount(list, Function(r) Clean(r.DepartmentName, "No department"))
            Return tile
        End Function

        Private Shared Function GroupCount(rows As List(Of DashboardEmployeeRow), keyOf As Func(Of DashboardEmployeeRow, String)) As List(Of DashboardCountItem)
            Return rows.GroupBy(keyOf, StringComparer.OrdinalIgnoreCase).
                        Select(Function(g) New DashboardCountItem With {
                            .Name = keyOf(g.First()),
                            .Count = g.Count(),
                            .RecordIds = g.Select(Function(r) r.RecordId).ToList()}).
                        OrderByDescending(Function(i) i.Count).
                        ThenBy(Function(i) i.Name, StringComparer.OrdinalIgnoreCase).
                        ToList()
        End Function

        Private Shared Function Clean(value As String, fallback As String) As String
            Return If(String.IsNullOrWhiteSpace(value), fallback, value.Trim())
        End Function

        ''' <summary>Walang laman o walang kahit isang digit (hal. "N/A", "-", "none") = kulang ang ID.</summary>
        Public Shared Function IsMissingId(value As String) As Boolean
            If String.IsNullOrWhiteSpace(value) Then Return True
            Return Not value.Any(Function(ch) Char.IsDigit(ch))
        End Function

        ''' <summary>Katapusan ng probation: mula DateProbationStart (galing Contractual) o Date Joined, dagdag ang ProbationMonths.</summary>
        Public Shared Function ProbationEnd(row As DashboardEmployeeRow, probationMonths As Integer?) As Date?
            If row Is Nothing OrElse Not row.DateJoined.HasValue Then Return Nothing
            Dim months = If(probationMonths.HasValue AndAlso probationMonths.Value > 0, probationMonths.Value, DefaultProbationMonths)
            Dim start = If(row.DateProbationStart.HasValue, row.DateProbationStart.Value.Date, row.DateJoined.Value.Date)
            Return start.AddMonths(months)
        End Function

        Private Shared Function IsType(row As DashboardEmployeeRow, typeName As String) As Boolean
            Return String.Equals(If(row.EmployeeStatus, "").Trim(), typeName, StringComparison.OrdinalIgnoreCase)
        End Function

        ' =============================================
        ' CUTOFFS
        ' =============================================

        Private Shared Function IsOpen(c As CutoffModel) As Boolean
            Return c.Status = CutoffStatus.Draft OrElse c.Status = CutoffStatus.Processed
        End Function

        ''' <summary>
        ''' Ang kasalukuyang cutoff ng bawat pay cycle: ang pinakamaagang bukas (Draft o Processed) na nagsimula na;
        ''' kapag wala pa, ang pinakamaagang bukas sa hinaharap. Kapareho ng prinsipyo ng CutoffRules.NextToProcess,
        ''' pero kasama ang Processed (hindi pa bayad hangga't hindi Posted).
        ''' </summary>
        Public Shared Function CurrentOpenCutoffs(cutoffs As IEnumerable(Of CutoffModel), today As Date) As List(Of CutoffModel)
            Return If(cutoffs, Enumerable.Empty(Of CutoffModel)()).
                Where(Function(c) IsOpen(c)).
                GroupBy(Function(c) PayCycleChoices.Normalize(c.CycleType), StringComparer.OrdinalIgnoreCase).
                Select(Function(g)
                           Dim started = g.Where(Function(c) c.CutoffStart.Date <= today).OrderBy(Function(c) c.CutoffStart).FirstOrDefault()
                           Return If(started, g.OrderBy(Function(c) c.CutoffStart).First())
                       End Function).
                OrderBy(Function(c) c.CycleType, StringComparer.OrdinalIgnoreCase).
                ToList()
        End Function

        Public Shared Function BuildCutoffs(cutoffs As IEnumerable(Of CutoffModel), today As Date) As DashboardCutoffTile
            Dim all = If(cutoffs, Enumerable.Empty(Of CutoffModel)()).ToList()
            Dim tile As New DashboardCutoffTile()

            For Each c As CutoffModel In CurrentOpenCutoffs(all, today)
                tile.Lines.Add(New DashboardCutoffLine With {
                    .CutoffId = c.CutoffID,
                    .CycleType = PayCycleChoices.Normalize(c.CycleType),
                    .Label = If(String.IsNullOrWhiteSpace(c.CutoffLabel), c.DisplayLabel, c.CutoffLabel),
                    .Status = c.Status,
                    .PayDate = c.PayDate,
                    .DeadlineText = CutoffRules.DeadlineText(c.PayDate, today),
                    .State = CutoffRules.DeadlineState(c.PayDate, today)})
            Next

            tile.ProcessedNotPosted = all.Where(Function(c) c.Status = CutoffStatus.Processed).
                                          OrderBy(Function(c) c.CutoffStart).ToList()
            Return tile
        End Function

        ' =============================================
        ' PAYROLL AMOUNTS
        ' =============================================

        Public Shared Function MonthKeyOf(d As Date) As Integer
            Return d.Year * 100 + d.Month
        End Function

        Public Shared Function MonthLabel(monthKey As Integer) As String
            Return New Date(monthKey \ 100, monthKey Mod 100, 1).ToString("MMM yy", CultureInfo.InvariantCulture)
        End Function

        Public Shared Function BuildLastPayroll(payDates As IEnumerable(Of DashboardPayDateRow), postedCutoffs As IEnumerable(Of CutoffModel)) As DashboardPayrollTile
            Dim ordered = If(payDates, Enumerable.Empty(Of DashboardPayDateRow)()).OrderByDescending(Function(p) p.PayDate).ToList()
            If ordered.Count = 0 Then Return Nothing

            Dim last = ordered(0)
            Dim tile As New DashboardPayrollTile With {
                .PayDate = last.PayDate,
                .Headcount = last.Headcount,
                .Gross = last.Gross,
                .Net = last.Net,
                .Tax = last.Tax,
                .EmployeeShare = last.EmployeeShare,
                .EmployerShare = last.EmployerShare,
                .CutoffIds = If(postedCutoffs, Enumerable.Empty(Of CutoffModel)()).
                                Where(Function(c) c.PayDate.HasValue AndAlso c.PayDate.Value.Date = last.PayDate.Date).
                                Select(Function(c) c.CutoffID).Distinct().ToList()
            }

            If ordered.Count > 1 AndAlso ordered(1).Gross <> 0D Then
                tile.GrossChangePercent = Math.Round((last.Gross - ordered(1).Gross) / ordered(1).Gross * 100D, 1)
            End If
            Return tile
        End Function

        ''' <summary>
        ''' Mga buwang ipapakita: hanggang ChartMonths, nagtatapos sa kasalukuyang buwan (o sa pinakahuling buwang may data
        ''' kung mas huli), at hindi bago ang unang buwang may data. Walang data = walang buwan.
        ''' </summary>
        Public Shared Function ChartMonthKeys(dataKeys As IEnumerable(Of Integer), today As Date) As List(Of Integer)
            Dim keys = If(dataKeys, Enumerable.Empty(Of Integer)()).Distinct().ToList()
            If keys.Count = 0 Then Return New List(Of Integer)()

            Dim lastMonth = New Date(today.Year, today.Month, 1)
            Dim maxKey = keys.Max()
            If maxKey > MonthKeyOf(lastMonth) Then lastMonth = New Date(maxKey \ 100, maxKey Mod 100, 1)

            Dim firstMonth = lastMonth.AddMonths(-(ChartMonths - 1))
            Dim minKey = keys.Min()
            Dim firstData = New Date(minKey \ 100, minKey Mod 100, 1)
            If firstData > firstMonth Then firstMonth = firstData

            Dim result As New List(Of Integer)()
            Dim m = firstMonth
            While m <= lastMonth
                result.Add(MonthKeyOf(m))
                m = m.AddMonths(1)
            End While
            Return result
        End Function

        Public Shared Function BuildPayrollCost(payDates As IEnumerable(Of DashboardPayDateRow), postedCutoffs As IEnumerable(Of CutoffModel), today As Date) As List(Of DashboardCostPoint)
            Dim rows = If(payDates, Enumerable.Empty(Of DashboardPayDateRow)()).ToList()
            Dim cutoffs = If(postedCutoffs, Enumerable.Empty(Of CutoffModel)()).Where(Function(c) c.PayDate.HasValue).ToList()
            Dim result As New List(Of DashboardCostPoint)()

            For Each key As Integer In ChartMonthKeys(rows.Select(Function(r) MonthKeyOf(r.PayDate)), today)
                Dim k = key
                Dim inMonth = rows.Where(Function(r) MonthKeyOf(r.PayDate) = k).ToList()
                result.Add(New DashboardCostPoint With {
                    .MonthKey = k,
                    .Label = MonthLabel(k),
                    .Gross = inMonth.Sum(Function(r) r.Gross),
                    .Net = inMonth.Sum(Function(r) r.Net),
                    .EmployerShare = inMonth.Sum(Function(r) r.EmployerShare),
                    .CutoffIds = cutoffs.Where(Function(c) MonthKeyOf(c.PayDate.Value) = k).
                                         Select(Function(c) c.CutoffID).Distinct().ToList()})
            Next
            Return result
        End Function

        Public Shared Function BuildRemittance(payDates As IEnumerable(Of DashboardPayDateRow), thirteenthTax As IEnumerable(Of DashboardMonthAmountRow), today As Date) As List(Of DashboardRemittancePoint)
            Dim rows = If(payDates, Enumerable.Empty(Of DashboardPayDateRow)()).ToList()
            Dim extraTax = If(thirteenthTax, Enumerable.Empty(Of DashboardMonthAmountRow)()).ToList()
            Dim result As New List(Of DashboardRemittancePoint)()

            ' Ang buwan ng 13th month lang (walang payroll) ay hindi nagdadagdag ng bagong buwan sa chart.
            For Each key As Integer In ChartMonthKeys(rows.Select(Function(r) MonthKeyOf(r.PayDate)), today)
                Dim k = key
                Dim inMonth = rows.Where(Function(r) MonthKeyOf(r.PayDate) = k).ToList()
                result.Add(New DashboardRemittancePoint With {
                    .MonthKey = k,
                    .Label = MonthLabel(k),
                    .Sss = inMonth.Sum(Function(r) r.SssEE + r.SssER),
                    .PhilHealth = inMonth.Sum(Function(r) r.PhilHealthEE + r.PhilHealthER),
                    .PagIbig = inMonth.Sum(Function(r) r.PagIbigEE + r.PagIbigER),
                    .Tax = inMonth.Sum(Function(r) r.Tax) + extraTax.Where(Function(t) t.MonthKey = k).Sum(Function(t) t.Amount)})
            Next
            Return result
        End Function

        ' =============================================
        ' LOANS
        ' =============================================

        Public Shared Function BuildLoans(totals As DashboardLoanTotals, dues As IEnumerable(Of DashboardLoanDueRow),
                                          cutoffs As IEnumerable(Of CutoffModel), payCycles As IEnumerable(Of PayCycleModel),
                                          today As Date) As DashboardLoansTile
            Dim t = If(totals, New DashboardLoanTotals())
            Dim tile As New DashboardLoansTile With {.ActiveLoans = t.ActiveLoans, .Employees = t.Employees, .Balance = t.Balance}

            Dim allCutoffs = If(cutoffs, Enumerable.Empty(Of CutoffModel)()).ToList()
            Dim cycles = If(payCycles, Enumerable.Empty(Of PayCycleModel)()).ToList()
            Dim dueList = If(dues, Enumerable.Empty(Of DashboardLoanDueRow)()).ToList()
            Dim texts As New List(Of String)()
            Dim overdueLoans As New HashSet(Of Integer)()
            Dim overdueEmployees As New HashSet(Of Integer)()

            For Each c As CutoffModel In CurrentOpenCutoffs(allCutoffs, today)
                Dim cycleKey = PayCycleChoices.Normalize(c.CycleType)
                Dim payCycle = cycles.FirstOrDefault(Function(p) String.Equals(PayCycleChoices.Normalize(p.PayCycleType), cycleKey, StringComparison.OrdinalIgnoreCase))
                Dim w = LoanDueRules.Window(c, allCutoffs, payCycle)

                Dim mine = dueList.Where(Function(d) String.Equals(PayCycleChoices.Normalize(d.PayCycle), cycleKey, StringComparison.OrdinalIgnoreCase)).ToList()
                Dim dueNow = mine.Where(Function(d) d.ScheduledDate.Date > w.LowerBound.Date AndAlso d.ScheduledDate.Date <= w.UpperBound.Date).ToList()
                tile.DueNext += dueNow.Sum(Function(d) d.Balance)
                texts.Add($"{cycleKey} {w.UpperBound.ToString("MMM d", CultureInfo.InvariantCulture)}")

                For Each d As DashboardLoanDueRow In mine.Where(Function(x) x.ScheduledDate.Date <= w.LowerBound.Date)
                    overdueLoans.Add(d.EmployeeLoanId)
                    overdueEmployees.Add(d.EmployeeRecordId)
                Next
            Next

            tile.DueNextText = String.Join(", ", texts)
            tile.OverdueLoanCount = overdueLoans.Count
            tile.OverdueRecordIds = overdueEmployees.OrderBy(Function(i) i).ToList()
            Return tile
        End Function

        ' =============================================
        ' NEEDS ATTENTION
        ' =============================================

        Public Shared Function BuildAttention(src As DashboardSource, snap As DashboardSnapshot, today As Date) As List(Of DashboardAttentionItem)
            Dim items As New List(Of DashboardAttentionItem)()
            Dim access = snap.Access

            ' ---------- Payroll ----------
            If snap.Cutoffs IsNot Nothing Then
                For Each c As CutoffModel In snap.Cutoffs.ProcessedNotPosted
                    Dim state = CutoffRules.DeadlineState(c.PayDate, today)
                    Dim sev = If(state = CutoffDeadlineState.Overdue OrElse state = CutoffDeadlineState.DueToday,
                                 DashboardSeverity.Critical, DashboardSeverity.Warning)
                    items.Add(New DashboardAttentionItem With {
                        .Severity = sev, .Area = "Payroll",
                        .Text = $"{LabelOf(c)} ({PayCycleChoices.Normalize(c.CycleType)}) is Processed but not Posted - {CutoffRules.DeadlineText(c.PayDate, today)}",
                        .Target = New DashboardTarget With {.Kind = DashboardTargetKind.PayrollOutput, .CutoffIds = New List(Of Integer) From {c.CutoffID}}})
                Next

                For Each line As DashboardCutoffLine In snap.Cutoffs.Lines.Where(Function(l) l.Status = CutoffStatus.Draft AndAlso
                                                                    (l.State = CutoffDeadlineState.Overdue OrElse l.State = CutoffDeadlineState.DueToday))
                    items.Add(New DashboardAttentionItem With {
                        .Severity = DashboardSeverity.Critical, .Area = "Payroll",
                        .Text = $"{line.Label} ({line.CycleType}) is not processed yet - {line.DeadlineText}",
                        .Target = DashboardTarget.Open(DashboardTargetKind.PayrollInput)})
                Next
            End If

            ' ---------- Employees ----------
            If snap.Employees IsNot Nothing Then
                Dim emps = If(src.Employees, New List(Of DashboardEmployeeRow)())

                AddEmployees(items, DashboardSeverity.Critical, "No Date Joined or Pay Cycle (not included in payroll)",
                             emps.Where(Function(e) Not e.DateJoined.HasValue OrElse String.IsNullOrWhiteSpace(e.PayCycle)))

                AddEmployees(items, DashboardSeverity.Warning, "No TIN", emps.Where(Function(e) IsMissingId(e.TIN)))
                AddEmployees(items, DashboardSeverity.Warning, "No SSS No.", emps.Where(Function(e) IsMissingId(e.SSSNo)))
                AddEmployees(items, DashboardSeverity.Warning, "No PhilHealth No.", emps.Where(Function(e) IsMissingId(e.PhilHealthNo)))
                AddEmployees(items, DashboardSeverity.Warning, "No Pag-IBIG No.", emps.Where(Function(e) IsMissingId(e.PagIBIGNo)))

                Dim contractual = emps.Where(Function(e) IsType(e, "Contractual") AndAlso e.ContractEndDate.HasValue).ToList()
                AddEmployees(items, DashboardSeverity.Critical, "Contract already ended (still active)",
                             contractual.Where(Function(e) e.ContractEndDate.Value.Date < today))
                AddEmployees(items, DashboardSeverity.Warning, $"Contract ends within {SoonDays} days",
                             contractual.Where(Function(e) e.ContractEndDate.Value.Date >= today AndAlso
                                                           e.ContractEndDate.Value.Date <= today.AddDays(SoonDays)))

                Dim probationary = emps.Where(Function(e) IsType(e, "Probationary") AndAlso e.DateJoined.HasValue).
                                        Select(Function(e) New With {.Row = e, .DueDate = ProbationEnd(e, src.ProbationMonths).Value}).ToList()
                AddEmployees(items, DashboardSeverity.Critical, "Probation ended - regularization overdue",
                             probationary.Where(Function(p) p.DueDate < today).Select(Function(p) p.Row))
                AddEmployees(items, DashboardSeverity.Warning, $"Probation ends within {SoonDays} days",
                             probationary.Where(Function(p) p.DueDate >= today AndAlso p.DueDate <= today.AddDays(SoonDays)).Select(Function(p) p.Row))

                If access.Salary Then
                    Dim mismatch As New List(Of DashboardEmployeeRow)()
                    Dim below As New List(Of DashboardEmployeeRow)()
                    For Each e As DashboardEmployeeRow In emps
                        Dim rate = MinimumWageRules.RateOn(src.MinimumWages, e.WageArea, today)
                        Dim cmp = MinimumWageRules.Compare(e.DailyRate, rate)
                        If cmp = WageComparison.BelowMinimum Then below.Add(e)
                        Dim suggested = MinimumWageRules.SuggestedMwe(cmp)
                        If suggested.HasValue AndAlso suggested.Value <> e.MinimumWage Then mismatch.Add(e)
                    Next
                    AddEmployees(items, DashboardSeverity.Critical, "Daily rate is below the minimum wage", below)
                    AddEmployees(items, DashboardSeverity.Warning, "Minimum Wage Earner flag doesn't match the rate", mismatch)
                End If
            End If

            ' ---------- Loans ----------
            If snap.Loans IsNot Nothing AndAlso snap.Loans.OverdueLoanCount > 0 Then
                items.Add(New DashboardAttentionItem With {
                    .Severity = DashboardSeverity.Warning, .Area = "Loans",
                    .Text = "Loans with unpaid installments from earlier paydays (not deducted automatically)",
                    .Count = snap.Loans.OverdueLoanCount,
                    .Target = New DashboardTarget With {.Kind = DashboardTargetKind.Loans, .RecordIds = snap.Loans.OverdueRecordIds}})
            End If

            ' ---------- Section na hindi nakuha ----------
            For Each kv As KeyValuePair(Of String, String) In snap.Errors
                items.Add(New DashboardAttentionItem With {
                    .Severity = DashboardSeverity.Critical, .Area = kv.Key,
                    .Text = $"Couldn't load this section: {kv.Value}",
                    .Target = DashboardTarget.Open(DashboardTargetKind.None)})
            Next

            Dim sorted = items.OrderByDescending(Function(i) i.Severity).
                               ThenBy(Function(i) AreaOrder(i.Area)).
                               ToList()

            If sorted.Count = 0 AndAlso (access.Employees OrElse access.Payroll OrElse access.Loans) Then
                sorted.Add(New DashboardAttentionItem With {
                    .Severity = DashboardSeverity.Info, .Area = "",
                    .Text = "All good - nothing needs attention right now.",
                    .Target = DashboardTarget.Open(DashboardTargetKind.None)})
            End If
            Return sorted
        End Function

        Private Shared Sub AddEmployees(items As List(Of DashboardAttentionItem), severity As DashboardSeverity, text As String,
                                        rows As IEnumerable(Of DashboardEmployeeRow))
            Dim ids = rows.Select(Function(r) r.RecordId).Distinct().ToList()
            If ids.Count = 0 Then Return
            items.Add(New DashboardAttentionItem With {
                .Severity = severity, .Area = "Employees", .Text = text, .Count = ids.Count,
                .Target = New DashboardTarget With {.Kind = DashboardTargetKind.Employees, .RecordIds = ids,
                                                    .Caption = $"{text} ({ids.Count})"}})
        End Sub

        Private Shared Function AreaOrder(area As String) As Integer
            Select Case area
                Case "Payroll" : Return 0
                Case "Employees" : Return 1
                Case "Loans" : Return 2
                Case Else : Return 3
            End Select
        End Function

        Private Shared Function LabelOf(c As CutoffModel) As String
            Return If(String.IsNullOrWhiteSpace(c.CutoffLabel), c.DisplayLabel, c.CutoffLabel)
        End Function

    End Class

End Namespace
