' ============================================================
' Modules/MainMenu/Dashboard/Services/DashboardService.vb   (D19 Dashboard)
' ============================================================
' Kumukuha LANG ng data ng mga section na may access ang user (DashboardAccess), tapos ipinapasa sa
' DashboardBuilder (pure logic). Bawat section ay may sariling Try: kapag pumalya ang isa (hal. kulang ang
' column sa SERVER), lalabas pa rin ang iba at may "Couldn't load" na linya sa Needs attention.
' ============================================================
Imports Payroll.Dashboard.Data
Imports Payroll.Dashboard.Models
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollSettings.Data

Namespace Dashboard.Services

    Public Interface IDashboardService
        Function LoadAsync(access As DashboardAccess, today As Date) As Task(Of DashboardSnapshot)
    End Interface

    Public Class DashboardService
        Implements IDashboardService

        Private ReadOnly _repo As IDashboardRepository
        Private ReadOnly _cutoffRepo As ICutoffRepository
        Private ReadOnly _payCycleRepo As IPayCycleRepository
        Private ReadOnly _minimumWageRepo As IMinimumWageRepository

        Public Sub New(repo As IDashboardRepository, cutoffRepo As ICutoffRepository,
                       payCycleRepo As IPayCycleRepository, minimumWageRepo As IMinimumWageRepository)
            _repo = repo
            _cutoffRepo = cutoffRepo
            _payCycleRepo = payCycleRepo
            _minimumWageRepo = minimumWageRepo
        End Sub

        Public Async Function LoadAsync(access As DashboardAccess, today As Date) As Task(Of DashboardSnapshot) _
            Implements IDashboardService.LoadAsync

            Dim src As New DashboardSource With {.Access = If(access, New DashboardAccess()), .Today = today.Date}
            Dim a = src.Access

            ' ---------- Employees ----------
            If a.Employees Then
                Try
                    src.Employees = Await _repo.GetActiveEmployeesAsync(includeRate:=a.Salary)
                    src.ProbationMonths = Await _repo.GetProbationMonthsAsync()
                    If a.Salary Then src.MinimumWages = Await _minimumWageRepo.GetRatesAsync()
                Catch ex As Exception
                    src.Errors(DashboardSections.Employees) = ShortMessage(ex)
                End Try
            End If

            ' ---------- Cutoffs (Payroll, at ang loan window ng Loans) ----------
            Dim cutoffsOk As Boolean = True
            If a.Payroll OrElse a.Loans Then
                Try
                    src.Cutoffs = Await _cutoffRepo.GetAllAsync()
                    If a.Loans Then src.PayCycles = Await _payCycleRepo.GetAllAsync()
                Catch ex As Exception
                    cutoffsOk = False
                    If a.Payroll Then src.Errors(DashboardSections.Payroll) = ShortMessage(ex)
                    If a.Loans Then src.Errors(DashboardSections.Loans) = ShortMessage(ex)
                End Try
            End If

            ' ---------- Payroll amounts ----------
            If a.PayrollAmounts Then
                Try
                    ' Isang buwan pa bago ang unang buwan ng chart: para sa "vs previous" ng huling payroll.
                    Dim fromDate = New Date(today.Year, today.Month, 1).AddMonths(-DashboardBuilder.ChartMonths)
                    src.PayDates = Await _repo.GetPostedPayDatesAsync(fromDate)
                    src.PostedCutoffs = Await _repo.GetPostedCutoffsAsync(fromDate)
                    src.ThirteenthMonthTax = Await _repo.GetThirteenthMonthTaxAsync(fromDate)
                Catch ex As Exception
                    src.Errors(DashboardSections.PayrollAmounts) = ShortMessage(ex)
                End Try
            End If

            ' ---------- Loans ----------
            If a.Loans AndAlso cutoffsOk Then
                Try
                    src.LoanTotals = Await _repo.GetLoanTotalsAsync()
                    src.LoanDues = Await _repo.GetLoanDuesAsync(LoanLookAhead(src.Cutoffs, today))
                Catch ex As Exception
                    src.Errors(DashboardSections.Loans) = ShortMessage(ex)
                End Try
            End If

            Return DashboardBuilder.Build(src)
        End Function

        ''' <summary>Hanggang kailan kukunin ang hulog: lampas nang kaunti sa pinakahuling payday ng kasalukuyang cutoff (sapat sa loan window).</summary>
        Private Shared Function LoanLookAhead(cutoffs As List(Of CutoffModel), today As Date) As Date
            Dim open = DashboardBuilder.CurrentOpenCutoffs(cutoffs, today)
            If open.Count = 0 Then Return today.Date
            Return open.Select(Function(c) If(c.PayDate.HasValue AndAlso c.PayDate.Value > c.CutoffEnd, c.PayDate.Value, c.CutoffEnd)).
                        Max().Date.AddDays(16)
        End Function

        Private Shared Function ShortMessage(ex As Exception) As String
            Global.Payroll.GlobalShared.Logging.AppLog.Error(ex, "Dashboard: loading a section")
            Dim msg = If(ex.InnerException IsNot Nothing, ex.InnerException.Message, ex.Message)
            Return If(msg.Length > 160, msg.Substring(0, 160) & "...", msg)
        End Function

    End Class

End Namespace
