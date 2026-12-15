' File: GlobalShared/Helpers/CompensationRateRules.vb
' ============================================================
' D22 Compensation Rate (multiplier) - PURE LOGIC LANG (walang database, walang UI).
'
' Patakaran:
'   * May "Rate" na ang Compensation, gaya ng Overtime/Holiday. Halaga ng Hours/Minutes/Days entry =
'       Qty x (Hourly o Daily Rate ng empleyado) x Rate.   Default = 1 (100%, gaya ng dati).
'     Hal. NDIF Rate 0.10: 8 hrs x 80/hr x 0.10 = 64.00
'   * Amount na Input unit: walang epekto ang Rate (ang peso na tinype ang halaga) - laging 1 ang ise-save.
'   * Ang Basic Salary Code (+) at ang RETRO ay may sariling computation, kaya dapat 1 ang Rate nila.
'   * Night Diff. Code (General Settings > Code Mapping): Compensation na Hours/Minutes at Rate na mas mababa sa 1
'     (karaniwang 0.10), O Amount (gaya ng C1Pay: si Accounting ang nagkukuwenta ng peso). Exempt ito sa tax ng
'     Minimum Wage Earner kahit walang "NDIF" sa 2316 Component.
'   * Ang ND sa OT / Rest day / Holiday ay HIWALAY na code sa Overtime/Holiday (hal. NDOT 0.125) -
'     4 decimals na ang Rate doon (D22 SQL).
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class CompensationRateRules

        Private Sub New()
        End Sub

        Public Const DefaultRate As Decimal = 1D

        ''' <summary>Pinakamataas na Rate na tinatanggap (hal. 3.38 = OT sa regular holiday na rest day). Pananggalang sa typo.</summary>
        Public Const MaxRate As Decimal = 10D

        ''' <summary>Ilang decimal ang naka-save (DECIMAL(9,4) sa tblCompensation, DECIMAL(18,4) sa tblOvertime/tblHoliday).</summary>
        Public Const RateDecimals As Integer = 4

        ''' <summary>Ang Rate na talagang ise-save: 1 kapag Amount ang unit; kung hindi, ni-round sa 4 decimals.</summary>
        Public Shared Function Normalize(unit As PayrollInputUnit, rate As Decimal) As Decimal
            If unit = PayrollInputUnit.Amount Then Return DefaultRate
            Return Math.Round(rate, RateDecimals, MidpointRounding.AwayFromZero)
        End Function

        ''' <summary>Validation ng Rate sa Save. Nothing = OK.</summary>
        Public Shared Function Validate(unit As PayrollInputUnit, rate As Decimal) As String
            If unit = PayrollInputUnit.Amount Then Return Nothing
            If rate <= 0D Then Return "Rate must be greater than 0 (1 = 100% of the employee's rate, 0.10 = 10%)."
            If rate > MaxRate Then Return $"Rate cannot be more than {MaxRate:0.##} (1 = 100% of the employee's rate, 0.10 = 10%)."
            Return Nothing
        End Function

        ''' <summary>Pang-display: 1 -> "1", 0.1 -> "0.10", 0.125 -> "0.125".</summary>
        Public Shared Function RateText(rate As Decimal) As String
            Return rate.ToString("0.00##")
        End Function

        ''' <summary>
        ''' Dugtong sa caption ng column sa Payroll Input Entry, para makita agad ng nag-e-encode ang multiplier
        ''' (hal. "Night Differential (hrs) x0.10"). Blangko kapag 1 o Amount.
        ''' </summary>
        Public Shared Function CaptionSuffix(unit As PayrollInputUnit, rate As Decimal) As String
            If unit = PayrollInputUnit.Amount OrElse rate = DefaultRate OrElse rate <= 0D Then Return ""
            Return " x" & RateText(rate)
        End Function

        ''' <summary>Catalog row para sa computation. Amount = Multiplier 1 (hindi ginagamit).</summary>
        Public Shared Function ToCatalogItem(c As CompensationModel, nightDiffCodeId As Integer?) As PayrollCatalogItem
            If c Is Nothing Then Return Nothing
            Return New PayrollCatalogItem With {
                .Category = ResultCategory.Compensation, .Code = c.Code, .Description = c.Description, .InputUnit = c.InputUnit,
                .Multiplier = If(c.InputUnit = PayrollInputUnit.Amount, DefaultRate, c.Rate),
                .TaxFlag = c.TaxFlag, .SSSFlag = c.SSSFlag, .PhilHealthFlag = c.PhilHealthFlag,
                .PagIbigFlag = c.PagIbigFlag, .IsActive = c.IsActive, .Component2316 = c.Component2316,
                .IsNightDiff = nightDiffCodeId.HasValue AndAlso c.Id = nightDiffCodeId.Value}
        End Function

        ''' <summary>General Settings: ang code na naka-map bilang Night Diff. Code. Nothing = OK.</summary>
        Public Shared Function NightDiffMappingError(c As CompensationModel) As String
            If c Is Nothing Then Return "Night Diff. Code points to a Compensation code that no longer exists."
            ' Amount = peso na kinuwenta na ni Accounting (C1Pay style) - walang Rate na susuriin.
            If c.InputUnit = PayrollInputUnit.Amount Then Return Nothing
            If c.InputUnit <> PayrollInputUnit.Hours AndAlso c.InputUnit <> PayrollInputUnit.Minutes Then
                Return $"Night Diff. Code '{c.Code}' must have Input unit = Hours, Minutes or Amount (Payroll Settings > Compensation). " &
                       "Days is not allowed because night differential is paid per hour."
            End If
            If c.Rate <= 0D OrElse c.Rate >= 1D Then
                Return $"Night Diff. Code '{c.Code}' has Rate {RateText(c.Rate)} (= {c.Rate * 100D:0.##}% of the hourly rate). " &
                       "Set its Rate in Payroll Settings > Compensation first, e.g. 0.10 for 10%."
            End If
            Return Nothing
        End Function

        ''' <summary>General Settings: dapat 1 ang Rate ng Basic Salary Code (+) - may sariling computation ang basic pay.</summary>
        Public Shared Function BasicCodeError(c As CompensationModel) As String
            If c Is Nothing Then Return Nothing
            If c.InputUnit <> PayrollInputUnit.Amount AndAlso c.Rate <> DefaultRate Then
                Return $"Basic Salary Code (+) '{c.Code}' must have Rate = 1 (Payroll Settings > Compensation). " &
                       "The basic pay has its own computation and does not use the Rate."
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' Babala sa Process: night diff na 100% pa rin (Rate 1 o higit). Mali iyon sa batas (10% lang), kaya Warning
        ''' (hinaharang ang Post hanggang maayos). Nothing = OK.
        ''' </summary>
        Public Shared Function NightDiffRateWarning(item As PayrollCatalogItem) As String
            If item Is Nothing OrElse item.InputUnit = PayrollInputUnit.Amount Then Return Nothing
            Dim isNd = item.IsNightDiff OrElse
                       String.Equals(If(item.Component2316, "").Trim(), "NDIF", StringComparison.OrdinalIgnoreCase)
            If Not isNd OrElse item.Category <> ResultCategory.Compensation Then Return Nothing
            If item.Multiplier < 1D Then Return Nothing
            Return $"{item.Description} ({item.Code}) is night differential but its Rate is {RateText(item.Multiplier)} " &
                   $"(= {item.Multiplier * 100D:0.##}% of the hourly rate). Set the Rate in Payroll Settings > Compensation (e.g. 0.10), then Process again."
        End Function

    End Class
End Namespace
