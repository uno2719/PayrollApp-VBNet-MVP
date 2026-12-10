' File: GlobalShared/Models/PayrollReportModels.vb
' D12: Payroll Register at Remittance Summary (Reports > Payroll / Reports > Statutory).
' Puro data lang dito (walang database, walang UI) para magamit ng builders at ng unit tests.
Imports System.Globalization

Namespace GlobalShared.Models

    ' ======================================================================
    ' SHARED
    ' ======================================================================

    ''' <summary>Live na detalye ng empleyado para sa reports (pangalan, department, gov't IDs).</summary>
    Public Class ReportEmployeeInfo
        Public Property RecordId As Integer
        Public Property LastName As String
        Public Property FirstName As String
        Public Property MiddleName As String
        Public Property Suffix As String
        Public Property DepartmentName As String
        Public Property BranchName As String
        Public Property PositionName As String
        Public Property SSSNo As String
        Public Property PhilHealthNo As String
        Public Property PagIBIGNo As String
        Public Property TIN As String
    End Class

    ''' <summary>Header ng company para sa title rows ng Excel.</summary>
    Public Class ReportCompanyInfo
        Public Property CompanyName As String
        Public Property AddressText As String
        ''' <summary>Registration no. ng company kada AgencyType (SSS / PHILHEALTH / PAGIBIG / BIR).</summary>
        Public Property AgencyNumbers As Dictionary(Of String, String) =
            New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

        Public Function AgencyNo(agencyType As String) As String
            Dim value As String = Nothing
            If AgencyNumbers IsNot Nothing AndAlso AgencyNumbers.TryGetValue(agencyType, value) Then Return If(value, "")
            Return ""
        End Function
    End Class

    ' ======================================================================
    ' PAYROLL REGISTER
    ' ======================================================================

    Public Enum RegisterGroupBy
        None = 0
        Department = 1
        Branch = 2
        PayCycle = 3
        Cutoff = 4
        ''' <summary>D15: Taxable / Minimum Wage Earner (MWE).</summary>
        TaxStatus = 5
    End Enum

    Public Enum RegisterSection
        Earning = 0
        Statutory = 1
        Deduction = 2
        Loan = 3
        Total = 4
        Employer = 5
    End Enum

    Public Class RegisterOptions
        Public Property GroupBy As RegisterGroupBy = RegisterGroupBy.Department
        ''' <summary>Dagdag na column ng Qty (oras / araw / minuto) bago ang amount ng bawat earning/deduction code.</summary>
        Public Property ShowQuantities As Boolean = False
        ''' <summary>Dagdag na columns ng employer share (SSS ER, MPF ER, ECC, PhilHealth ER, Pag-IBIG ER).</summary>
        Public Property ShowEmployerShare As Boolean = False
        ''' <summary>
        ''' False = huwag isama ang allowance codes (Payroll Settings > Compensation > "Allowance (Payslip)"),
        ''' parehong patakaran ng Payslip: walang column, at ibinabawas sa Gross at Net. Hindi apektado ang deductions/tax.
        ''' </summary>
        Public Property IncludeAllowance As Boolean = True
        Public Property GeneratedBy As String
    End Class

    ''' <summary>Hilaw na data ng register (galing sa repository).</summary>
    Public Class RegisterSource
        Public Property Cutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        Public Property Headers As List(Of PayrollResultModel) = New List(Of PayrollResultModel)()
        Public Property Lines As List(Of PayrollResultLineModel) = New List(Of PayrollResultLineModel)()
        Public Property Employees As List(Of ReportEmployeeInfo) = New List(Of ReportEmployeeInfo)()
        Public Property Company As ReportCompanyInfo = New ReportCompanyInfo()
        ''' <summary>Mga Compensation code na naka-check ang "Allowance (Payslip)".</summary>
        Public Property AllowanceCodes As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ''' <summary>Isang amount (o qty) column ng register. Ang Key ang susi sa RegisterRow.Values.</summary>
    Public Class RegisterColumn
        Public Property Key As String
        Public Property Caption As String
        Public Property Section As RegisterSection
        ''' <summary>True = Qty column (4 decimals, hindi pera).</summary>
        Public Property IsQuantity As Boolean
        ''' <summary>Hal. "BASIC" / "OVERTIME" / "LOAN" (blangko para sa fixed columns tulad ng GROSS).</summary>
        Public Property Category As String
        Public Property Code As String
    End Class

    ''' <summary>Isang row ng register: isang empleyado sa isang cutoff.</summary>
    Public Class RegisterRow
        Public Property No As Integer
        Public Property CutoffID As Integer
        Public Property CutoffLabel As String
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property BranchName As String
        Public Property PositionName As String
        Public Property PayCycle As String
        ''' <summary>D15: Minimum Wage Earner sa cutoff na ito (snapshot ng tblPayrollResult.IsMinimumWage).</summary>
        Public Property IsMinimumWage As Boolean
        ''' <summary>Text ng grupo (hal. pangalan ng Department). Blangko kapag RegisterGroupBy.None.</summary>
        Public Property GroupText As String
        Public Property Values As Dictionary(Of String, Decimal) = New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
        ''' <summary>May laman kapag hindi tugma ang mga linya sa header (Gross / Total deductions / Net). Dapat laging blangko.</summary>
        Public Property CheckText As String
        Public Property WarningText As String

        Public Function GetValue(key As String) As Decimal
            Dim v As Decimal
            If Values.TryGetValue(key, v) Then Return v
            Return 0D
        End Function
    End Class

    ''' <summary>Ang nabuong register (handa nang ipakita sa grid at isulat sa Excel).</summary>
    Public Class RegisterTable
        Public Property Cutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        Public Property Company As ReportCompanyInfo = New ReportCompanyInfo()
        Public Property Options As RegisterOptions = New RegisterOptions()
        Public Property Columns As List(Of RegisterColumn) = New List(Of RegisterColumn)()
        Public Property Rows As List(Of RegisterRow) = New List(Of RegisterRow)()
        ''' <summary>Detalye ng bawat linya (para sa "Detail" sheet - pang-pivot kontra C1Pay).</summary>
        Public Property Lines As List(Of RegisterDetailLine) = New List(Of RegisterDetailLine)()
        Public Property GeneratedAt As DateTime = DateTime.Now
        ''' <summary>Kabuuang allowance na hindi isinama (IncludeAllowance = False).</summary>
        Public Property ExcludedAllowance As Decimal

        ''' <summary>"" o " (allowance excluded)" - idinudugtong sa title.</summary>
        Public ReadOnly Property AllowanceNote As String
            Get
                Return If(Options.IncludeAllowance, "", " (allowance excluded)")
            End Get
        End Property

        ''' <summary>True kung may kahit isang cutoff na hindi pa Posted.</summary>
        Public ReadOnly Property IsDraft As Boolean
            Get
                Return Cutoffs.Any(Function(c) c.Status <> CutoffStatus.Posted)
            End Get
        End Property

        Public ReadOnly Property GroupCaption As String
            Get
                Select Case Options.GroupBy
                    Case RegisterGroupBy.Department : Return "Department"
                    Case RegisterGroupBy.Branch : Return "Branch"
                    Case RegisterGroupBy.PayCycle : Return "Pay Cycle"
                    Case RegisterGroupBy.Cutoff : Return "Cutoff"
                    Case RegisterGroupBy.TaxStatus : Return "Tax Status"
                    Case Else : Return ""
                End Select
            End Get
        End Property

        Public ReadOnly Property PeriodText As String
            Get
                If Cutoffs.Count = 0 Then Return ""
                Dim fmt = "MMM d, yyyy"
                Dim inv = CultureInfo.InvariantCulture
                If Cutoffs.Count = 1 Then
                    Dim c = Cutoffs(0)
                    Return $"{If(c.CutoffLabel, c.CycleType)}  -  {c.CutoffStart.ToString(fmt, inv)} to {c.CutoffEnd.ToString(fmt, inv)}"
                End If
                Return String.Join("; ", Cutoffs.Select(Function(c) $"{If(c.CutoffLabel, c.CycleType)} ({c.CutoffStart.ToString("MMM d", inv)}-{c.CutoffEnd.ToString("MMM d", inv)})"))
            End Get
        End Property

        Public ReadOnly Property PayDateText As String
            Get
                Dim dates = Cutoffs.Select(Function(c) If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).Date).Distinct().OrderBy(Function(d) d).ToList()
                Return String.Join(", ", dates.Select(Function(d) d.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)))
            End Get
        End Property

        Public Function Total(key As String, Optional rows As IEnumerable(Of RegisterRow) = Nothing) As Decimal
            Dim src = If(rows, Me.Rows)
            Return src.Sum(Function(r) r.GetValue(key))
        End Function

        ''' <summary>Mga row na hindi tugma ang linya at header (dapat walang laman).</summary>
        Public ReadOnly Property MismatchCount As Integer
            Get
                Return Rows.Where(Function(r) Not String.IsNullOrEmpty(r.CheckText)).Count()
            End Get
        End Property
    End Class

    ''' <summary>Isang linya sa Detail sheet.</summary>
    Public Class RegisterDetailLine
        Public Property CutoffLabel As String
        Public Property PayDate As Date
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property LineType As String
        Public Property Category As String
        Public Property Code As String
        Public Property Description As String
        Public Property Qty As Decimal
        Public Property Unit As String
        Public Property RateUsed As Decimal
        Public Property Amount As Decimal
        Public Property Remark As String
    End Class

    ' ======================================================================
    ' REMITTANCE SUMMARY (per PAY MONTH)
    ' ======================================================================

    Public Enum RemittanceAgency
        SSS = 0
        PhilHealth = 1
        PagIbig = 2
        Tax = 3
    End Enum

    ''' <summary>Isang pay month sa dropdown (lahat ng cutoff na ang Pay Date - o Cutoff End kung wala - ay nasa buwang iyon).</summary>
    Public Class RemittanceMonthModel
        ''' <summary>YYYYMM (kapareho ng PayrollComputationRules.PayMonthKey).</summary>
        Public Property MonthKey As Integer
        ''' <summary>Mga cutoff na may results (Processed o Posted).</summary>
        Public Property Cutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        ''' <summary>Mga cutoff ng parehong buwan na Draft pa (hindi pa na-process) - babala lang.</summary>
        Public Property DraftCutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()

        Public ReadOnly Property MonthStart As Date
            Get
                Return New Date(MonthKey \ 100, MonthKey Mod 100, 1)
            End Get
        End Property

        Public ReadOnly Property DisplayLabel As String
            Get
                Dim parts = Cutoffs.GroupBy(Function(c) c.Status).Select(Function(g) g.Count() & " " & g.Key.ToString())
                Return MonthStart.ToString("MMMM yyyy", CultureInfo.InvariantCulture) & "  -  " & Cutoffs.Count &
                       If(Cutoffs.Count = 1, " cutoff", " cutoffs") & " (" & String.Join(", ", parts) & ")" &
                       If(DraftCutoffs.Count > 0, $"  [{DraftCutoffs.Count} not processed]", "")
            End Get
        End Property
    End Class

    Public Class RemittanceOptions
        ''' <summary>False = Posted cutoffs lang. True = kasama ang Processed (DRAFT) - pang-parallel run.</summary>
        Public Property IncludeUnposted As Boolean = True
        Public Property GeneratedBy As String
    End Class

    ''' <summary>Hilaw na data ng isang pay month (galing sa repository).</summary>
    Public Class RemittanceSource
        Public Property Month As RemittanceMonthModel
        Public Property Headers As List(Of PayrollResultModel) = New List(Of PayrollResultModel)()
        Public Property Employees As List(Of ReportEmployeeInfo) = New List(Of ReportEmployeeInfo)()
        Public Property Company As ReportCompanyInfo = New ReportCompanyInfo()
        ''' <summary>D14: Posted na 13th month na ang Pay Date ay nasa buwan (Tax lang ang apektado).</summary>
        Public Property ThirteenthMonth As List(Of ThirteenthMonthTaxRow) = New List(Of ThirteenthMonthTaxRow)()
    End Class

    ''' <summary>
    ''' Isang empleyado sa isang agency para sa buong pay month (pinagsama ang lahat ng cutoff niya sa buwan).
    ''' Iisang class para sa 4 na agency; ang Excel/grid ang pumipili ng columns.
    ''' </summary>
    Public Class RemittanceRow
        Public Property No As Integer
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property LastName As String
        Public Property FirstName As String
        Public Property MiddleName As String
        Public Property Suffix As String
        Public Property DepartmentName As String
        ''' <summary>SSS No. / PhilHealth No. / Pag-IBIG MID No. / TIN (depende sa agency).</summary>
        Public Property IdNumber As String
        ''' <summary>Pinakamataas na lookup base ng buwan (ang ginamit sa bracket). HULA: ito ang "monthly compensation" ng report.</summary>
        Public Property Basis As Decimal
        Public Property EE As Decimal
        Public Property ER As Decimal
        Public Property ECC As Decimal
        Public Property MpfEE As Decimal
        Public Property MpfER As Decimal
        ' Tax
        Public Property GrossPay As Decimal
        Public Property TaxableIncome As Decimal
        Public Property WithholdingTax As Decimal
        Public Property IsMinimumWage As Boolean
        ''' <summary>Ilang cutoff ang pinagsama.</summary>
        Public Property CutoffCount As Integer

        Public ReadOnly Property FullName As String
            Get
                Dim first = Trim(FirstName)
                If Not String.IsNullOrWhiteSpace(Suffix) Then first &= " " & Suffix.Trim()
                Dim mi = If(String.IsNullOrWhiteSpace(MiddleName), "", " " & MiddleName.Trim().Substring(0, 1) & ".")
                Return $"{Trim(LastName)}, {first}{mi}"
            End Get
        End Property

        Public ReadOnly Property MissingId As Boolean
            Get
                Return String.IsNullOrWhiteSpace(IdNumber)
            End Get
        End Property

        Public ReadOnly Property TotalEE As Decimal
            Get
                Return EE + MpfEE
            End Get
        End Property

        Public ReadOnly Property TotalER As Decimal
            Get
                Return ER + MpfER + ECC
            End Get
        End Property

        Public ReadOnly Property Total As Decimal
            Get
                Return TotalEE + TotalER
            End Get
        End Property

        ''' <summary>Gross bawas Taxable (contributions + non-taxable earnings + MWE exempt).</summary>
        Public ReadOnly Property NonTaxable As Decimal
            Get
                Return GrossPay - TaxableIncome
            End Get
        End Property

        Private Shared Function Trim(s As String) As String
            Return If(s, "").Trim()
        End Function
    End Class

    ''' <summary>Ang nabuong remittance summary ng isang pay month (4 na listahan).</summary>
    Public Class RemittanceReport
        Public Property Month As RemittanceMonthModel
        ''' <summary>Ang mga cutoff na talagang isinama (depende sa IncludeUnposted).</summary>
        Public Property IncludedCutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        ''' <summary>Processed pero hindi isinama (IncludeUnposted = False).</summary>
        Public Property ExcludedCutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        Public Property Company As ReportCompanyInfo = New ReportCompanyInfo()
        Public Property Options As RemittanceOptions = New RemittanceOptions()
        Public Property GeneratedAt As DateTime = DateTime.Now

        Public Property Sss As List(Of RemittanceRow) = New List(Of RemittanceRow)()
        Public Property PhilHealth As List(Of RemittanceRow) = New List(Of RemittanceRow)()
        Public Property PagIbig As List(Of RemittanceRow) = New List(Of RemittanceRow)()
        Public Property Tax As List(Of RemittanceRow) = New List(Of RemittanceRow)()

        Public ReadOnly Property IsDraft As Boolean
            Get
                Return IncludedCutoffs.Any(Function(c) c.Status <> CutoffStatus.Posted)
            End Get
        End Property

        Public Function RowsFor(agency As RemittanceAgency) As List(Of RemittanceRow)
            Select Case agency
                Case RemittanceAgency.SSS : Return Sss
                Case RemittanceAgency.PhilHealth : Return PhilHealth
                Case RemittanceAgency.PagIbig : Return PagIbig
                Case Else : Return Tax
            End Select
        End Function

        Public Shared Function AgencyName(agency As RemittanceAgency) As String
            Select Case agency
                Case RemittanceAgency.SSS : Return "SSS"
                Case RemittanceAgency.PhilHealth : Return "PhilHealth"
                Case RemittanceAgency.PagIbig : Return "Pag-IBIG"
                Case Else : Return "Withholding Tax"
            End Select
        End Function

        ''' <summary>AgencyType sa tblCompanyAgencyRegistration.</summary>
        Public Shared Function AgencyType(agency As RemittanceAgency) As String
            Select Case agency
                Case RemittanceAgency.SSS : Return "SSS"
                Case RemittanceAgency.PhilHealth : Return "PHILHEALTH"
                Case RemittanceAgency.PagIbig : Return "PAGIBIG"
                Case Else : Return "BIR"
            End Select
        End Function

        Public Shared Function IdCaption(agency As RemittanceAgency) As String
            Select Case agency
                Case RemittanceAgency.SSS : Return "SSS No."
                Case RemittanceAgency.PhilHealth : Return "PhilHealth No."
                Case RemittanceAgency.PagIbig : Return "Pag-IBIG MID No."
                Case Else : Return "TIN"
            End Select
        End Function
    End Class

    ' ======================================================================
    ' WITHHOLDING TAX ON COMPENSATION (D15) - pang-BIR 1601-C (kada buwan) o Year to date
    ' ======================================================================

    Public Class WithholdingTaxOptions
        ''' <summary>False = Posted cutoffs lang. True = kasama ang Processed (DRAFT) - pang-parallel run.</summary>
        Public Property IncludeUnposted As Boolean = True
        ''' <summary>True = Enero hanggang sa napiling buwan (parehong taon).</summary>
        Public Property YearToDate As Boolean = False
        Public Property GeneratedBy As String
    End Class

    ''' <summary>Hilaw na data (galing sa repository).</summary>
    Public Class WithholdingTaxSource
        ''' <summary>Ang mga pay month na sakop (isa, o Enero hanggang sa napili kapag Year to date).</summary>
        Public Property Months As List(Of RemittanceMonthModel) = New List(Of RemittanceMonthModel)()
        Public Property Headers As List(Of PayrollResultModel) = New List(Of PayrollResultModel)()
        Public Property Lines As List(Of PayrollResultLineModel) = New List(Of PayrollResultLineModel)()
        Public Property Employees As List(Of ReportEmployeeInfo) = New List(Of ReportEmployeeInfo)()
        Public Property Company As ReportCompanyInfo = New ReportCompanyInfo()
        ''' <summary>D14: Posted na 13th month na ang Pay Date ay nasa mga buwang sakop.</summary>
        Public Property ThirteenthMonth As List(Of ThirteenthMonthTaxRow) = New List(Of ThirteenthMonthTaxRow)()
        ''' <summary>Mga Compensation code na naka-check ang "De minimis".</summary>
        Public Property DeminimisCodes As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ''' <summary>Isang empleyado: kabuuan ng lahat ng cutoff na sakop.</summary>
    Public Class WithholdingTaxRow
        Public Property No As Integer
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property LastName As String
        Public Property FirstName As String
        Public Property MiddleName As String
        Public Property Suffix As String
        Public Property Tin As String
        Public Property DepartmentName As String
        Public Property IsMinimumWage As Boolean
        Public Property CutoffCount As Integer

        ''' <summary>Kabuuang compensation = Gross pay - taxable na kaltas (late/absent/LWOP).</summary>
        Public Property Compensation As Decimal
        ''' <summary>MWE: Statutory Minimum Wage (BASIC + RETRO, bawas ang late/absent).</summary>
        Public Property MweBasic As Decimal
        ''' <summary>MWE: Holiday / Overtime pay.</summary>
        Public Property MweHolidayOvertime As Decimal
        ''' <summary>13th month at iba pang benefits (Bonus na hindi taxable).</summary>
        Public Property ThirteenthMonthBenefits As Decimal
        Public Property DeMinimis As Decimal
        ''' <summary>SSS (EE + MPF) + PhilHealth + Pag-IBIG ng empleyado (hindi MWE).</summary>
        Public Property Contributions As Decimal
        Public Property OtherNonTaxable As Decimal
        Public Property TaxableCompensation As Decimal
        Public Property TaxWithheld As Decimal

        Public ReadOnly Property TotalNonTaxable As Decimal
            Get
                Return MweBasic + MweHolidayOvertime + ThirteenthMonthBenefits + DeMinimis + Contributions + OtherNonTaxable
            End Get
        End Property

        ''' <summary>Compensation - Non-taxable - Taxable. Dapat 0 (may laman = i-check ang result o setup).</summary>
        Public ReadOnly Property Difference As Decimal
            Get
                Return Compensation - TotalNonTaxable - TaxableCompensation
            End Get
        End Property

        Public ReadOnly Property MissingTin As Boolean
            Get
                Return String.IsNullOrWhiteSpace(Tin)
            End Get
        End Property

        Public ReadOnly Property FullName As String
            Get
                Dim firstPart = String.Join(" ", {FirstName, MiddleName, Suffix}.
                                                 Where(Function(x) Not String.IsNullOrWhiteSpace(x)).Select(Function(x) x.Trim()))
                If String.IsNullOrWhiteSpace(firstPart) Then Return If(LastName, "").Trim()
                Return $"{If(LastName, "").Trim()}, {firstPart}"
            End Get
        End Property
    End Class

    Public Class WithholdingTaxReport
        Public Property Months As List(Of RemittanceMonthModel) = New List(Of RemittanceMonthModel)()
        Public Property IncludedCutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        Public Property ExcludedCutoffs As List(Of CutoffModel) = New List(Of CutoffModel)()
        Public Property Rows As List(Of WithholdingTaxRow) = New List(Of WithholdingTaxRow)()
        Public Property Company As ReportCompanyInfo = New ReportCompanyInfo()
        Public Property Options As WithholdingTaxOptions = New WithholdingTaxOptions()
        Public Property GeneratedAt As DateTime = DateTime.Now

        Public ReadOnly Property IsDraft As Boolean
            Get
                Return IncludedCutoffs.Any(Function(c) c.Status <> CutoffStatus.Posted)
            End Get
        End Property

        ''' <summary>Hal. "December 2026" o "January - December 2026 (Year to date)".</summary>
        Public ReadOnly Property PeriodText As String
            Get
                If Months.Count = 0 Then Return ""
                Dim inv = CultureInfo.InvariantCulture
                Dim last = Months.Max(Function(m) m.MonthStart)
                If Not Options.YearToDate Then Return last.ToString("MMMM yyyy", inv)
                Return $"{New Date(last.Year, 1, 1).ToString("MMMM", inv)} - {last.ToString("MMMM yyyy", inv)} (Year to date)"
            End Get
        End Property

        Public Function Total(selector As Func(Of WithholdingTaxRow, Decimal)) As Decimal
            Return Rows.Sum(selector)
        End Function
    End Class

End Namespace
