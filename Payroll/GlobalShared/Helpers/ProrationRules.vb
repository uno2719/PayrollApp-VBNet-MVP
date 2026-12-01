' File: GlobalShared/Helpers/ProrationRules.vb
' ============================================================
' Delivery 10 - Proration ng Basic pay para sa bagong pasok / umalis sa gitna ng cutoff.
' PURE LOGIC (walang database, walang UI).
'
' Patakaran (Basic Salary rate basis lang; ang Daily Rate ay Days Worked na ang basehan):
'   * Kalendaryong araw: Basic per cutoff x (araw na employed sa cutoff / lahat ng araw ng cutoff).
'     Hindi kailangang malaman ang rest day ng employee.
'   * Employed = mula sa mas huli sa (Cutoff Start, Date Joined) hanggang sa mas maaga sa
'     (Cutoff End, Separation Date). Kasama ang mismong araw ng pagpasok at ang Separation Date
'     (kapareho ng PayrollEligibilityRules: kasama pa sa cutoff ang umalis SA mismong Cutoff Start).
'
' Class (hindi Module) - patakaran ng D8.1.
' ============================================================
Namespace GlobalShared.Helpers

    Public NotInheritable Class ProrationRules

        Private Sub New()
        End Sub

        ''' <summary>Bilang ng araw sa cutoff (kasama ang dulo). Hal. Nov 1-15 = 15.</summary>
        Public Shared Function CutoffDays(cutoffStart As Date, cutoffEnd As Date) As Integer
            Return Math.Max(0, CInt((cutoffEnd.Date - cutoffStart.Date).TotalDays) + 1)
        End Function

        ''' <summary>
        ''' Ilang araw ng cutoff na employed ang tao (0 kung wala). Kapag buong cutoff, = CutoffDays.
        ''' </summary>
        Public Shared Function EmployedDays(cutoffStart As Date, cutoffEnd As Date, joined As Date?, separated As Date?) As Integer
            Dim first = cutoffStart.Date
            If joined.HasValue AndAlso joined.Value.Date > first Then first = joined.Value.Date
            Dim last = cutoffEnd.Date
            If separated.HasValue AndAlso separated.Value.Date < last Then last = separated.Value.Date
            If last < first Then Return 0
            Return CInt((last - first).TotalDays) + 1
        End Function

        ''' <summary>True kung pumasok pagkatapos ng Cutoff Start o umalis bago ang Cutoff End (hindi buong cutoff).</summary>
        Public Shared Function IsPartial(cutoffStart As Date, cutoffEnd As Date, joined As Date?, separated As Date?) As Boolean
            Return EmployedDays(cutoffStart, cutoffEnd, joined, separated) < CutoffDays(cutoffStart, cutoffEnd)
        End Function

        ''' <summary>Basic per cutoff x employedDays / cutoffDays, naka-round sa sentimo.</summary>
        Public Shared Function ProratedAmount(fullAmount As Decimal, employedDays As Integer, cutoffDays As Integer) As Decimal
            If cutoffDays <= 0 OrElse employedDays >= cutoffDays Then Return fullAmount
            If employedDays <= 0 Then Return 0D
            Return Math.Round(fullAmount * employedDays / cutoffDays, 2, MidpointRounding.AwayFromZero)
        End Function

    End Class

End Namespace
