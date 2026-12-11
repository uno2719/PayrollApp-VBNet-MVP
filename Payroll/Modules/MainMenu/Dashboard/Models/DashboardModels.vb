' ============================================================
' Modules/MainMenu/Dashboard/Models/DashboardModels.vb   (D19 Dashboard)
' ============================================================
' Mga model ng Dashboard (home screen pagka-login). READ-ONLY lahat.
'
' PERMISSION: bawat section ay may sariling module code (DashboardAccess). Ang section na walang access ay
' HINDI kinukuha sa database at HINDI ipinapakita (hindi lang naka-hide). Admin = lahat.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace Dashboard.Models

    ''' <summary>Kung aling section ang makikita ng naka-login na user. Galing sa PermissionService (Admin = lahat True).</summary>
    Public Class DashboardAccess
        ''' <summary>main_Employees: bilang ng empleyado, headcount chart, kulang na gov't IDs, kontrata, probation.</summary>
        Public Property Employees As Boolean
        ''' <summary>main_Employees_Salary: MWE flag vs rate check (gumagamit ng Daily Rate, kaya salary permission).</summary>
        Public Property Salary As Boolean
        ''' <summary>main_Payroll: susunod na cutoff, Pay Date, status, Processed na hindi pa Posted. Walang halaga (amount).</summary>
        Public Property Payroll As Boolean
        ''' <summary>main_Dashboard_Payroll: mga HALAGA - huling payroll, payroll cost at remittance chart.</summary>
        Public Property PayrollAmounts As Boolean
        ''' <summary>main_Loan: active loans, balance, kaltas sa susunod na payday, overdue na hulog.</summary>
        Public Property Loans As Boolean

        ' Pang-click lang (kung bubuksan ang kaugnay na report). Hindi nito binabago kung ano ang ipapakita.
        Public Property CanOpenRegister As Boolean        ' reports_Payroll
        Public Property CanOpenRemittance As Boolean      ' reports_Statutory

        Public ReadOnly Property AnySection As Boolean
            Get
                Return Employees OrElse Payroll OrElse PayrollAmounts OrElse Loans
            End Get
        End Property

        ''' <summary>canView = PermissionService.CanView (o pang-test na lambda).</summary>
        Public Shared Function FromPermissions(canView As Func(Of String, Boolean)) As DashboardAccess
            Return New DashboardAccess With {
                .Employees = canView(GlobalShared.Constants.ModuleCodes.Main_Employees),
                .Salary = canView(GlobalShared.Constants.ModuleCodes.Main_Employees) AndAlso
                          canView(GlobalShared.Constants.ModuleCodes.Main_Employees_Salary),
                .Payroll = canView(GlobalShared.Constants.ModuleCodes.Main_Payroll),
                .PayrollAmounts = canView(GlobalShared.Constants.ModuleCodes.Main_Dashboard_Payroll),
                .Loans = canView(GlobalShared.Constants.ModuleCodes.Main_Loan),
                .CanOpenRegister = canView(GlobalShared.Constants.ModuleCodes.Reports_Payroll),
                .CanOpenRemittance = canView(GlobalShared.Constants.ModuleCodes.Reports_Statutory)
            }
        End Function
    End Class

    ' =============================================
    ' NAVIGATION (click sa tile / item / chart)
    ' =============================================

    Public Enum DashboardTargetKind
        None = 0
        Employees = 1          ' RecordIds = listahang ipapakita (blangko = lahat ng Active)
        PayrollInput = 2
        PayrollOutput = 3
        Loans = 4              ' RecordIds: kapag iisa, iyon ang bubuksan
        PayrollRegister = 5    ' CutoffIds
        RemittanceSummary = 6
    End Enum

    Public Class DashboardTarget
        Public Property Kind As DashboardTargetKind
        Public Property RecordIds As New List(Of Integer)()
        Public Property CutoffIds As New List(Of Integer)()
        ''' <summary>Ipinapakita sa filter ng Employees, hal. "Dashboard: No TIN (3)".</summary>
        Public Property Caption As String

        Public Shared Function Open(kind As DashboardTargetKind) As DashboardTarget
            Return New DashboardTarget With {.Kind = kind}
        End Function
    End Class

    ' =============================================
    ' RAW ROWS (galing sa database)
    ' =============================================

    ''' <summary>Isang Active na empleyado. DailyRate = Nothing kapag walang salary permission (hindi kinukuha).</summary>
    Public Class DashboardEmployeeRow
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property LastName As String
        Public Property FirstName As String
        ''' <summary>Employment Type (Probationary / Regular / Contractual ...) - naka-store sa tblEmployeeEmployment.EmployeeStatus.</summary>
        Public Property EmployeeStatus As String
        Public Property DateJoined As Date?
        Public Property DateProbationStart As Date?
        Public Property ContractEndDate As Date?
        Public Property DepartmentName As String
        Public Property BranchName As String
        Public Property WageArea As String
        Public Property SSSNo As String
        Public Property PhilHealthNo As String
        Public Property PagIBIGNo As String
        Public Property TIN As String
        Public Property PayCycle As String
        Public Property MinimumWage As Boolean
        Public Property DailyRate As Decimal?
    End Class

    ''' <summary>Kabuuan ng isang Posted na Pay Date (lahat ng cutoff na may parehong Pay Date).</summary>
    Public Class DashboardPayDateRow
        Public Property PayDate As Date
        Public Property Headcount As Integer
        Public Property Gross As Decimal
        Public Property Net As Decimal
        Public Property Tax As Decimal
        Public Property SssEE As Decimal
        Public Property SssER As Decimal        ' kasama ang MPF ER at ECC
        Public Property PhilHealthEE As Decimal
        Public Property PhilHealthER As Decimal
        Public Property PagIbigEE As Decimal
        Public Property PagIbigER As Decimal

        Public ReadOnly Property EmployeeShare As Decimal
            Get
                Return SssEE + PhilHealthEE + PagIbigEE
            End Get
        End Property

        Public ReadOnly Property EmployerShare As Decimal
            Get
                Return SssER + PhilHealthER + PagIbigER
            End Get
        End Property
    End Class

    Public Class DashboardMonthAmountRow
        Public Property MonthKey As Integer      ' YYYYMM
        Public Property Amount As Decimal
    End Class

    ''' <summary>Hindi pa bayad na hulog ng Active na loan (hanggang sa pinakamalayong payday na titingnan).</summary>
    Public Class DashboardLoanDueRow
        Public Property EmployeeLoanId As Integer
        Public Property EmployeeRecordId As Integer
        Public Property PayCycle As String
        Public Property ScheduledDate As Date
        Public Property Balance As Decimal
    End Class

    Public Class DashboardLoanTotals
        Public Property ActiveLoans As Integer
        Public Property Employees As Integer
        Public Property Balance As Decimal
    End Class

    ''' <summary>Lahat ng hilaw na data na kailangan ng DashboardBuilder. Ang walang access ay blangko/Nothing.</summary>
    Public Class DashboardSource
        Public Property Access As New DashboardAccess()
        Public Property Today As Date = Date.Today

        Public Property Employees As New List(Of DashboardEmployeeRow)()
        Public Property ProbationMonths As Integer?
        Public Property MinimumWages As New List(Of MinimumWageModel)()

        ''' <summary>Lahat ng cutoff (para sa Payroll at para sa loan window ng Loans).</summary>
        Public Property Cutoffs As New List(Of CutoffModel)()
        Public Property PayCycles As New List(Of PayCycleModel)()

        Public Property PayDates As New List(Of DashboardPayDateRow)()
        ''' <summary>Posted na cutoff sa saklaw ng chart: CutoffID + PayDate (pang-click papunta sa Payroll Register).</summary>
        Public Property PostedCutoffs As New List(Of CutoffModel)()
        Public Property ThirteenthMonthTax As New List(Of DashboardMonthAmountRow)()

        Public Property LoanTotals As DashboardLoanTotals
        Public Property LoanDues As New List(Of DashboardLoanDueRow)()

        ''' <summary>Section na pumalya ang pagkuha (hal. kulang ang column sa SERVER): section -> mensahe.</summary>
        Public Property Errors As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ' =============================================
    ' SNAPSHOT (handa nang ipakita)
    ' =============================================

    Public Enum DashboardSeverity
        Info = 0
        Warning = 1
        Critical = 2
    End Enum

    Public Class DashboardCountItem
        Public Property Name As String
        Public Property Count As Integer
        Public Property RecordIds As New List(Of Integer)()
    End Class

    Public Class DashboardEmployeesTile
        Public Property ActiveCount As Integer
        Public Property NewThisMonth As Integer
        Public Property ByStatus As New List(Of DashboardCountItem)()
        Public Property ByDepartment As New List(Of DashboardCountItem)()
    End Class

    Public Class DashboardCutoffLine
        Public Property CutoffId As Integer
        Public Property CycleType As String
        Public Property Label As String
        Public Property Status As CutoffStatus
        Public Property PayDate As Date?
        Public Property DeadlineText As String
        Public Property State As GlobalShared.Helpers.CutoffDeadlineState
    End Class

    Public Class DashboardCutoffTile
        Public Property Lines As New List(Of DashboardCutoffLine)()
        Public Property ProcessedNotPosted As New List(Of CutoffModel)()
    End Class

    Public Class DashboardPayrollTile
        Public Property PayDate As Date
        Public Property Headcount As Integer
        Public Property Gross As Decimal
        Public Property Net As Decimal
        Public Property Tax As Decimal
        Public Property EmployeeShare As Decimal
        Public Property EmployerShare As Decimal
        ''' <summary>Gross kumpara sa naunang Posted na Pay Date (%). Nothing = walang nauna o 0 ang nauna.</summary>
        Public Property GrossChangePercent As Decimal?
        Public Property CutoffIds As New List(Of Integer)()
    End Class

    Public Class DashboardLoansTile
        Public Property ActiveLoans As Integer
        Public Property Employees As Integer
        Public Property Balance As Decimal
        Public Property DueNext As Decimal
        ''' <summary>Hal. "SemiMonthly Dec 15, Daily Dec 15". Blangko kapag walang bukas na cutoff.</summary>
        Public Property DueNextText As String
        Public Property OverdueLoanCount As Integer
        Public Property OverdueRecordIds As New List(Of Integer)()
    End Class

    Public Class DashboardAttentionItem
        Public Property Severity As DashboardSeverity
        Public Property Area As String
        Public Property Text As String
        Public Property Count As Integer
        Public Property Target As DashboardTarget

        ''' <summary>Para sa grid (Count = 0 ay blangko, hal. sa "All good").</summary>
        Public ReadOnly Property CountText As String
            Get
                Return If(Count > 0, Count.ToString("N0"), "")
            End Get
        End Property
    End Class

    Public Class DashboardCostPoint
        Public Property MonthKey As Integer
        Public Property Label As String
        Public Property Gross As Decimal
        Public Property Net As Decimal
        Public Property EmployerShare As Decimal
        Public Property CutoffIds As New List(Of Integer)()
    End Class

    Public Class DashboardRemittancePoint
        Public Property MonthKey As Integer
        Public Property Label As String
        Public Property Sss As Decimal          ' EE + ER + MPF + ECC
        Public Property PhilHealth As Decimal   ' EE + ER
        Public Property PagIbig As Decimal      ' EE + ER
        Public Property Tax As Decimal          ' payroll + 13th month na Posted

        Public ReadOnly Property Total As Decimal
            Get
                Return Sss + PhilHealth + PagIbig + Tax
            End Get
        End Property
    End Class

    Public Class DashboardSnapshot
        Public Property Access As New DashboardAccess()
        Public Property GeneratedAt As DateTime = DateTime.Now

        Public Property Employees As DashboardEmployeesTile
        Public Property Cutoffs As DashboardCutoffTile
        Public Property LastPayroll As DashboardPayrollTile
        Public Property Loans As DashboardLoansTile

        Public Property Attention As New List(Of DashboardAttentionItem)()
        Public Property PayrollCost As New List(Of DashboardCostPoint)()
        Public Property Remittance As New List(Of DashboardRemittancePoint)()

        Public Property Errors As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ''' <summary>Mga pangalan ng section (susi ng Errors).</summary>
    Public NotInheritable Class DashboardSections
        Private Sub New()
        End Sub

        Public Const Employees As String = "Employees"
        Public Const Payroll As String = "Payroll"
        Public Const PayrollAmounts As String = "Payroll amounts"
        Public Const Loans As String = "Loans"
    End Class

End Namespace
