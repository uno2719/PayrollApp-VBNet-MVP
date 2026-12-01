' ============================================================
' GlobalShared/Helpers/PayrollVarianceRules.vb
' ============================================================
' #3 Variance check - PURE LOGIC (walang DB, walang UI) para ma-unit test.
'
' Mga patakaran (default - nasa Const sa ibaba para madaling baguhin):
'   1. BASELINE: huling POSTED na cutoff ng parehong pay cycle na natapos BAGO magsimula ang cutoff na ito.
'      Mas gusto ang parehong PeriodInMonth (1st half vs 1st half), kasi magkaiba talaga ang 1st at 2nd half
'      (hal. sa 2nd half kinakaltas ang SSS) - kung ikukumpara sa katabing cutoff, lahat ay mafa-flag.
'      Kung walang ganoon, ang pinakahuling Posted ng parehong pay cycle.
'      Walang Posted pa (unang payroll) = walang variance check.
'   2. BIG CHANGE: |pagbabago ng Net| > EmployeePercent% NG naunang Net, AT |pagbabago| >= EmployeeMinimumAmount.
'      (Ang minimum ay para hindi ma-flag ang maliliit na halaga, hal. 200 -> 300 ay +50% pero 100 lang.)
'   3. NEW / NOT IN THIS PAYROLL: may Net ngayon pero wala sa baseline, o kabaligtaran.
'   4. TOTAL: |pagbabago ng kabuuang Net| > TotalPercent%.
' Babala lang ito (hindi hinaharang ang Post) - kailangan lang i-check ng user na "I reviewed these".
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    ' Class (hindi Module) para HINDI kumalat ang mga pangalan (hal. Info, Compare) sa bawat file na nag-Imports.
    Public NotInheritable Class PayrollVarianceRules

        Private Sub New()
        End Sub
        Public Const EmployeePercent As Decimal = 30D
        Public Const EmployeeMinimumAmount As Decimal = 500D
        Public Const TotalPercent As Decimal = 15D

        ''' <summary>Ang cutoff na pagkukumparahan (Nothing kung wala).</summary>
        Public Shared Function FindBaseline(current As CutoffModel, allCutoffs As IEnumerable(Of CutoffModel)) As CutoffModel
            If current Is Nothing OrElse allCutoffs Is Nothing Then Return Nothing
            Dim cycleKey = PayCycleChoices.Normalize(current.CycleType)

            Dim candidates = allCutoffs.Where(Function(c) c.CutoffID <> current.CutoffID AndAlso
                                                          c.Status = CutoffStatus.Posted AndAlso
                                                          c.CutoffEnd.Date < current.CutoffStart.Date AndAlso
                                                          String.Equals(PayCycleChoices.Normalize(c.CycleType), cycleKey,
                                                                        StringComparison.OrdinalIgnoreCase)).
                                        OrderByDescending(Function(c) c.CutoffEnd).ToList()
            If candidates.Count = 0 Then Return Nothing

            If current.PeriodInMonth.HasValue Then
                Dim samePeriod = candidates.FirstOrDefault(Function(c) c.PeriodInMonth.HasValue AndAlso
                                                                       c.PeriodInMonth.Value = current.PeriodInMonth.Value)
                If samePeriod IsNot Nothing Then Return samePeriod
            End If
            Return candidates(0)
        End Function

        ''' <summary>Rows ng isang cutoff: RecordId, EmployeeNo, EmployeeName, NetPay (PayrollPayoutRow).</summary>
        Public Shared Function Compare(currentLabel As String, baselineLabel As String,
                                current As IEnumerable(Of PayrollPayoutRow),
                                previous As IEnumerable(Of PayrollPayoutRow)) As PayrollVarianceReport

            Dim report As New PayrollVarianceReport With {.CutoffLabel = currentLabel, .BaselineLabel = baselineLabel}
            Dim cur = If(current, Enumerable.Empty(Of PayrollPayoutRow)()).ToList()
            Dim prev = If(previous, Enumerable.Empty(Of PayrollPayoutRow)()).ToList()

            report.CurrentTotalNet = cur.Sum(Function(r) r.NetPay)
            report.PreviousTotalNet = prev.Sum(Function(r) r.NetPay)
            If baselineLabel Is Nothing Then Return report      ' walang baseline = walang variance check

            Dim prevById = prev.GroupBy(Function(r) r.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.Sum(Function(r) r.NetPay))
            Dim curById = cur.GroupBy(Function(r) r.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.Sum(Function(r) r.NetPay))

            For Each r In cur.GroupBy(Function(x) x.RecordId).Select(Function(g) g.First())
                Dim nowNet = curById(r.RecordId)
                Dim before As Decimal
                If Not prevById.TryGetValue(r.RecordId, before) Then
                    If nowNet <> 0D Then
                        report.Items.Add(NewItem(currentLabel, r, VarianceReason.NewInPayroll, Nothing, nowNet))
                    End If
                    Continue For
                End If

                If IsBigChange(before, nowNet) Then
                    report.Items.Add(NewItem(currentLabel, r, VarianceReason.BigChange, before, nowNet))
                End If
            Next

            For Each r In prev.GroupBy(Function(x) x.RecordId).Select(Function(g) g.First())
                If curById.ContainsKey(r.RecordId) Then Continue For
                Dim before = prevById(r.RecordId)
                If before <> 0D Then
                    report.Items.Add(NewItem(currentLabel, r, VarianceReason.NotInPayroll, before, Nothing))
                End If
            Next

            report.TotalChangePercent = PercentChange(report.PreviousTotalNet, report.CurrentTotalNet)
            report.TotalIsFlagged = report.TotalChangePercent.HasValue AndAlso Math.Abs(report.TotalChangePercent.Value) > TotalPercent

            ' Pinakamalaking pagbabago muna
            report.Items = report.Items.OrderByDescending(Function(i) Math.Abs(i.Change)).ThenBy(Function(i) i.EmployeeName).ToList()
            Return report
        End Function

        Public Shared Function IsBigChange(previousNet As Decimal, currentNet As Decimal) As Boolean
            Dim diff = Math.Abs(currentNet - previousNet)
            If diff < EmployeeMinimumAmount Then Return False
            If previousNet = 0D Then Return True                    ' mula 0 papuntang >= minimum
            Return diff / Math.Abs(previousNet) * 100D > EmployeePercent
        End Function

        ''' <summary>Porsiyento ng pagbabago (2 decimals). Nothing kapag 0 ang nauna.</summary>
        Public Shared Function PercentChange(previousValue As Decimal, currentValue As Decimal) As Decimal?
            If previousValue = 0D Then Return Nothing
            Return Math.Round((currentValue - previousValue) / Math.Abs(previousValue) * 100D, 2, MidpointRounding.AwayFromZero)
        End Function

        Private Shared Function NewItem(cutoffLabel As String, r As PayrollPayoutRow, reason As String,
                                 before As Decimal?, now As Decimal?) As PayrollVarianceItem
            Return New PayrollVarianceItem With {
                .CutoffLabel = cutoffLabel,
                .EmployeeNo = r.EmployeeNo,
                .EmployeeName = r.EmployeeName,
                .Reason = reason,
                .PreviousNet = before,
                .CurrentNet = now,
                .Change = now.GetValueOrDefault() - before.GetValueOrDefault(),
                .ChangePercent = If(before.HasValue AndAlso now.HasValue, PercentChange(before.Value, now.Value), Nothing)
            }
        End Function

        ''' <summary>Maikling buod para sa itaas ng review screen.</summary>
        Public Shared Function SummaryText(reports As IEnumerable(Of PayrollVarianceReport)) As String
            Dim nl = Environment.NewLine
            Dim sb As New System.Text.StringBuilder()
            For Each r In reports
                sb.Append(r.CutoffLabel).Append(" vs ").Append(If(r.BaselineLabel, "(no earlier posted cutoff)")).Append(":  ")
                sb.Append("Total Net ").Append(r.PreviousTotalNet.ToString("N2")).Append(" -> ").Append(r.CurrentTotalNet.ToString("N2"))
                If r.TotalChangePercent.HasValue Then
                    sb.Append(" (").Append(If(r.TotalChangePercent.Value >= 0D, "+", "")).Append(r.TotalChangePercent.Value.ToString("N2")).Append("%)")
                End If
                If r.TotalIsFlagged Then sb.Append("   <-- total changed by more than ").Append(TotalPercent.ToString("N0")).Append("%")
                sb.Append(",  ").Append(r.Items.Count).Append(" employee(s) to review").Append(nl)
            Next
            sb.Append(nl).Append($"Flagged: Net Pay changed by more than {EmployeePercent:N0}% and at least {EmployeeMinimumAmount:N2}, ")
            sb.Append("or the employee is new / missing compared with the earlier posted cutoff.")
            Return sb.ToString()
        End Function

    End Class
End Namespace
