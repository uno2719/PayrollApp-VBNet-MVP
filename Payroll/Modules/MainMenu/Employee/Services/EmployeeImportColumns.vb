' File: Modules/MainMenu/Employee/Services/EmployeeImportColumns.vb
' Iisang listahan ng columns ng Employee Import: ginagamit ng reader (pag-match ng header), ng validator
' (mga tinatanggap na value / code ng C1Pay) at ng template writer (Download template). Purong logic, walang DB.
Imports System.Globalization
Imports System.Text

Namespace Employee.Services

    Public Enum ImportColumnKind
        Text
        [Date]
        Number
        WholeNumber
        List
        Lookup
    End Enum

    Public Class ImportColumnDef
        Public Property Header As String
        Public Property Section As String
        Public Property Required As Boolean
        Public Property Kind As ImportColumnKind
        ''' <summary>Pangalan ng listahan sa ImportValueLists (para sa Kind = List).</summary>
        Public Property ListName As String
        ''' <summary>Table sa LookupTableRegistry (para sa Kind = Lookup).</summary>
        Public Property LookupTable As String
        Public Property Note As String
        ''' <summary>Ibang pangalan ng header na tinatanggap din (hal. ang header ng C1Pay file ni HR).</summary>
        Public Property Aliases As String() = Array.Empty(Of String)()
    End Class

    Public NotInheritable Class EmployeeImportColumns

        Private Sub New()
        End Sub

        Public Const SecPersonal As String = "Personal Info"
        Public Const SecEmployment As String = "Employment"
        Public Const SecEarnings As String = "Earnings"
        Public Const SecStatutory As String = "Statutory"

        ' Canonical headers (ito ang nasa template)
        Public Const EmployeeNo As String = "Employee No"
        Public Const LastName As String = "Last Name"
        Public Const FirstName As String = "First Name"
        Public Const MiddleName As String = "Middle Name"
        Public Const Suffix As String = "Suffix"
        Public Const BirthDate As String = "Birth Date"
        Public Const BirthPlace As String = "Birth Place"
        Public Const Gender As String = "Gender"
        Public Const CivilStatus As String = "Civil Status"
        Public Const Religion As String = "Religion"
        Public Const Citizenship As String = "Citizenship"
        Public Const EmailAddress As String = "Email Address"
        Public Const ContactNo As String = "Contact No"
        Public Const MailAddress1 As String = "Mailing Address 1"
        Public Const MailAddress2 As String = "Mailing Address 2"
        Public Const MailZipCode As String = "Mailing Zip Code"
        Public Const PermAddress1 As String = "Permanent Address 1"
        Public Const PermAddress2 As String = "Permanent Address 2"
        Public Const PermZipCode As String = "Permanent Zip Code"
        Public Const Status As String = "Status"
        Public Const EmploymentType As String = "Employment Type"
        Public Const WorkSchedule As String = "Work Schedule"
        Public Const Branch As String = "Branch"
        Public Const Department As String = "Department"
        Public Const Position As String = "Position"
        Public Const Category As String = "Category"
        Public Const JobClass As String = "Job Class"
        Public Const LeaveGroup As String = "Leave Group"
        Public Const ScheduleGroup As String = "Schedule Group"
        Public Const SuperiorEmployeeNo As String = "Superior Employee No"
        Public Const DateJoined As String = "Date Joined"
        Public Const DateRegularization As String = "Date Regularization"
        Public Const ContractEndDate As String = "Contract End Date"
        Public Const TimekeepingControlNo As String = "Timekeeping Control No"
        Public Const PayCycle As String = "Pay Cycle"
        Public Const BasicSalary As String = "Basic Salary"
        Public Const DailyRate As String = "Daily Rate"
        Public Const DaysInYear As String = "Days In Year"
        Public Const WorkHoursPerDay As String = "Work Hours Per Day"
        Public Const MinimumWage As String = "Minimum Wage"
        Public Const IncludeInPayroll As String = "Include in Payroll"
        Public Const PayBy As String = "Pay By"
        Public Const Bank As String = "Bank"
        Public Const BankAccountNo As String = "Bank Account No"
        Public Const TIN As String = "TIN"
        Public Const SSSNo As String = "SSS No"
        Public Const PhilHealthNo As String = "PhilHealth No"
        Public Const PagIbigNo As String = "Pag-IBIG No"
        Public Const PagIbigVoluntary As String = "Pag-IBIG Voluntary"

        ' Hindi ini-import, pero kilala (galing sa C1Pay file): para hindi lumabas na "unknown column".
        Public Const TaxFlag As String = "Tax Flag"
        Public Shared ReadOnly IgnoredHeaders As String() = {"FULL NAME", "COST CENTER", "HOURLY RATE"}

        Private Shared ReadOnly _all As List(Of ImportColumnDef) = BuildColumns()

        Public Shared ReadOnly Property All As IReadOnlyList(Of ImportColumnDef)
            Get
                Return _all
            End Get
        End Property

        Private Shared Function Col(header As String, section As String, required As Boolean, kind As ImportColumnKind,
                                    note As String, Optional listName As String = Nothing,
                                    Optional lookupTable As String = Nothing,
                                    Optional aliases As String() = Nothing) As ImportColumnDef
            Return New ImportColumnDef With {
                .Header = header, .Section = section, .Required = required, .Kind = kind, .Note = note,
                .ListName = listName, .LookupTable = lookupTable,
                .Aliases = If(aliases, Array.Empty(Of String)())
            }
        End Function

        Private Shared Function BuildColumns() As List(Of ImportColumnDef)
            Dim L As New List(Of ImportColumnDef)
            Dim P = SecPersonal, E = SecEmployment, R = SecEarnings, S = SecStatutory
            Dim T = ImportColumnKind.Text, D = ImportColumnKind.Date, N = ImportColumnKind.Number
            Dim W = ImportColumnKind.WholeNumber, LI = ImportColumnKind.List, LK = ImportColumnKind.Lookup

            L.Add(Col(EmployeeNo, P, True, T, "Unique. Existing na Employee No = Skip (o Update kung pinili).", aliases:={"Employee No.", "Emp No"}))
            L.Add(Col(LastName, P, True, T, ""))
            L.Add(Col(FirstName, P, True, T, ""))
            L.Add(Col(MiddleName, P, False, T, ""))
            L.Add(Col(Suffix, P, False, T, "Jr., Sr., III"))
            L.Add(Col(BirthDate, P, False, D, "MM/DD/YYYY", aliases:={"Birthdate"}))
            L.Add(Col(BirthPlace, P, False, T, "", aliases:={"Birthplace"}))
            L.Add(Col(Gender, P, False, LI, "MALE/FEMALE (tinatanggap din ang M/F)", listName:="Gender"))
            L.Add(Col(CivilStatus, P, False, LI, "", listName:="CivilStatus"))
            L.Add(Col(Religion, P, False, LI, "", listName:="Religion"))
            L.Add(Col(Citizenship, P, False, T, "e.g. Filipino"))
            L.Add(Col(EmailAddress, P, False, T, "Optional. Kailangan ng valid na email para ma-email ang Payslip."))
            L.Add(Col(ContactNo, P, False, T, "Text para hindi mawala ang leading 0"))
            L.Add(Col(MailAddress1, P, False, T, "", aliases:={"Mail Address 1"}))
            L.Add(Col(MailAddress2, P, False, T, "", aliases:={"Mail Address 2"}))
            L.Add(Col(MailZipCode, P, False, T, "", aliases:={"Mail Zip Code"}))
            L.Add(Col(PermAddress1, P, False, T, ""))
            L.Add(Col(PermAddress2, P, False, T, ""))
            L.Add(Col(PermZipCode, P, False, T, ""))
            L.Add(Col(Status, E, False, LI, "Active/Inactive (A/X). Blank = Active. Inactive ay nilalaktawan.", listName:="Status", aliases:={"Employee Status"}))
            L.Add(Col(EmploymentType, E, True, LI, "Tinatanggap din: C = Contractual, P/Permanent = Regular", listName:="EmploymentType"))
            L.Add(Col(WorkSchedule, E, False, LI, "", listName:="WorkSchedule"))
            L.Add(Col(Branch, E, False, LK, "Code o Name (Settings > Master Data)", lookupTable:="tblBranch"))
            L.Add(Col(Department, E, False, LK, "Code o Name", lookupTable:="tblDepartment"))
            L.Add(Col(Position, E, False, LK, "Code o Name", lookupTable:="tblPosition"))
            L.Add(Col(Category, E, False, LK, "Code o Name", lookupTable:="tblCategoryCode"))
            L.Add(Col(JobClass, E, False, LK, "Optional", lookupTable:="tblJobClass"))
            L.Add(Col(LeaveGroup, E, False, LK, "Code o Name (Leave Settings > Group)", lookupTable:="tblLeaveGroup"))
            L.Add(Col(ScheduleGroup, E, False, LK, "Code o Name", lookupTable:="tblScheduleGroup"))
            L.Add(Col(SuperiorEmployeeNo, E, False, T, "Employee No ng superior (existing o kasama sa file)"))
            L.Add(Col(DateJoined, E, True, D, "MM/DD/YYYY"))
            L.Add(Col(DateRegularization, E, False, D, "Regular lang. Blank = Date Joined + N months (setting sa Import)."))
            L.Add(Col(ContractEndDate, E, False, D, "Contractual lang. Blank = Date Joined + Contract Months - 1 day."))
            L.Add(Col(TimekeepingControlNo, E, False, T, ""))
            L.Add(Col(PayCycle, R, True, LI, "Dapat Active sa Pay Cycle Settings. Tinatanggap din: D/M/S/W", listName:="PayCycle"))
            L.Add(Col(BasicSalary, R, False, N, "Required kapag Basic Salary ang rate basis ng Pay Cycle"))
            L.Add(Col(DailyRate, R, False, N, "Required kapag Daily Rate ang rate basis. Sa Basic Salary, auto-compute."))
            L.Add(Col(DaysInYear, R, False, W, "e.g. 313 / 261", aliases:={"Tot Days Per Year", "Total Days Per Year"}))
            L.Add(Col(WorkHoursPerDay, R, False, N, "e.g. 8", aliases:={"Work Hr Per Day", "Work Hours Per"}))
            L.Add(Col(MinimumWage, R, False, LI, "Y/N (tinatanggap din ang 1/0). Default N", listName:="YesNo", aliases:={"Min Wage Flag"}))
            L.Add(Col(IncludeInPayroll, R, False, LI, "Y/N (1/0). Default Y", listName:="YesNo", aliases:={"Payroll Flag"}))
            L.Add(Col(PayBy, R, False, LI, "Bank/Cash/Cheque (B/C/Q). Default Bank", listName:="PayBy"))
            L.Add(Col(Bank, R, False, LK, "Code o Name, e.g. BDO", lookupTable:="tblBank", aliases:={"Bank Code"}))
            L.Add(Col(BankAccountNo, R, False, T, "Text para hindi mawala ang leading zeros", aliases:={"Bank Acc No", "Bank Account"}))
            L.Add(Col(TIN, S, False, T, "", aliases:={"TIN No"}))
            L.Add(Col(SSSNo, S, False, T, ""))
            L.Add(Col(PhilHealthNo, S, False, T, "", aliases:={"PHIC No"}))
            L.Add(Col(PagIbigNo, S, False, T, "", aliases:={"PIBG No"}))
            L.Add(Col(PagIbigVoluntary, S, False, N, "Kapag may laman, PAPALIT sa fixed na EE share", aliases:={"PIBG Voluntary"}))
            ' Hindi kasama sa template; kilala lang para sa C1Pay file (Z = zero rated -> Minimum Wage kung blangko iyon).
            L.Add(Col(TaxFlag, R, False, T, "", aliases:={}))
            Return L
        End Function

        ''' <summary>Mga column na isinusulat sa template (lahat maliban sa Tax Flag).</summary>
        Public Shared Function TemplateColumns() As List(Of ImportColumnDef)
            Return _all.Where(Function(c) c.Header <> TaxFlag).ToList()
        End Function

        ' =============================================
        ' FIXED LISTS (dropdowns)
        ' =============================================
        Public Shared ReadOnly Lists As New Dictionary(Of String, String())(StringComparer.OrdinalIgnoreCase) From {
            {"Gender", {"MALE", "FEMALE"}},
            {"CivilStatus", {"Single", "Married", "Separated", "Divorced", "Widowed"}},
            {"Religion", {"Catholic", "Islam", "Iglesia ni Cristo", "Evangelical", "Protestant", "Jehova's Witnesses",
                          "Seventh-day Adventist", "Latter-day Saints", "Church of Christ", "Others"}},
            {"Status", {"Active", "Inactive"}},
            {"EmploymentType", {"Probationary", "Regular", "Contractual", "Project-based", "Casual", "Seasonal"}},
            {"WorkSchedule", {"Full-time", "Part-time", "Internship"}},
            {"PayCycle", {"SemiMonthly", "Daily", "Monthly", "Weekly"}},
            {"YesNo", {"Y", "N"}},
            {"PayBy", {"Bank", "Cash", "Cheque"}}
        }

        ' =============================================
        ' HEADER MATCHING
        ' =============================================

        ''' <summary>"PIBG NO." / "Pibg No" / "pibg_no" -> "PIBGNO": walang space/tuldok/gitling, uppercase.</summary>
        Public Shared Function NormalizeHeader(text As String) As String
            Dim sb As New StringBuilder()
            For Each ch In If(text, String.Empty)
                If Char.IsLetterOrDigit(ch) Then sb.Append(Char.ToUpperInvariant(ch))
            Next
            Return sb.ToString()
        End Function

        ''' <summary>Hinahanap ang column definition ng isang header (canonical o alias). Nothing kung hindi kilala.</summary>
        Public Shared Function FindByHeader(header As String) As ImportColumnDef
            Dim key = NormalizeHeader(header)
            If key.Length = 0 Then Return Nothing
            For Each c In _all
                If NormalizeHeader(c.Header) = key Then Return c
                If c.Aliases.Any(Function(a) NormalizeHeader(a) = key) Then Return c
            Next
            Return Nothing
        End Function

        Public Shared Function IsIgnoredHeader(header As String) As Boolean
            Dim key = NormalizeHeader(header)
            Return IgnoredHeaders.Any(Function(h) NormalizeHeader(h) = key)
        End Function

        ' =============================================
        ' VALUE NORMALIZERS (tinatanggap ang buong salita at ang code ng C1Pay)
        ' Nothing = hindi makilala.
        ' =============================================

        Private Shared Function Key(value As String) As String
            Return If(value, String.Empty).Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "").Replace("_", "")
        End Function

        Public Shared Function NormalizeGender(value As String) As String
            Select Case Key(value)
                Case "M", "MALE" : Return "MALE"
                Case "F", "FEMALE" : Return "FEMALE"
                Case Else : Return Nothing
            End Select
        End Function

        Public Shared Function NormalizeEmploymentType(value As String) As String
            Select Case Key(value)
                Case "C", "CONTRACTUAL" : Return "Contractual"
                Case "P", "PERMANENT", "R", "REGULAR" : Return "Regular"
                Case "PROBATIONARY", "PROB" : Return "Probationary"
                Case "PROJECTBASED", "PROJECT" : Return "Project-based"
                Case "CASUAL" : Return "Casual"
                Case "SEASONAL" : Return "Seasonal"
                Case Else : Return Nothing
            End Select
        End Function

        Public Shared Function NormalizeWorkSchedule(value As String) As String
            Select Case Key(value)
                Case "FULLTIME", "FT" : Return "Full-time"
                Case "PARTTIME", "PT" : Return "Part-time"
                Case "INTERNSHIP", "INTERN" : Return "Internship"
                Case Else : Return Nothing
            End Select
        End Function

        Public Shared Function NormalizePayCycle(value As String) As String
            Select Case Key(value)
                Case "D", "DAILY" : Return "Daily"
                Case "M", "MONTHLY" : Return "Monthly"
                Case "S", "SM", "SEMIMONTHLY" : Return "SemiMonthly"
                Case "W", "WEEKLY" : Return "Weekly"
                Case Else : Return Nothing
            End Select
        End Function

        Public Shared Function NormalizePayBy(value As String) As String
            Select Case Key(value)
                Case "B", "BANK" : Return "Bank"
                Case "C", "CASH" : Return "Cash"
                Case "Q", "CHEQUE", "CHECK" : Return "Cheque"
                Case Else : Return Nothing
            End Select
        End Function

        ''' <summary>True = Active, False = Inactive, Nothing = hindi makilala.</summary>
        Public Shared Function NormalizeStatus(value As String) As Boolean?
            Select Case Key(value)
                Case "A", "ACTIVE" : Return True
                Case "X", "I", "INACTIVE" : Return False
                Case Else : Return Nothing
            End Select
        End Function

        Public Shared Function NormalizeYesNo(value As String) As Boolean?
            Select Case Key(value)
                Case "Y", "YES", "1", "TRUE", "CHECKED" : Return True
                Case "N", "NO", "0", "FALSE", "UNCHECKED" : Return False
                Case Else : Return Nothing
            End Select
        End Function

        ''' <summary>Case-insensitive na match sa isang fixed list; ibinabalik ang tamang spelling.</summary>
        Public Shared Function MatchList(listName As String, value As String) As String
            Dim items As String() = Nothing
            If Not Lists.TryGetValue(listName, items) Then Return Nothing
            Dim k = Key(value)
            Return items.FirstOrDefault(Function(i) Key(i) = k)
        End Function

        ' =============================================
        ' PARSERS
        ' =============================================

        Private Shared ReadOnly DateFormats As String() = {
            "MM/dd/yyyy", "M/d/yyyy", "MM/dd/yy", "M/d/yy", "yyyy-MM-dd", "MM-dd-yyyy", "M-d-yyyy",
            "dd-MMM-yyyy", "d-MMM-yyyy", "dd-MMM-yy", "MMM d, yyyy", "MMMM d, yyyy", "yyyy/MM/dd",
            "MM/dd/yyyy HH:mm:ss", "M/d/yyyy h:mm:ss tt", "MM/dd/yyyy hh:mm:ss tt"}

        Public Shared Function TryParseDate(value As Object, ByRef result As Date) As Boolean
            If value Is Nothing Then Return False
            If TypeOf value Is Date Then result = CDate(value).Date : Return True
            If TypeOf value Is Double OrElse TypeOf value Is Decimal Then
                ' Excel serial date na naging number
                Dim d = Convert.ToDouble(value)
                If d > 0 AndAlso d < 2958466 Then result = Date.FromOADate(d).Date : Return True
                Return False
            End If
            Dim s = value.ToString().Trim()
            If s.Length = 0 Then Return False
            If Date.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, result) Then
                result = result.Date : Return True
            End If
            If Date.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, result) Then
                result = result.Date : Return True
            End If
            Return False
        End Function

        Public Shared Function TryParseDecimal(value As Object, ByRef result As Decimal) As Boolean
            If value Is Nothing Then Return False
            If TypeOf value Is Double OrElse TypeOf value Is Decimal OrElse TypeOf value Is Integer Then
                result = Convert.ToDecimal(value) : Return True
            End If
            Dim s = value.ToString().Trim().Replace(",", "").Replace("₱", "").Replace("PHP", "").Trim()
            If s.Length = 0 Then Return False
            Return Decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, result)
        End Function

        ''' <summary>Text ng cell. Ang number (hal. Employee No na naging 1234.0) ay ginagawang "1234".</summary>
        Public Shared Function AsText(value As Object) As String
            If value Is Nothing Then Return String.Empty
            If TypeOf value Is Double OrElse TypeOf value Is Decimal Then
                Dim d = Convert.ToDecimal(value)
                If d = Decimal.Truncate(d) Then Return Decimal.Truncate(d).ToString(CultureInfo.InvariantCulture)
                Return d.ToString(CultureInfo.InvariantCulture)
            End If
            If TypeOf value Is Date Then Return CDate(value).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
            Return value.ToString().Trim()
        End Function

    End Class

End Namespace
