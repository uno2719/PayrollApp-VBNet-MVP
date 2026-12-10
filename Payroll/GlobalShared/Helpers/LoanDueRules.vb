' ============================================================
' GlobalShared/Helpers/LoanDueRules.vb
' ============================================================
' D16.1: aling hulog ng loan ang sakop ng isang cutoff. PURE LOGIC (walang database) - may LoanDueRulesTests.
'
' Ang hulog ay laging naka-petsa sa REGULAR na payday (ika-15 o katapusan). Pero ang totoong Pay Date ay
' inililipat sa Friday kapag weekend o holiday (hal. Jan 31, 2027 = Linggo -> Jan 29).
' Kung ang Pay Date ang gagamitin: ang hulog na Jan 31 ay lampas sa Jan 29, kaya hindi makakaltas - at sa susunod
' na payday ay DALAWANG hulog ang kakaltasin. Kaya ang REGULAR na payday ng cutoff ang batayan dito.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    ''' <summary>Kakaltasin ang hulog kapag: LowerBound &lt; ScheduledDate &lt;= UpperBound. Ang hanggang LowerBound ay overdue.</summary>
    Public Class LoanDueWindow
        Public Property LowerBound As Date
        Public Property UpperBound As Date
    End Class

    Public NotInheritable Class LoanDueRules

        Private Sub New()
        End Sub

        ''' <summary>
        ''' Ang payday ng cutoff ayon sa pattern ng pay cycle, kahit inilipat na ang Pay Date. Hinahanap ang pattern row
        ''' na kapareho ang simula at dulo ng cutoff. Kapag walang tumugma (manual na cutoff, o nagbago ang pattern),
        ''' ang Pay Date ng cutoff ang ginagamit (o Cutoff End kung wala).
        ''' </summary>
        Public Shared Function RegularPayDate(cutoff As CutoffModel, payCycle As PayCycleModel) As Date
            If payCycle IsNot Nothing AndAlso payCycle.Periods IsNot Nothing Then
                For monthShift As Integer = -1 To 1
                    Dim payMonth = New Date(cutoff.CutoffEnd.Year, cutoff.CutoffEnd.Month, 1).AddMonths(monthShift)
                    For Each p In PayCyclePatternHelper.BuildForMonth(payCycle.Periods, payMonth.Year, payMonth.Month)
                        If p.CutoffStart = cutoff.CutoffStart.Date AndAlso p.CutoffEnd = cutoff.CutoffEnd.Date Then Return p.PayDate
                    Next
                Next
            End If
            Return If(cutoff.PayDate.HasValue, cutoff.PayDate.Value, cutoff.CutoffEnd).Date
        End Function

        ''' <summary>
        ''' Mula sa regular na payday ng naunang cutoff ng parehong pay cycle (hindi kasama) hanggang sa regular na payday
        ''' nito. Magkakadikit ang mga window, kaya walang hulog na nalalaktawan o nadodoble.
        ''' </summary>
        Public Shared Function Window(cutoff As CutoffModel, allCutoffs As IEnumerable(Of CutoffModel), payCycle As PayCycleModel) As LoanDueWindow
            Dim upper = RegularPayDate(cutoff, payCycle)
            Dim cycleKey = PayCycleChoices.Normalize(cutoff.CycleType)

            Dim previous = allCutoffs.Where(Function(c) c.CutoffID <> cutoff.CutoffID AndAlso c.PayDate.HasValue AndAlso
                                                        String.Equals(PayCycleChoices.Normalize(c.CycleType), cycleKey, StringComparison.OrdinalIgnoreCase)).
                                      Select(Function(c) RegularPayDate(c, payCycle)).
                                      Where(Function(d) d < upper).ToList()

            Dim lower = If(previous.Count > 0, previous.Max(),
                           upper.AddDays(-((cutoff.CutoffEnd.Date - cutoff.CutoffStart.Date).Days + 1)))

            Return New LoanDueWindow With {.LowerBound = lower, .UpperBound = upper}
        End Function

    End Class

End Namespace
