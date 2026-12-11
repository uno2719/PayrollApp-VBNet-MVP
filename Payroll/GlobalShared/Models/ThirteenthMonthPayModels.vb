' File: GlobalShared/Models/ThirteenthMonthPayModels.vb
' D14 13th Month Pay (computation sa app). Ang ThirteenthMonthModels.vb ay para sa payslip dialog (Excel).
Namespace GlobalShared.Models

    Public Enum ThirteenthMonthStatus As Byte
        Draft = 0
        ''' <summary>FINAL: naka-lock ang mga halaga; saka lang pwede ang bank file at payslip email.</summary>
        Posted = 1
    End Enum

    Public NotInheritable Class ThirteenthMonthRateType
        Private Sub New()
        End Sub
        Public Const Monthly As String = "Monthly"
        Public Const Daily As String = "Daily"
        Public Const Mixed As String = "Mixed"
    End Class

    ''' <summary>tbl13thMonthSettings (isang row).</summary>
    Public Class ThirteenthMonthSettings
        ''' <summary>Pinakamababang buwan ng serbisyo sa taon. 1 ang nasa DOLE advisory.</summary>
        Public Property MinServiceMonths As Decimal = 1D
        Public Property DeductLwop As Boolean = True
        Public Property DeductLate As Boolean = False
        ''' <summary>Ilang huling cutoff ang ia-average para sa Daily cutoffs na wala pa.</summary>
        Public Property EstimateCutoffs As Integer = 6
    End Class

    ''' <summary>Bonus code at kung kasama ito sa 90k ceiling.</summary>
    Public Class ThirteenthMonthBonusFlag
        Public Property Code As String
        Public Property Description As String
        Public Property TaxFlag As Boolean
        Public Property CountsToCeiling As Boolean
    End Class

    ''' <summary>tbl13thMonthRelease.</summary>
    Public Class ThirteenthMonthRelease
        Public Property ReleaseId As Integer
        Public Property PayYear As Integer
        Public Property Title As String
        Public Property PayDate As Date
        ''' <summary>Hanggang kailan binibilang ang buwan ng Monthly-rated (default Dec 31 = project).</summary>
        Public Property CoverTo As Date
        ''' <summary>% ng buong-taong 13th month na dapat naibigay na PAGKATAPOS ng release na ito (hal. 50 sa Hunyo, 100 sa Disyembre).</summary>
        Public Property PercentToDate As Decimal = 100D
        ''' <summary>True = isasama sa bank file ng payroll na may parehong Pay Date (walang sariling bank file).</summary>
        Public Property PayWithPayroll As Boolean
        Public Property Status As ThirteenthMonthStatus
        Public Property Ceiling As Decimal
        Public Property MinServiceMonths As Decimal = 1D
        Public Property DeductLwop As Boolean = True
        Public Property DeductLate As Boolean
        Public Property ComputedBy As String
        Public Property ComputedDate As DateTime?
        Public Property PostedBy As String
        Public Property PostedDate As DateTime?
        Public Property CreatedBy As String

        Public ReadOnly Property IsPosted As Boolean
            Get
                Return Status = ThirteenthMonthStatus.Posted
            End Get
        End Property

        Public ReadOnly Property DisplayLabel As String
            Get
                Return $"{Title}  (pay date {PayDate.ToString("MM/dd/yyyy", Globalization.CultureInfo.InvariantCulture)}) - {Status}"
            End Get
        End Property
    End Class

    ''' <summary>tbl13thMonthOpening: mga halaga ng taon na WALA sa app (hal. 2026 sa C1Pay).</summary>
    Public Class ThirteenthMonthOpening
        Public Property PayYear As Integer
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        ''' <summary>Kabuuang BASIC (+RETRO) habang Daily-rated.</summary>
        Public Property DailyBasic As Decimal
        ''' <summary>Petsa kung kailan naging Monthly-rated, kung lumipat sa loob ng taon bago ang app.</summary>
        Public Property MonthlySince As Date?
        ''' <summary>KABUUANG LWOP ng taon (ang app ang maghahati sa 12).</summary>
        Public Property Lwop As Decimal
        Public Property Late As Decimal
        ''' <summary>Ibang bonus/benefits na kasama sa 90k.</summary>
        Public Property OtherBenefits As Decimal
        ''' <summary>13th month na naibigay na sa taon, sa labas ng app.</summary>
        Public Property Paid13th As Decimal
    End Class

    ''' <summary>Empleyado na pagkukunan ng computation.</summary>
    Public Class ThirteenthMonthEmployee
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property PayCycle As String
        Public Property BasicSalary As Decimal?
        Public Property DailyRate As Decimal?
        Public Property MinimumWage As Boolean
        Public Property PayrollFlag As Boolean = True
        Public Property IsActive As Boolean = True
        Public Property DateJoined As Date?
        Public Property DateRegularization As Date?
        Public Property DateResigned As Date?
        Public Property DateRetired As Date?
        Public Property DateTerminated As Date?
        Public Property DateEndOfContract As Date?

        Public ReadOnly Property DateSeparated As Date?
            Get
                Dim result As Date? = Nothing
                For Each d In {DateResigned, DateRetired, DateTerminated, DateEndOfContract}
                    If d.HasValue AndAlso (Not result.HasValue OrElse d.Value.Date < result.Value) Then result = d.Value.Date
                Next
                Return result
            End Get
        End Property
    End Class

    ''' <summary>Isang payroll result ng empleyado (isang cutoff na ang Pay Date ay nasa taon).</summary>
    Public Class ThirteenthMonthPayrollRow
        Public Property RecordId As Integer
        Public Property CutoffID As Integer
        Public Property CutoffStart As Date
        Public Property PayDate As Date
        Public Property PayCycle As String
        Public Property RateBasis As Byte
        Public Property BasicPay As Decimal
        Public Property RetroPay As Decimal
        Public Property Lwop As Decimal
        Public Property Late As Decimal
        ''' <summary>Non-taxable na Bonus na naka-flag sa 90k.</summary>
        Public Property Benefits As Decimal
        Public Property TaxableIncome As Decimal
        Public Property DaysWorked As Decimal?
    End Class

    ''' <summary>Naibigay na sa naunang Posted release ng parehong taon.</summary>
    Public Class ThirteenthMonthPrior
        Public Property RecordId As Integer
        Public Property Gross As Decimal
        Public Property Lwop As Decimal
        Public Property Late As Decimal
    End Class

    ''' <summary>Lahat ng hilaw na data para sa Compute.</summary>
    Public Class ThirteenthMonthSource
        Public Property Employees As List(Of ThirteenthMonthEmployee) = New List(Of ThirteenthMonthEmployee)()
        Public Property RateHistory As List(Of RateHistoryRow) = New List(Of RateHistoryRow)()
        ''' <summary>Normalized na pay cycle na Daily Rate ang basis.</summary>
        Public Property DailyCycles As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Public Property Cutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        Public Property Payroll As List(Of ThirteenthMonthPayrollRow) = New List(Of ThirteenthMonthPayrollRow)()
        Public Property Openings As List(Of ThirteenthMonthOpening) = New List(Of ThirteenthMonthOpening)()
        Public Property Priors As List(Of ThirteenthMonthPrior) = New List(Of ThirteenthMonthPrior)()
        ''' <summary>Naka-save na rows ng release (para manatili ang mga in-edit ng user).</summary>
        Public Property Existing As List(Of ThirteenthMonthPayRow) = New List(Of ThirteenthMonthPayRow)()
        ''' <summary>Tax brackets kada normalized na pay cycle (ang version na umiiral sa Pay Date).</summary>
        Public Property TaxBrackets As Dictionary(Of String, List(Of IncomeTaxBracketModel)) =
            New Dictionary(Of String, List(Of IncomeTaxBracketModel))(StringComparer.OrdinalIgnoreCase)
        Public Property LwopCode As String
        Public Property Today As Date = Date.Today
    End Class

    ''' <summary>tbl13thMonthResult: isang empleyado sa isang release.</summary>
    Public Class ThirteenthMonthPayRow
        Public Property ReleaseId As Integer
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property PayCycle As String
        Public Property RateType As String
        Public Property IsMinimumWage As Boolean
        Public Property DateJoined As Date?
        Public Property DateSeparated As Date?
        Public Property ServiceMonths As Decimal

        ' Monthly part
        Public Property MonthlyFrom As Date?
        Public Property MonthlyTo As Date?
        Public Property MonthlyMonths As Decimal
        Public Property LatestBasic As Decimal
        Public Property MonthlyPart As Decimal

        ' Daily part
        Public Property LatestDailyRate As Decimal
        Public Property DailyActual As Decimal
        Public Property DailyOpening As Decimal
        Public Property EstimateCount As Integer
        Public Property DailyEstimateAuto As Decimal
        Public Property DailyEstimateOverride As Decimal?
        Public Property DailyPart As Decimal

        ''' <summary>Buong-taong 13th month bago ang LWOP.</summary>
        Public Property FullAmount As Decimal
        Public Property LwopTotal As Decimal
        Public Property LateTotal As Decimal
        Public Property PriorGross As Decimal
        Public Property PriorLwop As Decimal
        Public Property PriorLate As Decimal
        Public Property OtherBenefits As Decimal

        ' Sa release na ito
        Public Property Gross As Decimal
        Public Property Lwop As Decimal
        Public Property Late As Decimal
        Public Property NonTaxable As Decimal
        Public Property Taxable As Decimal
        Public Property TaxBaseCycle As String
        Public Property TaxBase As Decimal
        Public Property TaxBaseDays As Decimal?
        Public Property TaxAuto As Decimal
        Public Property TaxOverride As Decimal?
        Public Property Tax As Decimal
        Public Property NetPay As Decimal

        Public Property IsIncluded As Boolean
        ''' <summary>Pinili ng user (Nothing = sundin ang patakaran).</summary>
        Public Property IncludeOverride As Boolean?
        Public Property AutoExcludeReason As String
        ''' <summary>Mga babala mula sa source data (hindi nagbabago sa pag-edit ng row).</summary>
        Public Property SourceWarning As String
        Public Property Remarks As String

        Public Property M01 As Decimal
        Public Property M02 As Decimal
        Public Property M03 As Decimal
        Public Property M04 As Decimal
        Public Property M05 As Decimal
        Public Property M06 As Decimal
        Public Property M07 As Decimal
        Public Property M08 As Decimal
        Public Property M09 As Decimal
        Public Property M10 As Decimal
        Public Property M11 As Decimal
        Public Property M12 As Decimal

        ' Excel ng Accounting (Compare)
        Public Property RefGross As Decimal?
        Public Property RefLwop As Decimal?
        Public Property RefTax As Decimal?
        Public Property RefNet As Decimal?

        ' ---- Hindi naka-save ----
        ''' <summary>Babala na galing sa halaga (kinukuwenta ng ThirteenthMonthRules.Compute).</summary>
        Public Property AmountWarning As String

        ''' <summary>Daily estimate na ginagamit: ang in-edit ng user, o ang awtomatiko.</summary>
        Public ReadOnly Property DailyEstimate As Decimal
            Get
                Return If(DailyEstimateOverride, DailyEstimateAuto)
            End Get
        End Property

        Public ReadOnly Property DailyTotal As Decimal
            Get
                Return DailyActual + DailyOpening + DailyEstimate
            End Get
        End Property

        ''' <summary>Gross na bawas na ang LWOP/late: ito ang "13th month benefit" sa 90k at sa 1601-C.</summary>
        Public ReadOnly Property Benefit As Decimal
            Get
                Return Gross - Lwop - Late
            End Get
        End Property

        Public ReadOnly Property RefDifference As Decimal?
            Get
                If Not RefGross.HasValue Then Return Nothing
                Return FullAmount - RefGross.Value
            End Get
        End Property

        ''' <summary>Paliwanag ng pagkakaiba sa Excel ng Accounting.</summary>
        Public ReadOnly Property CompareText As String
            Get
                Return Global.Payroll.GlobalShared.Helpers.ThirteenthMonthRules.CompareText(Me)
            End Get
        End Property

        Public ReadOnly Property HasWarning As Boolean
            Get
                Return IsIncluded AndAlso (Not String.IsNullOrEmpty(SourceWarning) OrElse Not String.IsNullOrEmpty(AmountWarning))
            End Get
        End Property

        Public ReadOnly Property StatusText As String
            Get
                If Not IsIncluded Then
                    Return "Not included" & If(String.IsNullOrEmpty(AutoExcludeReason), "", ": " & AutoExcludeReason)
                End If
                Dim parts = {SourceWarning, AmountWarning}.Where(Function(s) Not String.IsNullOrEmpty(s)).ToList()
                If Not String.IsNullOrEmpty(AutoExcludeReason) Then parts.Insert(0, "Included manually (" & AutoExcludeReason & ")")
                Return If(parts.Count = 0, "OK", String.Join("; ", parts))
            End Get
        End Property

        Public Sub AddToMonth(month As Integer, amount As Decimal)
            Select Case month
                Case 1 : M01 += amount
                Case 2 : M02 += amount
                Case 3 : M03 += amount
                Case 4 : M04 += amount
                Case 5 : M05 += amount
                Case 6 : M06 += amount
                Case 7 : M07 += amount
                Case 8 : M08 += amount
                Case 9 : M09 += amount
                Case 10 : M10 += amount
                Case 11 : M11 += amount
                Case 12 : M12 += amount
            End Select
        End Sub
    End Class

    ''' <summary>Posted na 13th month para sa 1601-C / Withholding Tax / Remittance.</summary>
    Public Class ThirteenthMonthTaxRow
        Public Property RecordId As Integer
        ''' <summary>D18: buwan ng Pay Date ng release (YYYYMM). 0 = hindi alam.</summary>
        Public Property MonthKey As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property IsMinimumWage As Boolean
        Public Property Amount As Decimal
        Public Property NonTaxable As Decimal
        Public Property Taxable As Decimal
        Public Property Tax As Decimal
    End Class

    ''' <summary>Posted na 13th month na isasama sa bank file ng payroll (PayWithPayroll).</summary>
    Public Class ThirteenthMonthPayoutRow
        Inherits PayrollPayoutRow
        Public Property PayDate As Date
    End Class

End Namespace
