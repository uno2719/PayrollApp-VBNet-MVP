' ============================================================
' Modules/MainMenu/Dashboard/Data/DashboardRepository.vb   (D19 Dashboard)
' ============================================================
' READ-ONLY. Maliliit na query na may GROUP BY sa database (SQL Server 2008 R2: walang IIF/FORMAT/OFFSET).
' Ang pagpili kung aling section ang kukunin ay nasa DashboardService (ayon sa access ng user).
' ============================================================
Imports Dapper
Imports Payroll.Dashboard.Models
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Models

Namespace Dashboard.Data

    Public Interface IDashboardRepository
        ''' <summary>Active na empleyado (IsActive = 1, hindi deleted). includeRate = False: hindi kinukuha ang Daily Rate.</summary>
        Function GetActiveEmployeesAsync(includeRate As Boolean) As Task(Of List(Of DashboardEmployeeRow))
        Function GetProbationMonthsAsync() As Task(Of Integer?)

        ''' <summary>Kabuuan kada Posted na Pay Date, mula fromDate.</summary>
        Function GetPostedPayDatesAsync(fromDate As Date) As Task(Of List(Of DashboardPayDateRow))
        Function GetPostedCutoffsAsync(fromDate As Date) As Task(Of List(Of CutoffModel))
        ''' <summary>Withholding tax ng Posted na 13th month kada buwan ng Pay Date. Blangko kapag wala pa ang mga table.</summary>
        Function GetThirteenthMonthTaxAsync(fromDate As Date) As Task(Of List(Of DashboardMonthAmountRow))

        Function GetLoanTotalsAsync() As Task(Of DashboardLoanTotals)
        ''' <summary>Hindi pa bayad na hulog ng Active na loan hanggang upTo (kasama ang overdue).</summary>
        Function GetLoanDuesAsync(upTo As Date) As Task(Of List(Of DashboardLoanDueRow))
    End Interface

    Public Class DashboardRepository
        Inherits BaseRepository(Of DashboardEmployeeRow)
        Implements IDashboardRepository

        ' {0} = Daily Rate (o NULL kapag walang salary permission)
        Private Const EmployeesSqlFormat As String =
            "SELECT e.RecordId, e.EmployeeNo, e.LastName, e.FirstName,
                    em.EmployeeStatus, em.DateJoined, em.DateProbationStart, em.ContractEndDate,
                    d.DepartmentName, b.BranchName, b.WageArea,
                    st.SSSNo, st.PhilHealthNo, st.PagIBIGNo, st.TIN,
                    ern.PayCycle, CAST(ISNULL(ern.MinimumWage, 0) AS BIT) AS MinimumWage,
                    {0} AS DailyRate
             FROM tblEmployee e
                  LEFT JOIN tblEmployeeEmployment em ON em.RecordId = e.RecordId
                  LEFT JOIN tblDepartment d ON d.DepartmentId = em.DepartmentId
                  LEFT JOIN tblBranch b ON b.BranchId = em.BranchId
                  LEFT JOIN tblEmployeeStatutory st ON st.RecordId = e.RecordId
                  LEFT JOIN tblEmployeeEarnings ern ON ern.RecordId = e.RecordId
             WHERE e.IsActive = 1 AND e.IsDeleted = 0"

        ' Iisang Pay Date = lahat ng cutoff (pay cycle) na may parehong Pay Date.
        Private Const PayDatesSql As String =
            "SELECT c.PayDate,
                    COUNT(DISTINCT r.RecordId)                                   AS Headcount,
                    ISNULL(SUM(r.GrossPay), 0)                                   AS Gross,
                    ISNULL(SUM(r.NetPay), 0)                                     AS Net,
                    ISNULL(SUM(r.WithholdingTax), 0)                             AS Tax,
                    ISNULL(SUM(r.SSSEE + r.SSSMPFEE), 0)                         AS SssEE,
                    ISNULL(SUM(r.SSSER + r.SSSMPFER + r.ECC), 0)                 AS SssER,
                    ISNULL(SUM(r.PhilHealthEE), 0)                               AS PhilHealthEE,
                    ISNULL(SUM(r.PhilHealthER), 0)                               AS PhilHealthER,
                    ISNULL(SUM(r.PagIbigEE), 0)                                  AS PagIbigEE,
                    ISNULL(SUM(r.PagIbigER), 0)                                  AS PagIbigER
             FROM tblPayrollResult r
                  INNER JOIN tblCutoff c ON c.CutoffID = r.CutoffID
             WHERE c.Status = @posted AND c.PayDate IS NOT NULL AND c.PayDate >= @fromDate
             GROUP BY c.PayDate"

        Private Const PostedCutoffsSql As String =
            "SELECT c.* FROM tblCutoff c
             WHERE c.Status = @posted AND c.PayDate IS NOT NULL AND c.PayDate >= @fromDate"

        Private Const ThirteenthMonthTaxSql As String =
            "SELECT (YEAR(r.PayDate) * 100 + MONTH(r.PayDate)) AS MonthKey, ISNULL(SUM(x.Tax), 0) AS Amount
             FROM tbl13thMonthResult x
                  INNER JOIN tbl13thMonthRelease r ON r.ReleaseId = x.ReleaseId
             WHERE r.Status = 1 AND x.IsIncluded = 1 AND r.PayDate >= @fromDate
             GROUP BY (YEAR(r.PayDate) * 100 + MONTH(r.PayDate))"

        Private Const LoanTotalsSql As String =
            "SELECT COUNT(*) AS ActiveLoans,
                    COUNT(DISTINCT l.EmployeeRecordId) AS Employees,
                    ISNULL((SELECT SUM(CASE WHEN s.AmountDue > s.AmountPaid THEN s.AmountDue - s.AmountPaid ELSE 0 END)
                            FROM tblEmployeeLoanSchedule s
                                 INNER JOIN tblEmployeeLoan x ON x.EmployeeLoanId = s.EmployeeLoanId
                            WHERE x.Status = @active AND s.IsPaid = 0), 0) AS Balance
             FROM tblEmployeeLoan l
             WHERE l.Status = @active"

        Private Const LoanDuesSql As String =
            "SELECT l.EmployeeLoanId, l.EmployeeRecordId, ern.PayCycle, s.ScheduledDate,
                    (s.AmountDue - s.AmountPaid) AS Balance
             FROM tblEmployeeLoanSchedule s
                  INNER JOIN tblEmployeeLoan l ON l.EmployeeLoanId = s.EmployeeLoanId
                  LEFT JOIN tblEmployeeEarnings ern ON ern.RecordId = l.EmployeeRecordId
             WHERE l.Status = @active AND s.IsPaid = 0 AND s.ScheduledDate <= @upTo
               AND s.AmountDue > s.AmountPaid"

        Public Async Function GetActiveEmployeesAsync(includeRate As Boolean) As Task(Of List(Of DashboardEmployeeRow)) _
            Implements IDashboardRepository.GetActiveEmployeesAsync

            Dim sql = String.Format(EmployeesSqlFormat, If(includeRate, "ern.DailyRate", "CAST(NULL AS DECIMAL(18, 2))"))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of DashboardEmployeeRow)(sql)).ToList()
            End Using
        End Function

        Public Async Function GetProbationMonthsAsync() As Task(Of Integer?) Implements IDashboardRepository.GetProbationMonthsAsync
            Try
                Using conn = GetConnection()
                    Return Await conn.QuerySingleOrDefaultAsync(Of Integer?)(
                        "SELECT TOP 1 ProbationMonths FROM tblGeneralSettings ORDER BY GeneralSettingsId")
                End Using
            Catch ex As Exception
                ' Lumang DB na wala pang column: default (5) ang gagamitin ng builder.
                Debug.WriteLine($"ProbationMonths not available: {ex.Message}")
                Return Nothing
            End Try
        End Function

        Public Async Function GetPostedPayDatesAsync(fromDate As Date) As Task(Of List(Of DashboardPayDateRow)) _
            Implements IDashboardRepository.GetPostedPayDatesAsync

            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of DashboardPayDateRow)(
                    PayDatesSql, New With {.posted = CInt(CutoffStatus.Posted), .fromDate = fromDate.Date})).ToList()
            End Using
        End Function

        Public Async Function GetPostedCutoffsAsync(fromDate As Date) As Task(Of List(Of CutoffModel)) _
            Implements IDashboardRepository.GetPostedCutoffsAsync

            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of CutoffModel)(
                    PostedCutoffsSql, New With {.posted = CInt(CutoffStatus.Posted), .fromDate = fromDate.Date})).ToList()
            End Using
        End Function

        Public Async Function GetThirteenthMonthTaxAsync(fromDate As Date) As Task(Of List(Of DashboardMonthAmountRow)) _
            Implements IDashboardRepository.GetThirteenthMonthTaxAsync

            Try
                Using conn = GetConnection()
                    Return (Await conn.QueryAsync(Of DashboardMonthAmountRow)(
                        ThirteenthMonthTaxSql, New With {.fromDate = fromDate.Date})).ToList()
                End Using
            Catch ex As Exception
                Debug.WriteLine($"13th month tax not available: {ex.Message}")
                Return New List(Of DashboardMonthAmountRow)()
            End Try
        End Function

        Public Async Function GetLoanTotalsAsync() As Task(Of DashboardLoanTotals) Implements IDashboardRepository.GetLoanTotalsAsync
            Using conn = GetConnection()
                Dim row = Await conn.QuerySingleOrDefaultAsync(Of DashboardLoanTotals)(
                    LoanTotalsSql, New With {.active = GlobalShared.Constants.LoanStatus.Active})
                Return If(row, New DashboardLoanTotals())
            End Using
        End Function

        Public Async Function GetLoanDuesAsync(upTo As Date) As Task(Of List(Of DashboardLoanDueRow)) _
            Implements IDashboardRepository.GetLoanDuesAsync

            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of DashboardLoanDueRow)(
                    LoanDuesSql, New With {.active = GlobalShared.Constants.LoanStatus.Active, .upTo = upTo.Date})).ToList()
            End Using
        End Function

    End Class

End Namespace
