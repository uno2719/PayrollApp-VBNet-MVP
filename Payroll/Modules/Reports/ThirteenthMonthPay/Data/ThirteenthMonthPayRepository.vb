Imports System.Data
Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Database
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Namespace ThirteenthMonthPay.Data

    ''' <summary>D14: lahat ng SQL ng 13th Month Pay (settings, releases, results, opening, export log).</summary>
    Public Class ThirteenthMonthPayRepository
        Inherits BaseRepository(Of ThirteenthMonthPayRow)

        ' Mga column ng tbl13thMonthResult na sine-save (kapareho ng property ng ThirteenthMonthPayRow).
        Private Shared ReadOnly ResultColumns As String() = {
            "ReleaseId", "RecordId", "EmployeeNo", "EmployeeName", "DepartmentName", "PayCycle", "RateType", "IsMinimumWage",
            "DateJoined", "DateSeparated", "ServiceMonths", "MonthlyFrom", "MonthlyTo", "MonthlyMonths", "LatestBasic", "MonthlyPart",
            "LatestDailyRate", "DailyActual", "DailyOpening", "EstimateCount", "DailyEstimateAuto", "DailyEstimateOverride", "DailyPart",
            "FullAmount", "LwopTotal", "LateTotal", "PriorGross", "PriorLwop", "PriorLate", "OtherBenefits",
            "Gross", "Lwop", "Late", "NonTaxable", "Taxable", "TaxBaseCycle", "TaxBase", "TaxBaseDays", "TaxAuto", "TaxOverride", "Tax", "NetPay",
            "IsIncluded", "IncludeOverride", "AutoExcludeReason", "SourceWarning", "Remarks",
            "M01", "M02", "M03", "M04", "M05", "M06", "M07", "M08", "M09", "M10", "M11", "M12",
            "RefGross", "RefLwop", "RefTax", "RefNet"}

        Private Const EmployeesSql As String =
            "SELECT e.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo, (e.LastName + ', ' + e.FirstName) AS EmployeeName,
                    d.DepartmentName, ee.PayCycle, ee.BasicSalary, ee.DailyRate,
                    CAST(ISNULL(ee.MinimumWage, 0) AS BIT) AS MinimumWage,
                    CAST(ISNULL(ee.PayrollFlag, 0) AS BIT) AS PayrollFlag,
                    CAST(ISNULL(e.IsActive, 0) AS BIT) AS IsActive,
                    em.DateJoined, em.DateRegularization, em.DateResigned, em.DateRetired, em.DateTerminated, em.DateEndOfContract
             FROM tblEmployee e
                  INNER JOIN tblEmployeeEarnings ee ON ee.RecordId = e.RecordId
                  LEFT JOIN tblEmployeeEmployment em ON em.RecordId = e.RecordId
                  LEFT JOIN tblDepartment d ON d.DepartmentId = em.DepartmentId
             WHERE ISNULL(e.IsDeleted, 0) = 0"

        ' Taon = taon ng Pay Date (kapareho ng CutoffYear). Processed at Posted.
        Private Const PayrollSql As String =
            "SELECT r.RecordId, r.CutoffID, c.CutoffStart, ISNULL(c.PayDate, c.CutoffEnd) AS PayDate,
                    r.PayCycle, r.RateBasis, r.BasicPay, r.TaxableIncome, r.DaysWorked,
                    ISNULL(x.RetroPay, 0) AS RetroPay, ISNULL(x.Lwop, 0) AS Lwop, ISNULL(x.Late, 0) AS Late, ISNULL(x.Benefits, 0) AS Benefits
             FROM tblPayrollResult r
                  INNER JOIN tblCutoff c ON c.CutoffID = r.CutoffID
                  OUTER APPLY (
                      SELECT SUM(CASE WHEN l.LineType = 'EARNING' AND l.Category = 'COMPENSATION' AND l.Code = @retroCode THEN l.Amount ELSE 0 END) AS RetroPay,
                             SUM(CASE WHEN l.LineType = 'DEDUCTION' AND l.Category = 'DEDUCTION' AND l.Code = @lwopCode THEN l.Amount ELSE 0 END) AS Lwop,
                             SUM(CASE WHEN l.LineType = 'DEDUCTION' AND l.Category = 'DEDUCTION' AND l.Code IN (@lateCode, @earlyCode) THEN l.Amount ELSE 0 END) AS Late,
                             SUM(CASE WHEN l.LineType = 'EARNING' AND l.Category = 'BONUS' AND l.TaxFlag = 0 AND b.CountsToCeiling = 1 THEN l.Amount ELSE 0 END) AS Benefits
                      FROM tblPayrollResultLine l
                           LEFT JOIN tblBonus b ON l.Category = 'BONUS' AND b.Code = l.Code
                      WHERE l.ResultId = r.ResultId) x
             WHERE c.Status IN (1, 2) AND YEAR(ISNULL(c.PayDate, c.CutoffEnd)) = @year"

        Private Class CodeRow
            Public Property LwopCode As String
            Public Property LateCode As String
            Public Property EarlyCode As String
        End Class

        Private Const CodesSql As String =
            "SELECT TOP 1 a.Code AS LwopCode, l.Code AS LateCode, o.Code AS EarlyCode
             FROM tblGeneralSettings g
                  LEFT JOIN tblDeduction a ON a.DeductionId = g.AbsentCodeId
                  LEFT JOIN tblDeduction l ON l.DeductionId = g.LateInCodeId
                  LEFT JOIN tblDeduction o ON o.DeductionId = g.EarlyOutCodeId
             ORDER BY g.GeneralSettingsId"

        Private Const PriorsSql As String =
            "SELECT x.RecordId, SUM(x.Gross) AS Gross, SUM(x.Lwop) AS Lwop, SUM(x.Late) AS Late
             FROM tbl13thMonthResult x
                  INNER JOIN tbl13thMonthRelease r ON r.ReleaseId = x.ReleaseId
             WHERE r.Status = 1 AND r.PayYear = @year AND r.ReleaseId <> @releaseId AND x.IsIncluded = 1
             GROUP BY x.RecordId"

        ' =============================================
        ' SETTINGS
        ' =============================================

        Public Async Function GetSettingsAsync() As Task(Of ThirteenthMonthSettings)
            Using conn = GetConnection()
                Dim s = Await conn.QuerySingleOrDefaultAsync(Of ThirteenthMonthSettings)(
                    "SELECT MinServiceMonths, DeductLwop, DeductLate, EstimateCutoffs FROM tbl13thMonthSettings WHERE SettingsId = 1")
                Return If(s, New ThirteenthMonthSettings())
            End Using
        End Function

        Public Async Function GetBonusFlagsAsync() As Task(Of List(Of ThirteenthMonthBonusFlag))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of ThirteenthMonthBonusFlag)(
                    "SELECT Code, Description, TaxFlag, CountsToCeiling FROM tblBonus WHERE IsActive = 1 ORDER BY Code")).ToList()
            End Using
        End Function

        Public Async Function SaveSettingsAsync(s As ThirteenthMonthSettings, bonuses As IEnumerable(Of ThirteenthMonthBonusFlag), userName As String) As Task
            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Await conn.ExecuteAsync(
                        "UPDATE tbl13thMonthSettings
                         SET MinServiceMonths = @MinServiceMonths, DeductLwop = @DeductLwop, DeductLate = @DeductLate,
                             EstimateCutoffs = @EstimateCutoffs, UpdatedAt = GETDATE(), UpdatedBy = @userName
                         WHERE SettingsId = 1",
                        New With {s.MinServiceMonths, s.DeductLwop, s.DeductLate, s.EstimateCutoffs, userName}, tx)
                    For Each b In bonuses
                        Await conn.ExecuteAsync("UPDATE tblBonus SET CountsToCeiling = @CountsToCeiling WHERE Code = @Code AND CountsToCeiling <> @CountsToCeiling",
                                                New With {b.CountsToCeiling, b.Code}, tx)
                    Next
                    tx.Commit()
                End Using
            End Using
        End Function

        ' =============================================
        ' RELEASE
        ' =============================================

        Public Async Function GetReleasesAsync() As Task(Of List(Of ThirteenthMonthRelease))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of ThirteenthMonthRelease)(
                    "SELECT * FROM tbl13thMonthRelease ORDER BY PayYear DESC, PayDate DESC, ReleaseId DESC")).ToList()
            End Using
        End Function

        Public Async Function InsertReleaseAsync(r As ThirteenthMonthRelease, userName As String) As Task(Of Integer)
            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of Integer)(
                    "INSERT INTO tbl13thMonthRelease (PayYear, Title, PayDate, CoverTo, PercentToDate, PayWithPayroll, CreatedBy)
                     OUTPUT INSERTED.ReleaseId
                     VALUES (@PayYear, @Title, @PayDate, @CoverTo, @PercentToDate, @PayWithPayroll, @userName)",
                    New With {r.PayYear, r.Title, r.PayDate, r.CoverTo, r.PercentToDate, r.PayWithPayroll, userName})
            End Using
        End Function

        ''' <summary>Binabago ang release (Draft lang). Ang Compute ang susunod na tatawagin.</summary>
        Public Async Function UpdateReleaseAsync(r As ThirteenthMonthRelease) As Task
            Using conn = GetConnection()
                Dim n = Await conn.ExecuteAsync(
                    "UPDATE tbl13thMonthRelease
                     SET PayYear = @PayYear, Title = @Title, PayDate = @PayDate, CoverTo = @CoverTo,
                         PercentToDate = @PercentToDate, PayWithPayroll = @PayWithPayroll
                     WHERE ReleaseId = @ReleaseId AND Status = 0",
                    New With {r.PayYear, r.Title, r.PayDate, r.CoverTo, r.PercentToDate, r.PayWithPayroll, r.ReleaseId})
                If n = 0 Then Throw New InvalidOperationException(AlreadyPostedText)
            End Using
        End Function

        Public Async Function DeleteReleaseAsync(releaseId As Integer) As Task
            Using conn = GetConnection()
                Dim n = Await conn.ExecuteAsync("DELETE FROM tbl13thMonthRelease WHERE ReleaseId = @releaseId AND Status = 0", New With {releaseId})
                If n = 0 Then Throw New InvalidOperationException(AlreadyPostedText)
            End Using
        End Function

        Private Const AlreadyPostedText As String = "This release is already Posted (or was deleted). Click Refresh."

        Public Async Function GetRowsAsync(releaseId As Integer) As Task(Of List(Of ThirteenthMonthPayRow))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of ThirteenthMonthPayRow)(
                    "SELECT * FROM tbl13thMonthResult WHERE ReleaseId = @releaseId ORDER BY EmployeeName, EmployeeNo", New With {releaseId})).ToList()
            End Using
        End Function

        ''' <summary>Pinapalitan ang lahat ng row ng release + snapshot ng settings. Isang transaction; Draft lang.</summary>
        Public Async Function SaveRowsAsync(r As ThirteenthMonthRelease, rows As IEnumerable(Of ThirteenthMonthPayRow), userName As String) As Task
            Dim insertSql = "INSERT INTO tbl13thMonthResult (" & String.Join(", ", ResultColumns) & ") VALUES (" &
                            String.Join(", ", ResultColumns.Select(Function(c) "@" & c)) & ")"
            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Dim n = Await conn.ExecuteAsync(
                        "UPDATE tbl13thMonthRelease
                         SET Ceiling = @Ceiling, MinServiceMonths = @MinServiceMonths, DeductLwop = @DeductLwop, DeductLate = @DeductLate,
                             ComputedBy = @userName, ComputedDate = GETDATE()
                         WHERE ReleaseId = @ReleaseId AND Status = 0",
                        New With {r.Ceiling, r.MinServiceMonths, r.DeductLwop, r.DeductLate, userName, r.ReleaseId}, tx)
                    If n = 0 Then Throw New InvalidOperationException(AlreadyPostedText)

                    Await conn.ExecuteAsync("DELETE FROM tbl13thMonthResult WHERE ReleaseId = @ReleaseId", New With {r.ReleaseId}, tx)
                    Await conn.ExecuteAsync(insertSql, rows.ToList(), tx)
                    tx.Commit()
                End Using
            End Using
        End Function

        Public Async Function PostAsync(releaseId As Integer, userName As String) As Task
            Using conn = GetConnection()
                Dim n = Await conn.ExecuteAsync(
                    "UPDATE tbl13thMonthRelease SET Status = 1, PostedBy = @userName, PostedDate = GETDATE() WHERE ReleaseId = @releaseId AND Status = 0",
                    New With {releaseId, userName})
                If n = 0 Then Throw New InvalidOperationException(AlreadyPostedText)
            End Using
        End Function

        ' =============================================
        ' SOURCE (Compute)
        ' =============================================

        Public Async Function LoadSourceAsync(r As ThirteenthMonthRelease) As Task(Of ThirteenthMonthSource)
            Dim src As New ThirteenthMonthSource()
            Dim year = r.PayYear
            Dim releaseId = r.ReleaseId
            Using conn = GetConnection()
                src.Employees = (Await conn.QueryAsync(Of ThirteenthMonthEmployee)(EmployeesSql)).ToList()
                src.RateHistory = Await RateHistoryStore.LoadAllAsync(conn)
                src.Cutoffs = (Await conn.QueryAsync(Of CutoffModel)("SELECT * FROM tblCutoff")).ToList()

                Dim codes = If(Await conn.QuerySingleOrDefaultAsync(Of CodeRow)(CodesSql), New CodeRow())
                src.LwopCode = codes.LwopCode
                src.Payroll = (Await conn.QueryAsync(Of ThirteenthMonthPayrollRow)(PayrollSql, New With {
                    year, .retroCode = RetroPayRules.Code, .lwopCode = codes.LwopCode,
                    .lateCode = codes.LateCode, .earlyCode = codes.EarlyCode})).ToList()

                src.Openings = (Await conn.QueryAsync(Of ThirteenthMonthOpening)(
                    "SELECT * FROM tbl13thMonthOpening WHERE PayYear = @year", New With {year})).ToList()
                src.Priors = (Await conn.QueryAsync(Of ThirteenthMonthPrior)(PriorsSql, New With {year, releaseId})).ToList()
                src.Existing = (Await conn.QueryAsync(Of ThirteenthMonthPayRow)(
                    "SELECT * FROM tbl13thMonthResult WHERE ReleaseId = @releaseId", New With {releaseId})).ToList()
            End Using
            Return src
        End Function

        ' =============================================
        ' OPENING
        ' =============================================

        Public Async Function GetEmployeesAsync() As Task(Of List(Of ThirteenthMonthEmployee))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of ThirteenthMonthEmployee)(EmployeesSql & " ORDER BY e.LastName, e.FirstName")).ToList()
            End Using
        End Function

        Public Async Function GetOpeningsAsync(payYear As Integer) As Task(Of List(Of ThirteenthMonthOpening))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of ThirteenthMonthOpening)(
                    "SELECT * FROM tbl13thMonthOpening WHERE PayYear = @payYear", New With {payYear})).ToList()
            End Using
        End Function

        ''' <summary>Pinapalitan ang opening ng mga empleyadong nasa listahan (ang wala sa listahan ay hindi ginagalaw).</summary>
        Public Async Function SaveOpeningsAsync(payYear As Integer, items As IEnumerable(Of ThirteenthMonthOpening), userName As String) As Task
            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    For Each o In items
                        Await conn.ExecuteAsync("DELETE FROM tbl13thMonthOpening WHERE PayYear = @payYear AND RecordId = @RecordId",
                                                New With {payYear, o.RecordId}, tx)
                        If o.DailyBasic = 0D AndAlso Not o.MonthlySince.HasValue AndAlso o.Lwop = 0D AndAlso o.Late = 0D AndAlso
                           o.OtherBenefits = 0D AndAlso o.Paid13th = 0D Then Continue For
                        Await conn.ExecuteAsync(
                            "INSERT INTO tbl13thMonthOpening (PayYear, RecordId, DailyBasic, MonthlySince, Lwop, Late, OtherBenefits, Paid13th, UpdatedAt, UpdatedBy)
                             VALUES (@payYear, @RecordId, @DailyBasic, @MonthlySince, @Lwop, @Late, @OtherBenefits, @Paid13th, GETDATE(), @userName)",
                            New With {payYear, o.RecordId, o.DailyBasic, o.MonthlySince, o.Lwop, o.Late, o.OtherBenefits, o.Paid13th, userName}, tx)
                    Next
                    tx.Commit()
                End Using
            End Using
        End Function

        ' =============================================
        ' BANK FILE
        ' =============================================

        Public Async Function GetPayoutsAsync(releaseId As Integer) As Task(Of List(Of PayrollPayoutRow))
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of PayrollPayoutRow)(
                    "SELECT x.RecordId, x.EmployeeNo, x.EmployeeName, x.NetPay,
                            ee.PayBy, ee.BankId, b.BankCode, ISNULL(b.BankName, ee.BankName) AS BankName, ee.BankAccount
                     FROM tbl13thMonthResult x
                          LEFT JOIN tblEmployeeEarnings ee ON ee.RecordId = x.RecordId
                          LEFT JOIN tblBank b ON b.BankId = ee.BankId
                     WHERE x.ReleaseId = @releaseId AND x.IsIncluded = 1
                     ORDER BY x.EmployeeName, x.EmployeeNo", New With {releaseId})).ToList()
            End Using
        End Function

        Public Async Function InsertExportLogAsync(releaseId As Integer, kind As String, fileName As String, count As Integer,
                                                   total As Decimal, userName As String) As Task
            Using conn = GetConnection()
                Await conn.ExecuteAsync(
                    "INSERT INTO tbl13thMonthExportLog (ReleaseId, Format, FileName, EmployeeCount, TotalAmount, ExportedBy)
                     VALUES (@releaseId, @kind, @fileName, @count, @total, @userName)",
                    New With {releaseId, kind, fileName, count, total, userName})
            End Using
        End Function

        Public Async Function GetCompanyNameAsync() As Task(Of String)
            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of String)(
                    "SELECT TOP 1 CompanyName FROM tblCompany ORDER BY CASE WHEN IsActive = 1 THEN 0 ELSE 1 END, CompanyId")
            End Using
        End Function

    End Class

End Namespace
