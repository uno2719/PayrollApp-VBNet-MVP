' File: GlobalShared/Helpers/PayrollFileNames.vb
' Delivery 10 - default na filename ng mga export. PURE LOGIC. Class (hindi Module) - patakaran ng D8.1.
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    ''' <summary>Delivery 10: mga default na filename ng export (iisang lugar para pare-pareho).</summary>
    Public NotInheritable Class PayrollFileNames

        Private Sub New()
        End Sub

        ''' <summary>
        ''' "PayrollInput_D2_Nov2026.xlsx" mula sa cutoff label na "D2 Nov 2026".
        ''' Kapag walang label (lumang cutoff): "PayrollInput_Daily_20261021-20261105.xlsx" (lumang format).
        ''' </summary>
        Public Shared Function PayrollInputTemplate(cutoff As CutoffModel) As String
            Return $"PayrollInput_{CutoffPart(cutoff)}.xlsx"
        End Function

        ''' <summary>"D2_Nov2026" (unang salita + "_" + ang natitira nang walang space).</summary>
        Public Shared Function CutoffPart(cutoff As CutoffModel) As String
            If cutoff Is Nothing Then Return "Cutoff"
            Dim label = If(cutoff.CutoffLabel, "").Trim()
            Dim parts = label.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
            Dim result As String
            If parts.Length >= 2 Then
                result = parts(0) & "_" & String.Concat(parts.Skip(1))
            ElseIf parts.Length = 1 Then
                result = parts(0)
            Else
                result = $"{cutoff.CycleType}_{cutoff.CutoffStart:yyyyMMdd}-{cutoff.CutoffEnd:yyyyMMdd}"
            End If
            Return SafeName(result)
        End Function

        Private Shared Function SafeName(value As String) As String
            Dim bad = IO.Path.GetInvalidFileNameChars()
            Dim chars = value.Select(Function(c) If(bad.Contains(c), "-"c, c)).ToArray()
            Return New String(chars)
        End Function

    End Class

End Namespace
