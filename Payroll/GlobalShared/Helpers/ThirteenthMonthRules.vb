' File: GlobalShared/Helpers/ThirteenthMonthRules.vb
' ============================================================
' D14 13th Month Pay - PURE LOGIC (walang database, walang UI).
'
'   Monthly-rated : Latest Basic / 12 x buwan (partial na buwan = kalendaryong araw / araw ng buwan)
'   Daily-rated   : (BASIC + RETRO ng taon + opening + estimate) / 12
'   Lumipat       : Daily part + Monthly part. Ang Monthly part ay nagsisimula sa araw pagkatapos ng huling
'                   Daily cutoff, kaya walang doble at walang puwang.
'   RETRO         : sa Daily lang (ang Monthly ay latest Basic na ang gamit)
'   LWOP / late   : kabuuan / 12, sa Monthly-rated na cutoffs lang (sa Daily, wala na sa BASIC ang araw na hindi pinasok)
'   90k ceiling   : ang lampas lang ang taxable; kasama ang naka-flag na Bonus at ang naunang release
'   Tax sa lampas : tax(huling cutoff taxable + lampas) - tax(huling cutoff taxable). HULA - kaya may override.
'   Maraming release : (buong taon x % to date) - naibigay na
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class ThirteenthMonthRules

        Private Sub New()
        End Sub

        Public Class Segment
            Public Property IsDaily As Boolean
            Public Property FromDate As Date
            Public Property ToDate As Date
        End Class

        ''' <summary>Buwan mula fromDate hanggang toDate (kasama pareho). Apr 16 - Dec 31 = 8.5</summary>
        Public Shared Function MonthsBetween(fromDate As Date, toDate As Date) As Decimal
            Dim total As Decimal = 0D
            Dim d = fromDate.Date
            While d <= toDate.Date
                Dim monthDays = Date.DaysInMonth(d.Year, d.Month)
                Dim monthEnd = New Date(d.Year, d.Month, monthDays)
                Dim last = If(monthEnd < toDate.Date, monthEnd, toDate.Date)
                total += CDec((last - d).Days + 1) / monthDays
                d = monthEnd.AddDays(1)
            End While
            Return total
        End Function

        ''' <summary>Mga bahagi ng taon na Daily-rated o Monthly-rated ang empleyado.</summary>
        Public Shared Function Timeline(emp As ThirteenthMonthEmployee, history As IEnumerable(Of RateHistoryRow),
                                        payYear As Integer, coverTo As Date, dailyCycles As ISet(Of String),
                                        cutoffs As IEnumerable(Of CutoffModel), monthlySince As Date?) As List(Of Segment)
            Dim result As New List(Of Segment)()
            If Not emp.DateJoined.HasValue Then Return result

            Dim first = New Date(payYear, 1, 1)
            If emp.DateJoined.Value.Date > first Then first = emp.DateJoined.Value.Date
            Dim last = coverTo.Date
            Dim sep = emp.DateSeparated
            If sep.HasValue AndAlso sep.Value < last Then last = sep.Value
            If last < first Then Return result

            If monthlySince.HasValue Then
                Dim ms = monthlySince.Value.Date
                If ms > first Then
                    Dim dailyTo = ms.AddDays(-1)
                    If dailyTo > last Then dailyTo = last
                    result.Add(New Segment With {.IsDaily = True, .FromDate = first, .ToDate = dailyTo})
                End If
                If ms <= last Then result.Add(New Segment With {.IsDaily = False, .FromDate = If(ms > first, ms, first), .ToDate = last})
                Return result
            End If

            Dim rows = If(history, Enumerable.Empty(Of RateHistoryRow)()).
                OrderBy(Function(r) r.EffectiveDate).ThenBy(Function(r) r.RateHistoryId).ToList()
            If rows.Count = 0 Then
                result.Add(New Segment With {.IsDaily = IsDailyCycle(emp.PayCycle, dailyCycles), .FromDate = first, .ToDate = last})
                Return result
            End If

            Dim starts As New List(Of Date) From {first}
            For Each r In rows
                Dim eff = r.EffectiveDate.Date
                If eff > first AndAlso eff <= last AndAlso Not starts.Contains(eff) Then starts.Add(eff)
            Next
            starts.Sort()

            For Each s In starts
                Dim daily = IsDailyCycle(RetroPayRules.RowAsOf(rows, s).PayCycle, dailyCycles)
                Dim prev = result.LastOrDefault()
                If prev IsNot Nothing AndAlso prev.IsDaily = daily Then Continue For

                Dim startDate = s
                If prev IsNot Nothing AndAlso prev.IsDaily AndAlso Not daily Then
                    ' Daily -> Monthly: Daily pa rin hanggang sa dulo ng cutoff na nagsimula bago ang effective date.
                    Dim eff = s
                    Dim open = If(cutoffs, Enumerable.Empty(Of CutoffModel)()).
                        Where(Function(c) IsDailyCycle(c.CycleType, dailyCycles) AndAlso
                                          c.CutoffStart.Date < eff AndAlso c.CutoffEnd.Date >= eff).
                        OrderByDescending(Function(c) c.CutoffEnd).FirstOrDefault()
                    If open IsNot Nothing Then startDate = open.CutoffEnd.Date.AddDays(1)
                End If
                If startDate > last Then Continue For
                If prev IsNot Nothing Then prev.ToDate = startDate.AddDays(-1)
                result.Add(New Segment With {.IsDaily = daily, .FromDate = startDate, .ToDate = last})
            Next
            Return result
        End Function

        Public Shared Function IsDailyCycle(payCycle As String, dailyCycles As ISet(Of String)) As Boolean
            If String.IsNullOrWhiteSpace(payCycle) OrElse dailyCycles Is Nothing Then Return False
            Return dailyCycles.Contains(PayCycleChoices.Normalize(payCycle))
        End Function

        ' =============================================
        ' BUILD: lahat ng empleyado
        ' =============================================

        Public Shared Function Build(src As ThirteenthMonthSource, rel As ThirteenthMonthRelease,
                                     settings As ThirteenthMonthSettings) As List(Of ThirteenthMonthPayRow)
            Dim history = src.RateHistory.ToLookup(Function(r) r.RecordId)
            Dim payroll = src.Payroll.Where(Function(p) p.PayDate.Year = rel.PayYear).ToLookup(Function(p) p.RecordId)
            Dim openings = src.Openings.GroupBy(Function(o) o.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Dim priors = src.Priors.ToLookup(Function(p) p.RecordId)
            Dim existing = src.Existing.GroupBy(Function(x) x.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Dim pending = PendingDailyCutoffs(src, rel)
            Dim result As New List(Of ThirteenthMonthPayRow)()

            For Each emp In src.Employees
                Dim op As ThirteenthMonthOpening = Nothing
                openings.TryGetValue(emp.RecordId, op)
                Dim mine = payroll(emp.RecordId).OrderBy(Function(p) p.PayDate).ToList()

                ' Umalis na bago ang taon at walang kahit anong kinita: hindi na ipinapakita.
                Dim sep = emp.DateSeparated
                If sep.HasValue AndAlso sep.Value < New Date(rel.PayYear, 1, 1) AndAlso mine.Count = 0 AndAlso op Is Nothing Then Continue For
                ' Inactive na walang petsa ng pag-alis at walang payroll: hindi rin.
                If Not emp.IsActive AndAlso Not sep.HasValue AndAlso mine.Count = 0 AndAlso op Is Nothing Then Continue For
                If emp.DateJoined.HasValue AndAlso emp.DateJoined.Value.Date > rel.CoverTo.Date Then Continue For

                Dim row = Gather(emp, history(emp.RecordId).ToList(), mine, op, priors(emp.RecordId), pending, src, rel, settings)

                Dim old As ThirteenthMonthPayRow = Nothing
                If existing.TryGetValue(emp.RecordId, old) Then
                    row.IncludeOverride = old.IncludeOverride
                    row.DailyEstimateOverride = old.DailyEstimateOverride
                    row.TaxOverride = old.TaxOverride
                    row.Remarks = old.Remarks
                    row.RefGross = old.RefGross
                    row.RefLwop = old.RefLwop
                    row.RefTax = old.RefTax
                    row.RefNet = old.RefNet
                End If

                Compute(row, rel, src.TaxBrackets)
                result.Add(row)
            Next

            Return result.OrderBy(Function(r) If(r.EmployeeName, ""), StringComparer.OrdinalIgnoreCase).ThenBy(Function(r) r.EmployeeNo).ToList()
        End Function

        ''' <summary>
        ''' Daily cutoffs ng taon na wala pang payroll: Draft lang, at pagkatapos ng huling na-process
        ''' (kapag wala pang na-process, ang hindi pa natatapos ngayon).
        ''' </summary>
        Private Shared Function PendingDailyCutoffs(src As ThirteenthMonthSource, rel As ThirteenthMonthRelease) As List(Of CutoffModel)
            Dim daily = src.Cutoffs.Where(Function(c) IsDailyCycle(c.CycleType, src.DailyCycles)).ToList()
            Dim done = daily.Where(Function(c) c.Status = CutoffStatus.Processed OrElse c.Status = CutoffStatus.Posted).ToList()
            Dim list = daily.Where(Function(c) c.Status = CutoffStatus.Draft AndAlso PayDateOf(c).Year = rel.PayYear)
            If done.Count > 0 Then
                Dim lastDone = done.Max(Function(c) c.CutoffStart.Date)
                list = list.Where(Function(c) c.CutoffStart.Date > lastDone)
            Else
                list = list.Where(Function(c) c.CutoffEnd.Date >= src.Today.Date)
            End If
            Return list.ToList()
        End Function

        Private Shared Function PayDateOf(c As CutoffModel) As Date
            Return If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).Date
        End Function

        Private Shared Function Gather(emp As ThirteenthMonthEmployee, history As List(Of RateHistoryRow),
                                       payroll As List(Of ThirteenthMonthPayrollRow), op As ThirteenthMonthOpening,
                                       priors As IEnumerable(Of ThirteenthMonthPrior), pending As List(Of CutoffModel),
                                       src As ThirteenthMonthSource, rel As ThirteenthMonthRelease,
                                       settings As ThirteenthMonthSettings) As ThirteenthMonthPayRow
            Dim row As New ThirteenthMonthPayRow With {
                .ReleaseId = rel.ReleaseId, .RecordId = emp.RecordId, .EmployeeNo = emp.EmployeeNo, .EmployeeName = emp.EmployeeName,
                .DepartmentName = emp.DepartmentName, .PayCycle = emp.PayCycle, .IsMinimumWage = emp.MinimumWage,
                .DateJoined = emp.DateJoined, .DateSeparated = emp.DateSeparated}
            Dim warn As New List(Of String)()

            Dim segments = Timeline(emp, history, rel.PayYear, rel.CoverTo, src.DailyCycles, src.Cutoffs, op?.MonthlySince)
            row.ServiceMonths = Math.Round(segments.Sum(Function(s) MonthsBetween(s.FromDate, s.ToDate)), 4)

            ' ---- Monthly ----
            Dim monthly = segments.Where(Function(s) Not s.IsDaily).ToList()
            If monthly.Count > 0 Then
                row.MonthlyFrom = monthly.Min(Function(s) s.FromDate)
                row.MonthlyTo = monthly.Max(Function(s) s.ToDate)
                row.MonthlyMonths = Math.Round(monthly.Sum(Function(s) MonthsBetween(s.FromDate, s.ToDate)), 8)
                Dim upTo = row.MonthlyTo.Value
                Dim basicRow = history.Where(Function(r) Not IsDailyCycle(r.PayCycle, src.DailyCycles) AndAlso
                                                         r.BasicSalary.GetValueOrDefault() > 0D AndAlso r.EffectiveDate.Date <= upTo).
                    OrderBy(Function(r) r.EffectiveDate).ThenBy(Function(r) r.RateHistoryId).LastOrDefault()
                row.LatestBasic = If(basicRow IsNot Nothing, basicRow.BasicSalary.Value, emp.BasicSalary.GetValueOrDefault())
                If row.LatestBasic <= 0D Then warn.Add("No Basic Salary")
            End If

            ' ---- Daily ----
            row.LatestDailyRate = emp.DailyRate.GetValueOrDefault()
            Dim dailyRows = payroll.Where(Function(p) p.RateBasis = CByte(PayRateBasis.DailyRate)).ToList()
            row.DailyActual = dailyRows.Sum(Function(p) p.BasicPay + p.RetroPay)
            row.DailyOpening = If(op Is Nothing, 0D, op.DailyBasic)
            Dim dailySegments = segments.Where(Function(s) s.IsDaily).ToList()

            Dim missing = pending.Where(Function(c) dailySegments.Any(Function(s) c.CutoffStart.Date <= s.ToDate AndAlso c.CutoffEnd.Date >= s.FromDate) AndAlso
                                                    PayCycleChoices.Normalize(c.CycleType) = PayCycleChoices.Normalize(emp.PayCycle)).ToList()
            row.EstimateCount = missing.Count
            If missing.Count > 0 Then
                Dim recent = dailyRows.Where(Function(p) p.BasicPay > 0D).OrderByDescending(Function(p) p.PayDate).
                    Take(Math.Max(1, settings.EstimateCutoffs)).ToList()
                If recent.Count > 0 Then
                    row.DailyEstimateAuto = PayrollComputationRules.Round2(recent.Average(Function(p) p.BasicPay) * missing.Count)
                End If
            End If
            If dailySegments.Count > 0 AndAlso row.DailyActual + row.DailyOpening = 0D Then
                warn.Add("No Daily basic earnings in the app for this year")
            End If

            ' ---- Uri ----
            Dim hasDaily = dailySegments.Count > 0 OrElse row.DailyActual + row.DailyOpening > 0D
            Dim hasMonthly = row.MonthlyMonths > 0D
            row.RateType = If(hasDaily AndAlso hasMonthly, ThirteenthMonthRateType.Mixed,
                              If(hasDaily, ThirteenthMonthRateType.Daily, ThirteenthMonthRateType.Monthly))

            ' Na-regularize sa taon pero walang makitang Daily na bahagi: baka lumipat bago pa ang app.
            If Not hasDaily AndAlso emp.DateRegularization.HasValue AndAlso emp.DateRegularization.Value.Year = rel.PayYear AndAlso
               emp.DateJoined.HasValue AndAlso emp.DateRegularization.Value.Date > emp.DateJoined.Value.Date Then
                warn.Add($"Regularized {emp.DateRegularization.Value.ToString("MM/dd/yyyy", Globalization.CultureInfo.InvariantCulture)}: if Daily-rated before that, add it in Opening (Monthly Since + Daily Basic)")
            End If

            ' ---- LWOP / late (Monthly-rated na cutoffs lang) ----
            Dim basicRows = payroll.Where(Function(p) p.RateBasis <> CByte(PayRateBasis.DailyRate)).ToList()
            row.LwopTotal = basicRows.Sum(Function(p) p.Lwop) + If(op Is Nothing, 0D, op.Lwop)
            row.LateTotal = basicRows.Sum(Function(p) p.Late) + If(op Is Nothing, 0D, op.Late)

            ' ---- Naibigay na / 90k ----
            row.PriorGross = priors.Sum(Function(p) p.Gross) + If(op Is Nothing, 0D, op.Paid13th)
            row.PriorLwop = priors.Sum(Function(p) p.Lwop)
            row.PriorLate = priors.Sum(Function(p) p.Late)
            row.OtherBenefits = payroll.Sum(Function(p) p.Benefits) + If(op Is Nothing, 0D, op.OtherBenefits)

            ' ---- Batayan ng tax ----
            Dim lastPay = payroll.OrderBy(Function(p) p.PayDate).ThenBy(Function(p) p.CutoffStart).LastOrDefault()
            If lastPay IsNot Nothing Then
                row.TaxBaseCycle = lastPay.PayCycle
                row.TaxBase = lastPay.TaxableIncome
                row.TaxBaseDays = lastPay.DaysWorked
            Else
                row.TaxBaseCycle = emp.PayCycle
            End If

            For Each p In payroll
                row.AddToMonth(p.PayDate.Month, p.BasicPay + p.RetroPay)
            Next

            row.AutoExcludeReason = ExcludeReason(emp, row, settings)
            row.SourceWarning = String.Join("; ", warn)
            Return row
        End Function

        Private Shared Function ExcludeReason(emp As ThirteenthMonthEmployee, row As ThirteenthMonthPayRow,
                                              settings As ThirteenthMonthSettings) As String
            If Not emp.DateJoined.HasValue Then Return "No Date Joined"
            If emp.DateSeparated.HasValue Then
                Return "Separated " & emp.DateSeparated.Value.ToString("MM/dd/yyyy", Globalization.CultureInfo.InvariantCulture) & " (final pay)"
            End If
            If Not emp.PayrollFlag Then Return "Include in Payroll is off"
            If row.ServiceMonths < settings.MinServiceMonths Then
                Return $"Less than {settings.MinServiceMonths:0.##} month(s) of service ({row.ServiceMonths:0.##})"
            End If
            Return ""
        End Function

        ' =============================================
        ' COMPUTE: isang row (tinatawag din kapag nag-edit ang user)
        ' =============================================

        Public Shared Sub Compute(row As ThirteenthMonthPayRow, rel As ThirteenthMonthRelease,
                                  brackets As IDictionary(Of String, List(Of IncomeTaxBracketModel)))
            Dim warn As New List(Of String)()

            row.MonthlyPart = PayrollComputationRules.Round2(row.LatestBasic / 12D * row.MonthlyMonths)
            row.DailyPart = PayrollComputationRules.Round2(row.DailyTotal / 12D)
            row.FullAmount = row.MonthlyPart + row.DailyPart
            row.IsIncluded = If(row.IncludeOverride, String.IsNullOrEmpty(row.AutoExcludeReason))

            row.Gross = 0D
            row.Lwop = 0D
            row.Late = 0D
            row.NonTaxable = 0D
            row.Taxable = 0D
            row.TaxAuto = 0D
            row.Tax = 0D
            row.NetPay = 0D

            If row.IsIncluded Then
                Dim pct = rel.PercentToDate / 100D
                Dim lwopShare = If(rel.DeductLwop, PayrollComputationRules.Round2(row.LwopTotal / 12D), 0D)
                Dim lateShare = If(rel.DeductLate, PayrollComputationRules.Round2(row.LateTotal / 12D), 0D)

                Dim due = PayrollComputationRules.Round2(row.FullAmount * pct) - row.PriorGross
                If due < 0D Then
                    warn.Add($"Already given {row.PriorGross:N2}, more than what is due")
                    due = 0D
                End If
                row.Gross = due
                row.Lwop = Math.Max(0D, PayrollComputationRules.Round2(lwopShare * pct) - row.PriorLwop)
                row.Late = Math.Max(0D, PayrollComputationRules.Round2(lateShare * pct) - row.PriorLate)

                ' 90k: sabay na binibilang ang ibang benefits at ang naunang release.
                Dim benefit = Math.Max(0D, row.Benefit)
                Dim used = row.OtherBenefits + row.PriorGross - row.PriorLwop - row.PriorLate
                Dim over = Math.Max(0D, used + benefit - rel.Ceiling) - Math.Max(0D, used - rel.Ceiling)
                row.Taxable = over
                row.NonTaxable = row.Benefit - over

                If over > 0D Then
                    Dim note As String = Nothing
                    row.TaxAuto = TaxOnExcess(row, over, brackets, note)
                    If Not row.TaxOverride.HasValue AndAlso note IsNot Nothing Then warn.Add(note)
                End If
                row.Tax = If(row.TaxOverride, row.TaxAuto)
                row.NetPay = row.Benefit - row.Tax
                If row.NetPay <= 0D Then warn.Add("Net is zero or negative")
            End If

            row.AmountWarning = String.Join("; ", warn)
        End Sub

        ''' <summary>tax(base + lampas) - tax(base). Ang tax table ng pay cycle na "Daily" ay kada araw.</summary>
        Public Shared Function TaxOnExcess(row As ThirteenthMonthPayRow, excess As Decimal,
                                           brackets As IDictionary(Of String, List(Of IncomeTaxBracketModel)),
                                           ByRef note As String) As Decimal
            note = Nothing
            Dim key = PayCycleChoices.Normalize(row.TaxBaseCycle)
            Dim rows As List(Of IncomeTaxBracketModel) = Nothing
            If brackets Is Nothing OrElse String.IsNullOrEmpty(key) OrElse Not brackets.TryGetValue(key, rows) OrElse rows.Count = 0 Then
                note = $"Over the ceiling by {excess:N2} but there is no tax table - enter the tax"
                Return 0D
            End If

            Dim days As Decimal = 1D
            If String.Equals(key, "Daily", StringComparison.OrdinalIgnoreCase) Then
                If row.TaxBaseDays.GetValueOrDefault() <= 0D Then
                    note = $"Over the ceiling by {excess:N2} but there are no days worked to base the tax on - enter the tax"
                    Return 0D
                End If
                days = row.TaxBaseDays.Value
            End If

            Dim taxBase = row.TaxBase / days
            Dim withExcess = (row.TaxBase + excess) / days
            Dim t1 = PayrollComputationRules.TaxFor(PayrollComputationRules.FindTaxBracket(rows, taxBase), taxBase)
            Dim t2 = PayrollComputationRules.TaxFor(PayrollComputationRules.FindTaxBracket(rows, withExcess), withExcess)
            Return Math.Max(0D, PayrollComputationRules.Round2((t2 - t1) * days))
        End Function

        ' =============================================
        ' COMPARE sa Excel ng Accounting
        ' =============================================

        ''' <summary>
        ''' Paliwanag ng pagkakaiba. Monthly: ilang buwan ang katumbas ng Excel. Daily: ilang araw ng trabaho
        ''' (walang BASIC sa app ang 2026, kaya "makatuwiran ba" lang ang masasabi).
        ''' </summary>
        Public Shared Function CompareText(row As ThirteenthMonthPayRow) As String
            If Not row.RefGross.HasValue Then Return ""
            Dim ref = row.RefGross.Value
            If Math.Abs(row.FullAmount - ref) < 1D Then Return "Match"

            If row.RateType = ThirteenthMonthRateType.Monthly AndAlso row.LatestBasic > 0D Then
                Return $"Excel = {ref * 12D / row.LatestBasic:0.##} months, app = {row.MonthlyMonths:0.##}"
            End If
            If row.RateType = ThirteenthMonthRateType.Daily AndAlso row.LatestDailyRate > 0D Then
                Dim days = ref * 12D / row.LatestDailyRate
                ' 27 araw/buwan ang pinakamataas na makatuwiran sa 6 na araw/linggo.
                Return $"Excel = {days:0} days worked" & If(days > row.ServiceMonths * 27D, " - CHECK, too many", "")
            End If
            Return "Different"
        End Function

    End Class

End Namespace
