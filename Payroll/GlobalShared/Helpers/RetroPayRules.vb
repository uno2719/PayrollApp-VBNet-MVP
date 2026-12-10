' File: GlobalShared/Helpers/RetroPayRules.vb
' ============================================================
' D13 Retro Pay - PURE LOGIC LANG (walang database, walang UI).
'
' Patakaran:
'   * Ang rate sa simula ng cutoff ang gamit ng BASIC (at ng ibang linya: OT/Holiday/Late ay HINDI nire-recompute).
'   * Basic Salary basis (hal. SemiMonthly): awtomatikong RETRO line para sa
'       - kasalukuyang cutoff kapag ang rate change ay effective SA GITNA nito, at
'       - bawat Posted na cutoff (parehong pay cycle) na nabayaran sa lumang rate (backdated).
'     Halaga kada cutoff = (dapat na BASIC ayon sa rate history, kalendaryong araw) - (BASIC na nabayaran) - (retro na naibigay na).
'     Hal. 25,000 -> 27,000 effective ika-10 ng 15-araw na cutoff: (27,000-25,000)/2 x 6/15 = 400.
'   * Daily Rate basis: ang user ang naglalagay ng "Retro days" (RETRO column); amount = araw x (bagong - lumang Daily Rate).
'   * Pagbaba ng sahod: forward lang - walang negative retro.
'   * Ang "Seed" row (rate bago ang D13) ay hindi pinagmumulan ng retro.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class RetroPayRules

        Private Sub New()
        End Sub

        ''' <summary>Code ng Compensation na ginagamit ng retro (ginawa ng 2026-12-07_RetroPay.sql).</summary>
        Public Const Code As String = "RETRO"

        ''' <summary>Babala kapag ang retro ay umaabot sa cutoff na mahigit 1 buwan bago ang cutoff na ito.</summary>
        Public Const BackdateNoticeDays As Integer = 31

        ''' <summary>Gaano katagal ipinapaalala ang rate change na wala pang retro (Daily / bago ang app).</summary>
        Public Const RecentChangeDays As Integer = 62

        Private Const RemarkMax As Integer = 200

        ' =============================================
        ' MALILIIT NA HELPER
        ' =============================================

        Public Shared Function IsRetroCode(value As String) As Boolean
            Return String.Equals(If(value, "").Trim(), Code, StringComparison.OrdinalIgnoreCase)
        End Function

        Public Shared Function IsRetroTxn(t As PayrollTxnInput) As Boolean
            Return t IsNot Nothing AndAlso
                   String.Equals(If(t.TxnCategory, "").Trim(), ResultCategory.Compensation, StringComparison.OrdinalIgnoreCase) AndAlso
                   IsRetroCode(t.TxnCode)
        End Function

        Public Shared Function SameCycle(a As String, b As String) As Boolean
            Return String.Equals(PayCycleChoices.Normalize(a), PayCycleChoices.Normalize(b), StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>Mga row ng isang pay cycle, sunod-sunod ayon sa Effective Date.</summary>
        Public Shared Function RowsOfCycle(rows As IEnumerable(Of RateHistoryRow), cycle As String) As List(Of RateHistoryRow)
            If rows Is Nothing Then Return New List(Of RateHistoryRow)()
            Return rows.Where(Function(r) SameCycle(r.PayCycle, cycle)).
                        OrderBy(Function(r) r.EffectiveDate).ThenBy(Function(r) r.RateHistoryId).ToList()
        End Function

        ''' <summary>
        ''' Ang row na umiiral sa onDate (pinakahuling EffectiveDate &lt;= onDate). Kung wala pa (hal. pumasok pagkatapos ng onDate),
        ''' ang pinakaunang row. Nothing kung walang row.
        ''' </summary>
        Public Shared Function RowAsOf(rows As IEnumerable(Of RateHistoryRow), onDate As Date) As RateHistoryRow
            If rows Is Nothing Then Return Nothing
            Dim list = rows.OrderBy(Function(r) r.EffectiveDate).ThenBy(Function(r) r.RateHistoryId).ToList()
            If list.Count = 0 Then Return Nothing
            Dim hit = list.LastOrDefault(Function(r) r.EffectiveDate.Date <= onDate.Date)
            Return If(hit, list(0))
        End Function

        ''' <summary>
        ''' True kung may rate change PAGKATAPOS ng onDate - saka lang kailangang palitan ang kasalukuyang rate ng Earnings
        ''' (ang pinakahuling row ay laging kapareho ng Earnings, kaya kapag wala nang mas bago, ang Earnings na ang gamit).
        ''' </summary>
        Private Shared Function HasLaterChange(rows As IEnumerable(Of RateHistoryRow), onDate As Date) As Boolean
            Return rows IsNot Nothing AndAlso rows.Any(Function(r) r.EffectiveDate.Date > onDate.Date)
        End Function

        ''' <summary>
        ''' Eligibility (Input Entry at Process): ang Pay Cycle at rate na umiiral sa SIMULA ng cutoff.
        ''' Kaya ang na-regularize (Daily -> SemiMonthly) ay nasa Daily cutoff pa rin na nagsimula bago ang effective date,
        ''' at nasa SemiMonthly na simula sa unang SemiMonthly cutoff na nagsimula sa/pagkatapos ng effective date.
        ''' </summary>
        Public Shared Sub ApplyAsOf(candidate As EligibilityCandidate, rows As IEnumerable(Of RateHistoryRow), cutoffStart As Date)
            If candidate Is Nothing OrElse Not HasLaterChange(rows, cutoffStart) Then Return
            Dim r = RowAsOf(rows, cutoffStart)
            If r Is Nothing Then Return
            candidate.PayCycle = r.PayCycle
            candidate.BasicSalary = r.BasicSalary
            candidate.DailyRate = r.DailyRate
        End Sub

        ''' <summary>Process: ang rate na umiiral sa simula ng cutoff (BASIC, OT, Late, ... at ang snapshot sa results).</summary>
        Public Shared Sub ApplyAsOf(emp As PayrollEmployeeInput, rows As IEnumerable(Of RateHistoryRow), cutoffStart As Date)
            If emp Is Nothing OrElse Not HasLaterChange(rows, cutoffStart) Then Return
            Dim r = RowAsOf(rows, cutoffStart)
            If r Is Nothing Then Return
            emp.PayCycle = r.PayCycle
            emp.BasicSalary = r.BasicSalary
            emp.DailyRate = r.DailyRate
            emp.HourlyRate = r.HourlyRate
        End Sub

        ' =============================================
        ' BASIC SALARY BASIS
        ' =============================================

        ''' <summary>Isang bahagi ng cutoff na iisa ang Basic Salary.</summary>
        Public Class BasicSegment
            Public Property FromDate As Date
            Public Property ToDate As Date
            Public Property Days As Integer
            Public Property BasicSalary As Decimal
            Public Property Amount As Decimal
        End Class

        ''' <summary>
        ''' Ang DAPAT na BASIC ng isang cutoff ayon sa rate history (cycleRows = mga row ng pay cycle ng cutoff, sunod-sunod):
        ''' hinahati ang employed days ng cutoff sa bawat rate; bawat bahagi = (Basic / periods) x araw / araw ng cutoff.
        ''' Kapag iisa ang rate at buong cutoff, ito mismo ang Round2(Basic / periods) - kapareho ng BASIC ng engine.
        ''' </summary>
        Public Shared Function ExpectedBasic(cycleRows As List(Of RateHistoryRow), periods As Integer,
                                             cutoffStart As Date, cutoffEnd As Date,
                                             joined As Date?, separated As Date?,
                                             ByRef segments As List(Of BasicSegment)) As Decimal
            segments = New List(Of BasicSegment)()
            If cycleRows Is Nothing OrElse cycleRows.Count = 0 Then Return 0D

            Dim cutoffDays = ProrationRules.CutoffDays(cutoffStart, cutoffEnd)
            Dim first = cutoffStart.Date
            If joined.HasValue AndAlso joined.Value.Date > first Then first = joined.Value.Date
            Dim last = cutoffEnd.Date
            If separated.HasValue AndAlso separated.Value.Date < last Then last = separated.Value.Date
            If last < first OrElse cutoffDays <= 0 Then Return 0D

            Dim starts As New List(Of Date) From {first}
            For Each r In cycleRows
                Dim d = r.EffectiveDate.Date
                If d > first AndAlso d <= last AndAlso Not starts.Contains(d) Then starts.Add(d)
            Next
            starts.Sort()

            Dim total As Decimal = 0D
            Dim p = Math.Max(1, periods)
            For i = 0 To starts.Count - 1
                Dim segFrom = starts(i)
                Dim segTo = If(i < starts.Count - 1, starts(i + 1).AddDays(-1), last)
                Dim days = CInt((segTo - segFrom).TotalDays) + 1
                Dim row = RowAsOf(cycleRows, segFrom)
                Dim basic = row.BasicSalary.GetValueOrDefault()
                Dim amount = ProrationRules.ProratedAmount(PayrollComputationRules.Round2(basic / CDec(p)), days, cutoffDays)
                segments.Add(New BasicSegment With {.FromDate = segFrom, .ToDate = segTo, .Days = days, .BasicSalary = basic, .Amount = amount})
                total += amount
            Next

            Return total
        End Function

        ''' <summary>
        ''' Retro ng Basic Salary basis (awtomatiko). currentBasicPay = ang BASIC na kinuwenta ng engine sa cutoff na ito.
        ''' Nagdadagdag ng RETRO line(s), RetroEntries, at Notices sa res.
        ''' </summary>
        Public Shared Sub ApplyBasicSalaryRetro(ctx As PayrollComputationContext, emp As PayrollEmployeeInput,
                                                res As PayrollEmployeeResult, currentBasicPay As Decimal)
            Dim cutoff = ctx.Cutoff
            Dim rows = RowsOfCycle(emp.RateHistory, cutoff.CycleType)
            ' Ang unang row ng pay cycle ay ang simulang rate (pagpasok, o paglipat sa cycle na ito) - hindi "pagbabago".
            Dim changes = rows.Skip(1).Where(Function(r) Not r.IsSeed).ToList()
            If changes.Count = 0 Then Return

            Dim periods = Math.Max(1, ctx.PayCycle.PeriodsPerMonth)
            Dim separated = PayrollComputationRules.SeparationDateOf(emp)
            Dim fromDate = changes.Min(Function(r) r.EffectiveDate.Date)
            Dim posted = If(emp.PostedBasics, New List(Of PostedBasicRow)()).
                         Where(Function(x) SameCycle(x.CycleType, cutoff.CycleType) AndAlso x.CutoffID <> cutoff.CutoffID).ToList()

            ' Mga cutoff na susuriin: Posted na tinamaan ng rate change + ang kasalukuyan (kung may change sa gitna nito).
            Dim targets = posted.Where(Function(x) x.CutoffEnd.Date >= fromDate AndAlso x.CutoffStart.Date < cutoff.CutoffStart.Date).
                                 OrderBy(Function(x) x.CutoffStart).ToList()
            If changes.Any(Function(r) r.EffectiveDate.Date > cutoff.CutoffStart.Date AndAlso r.EffectiveDate.Date <= cutoff.CutoffEnd.Date) Then
                targets.Add(New PostedBasicRow With {
                    .CutoffID = cutoff.CutoffID, .RecordId = emp.RecordId, .CycleType = cutoff.CycleType,
                    .CutoffLabel = LabelOf(cutoff), .CutoffStart = cutoff.CutoffStart, .CutoffEnd = cutoff.CutoffEnd,
                    .BasicPay = currentBasicPay, .BasicSalary = emp.BasicSalary})
            End If

            Dim paid = If(emp.RetroPaid, New List(Of RetroPaidRow)())
            Dim earliestPaidSource As PostedBasicRow = Nothing

            For Each t In targets
                Dim segments As List(Of BasicSegment) = Nothing
                Dim expected = ExpectedBasic(rows, periods, t.CutoffStart, t.CutoffEnd, emp.DateJoined, separated, segments)
                If segments.Count = 0 Then Continue For

                Dim tid = t.CutoffID
                Dim alreadyRetro = If(tid = cutoff.CutoffID, 0D,
                                      paid.Where(Function(x) x.SourceCutoffId.HasValue AndAlso x.SourceCutoffId.Value = tid).Sum(Function(x) x.Amount))
                Dim amount = PayrollComputationRules.Round2(expected - t.BasicPay - alreadyRetro)
                If amount < 0.01D Then Continue For    ' wala o pababa (forward lang)

                If Not EnsureRetroCode(ctx, res, amount) Then Return

                Dim oldRate As Decimal = If(t.BasicSalary.HasValue, t.BasicSalary.Value, segments(0).BasicSalary)
                Dim newSeg = segments.Last()
                Dim daysAtNew = segments.Where(Function(s) s.BasicSalary <> oldRate).Sum(Function(s) s.Days)
                Dim cutoffDays = ProrationRules.CutoffDays(t.CutoffStart, t.CutoffEnd)
                Dim changeRow = changes.LastOrDefault(Function(r) r.EffectiveDate.Date <= t.CutoffEnd.Date)

                Dim remark = $"Retro {t.CutoffLabel}: {daysAtNew}/{cutoffDays} day(s) at {newSeg.BasicSalary:N2} (paid at {oldRate:N2})"
                Dim ln = AddRetroLine(ctx, res, 1D, "", amount, amount, remark)

                res.RetroEntries.Add(New RetroPayEntry With {
                    .RecordId = emp.RecordId,
                    .SourceCutoffId = tid,
                    .RateHistoryId = changeRow?.RateHistoryId,
                    .OldRate = oldRate,
                    .NewRate = newSeg.BasicSalary,
                    .Amount = amount,
                    .Remark = ln.Remark})

                If tid <> cutoff.CutoffID AndAlso (earliestPaidSource Is Nothing OrElse t.CutoffStart < earliestPaidSource.CutoffStart) Then
                    earliestPaidSource = t
                End If
            Next

            If earliestPaidSource IsNot Nothing AndAlso
               earliestPaidSource.CutoffEnd.Date < cutoff.CutoffStart.Date.AddDays(-BackdateNoticeDays) Then
                res.Notices.Add($"Retro goes back more than 1 month (earliest: {earliestPaidSource.CutoffLabel}). Please double-check the effective date.")
            End If

            ' Rate change na mas maaga pa sa unang cutoff na binayaran sa app na ito (hal. panahon ng C1Pay): hindi kayang kuwentahin.
            Dim firstInApp = If(posted.Count > 0, posted.Min(Function(x) x.CutoffStart.Date), cutoff.CutoffStart.Date)
            Dim paidIds = PaidHistoryIds(paid)
            For Each r In changes
                If r.EffectiveDate.Date < firstInApp AndAlso
                   r.EffectiveDate.Date >= cutoff.CutoffStart.Date.AddDays(-RecentChangeDays) AndAlso
                   Not paidIds.Contains(r.RateHistoryId) AndAlso
                   Not res.RetroEntries.Any(Function(x) x.RateHistoryId.HasValue AndAlso x.RateHistoryId.Value = r.RateHistoryId) Then
                    res.Notices.Add($"Rate change effective {r.EffectiveDate:MM/dd/yyyy} is earlier than the first cutoff paid in this app " &
                                    $"({firstInApp:MM/dd/yyyy}): retro for the days before that is not computed. Add it manually if it is owed.")
                End If
            Next
        End Sub

        ' =============================================
        ' DAILY RATE BASIS
        ' =============================================

        Private Class DailyIncrease
            Public Property Row As RateHistoryRow
            Public Property Previous As RateHistoryRow

            Public ReadOnly Property Difference As Decimal
                Get
                    Return Row.DailyRate.GetValueOrDefault() - Previous.DailyRate.GetValueOrDefault()
                End Get
            End Property
        End Class

        ''' <summary>
        ''' Retro ng Daily Rate basis: retroDays = ang inilagay ng user sa RETRO column (Retro days).
        ''' Ang diperensya ay sa pinakahuling pagtaas ng Daily Rate na wala pang retro (o ang pinakahuli kung bayad na lahat).
        ''' </summary>
        Public Shared Sub ApplyDailyRetro(ctx As PayrollComputationContext, emp As PayrollEmployeeInput,
                                          res As PayrollEmployeeResult, retroDays As Decimal)
            Dim cutoff = ctx.Cutoff
            Dim rows = RowsOfCycle(emp.RateHistory, cutoff.CycleType)

            Dim increases As New List(Of DailyIncrease)()
            For i = 1 To rows.Count - 1
                Dim r = rows(i)
                If r.IsSeed OrElse r.EffectiveDate.Date > cutoff.CutoffEnd.Date Then Continue For
                If r.DailyRate.GetValueOrDefault() > rows(i - 1).DailyRate.GetValueOrDefault() Then
                    increases.Add(New DailyIncrease With {.Row = r, .Previous = rows(i - 1)})
                End If
            Next

            Dim paidIds = PaidHistoryIds(emp.RetroPaid)
            Dim unpaid = increases.Where(Function(x) Not paidIds.Contains(x.Row.RateHistoryId)).ToList()

            If retroDays = 0D Then
                Dim pending = unpaid.LastOrDefault(Function(x) x.Row.EffectiveDate.Date >= cutoff.CutoffStart.Date.AddDays(-RecentChangeDays))
                If pending IsNot Nothing Then
                    res.Notices.Add($"Daily Rate increased {pending.Previous.DailyRate.GetValueOrDefault():N2} -> {pending.Row.DailyRate.GetValueOrDefault():N2} " &
                                    $"effective {pending.Row.EffectiveDate:MM/dd/yyyy}. Days worked from that date that were paid at the old rate " &
                                    "need Retro days (RETRO column).")
                End If
                Return
            End If

            If retroDays < 0D Then
                res.Warnings.Add($"Retro days ({retroDays:0.##}) can't be negative - not paid.")
                Return
            End If

            If increases.Count = 0 Then
                res.Warnings.Add($"Retro days ({retroDays:0.##}) entered, but this employee has no Daily Rate increase - not paid.")
                Return
            End If

            Dim target = If(unpaid.Count > 0, unpaid.Last(), increases.Last())
            If unpaid.Count > 1 Then
                res.Notices.Add($"More than one Daily Rate increase has no retro yet; Retro days used the latest ({target.Row.EffectiveDate:MM/dd/yyyy}).")
            End If

            Dim diff = target.Difference
            Dim amount = PayrollComputationRules.Round2(retroDays * diff)
            If amount <= 0D Then Return
            If Not EnsureRetroCode(ctx, res, amount) Then Return

            Dim remark = $"Retro {retroDays:0.##} day(s) x {diff:N2} ({target.Previous.DailyRate.GetValueOrDefault():N2} -> " &
                         $"{target.Row.DailyRate.GetValueOrDefault():N2}, eff {target.Row.EffectiveDate:MM/dd/yyyy})"
            Dim ln = AddRetroLine(ctx, res, retroDays, "Days", diff, amount, remark)

            res.RetroEntries.Add(New RetroPayEntry With {
                .RecordId = emp.RecordId,
                .RateHistoryId = target.Row.RateHistoryId,
                .RetroDays = retroDays,
                .OldRate = target.Previous.DailyRate.GetValueOrDefault(),
                .NewRate = target.Row.DailyRate.GetValueOrDefault(),
                .Amount = amount,
                .Remark = ln.Remark})
        End Sub

        ' =============================================
        ' PRIVATE
        ' =============================================

        Private Shared Function PaidHistoryIds(paid As IEnumerable(Of RetroPaidRow)) As HashSet(Of Integer)
            Dim ids As New HashSet(Of Integer)()
            If paid Is Nothing Then Return ids
            For Each p In paid
                If p.RateHistoryId.HasValue Then ids.Add(p.RateHistoryId.Value)
            Next
            Return ids
        End Function

        ''' <summary>False (at may babala/paalala) kung walang magagamit na RETRO code.</summary>
        Private Shared Function EnsureRetroCode(ctx As PayrollComputationContext, res As PayrollEmployeeResult, amount As Decimal) As Boolean
            If ctx.RetroCode Is Nothing Then
                res.Warnings.Add($"Retro pay of {amount:N2} is due, but the RETRO compensation code is missing (run SQL 2026-12-07_RetroPay.sql).")
                Return False
            End If
            If Not ctx.RetroCode.IsActive Then
                If Not res.Notices.Any(Function(n) n.StartsWith("RETRO code is inactive", StringComparison.Ordinal)) Then
                    res.Notices.Add($"RETRO code is inactive in Payroll Settings > Compensation: automatic retro of {amount:N2} was skipped.")
                End If
                Return False
            End If
            Return True
        End Function

        Private Shared Function AddRetroLine(ctx As PayrollComputationContext, res As PayrollEmployeeResult,
                                             qty As Decimal, unit As String, rateUsed As Decimal, amount As Decimal,
                                             remark As String) As PayrollResultLineModel
            Dim rc = ctx.RetroCode
            Dim ln As New PayrollResultLineModel With {
                .SeqNo = res.Lines.Count + 1,
                .RecordId = res.Header.RecordId,
                .CutoffID = res.Header.CutoffID,
                .LineType = ResultLineType.Earning,
                .Category = ResultCategory.Compensation,
                .Code = rc.Code,
                .Description = rc.Description,
                .Qty = qty,
                .Unit = unit,
                .RateUsed = rateUsed,
                .Amount = amount,
                .TaxFlag = rc.TaxFlag,
                .SSSFlag = rc.SSSFlag,
                .PhilHealthFlag = rc.PhilHealthFlag,
                .PagIbigFlag = rc.PagIbigFlag,
                .Remark = If(remark.Length > RemarkMax, remark.Substring(0, RemarkMax), remark)
            }
            res.Lines.Add(ln)
            Return ln
        End Function

        Private Shared Function LabelOf(c As CutoffModel) As String
            Return If(String.IsNullOrWhiteSpace(c.CutoffLabel), c.DisplayLabel, c.CutoffLabel)
        End Function

    End Class

End Namespace
