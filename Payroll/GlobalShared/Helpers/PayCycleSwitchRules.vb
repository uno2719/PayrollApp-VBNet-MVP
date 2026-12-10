' File: GlobalShared/Helpers/PayCycleSwitchRules.vb
' ============================================================
' D14 - PURE LOGIC: babala kapag lumipat ng pay cycle (hal. Daily -> SemiMonthly).
' Ang eligibility (D13) ay ayon sa pay cycle sa SIMULA ng cutoff. Dahil magkaiba ang petsa ng cutoffs (Daily 6-20 / 21-5,
' SemiMonthly 1-15 / 16-EOM), may mga araw na pwedeng walang cutoff na nagbabayad (puwang) o dalawang cutoff (doble).
' Babala lang ito sa Process; hindi binabago ang computation.
' ============================================================
Imports System.Globalization
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class PayCycleSwitchRules

        Private Sub New()
        End Sub

        ''' <summary>Babala para sa cutoff na pinoproseso, o blangko. Lumalabas sa huling cutoff ng dating cycle at sa una ng bago.</summary>
        Public Shared Function Check(history As IEnumerable(Of RateHistoryRow), cutoffs As IEnumerable(Of CutoffModel), current As CutoffModel) As String
            If history Is Nothing OrElse cutoffs Is Nothing OrElse current Is Nothing Then Return ""
            Dim rows = history.OrderBy(Function(r) r.EffectiveDate).ThenBy(Function(r) r.RateHistoryId).ToList()
            Dim all = cutoffs.ToList()

            For i = 1 To rows.Count - 1
                Dim before = rows(i - 1)
                Dim after = rows(i)
                If RetroPayRules.SameCycle(before.PayCycle, after.PayCycle) Then Continue For
                Dim eff = after.EffectiveDate.Date

                ' Huling cutoff ng dating cycle: ang nagsimula bago ang effective date.
                Dim lastOld = all.Where(Function(c) RetroPayRules.SameCycle(c.CycleType, before.PayCycle) AndAlso c.CutoffStart.Date < eff).
                    OrderByDescending(Function(c) c.CutoffStart).FirstOrDefault()
                ' Unang cutoff ng bago: ang nagsimula sa/pagkatapos ng effective date.
                Dim firstNew = all.Where(Function(c) RetroPayRules.SameCycle(c.CycleType, after.PayCycle) AndAlso c.CutoffStart.Date >= eff).
                    OrderBy(Function(c) c.CutoffStart).FirstOrDefault()
                If lastOld Is Nothing OrElse firstNew Is Nothing Then Continue For
                If current.CutoffID <> lastOld.CutoffID AndAlso current.CutoffID <> firstNew.CutoffID Then Continue For

                Dim oldEnd = lastOld.CutoffEnd.Date
                Dim newStart = firstNew.CutoffStart.Date
                If newStart > oldEnd.AddDays(1) Then
                    Return $"Pay cycle change effective {Fmt(eff)}: {Fmt(oldEnd.AddDays(1))} - {Fmt(newStart.AddDays(-1))} is NOT paid by any cutoff. Add those days manually."
                End If
                If newStart <= oldEnd Then
                    Return $"Pay cycle change effective {Fmt(eff)}: {Fmt(newStart)} - {Fmt(oldEnd)} is in both the {lastOld.CycleType} and {firstNew.CycleType} cutoffs. " &
                           "Do not count those days twice."
                End If
            Next
            Return ""
        End Function

        Private Shared Function Fmt(d As Date) As String
            Return d.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
        End Function

    End Class

End Namespace
