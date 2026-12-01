' File: GlobalShared/Helpers/EffectiveTableRules.vb
' ============================================================
' #6 Delivery 9 - Effective-dated statutory at tax tables (PURE LOGIC: walang database, walang UI).
'
' Patakaran:
'   * Bawat row ng tblStatutorySSS/PhilHealth/PagIbig at ng 5 tblIncomeTax* ay may EffectiveFrom.
'     Lahat ng row na may parehong EffectiveFrom = iisang VERSION ng table.
'   * Ang compute ay gumagamit ng version na may pinakahuling EffectiveFrom na <= "as-of" date,
'     kung saan as-of = Pay Date ng cutoff (kung wala, Cutoff End).
'   * Walang paghahalo ng version: kung ang napiling version ay walang active na row, hindi ito
'     "babagsak" sa mas lumang version - error iyon sa setup (sinasabi ng PayrollProcessService).
'
' Class (hindi Module) - patakaran ng D8.1: hindi kumakalat ang mga pangalan sa mga file na nag-Imports.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class EffectiveTableRules

        Private Sub New()
        End Sub

        ''' <summary>Pinakamaagang petsang tinatanggap bilang EffectiveFrom (iwas Date.MinValue / maling input).</summary>
        Public Shared ReadOnly MinEffectiveFrom As New Date(1990, 1, 1)

        ''' <summary>Pinakahuling petsang tinatanggap (iwas typo gaya ng 2205).</summary>
        Public Shared ReadOnly MaxEffectiveFrom As New Date(2099, 12, 31)

        ''' <summary>Ang petsang ginagamit sa pagpili ng version: Pay Date, o Cutoff End kung walang Pay Date.</summary>
        Public Shared Function AsOfDate(cutoff As CutoffModel) As Date
            If cutoff Is Nothing Then Return Date.Today
            Return If(cutoff.PayDate.HasValue, cutoff.PayDate.Value, cutoff.CutoffEnd).Date
        End Function

        ''' <summary>Lahat ng version (EffectiveFrom) ng table, pinakabago muna.</summary>
        Public Shared Function Versions(Of T As IEffectiveDated)(rows As IEnumerable(Of T)) As List(Of Date)
            If rows Is Nothing Then Return New List(Of Date)()
            Return rows.Select(Function(r) r.EffectiveFrom.Date).Distinct().OrderByDescending(Function(d) d).ToList()
        End Function

        ''' <summary>Ang version na umiiral sa as-of date (pinakahuling EffectiveFrom na &lt;= asOf). Nothing kung wala pa.</summary>
        Public Shared Function VersionFor(Of T As IEffectiveDated)(rows As IEnumerable(Of T), asOf As Date) As Date?
            Dim found As Date? = Nothing
            For Each d In Versions(rows)
                If d <= asOf.Date Then
                    found = d
                    Exit For
                End If
            Next
            Return found
        End Function

        ''' <summary>Mga row ng isang version (lahat - active at inactive).</summary>
        Public Shared Function RowsOfVersion(Of T As IEffectiveDated)(rows As IEnumerable(Of T), version As Date) As List(Of T)
            If rows Is Nothing Then Return New List(Of T)()
            Return rows.Where(Function(r) r.EffectiveFrom.Date = version.Date).ToList()
        End Function

        ''' <summary>Mga row ng version na umiiral sa as-of date. Walang laman kung wala pang version noon.</summary>
        Public Shared Function RowsFor(Of T As IEffectiveDated)(rows As IEnumerable(Of T), asOf As Date) As List(Of T)
            Dim v = VersionFor(rows, asOf)
            If Not v.HasValue Then Return New List(Of T)()
            Return RowsOfVersion(rows, v.Value)
        End Function

        ''' <summary>True kung isa lang (o wala) ang version sa listahan - wala nang kailangang salain.</summary>
        Public Shared Function IsSingleVersion(Of T As IEffectiveDated)(rows As IEnumerable(Of T)) As Boolean
            If rows Is Nothing Then Return True
            Dim first As Date? = Nothing
            For Each r In rows
                If Not first.HasValue Then
                    first = r.EffectiveFrom.Date
                ElseIf r.EffectiveFrom.Date <> first.Value Then
                    Return False
                End If
            Next
            Return True
        End Function

        ''' <summary>
        ''' Kopya ng context na ang SSS/PhilHealth/Pag-IBIG/Tax brackets ay ang version lang na umiiral sa Pay Date
        ''' (fallback: Cutoff End). Kung isa lang ang version ng bawat table, ibinabalik ang parehong context (walang kopya).
        ''' </summary>
        Public Shared Function ForCutoff(ctx As PayrollComputationContext) As PayrollComputationContext
            If ctx Is Nothing Then Return Nothing
            If IsSingleVersion(ctx.SssBrackets) AndAlso IsSingleVersion(ctx.PhilHealthBrackets) AndAlso
               IsSingleVersion(ctx.PagIbigBrackets) AndAlso IsSingleVersion(ctx.TaxBrackets) Then
                Return ctx
            End If

            Dim asOf = AsOfDate(ctx.Cutoff)
            Dim copy = ctx.ShallowCopy()
            copy.SssBrackets = RowsFor(ctx.SssBrackets, asOf)
            copy.PhilHealthBrackets = RowsFor(ctx.PhilHealthBrackets, asOf)
            copy.PagIbigBrackets = RowsFor(ctx.PagIbigBrackets, asOf)
            copy.TaxBrackets = RowsFor(ctx.TaxBrackets, asOf)
            Return copy
        End Function

        ''' <summary>
        ''' Mga version para sa dropdown ng maintenance screen, pinakabago muna. "current" = ang version na umiiral
        ''' ngayong araw; "future" = hindi pa umiiral; "previous" = napalitan na.
        ''' </summary>
        Public Shared Function BuildVersionItems(Of T As IEffectiveDated)(rows As IEnumerable(Of T), today As Date) As List(Of EffectiveVersionItem)
            Dim list As New List(Of EffectiveVersionItem)()
            If rows Is Nothing Then Return list

            Dim current = VersionFor(rows, today)
            For Each g In rows.GroupBy(Function(r) r.EffectiveFrom.Date).OrderByDescending(Function(x) x.Key)
                Dim item As New EffectiveVersionItem With {
                    .EffectiveFrom = g.Key,
                    .RowCount = g.Count(),
                    .ActiveCount = g.Count(Function(r) r.IsActive),
                    .IsCurrent = current.HasValue AndAlso current.Value = g.Key,
                    .IsFuture = g.Key > today.Date}
                item.Label = VersionLabel(item)
                list.Add(item)
            Next
            Return list
        End Function

        ''' <summary>"2025-01-01   current, 31 rows"</summary>
        Public Shared Function VersionLabel(item As EffectiveVersionItem) As String
            If item Is Nothing Then Return ""
            Dim status As String
            If item.IsPending Then
                status = "new - not saved yet"
            ElseIf item.IsCurrent Then
                status = "current"
            ElseIf item.IsFuture Then
                status = "future"
            Else
                status = "previous"
            End If
            If item.IsPending Then Return $"{item.EffectiveFrom:yyyy-MM-dd}   ({status})"
            Dim inactive = item.RowCount - item.ActiveCount
            Return $"{item.EffectiveFrom:yyyy-MM-dd}   ({status}, {item.ActiveCount} active row{If(item.ActiveCount = 1, "", "s")}" &
                   If(inactive > 0, $", {inactive} inactive", "") & ")"
        End Function

        ''' <summary>Nothing kung OK ang petsa; kung hindi, ang mensahe ng error.</summary>
        Public Shared Function ValidateEffectiveFrom(value As Date) As String
            If value.Date < MinEffectiveFrom OrElse value.Date > MaxEffectiveFrom Then
                Return $"Effective From must be between {MinEffectiveFrom:yyyy-MM-dd} and {MaxEffectiveFrom:yyyy-MM-dd}."
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' Petsa mula sa Excel import: "2025-01-01", petsang ayon sa Windows format (hal. 1/1/2025), o Excel serial
        ''' number (hal. "45658" kapag Date ang cell). False kung blangko o hindi mabasa.
        ''' </summary>
        Public Shared Function TryParseEffectiveFrom(text As String, ByRef value As Date) As Boolean
            value = Date.MinValue
            Dim s = If(text, "").Trim()
            If s.Length = 0 Then Return False

            Dim d As Date
            If Date.TryParseExact(s, {"yyyy-MM-dd", "yyyy-M-d", "yyyy/MM/dd", "yyyy/M/d"},
                                  Globalization.CultureInfo.InvariantCulture, Globalization.DateTimeStyles.None, d) Then
                value = d.Date
                Return True
            End If

            ' Excel serial date (1990..2099 ay nasa pagitan ng ~32874 at ~73050)
            Dim serial As Double
            If Double.TryParse(s, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, serial) Then
                If serial >= 30000 AndAlso serial <= 80000 Then
                    value = Date.FromOADate(Math.Floor(serial)).Date
                    Return True
                End If
                Return False
            End If

            If Date.TryParse(s, Globalization.CultureInfo.CurrentCulture, Globalization.DateTimeStyles.None, d) Then
                value = d.Date
                Return True
            End If
            Return False
        End Function

        ''' <summary>Para sa "Copy to new version" at "Change date": dapat valid at hindi pa ginagamit ng ibang version.</summary>
        Public Shared Function ValidateNewVersionDate(existingVersions As IEnumerable(Of Date), newDate As Date) As String
            Dim err = ValidateEffectiveFrom(newDate)
            If err IsNot Nothing Then Return err
            If existingVersions IsNot Nothing AndAlso existingVersions.Any(Function(d) d.Date = newDate.Date) Then
                Return $"A version effective {newDate:yyyy-MM-dd} already exists. Choose another date, or select that version to edit it."
            End If
            Return Nothing
        End Function

    End Class

End Namespace
