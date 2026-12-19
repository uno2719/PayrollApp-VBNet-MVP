' ============================================================
' Modules/MainMenu/Leave/Data/LeaveRepository.vb
' ============================================================
' D23 (Leave L1). Dapper + SQL 2008 R2 (walang IIF/CONCAT/OFFSET).
'
' Ang balance ay HINDI naka-save kahit saan - laging SUM ng tblLeaveLedger. Kaya walang
' "balance na hindi tugma sa history": isa lang ang pinanggagalingan ng totoo.
'
' Ang taunang credit ay protektado ng UX_tblLeaveLedger_YearCredit (filtered unique). Dagdag pa, ang
' INSERT dito ay may NOT EXISTS - kaya kahit sabay pang mag-run ang dalawang PC, walang madodoble
' (ang pangalawa ay 0 rows lang, o error ng unique index na ibinabalik ng transaction).
' ============================================================
Imports System.Data.SqlClient
Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models

Namespace LeaveModule.Data

    Public Class LeaveRepository
        Inherits BaseRepository(Of LeaveLedgerRow)
        Implements ILeaveRepository

        ' ========================================================
        ' SETTINGS / LOOKUPS
        ' ========================================================
        Public Async Function GetSettingsAsync() As Task(Of LeaveSettingsModel) Implements ILeaveRepository.GetSettingsAsync
            Const sql As String =
                "SELECT DefaultLeaveGroupId, EligibleStatuses, ProrateRoundTo,
                        CAST(ProrateCountMonthDay AS INT) AS ProrateCountMonthDay, AutoSplitLwop, UpdatedAt, UpdatedBy
                 FROM dbo.tblLeaveSettings WHERE LeaveSettingsId = 1"
            Using conn = GetConnection()
                Dim s = Await conn.QuerySingleOrDefaultAsync(Of LeaveSettingsModel)(sql)
                Return If(s, New LeaveSettingsModel())
            End Using
        End Function

        Public Async Function SaveSettingsAsync(settings As LeaveSettingsModel, userName As String) As Task _
            Implements ILeaveRepository.SaveSettingsAsync
            Const sql As String =
                "IF EXISTS (SELECT 1 FROM dbo.tblLeaveSettings WHERE LeaveSettingsId = 1)
                     UPDATE dbo.tblLeaveSettings
                        SET DefaultLeaveGroupId = @DefaultLeaveGroupId, EligibleStatuses = @EligibleStatuses,
                            ProrateRoundTo = @ProrateRoundTo, ProrateCountMonthDay = @ProrateCountMonthDay,
                            AutoSplitLwop = @AutoSplitLwop, UpdatedAt = GETDATE(), UpdatedBy = @UserName
                      WHERE LeaveSettingsId = 1
                 ELSE
                     INSERT INTO dbo.tblLeaveSettings (LeaveSettingsId, DefaultLeaveGroupId, EligibleStatuses, ProrateRoundTo,
                                                       ProrateCountMonthDay, AutoSplitLwop, UpdatedAt, UpdatedBy)
                     VALUES (1, @DefaultLeaveGroupId, @EligibleStatuses, @ProrateRoundTo, @ProrateCountMonthDay, @AutoSplitLwop,
                             GETDATE(), @UserName)"
            Using conn = GetConnection()
                Await conn.ExecuteAsync(sql, New With {
                    settings.DefaultLeaveGroupId,
                    settings.EligibleStatuses,
                    settings.ProrateRoundTo,
                    .ProrateCountMonthDay = CByte(settings.ProrateCountMonthDay),
                    settings.AutoSplitLwop,
                    .UserName = userName})
            End Using
        End Function

        Public Async Function GetLeaveGroupsAsync() As Task(Of List(Of LeaveLookupItem)) Implements ILeaveRepository.GetLeaveGroupsAsync
            Const sql As String =
                "SELECT LeaveGroupId AS Id, LeaveGroupCode AS Code, LeaveGroupName AS Name
                 FROM dbo.tblLeaveGroup WHERE IsActive = 1 ORDER BY LeaveGroupCode"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveLookupItem)(sql)).ToList()
            End Using
        End Function

        ''' <summary>Leave types na may credit (hindi Unpaid) - para sa Adjustment.</summary>
        Public Async Function GetCreditLeaveTypesAsync() As Task(Of List(Of LeaveLookupItem)) Implements ILeaveRepository.GetCreditLeaveTypesAsync
            Dim sql =
                $"SELECT LeaveTypeId AS Id, LeaveTypeCode AS Code, LeaveTypeName AS Name
                  FROM dbo.tblLeaveType
                  WHERE IsActive = 1 AND LeaveCategory <> '{LeaveCategory.Unpaid}'
                  ORDER BY LeaveTypeCode"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveLookupItem)(sql)).ToList()
            End Using
        End Function

        Public Async Function GetEmployeesAsync() As Task(Of List(Of LeaveEmployeeItem)) Implements ILeaveRepository.GetEmployeesAsync
            Const sql As String =
                "SELECT e.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo, (e.LastName + ', ' + e.FirstName) AS EmployeeName,
                        em.EmployeeStatus
                 FROM dbo.tblEmployee e
                      LEFT JOIN dbo.tblEmployeeEmployment em ON em.RecordId = e.RecordId
                 WHERE ISNULL(e.IsDeleted, 0) = 0 AND ISNULL(e.IsActive, 0) = 1
                 ORDER BY e.LastName, e.FirstName, e.EmployeeNo"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveEmployeeItem)(sql)).ToList()
            End Using
        End Function

        ' ========================================================
        ' YEAR CREDIT
        ' ========================================================
        ''' <summary>Aktibong employees lang (ang inactive ay umalis na - wala nang bagong credit).</summary>
        Public Async Function GetCreditCandidatesAsync() As Task(Of List(Of LeaveCreditCandidate)) Implements ILeaveRepository.GetCreditCandidatesAsync
            Const sql As String =
                "SELECT e.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo, (e.LastName + ', ' + e.FirstName) AS EmployeeName,
                        em.EmployeeStatus, CAST(ISNULL(e.IsActive, 0) AS BIT) AS IsActive, em.LeaveGroupId,
                        em.DateJoined, em.DateRegularization, em.DateResigned, em.DateRetired, em.DateTerminated, em.DateEndOfContract
                 FROM dbo.tblEmployee e
                      LEFT JOIN dbo.tblEmployeeEmployment em ON em.RecordId = e.RecordId
                 WHERE ISNULL(e.IsDeleted, 0) = 0 AND ISNULL(e.IsActive, 0) = 1"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveCreditCandidate)(sql)).ToList()
            End Using
        End Function

        Private Class BracketRow
            Public Property LeaveRuleId As Integer
            Public Property YosFrom As Decimal
            Public Property YosTo As Decimal
            Public Property Entitlement As Decimal
            Public Property Prorate As Boolean
        End Class

        ''' <summary>
        ''' Aktibong rules (aktibong group at type) na may credit: hindi Unpaid, Lumpsum, Days.
        ''' (Ang Hours na unit ay hindi pa suportado ng L1 - hindi ito isinasama.)
        ''' </summary>
        Public Async Function GetCreditRulesAsync() As Task(Of List(Of LeaveCreditRule)) Implements ILeaveRepository.GetCreditRulesAsync
            Dim rulesSql =
                $"SELECT r.LeaveRuleId, r.LeaveGroupId, r.LeaveTypeId, t.LeaveTypeCode, r.ComputeBasedOn
                  FROM dbo.tblLeaveRule r
                       INNER JOIN dbo.tblLeaveType t  ON t.LeaveTypeId = r.LeaveTypeId
                       INNER JOIN dbo.tblLeaveGroup g ON g.LeaveGroupId = r.LeaveGroupId
                  WHERE r.IsActive = 1 AND t.IsActive = 1 AND g.IsActive = 1
                    AND t.LeaveCategory <> '{LeaveCategory.Unpaid}'
                    AND r.EntitlementMethod = '{LeaveEntitlementMethod.Lumpsum}'
                    AND r.UnitOfMeasure = '{LeaveUnitOfMeasure.Days}'"
            Const bracketSql As String =
                "SELECT LeaveRuleId, YosFrom, YosTo, Entitlement, Prorate
                 FROM dbo.tblLeaveRuleBracket WHERE LeaveRuleId IN @ids ORDER BY LeaveRuleId, YosFrom"

            Using conn = GetConnection()
                Dim rules = (Await conn.QueryAsync(Of LeaveCreditRule)(rulesSql)).ToList()
                If rules.Count = 0 Then Return rules

                Dim brackets = (Await conn.QueryAsync(Of BracketRow)(bracketSql,
                                    New With {.ids = rules.Select(Function(r) r.LeaveRuleId).ToList()})).ToList()
                For Each r In rules
                    Dim id = r.LeaveRuleId
                    r.Brackets = brackets.Where(Function(b) b.LeaveRuleId = id).
                        Select(Function(b) New LeaveCreditBracket With {
                            .YosFrom = b.YosFrom, .YosTo = b.YosTo, .Entitlement = b.Entitlement, .Prorate = b.Prorate}).
                        ToList()
                Next
                Return rules
            End Using
        End Function

        Private Class KeyRow
            Public Property RecordId As Integer
            Public Property LeaveTypeId As Integer
        End Class

        Public Async Function GetCreditedKeysAsync(year As Integer) As Task(Of HashSet(Of (RecordId As Integer, LeaveTypeId As Integer))) _
            Implements ILeaveRepository.GetCreditedKeysAsync
            Dim sql =
                $"SELECT RecordId, LeaveTypeId FROM dbo.tblLeaveLedger
                  WHERE LeaveYear = @year AND EntryType IN ('{LeaveEntryType.Credit}', '{LeaveEntryType.Prorate}')"
            Using conn = GetConnection()
                Dim rows = Await conn.QueryAsync(Of KeyRow)(sql, New With {.year = CShort(year)})
                Return New HashSet(Of (RecordId As Integer, LeaveTypeId As Integer))(rows.Select(Function(k) (k.RecordId, k.LeaveTypeId)))
            End Using
        End Function

        Public Async Function PostCreditRunAsync(year As Integer, asOfDate As Date, rows As List(Of LeaveCreditPreviewRow),
                                                 userName As String) As Task(Of (RunId As Integer, Posted As Integer)) _
            Implements ILeaveRepository.PostCreditRunAsync

            Const runSql As String =
                "INSERT INTO dbo.tblLeaveCreditRun (LeaveYear, AsOfDate, PostedCount, RunAt, RunBy)
                 VALUES (@LeaveYear, @AsOfDate, 0, GETDATE(), @UserName);
                 SELECT CAST(SCOPE_IDENTITY() AS INT);"
            Dim ledgerSql =
                $"INSERT INTO dbo.tblLeaveLedger (RecordId, LeaveTypeId, LeaveYear, TxnDate, EntryType, Days, RunId, YosUsed, BasisNote, CreatedAt, CreatedBy)
                  SELECT @RecordId, @LeaveTypeId, @LeaveYear, @TxnDate, @EntryType, @Days, @RunId, @YosUsed, @BasisNote, GETDATE(), @UserName
                  WHERE NOT EXISTS (SELECT 1 FROM dbo.tblLeaveLedger x
                                    WHERE x.RecordId = @RecordId AND x.LeaveTypeId = @LeaveTypeId AND x.LeaveYear = @LeaveYear
                                      AND x.EntryType IN ('{LeaveEntryType.Credit}', '{LeaveEntryType.Prorate}'))"
            Const countSql As String = "UPDATE dbo.tblLeaveCreditRun SET PostedCount = @Posted WHERE RunId = @RunId"

            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Try
                        Dim runId = Await conn.ExecuteScalarAsync(Of Integer)(runSql,
                                        New With {.LeaveYear = CShort(year), .AsOfDate = asOfDate.Date, .UserName = userName}, tx)

                        Dim params = rows.Select(Function(r) New With {
                                         r.RecordId, .LeaveTypeId = r.LeaveTypeId.Value, .LeaveYear = CShort(year),
                                         .TxnDate = r.TxnDate.Value.Date, r.EntryType, r.Days, .RunId = runId,
                                         .YosUsed = r.Yos, .BasisNote = Cut(r.BasisNote, 200), .UserName = userName}).ToList()

                        Dim posted = If(params.Count = 0, 0, Await conn.ExecuteAsync(ledgerSql, params, tx))

                        If posted = 0 Then
                            tx.Rollback()
                            Return (0, 0)
                        End If

                        Await conn.ExecuteAsync(countSql, New With {.Posted = posted, .RunId = runId}, tx)
                        tx.Commit()
                        Return (runId, posted)
                    Catch
                        tx.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        Public Async Function GetActiveRunsAsync(year As Integer) As Task(Of List(Of LeaveCreditRunInfo)) Implements ILeaveRepository.GetActiveRunsAsync
            Const sql As String =
                "SELECT RunId, CAST(LeaveYear AS INT) AS LeaveYear, AsOfDate, PostedCount, RunAt, RunBy
                 FROM dbo.tblLeaveCreditRun
                 WHERE LeaveYear = @year AND UndoneAt IS NULL
                 ORDER BY RunId DESC"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveCreditRunInfo)(sql, New With {.year = CShort(year)})).ToList()
            End Using
        End Function

        Public Async Function CountUsageAffectedByRunAsync(runId As Integer) As Task(Of Integer) Implements ILeaveRepository.CountUsageAffectedByRunAsync
            Dim sql =
                $"SELECT COUNT(*) FROM dbo.tblLeaveLedger u
                  WHERE u.EntryType = '{LeaveEntryType.Used}'
                    AND EXISTS (SELECT 1 FROM dbo.tblLeaveLedger c
                                WHERE c.RunId = @runId AND c.RecordId = u.RecordId
                                  AND c.LeaveTypeId = u.LeaveTypeId AND c.LeaveYear = u.LeaveYear)"
            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of Integer)(sql, New With {.runId = runId})
            End Using
        End Function

        Public Async Function UndoRunAsync(runId As Integer, userName As String) As Task(Of Integer) Implements ILeaveRepository.UndoRunAsync
            Dim deleteSql =
                $"DELETE FROM dbo.tblLeaveLedger
                  WHERE RunId = @runId AND EntryType IN ('{LeaveEntryType.Credit}', '{LeaveEntryType.Prorate}')"
            Const markSql As String =
                "UPDATE dbo.tblLeaveCreditRun SET UndoneAt = GETDATE(), UndoneBy = @userName WHERE RunId = @runId AND UndoneAt IS NULL"

            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Try
                        Dim deleted = Await conn.ExecuteAsync(deleteSql, New With {.runId = runId}, tx)
                        Await conn.ExecuteAsync(markSql, New With {.runId = runId, .userName = userName}, tx)
                        tx.Commit()
                        Return deleted
                    Catch
                        tx.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        ' ========================================================
        ' LEDGER
        ' ========================================================
        Public Async Function GetLedgerAsync(year As Integer) As Task(Of List(Of LeaveLedgerRow)) Implements ILeaveRepository.GetLedgerAsync
            Const sql As String =
                "SELECT l.LedgerId, l.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo, (e.LastName + ', ' + e.FirstName) AS EmployeeName,
                        d.DepartmentName, em.EmployeeStatus,
                        l.LeaveTypeId, t.LeaveTypeCode, CAST(l.LeaveYear AS INT) AS LeaveYear, l.TxnDate, l.EntryType, l.Days,
                        l.RunId, l.RefApplicationId, l.YosUsed, l.BasisNote, l.Remarks, l.CreatedAt, l.CreatedBy
                 FROM dbo.tblLeaveLedger l
                      INNER JOIN dbo.tblEmployee e ON e.RecordId = l.RecordId
                      INNER JOIN dbo.tblLeaveType t ON t.LeaveTypeId = l.LeaveTypeId
                      LEFT JOIN dbo.tblEmployeeEmployment em ON em.RecordId = l.RecordId
                      LEFT JOIN dbo.tblDepartment d ON d.DepartmentId = em.DepartmentId
                 WHERE l.LeaveYear = @year
                 ORDER BY e.LastName, e.FirstName, e.EmployeeNo, t.LeaveTypeCode, l.TxnDate, l.LedgerId"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveLedgerRow)(sql, New With {.year = CShort(year)})).ToList()
            End Using
        End Function

        Public Async Function InsertAdjustmentAsync(request As LeaveAdjustRequest, userName As String) As Task(Of Integer) _
            Implements ILeaveRepository.InsertAdjustmentAsync
            Dim sql =
                $"INSERT INTO dbo.tblLeaveLedger (RecordId, LeaveTypeId, LeaveYear, TxnDate, EntryType, Days, Remarks, CreatedAt, CreatedBy)
                  VALUES (@RecordId, @LeaveTypeId, @LeaveYear, @TxnDate, '{LeaveEntryType.Adjustment}', @Days, @Remarks, GETDATE(), @UserName);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);"
            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of Integer)(sql, New With {
                    request.RecordId, request.LeaveTypeId, .LeaveYear = CShort(request.LeaveYear),
                    .TxnDate = request.TxnDate.Date, request.Days, .Remarks = Cut(request.Remarks.Trim(), 300), .UserName = userName})
            End Using
        End Function

        Public Async Function DeleteManualEntryAsync(ledgerId As Integer) As Task(Of Integer) Implements ILeaveRepository.DeleteManualEntryAsync
            Dim sql =
                $"DELETE FROM dbo.tblLeaveLedger
                  WHERE LedgerId = @ledgerId AND EntryType IN ('{LeaveEntryType.Adjustment}', '{LeaveEntryType.Opening}')"
            Using conn = GetConnection()
                Return Await conn.ExecuteAsync(sql, New With {.ledgerId = ledgerId})
            End Using
        End Function

        ' ========================================================
        ' D24 (L2) APPLICATIONS
        ' ========================================================
        Public Async Function GetApplicationLeaveTypesAsync() As Task(Of List(Of LeaveLookupItem)) _
            Implements ILeaveRepository.GetApplicationLeaveTypesAsync
            Const sql As String =
                "SELECT LeaveTypeId AS Id, LeaveTypeCode AS Code, LeaveTypeName AS Name, LeaveCategory AS Category
                 FROM dbo.tblLeaveType WHERE IsActive = 1 ORDER BY LeaveTypeCode"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveLookupItem)(sql)).ToList()
            End Using
        End Function

        Public Async Function GetActiveHolidaysAsync() As Task(Of List(Of LeaveHolidayModel)) Implements ILeaveRepository.GetActiveHolidaysAsync
            Const sql As String =
                "SELECT LeaveHolidayId AS Id, HolidayName, HolidayType, IsRecurring,
                        CAST(HolidayMonth AS INT) AS HolidayMonth, CAST(HolidayDay AS INT) AS HolidayDay, HolidayDate, IsActive
                 FROM dbo.tblLeaveHoliday WHERE IsActive = 1"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveHolidayModel)(sql)).ToList()
            End Using
        End Function

        Private Const AppSelect As String =
            "SELECT a.ApplicationId, a.AppNo, a.RecordId, LTRIM(RTRIM(e.EmployeeNo)) AS EmployeeNo,
                    (e.LastName + ', ' + e.FirstName) AS EmployeeName, d.DepartmentName, em.EmployeeStatus,
                    a.LeaveTypeId, t.LeaveTypeCode, t.LeaveCategory, CAST(a.LeaveYear AS INT) AS LeaveYear,
                    a.DateFrom, a.DateTo, a.DateFiled, a.IsEmergency, a.WithPay, a.Reason, a.FormReceived, a.FormApprovedBy,
                    a.Status, a.TotalDays, a.PaidDays, a.LwopDays, a.RevisedFromId, r.AppNo AS RevisedFromAppNo, a.StatusReason,
                    a.CreatedAt, a.CreatedBy, a.ApprovedAt, a.ApprovedBy, a.RejectedAt, a.RejectedBy, a.CancelledAt, a.CancelledBy
             FROM dbo.tblLeaveApplication a
                  INNER JOIN dbo.tblEmployee e ON e.RecordId = a.RecordId
                  INNER JOIN dbo.tblLeaveType t ON t.LeaveTypeId = a.LeaveTypeId
                  LEFT JOIN dbo.tblEmployeeEmployment em ON em.RecordId = a.RecordId
                  LEFT JOIN dbo.tblDepartment d ON d.DepartmentId = em.DepartmentId
                  LEFT JOIN dbo.tblLeaveApplication r ON r.ApplicationId = a.RevisedFromId "

        ''' <summary>Applications ng taon + lahat ng buhay na "Form pending" (kahit ibang taon - para sa reminder).</summary>
        Public Async Function GetApplicationsAsync(year As Integer) As Task(Of List(Of LeaveApplicationRow)) Implements ILeaveRepository.GetApplicationsAsync
            Dim sql = AppSelect &
                $"WHERE a.LeaveYear = @year
                     OR (a.FormReceived = 0 AND a.Status IN ('{LeaveAppStatus.Pending}', '{LeaveAppStatus.Approved}'))
                  ORDER BY a.DateFrom DESC, a.ApplicationId DESC"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveApplicationRow)(sql, New With {.year = CShort(year)})).ToList()
            End Using
        End Function

        Public Async Function GetApplicationAsync(applicationId As Integer) As Task(Of LeaveApplicationRow) Implements ILeaveRepository.GetApplicationAsync
            Dim sql = AppSelect & "WHERE a.ApplicationId = @applicationId"
            Using conn = GetConnection()
                Return Await conn.QuerySingleOrDefaultAsync(Of LeaveApplicationRow)(sql, New With {applicationId})
            End Using
        End Function

        Public Async Function GetApplicationDaysAsync(applicationId As Integer) As Task(Of List(Of LeaveApplicationDay)) _
            Implements ILeaveRepository.GetApplicationDaysAsync
            Const sql As String =
                "SELECT DayId, ApplicationId, LeaveDate, Portion, IsCounted, PaidDays, LwopDays, Note, CutoffId
                 FROM dbo.tblLeaveApplicationDay WHERE ApplicationId = @applicationId ORDER BY LeaveDate"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveApplicationDay)(sql, New With {applicationId})).ToList()
            End Using
        End Function

        Public Async Function CountFormPendingAsync() As Task(Of Integer) Implements ILeaveRepository.CountFormPendingAsync
            Dim sql =
                $"SELECT COUNT(*) FROM dbo.tblLeaveApplication
                  WHERE FormReceived = 0 AND Status IN ('{LeaveAppStatus.Pending}', '{LeaveAppStatus.Approved}')"
            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of Integer)(sql)
            End Using
        End Function

        Public Async Function GetPendingPaidAsync(year As Integer) As Task(Of List(Of LeavePendingRow)) Implements ILeaveRepository.GetPendingPaidAsync
            Dim sql =
                $"SELECT RecordId, LeaveTypeId, SUM(PaidDays) AS PaidDays
                  FROM dbo.tblLeaveApplication
                  WHERE LeaveYear = @year AND Status = '{LeaveAppStatus.Pending}'
                  GROUP BY RecordId, LeaveTypeId"
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeavePendingRow)(sql, New With {.year = CShort(year)})).ToList()
            End Using
        End Function

        Public Async Function GetAvailabilityAsync(recordId As Integer, leaveTypeId As Integer, year As Integer,
                                                   excludeAppId As Integer?, reviseOfId As Integer?) As Task(Of LeaveAvailability) _
            Implements ILeaveRepository.GetAvailabilityAsync
            Dim sql =
                $"SELECT
                      ISNULL((SELECT SUM(l.Days) FROM dbo.tblLeaveLedger l
                              WHERE l.RecordId = @r AND l.LeaveTypeId = @t AND l.LeaveYear = @y), 0) AS Remaining,
                      CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.tblLeaveLedger l
                                             WHERE l.RecordId = @r AND l.LeaveTypeId = @t AND l.LeaveYear = @y)
                                THEN 1 ELSE 0 END AS BIT) AS HasLedger,
                      ISNULL((SELECT SUM(a.PaidDays) FROM dbo.tblLeaveApplication a
                              WHERE a.RecordId = @r AND a.LeaveTypeId = @t AND a.LeaveYear = @y
                                AND a.Status = '{LeaveAppStatus.Pending}'
                                AND a.ApplicationId <> @ex AND a.ApplicationId <> @rev), 0) AS PendingOthers,
                      ISNULL((SELECT a.PaidDays FROM dbo.tblLeaveApplication a
                              WHERE a.ApplicationId = @rev AND a.Status = '{LeaveAppStatus.Approved}'
                                AND a.RecordId = @r AND a.LeaveTypeId = @t AND a.LeaveYear = @y), 0) AS ReviseCredit,
                      CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.tblLeaveType x
                                             WHERE x.LeaveTypeId = @t AND x.LeaveCategory = '{LeaveCategory.Unpaid}')
                                THEN 0 ELSE 1 END AS BIT) AS IsPaidType,
                      (SELECT TOP 1 em.EmployeeStatus FROM dbo.tblEmployeeEmployment em WHERE em.RecordId = @r) AS EmployeeStatus"
            Using conn = GetConnection()
                Return Await conn.QuerySingleAsync(Of LeaveAvailability)(sql, New With {
                    .r = recordId, .t = leaveTypeId, .y = CShort(year),
                    .ex = If(excludeAppId, -1), .rev = If(reviseOfId, -1)})
            End Using
        End Function

        Public Async Function GetActiveDaysAsync(recordId As Integer, dateFrom As Date, dateTo As Date,
                                                 excludeIds As IEnumerable(Of Integer)) As Task(Of List(Of LeaveExistingDay)) _
            Implements ILeaveRepository.GetActiveDaysAsync
            Dim sql =
                $"SELECT a.ApplicationId, a.AppNo, a.Status, d.LeaveDate, d.Portion
                  FROM dbo.tblLeaveApplicationDay d
                       INNER JOIN dbo.tblLeaveApplication a ON a.ApplicationId = d.ApplicationId
                  WHERE d.RecordId = @recordId AND d.LeaveDate BETWEEN @dateFrom AND @dateTo AND d.IsCounted = 1
                    AND a.Status IN ('{LeaveAppStatus.Pending}', '{LeaveAppStatus.Approved}')
                    AND a.ApplicationId NOT IN @ids"
            Dim ids = If(excludeIds, Enumerable.Empty(Of Integer)()).Concat({-1}).Distinct().ToList()
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of LeaveExistingDay)(sql, New With {
                    recordId, .dateFrom = dateFrom.Date, .dateTo = dateTo.Date, ids})).ToList()
            End Using
        End Function

        Private Class LockedApp
            Public Property ApplicationId As Integer
            Public Property AppNo As String
            Public Property Status As String
            Public Property RecordId As Integer
            Public Property LeaveTypeId As Integer
            Public Property LeaveYear As Integer
            Public Property PaidDays As Decimal
            Public Property DateFrom As Date
            Public Property DateTo As Date
            Public Property Reason As String
        End Class

        Private Shared Function LockAppAsync(conn As SqlConnection, tx As SqlTransaction, applicationId As Integer) As Task(Of LockedApp)
            Const sql As String =
                "SELECT ApplicationId, AppNo, Status, RecordId, LeaveTypeId, CAST(LeaveYear AS INT) AS LeaveYear, PaidDays, DateFrom, DateTo, Reason
                 FROM dbo.tblLeaveApplication WITH (UPDLOCK, HOLDLOCK) WHERE ApplicationId = @applicationId"
            Return conn.QuerySingleOrDefaultAsync(Of LockedApp)(sql, New With {applicationId}, tx)
        End Function

        Private Shared Function InsertLedgerAsync(conn As SqlConnection, tx As SqlTransaction, recordId As Integer, leaveTypeId As Integer,
                                                  year As Integer, txnDate As Date, entryType As String, days As Decimal,
                                                  applicationId As Integer, remarks As String, userName As String) As Task(Of Integer)
            Const sql As String =
                "INSERT INTO dbo.tblLeaveLedger (RecordId, LeaveTypeId, LeaveYear, TxnDate, EntryType, Days, RefApplicationId, Remarks, CreatedAt, CreatedBy)
                 VALUES (@recordId, @leaveTypeId, @year, @txnDate, @entryType, @days, @applicationId, @remarks, GETDATE(), @userName)"
            Return conn.ExecuteAsync(sql, New With {
                recordId, leaveTypeId, .year = CShort(year), .txnDate = txnDate.Date, entryType, days, applicationId,
                .remarks = Cut(remarks, 300), userName}, tx)
        End Function

        Public Async Function SaveApplicationAsync(input As LeaveApplicationInput, split As LeaveSplitResult,
                                                   userName As String) As Task(Of (ApplicationId As Integer, AppNo As String)) _
            Implements ILeaveRepository.SaveApplicationAsync

            Dim overlapSql =
                $"SELECT TOP 1 a.AppNo, a.Status, d.Portion
                  FROM dbo.tblLeaveApplicationDay d WITH (UPDLOCK, HOLDLOCK)
                       INNER JOIN dbo.tblLeaveApplication a ON a.ApplicationId = d.ApplicationId
                  WHERE d.RecordId = @RecordId AND d.LeaveDate = @LeaveDate AND d.IsCounted = 1
                    AND a.Status IN ('{LeaveAppStatus.Pending}', '{LeaveAppStatus.Approved}')
                    AND a.ApplicationId <> @ex AND a.ApplicationId <> @rev
                    AND (d.Portion = '{LeaveDayPortion.Whole}' OR @Portion = '{LeaveDayPortion.Whole}' OR d.Portion = @Portion)"
            Const seqSql As String =
                "SELECT ISNULL(MAX(CAST(RIGHT(AppNo, 5) AS INT)), 0) + 1
                 FROM dbo.tblLeaveApplication WITH (UPDLOCK, HOLDLOCK) WHERE LeaveYear = @year"
            Const insertSql As String =
                "INSERT INTO dbo.tblLeaveApplication
                     (AppNo, RecordId, LeaveTypeId, LeaveYear, DateFrom, DateTo, DateFiled, IsEmergency, WithPay, Reason, FormReceived,
                      FormApprovedBy, Status, TotalDays, PaidDays, LwopDays, RevisedFromId, CreatedAt, CreatedBy,
                      ApprovedAt, ApprovedBy, FormReceivedAt, FormReceivedBy)
                 OUTPUT INSERTED.ApplicationId
                 VALUES (@AppNo, @RecordId, @LeaveTypeId, @LeaveYear, @DateFrom, @DateTo, @DateFiled, @IsEmergency, @WithPay, @Reason, @FormReceived,
                         @FormApprovedBy, @Status, @TotalDays, @PaidDays, @LwopDays, @RevisedFromId, GETDATE(), @UserName,
                         CASE WHEN @Approve = 1 THEN GETDATE() END, CASE WHEN @Approve = 1 THEN @UserName END,
                         CASE WHEN @FormReceived = 1 THEN GETDATE() END, CASE WHEN @FormReceived = 1 THEN @UserName END)"
            Dim updateSql =
                $"UPDATE dbo.tblLeaveApplication
                     SET RecordId = @RecordId, LeaveTypeId = @LeaveTypeId, LeaveYear = @LeaveYear, DateFrom = @DateFrom, DateTo = @DateTo,
                         DateFiled = @DateFiled, IsEmergency = @IsEmergency, WithPay = @WithPay, Reason = @Reason,
                         FormApprovedBy = @FormApprovedBy, Status = @Status,
                         TotalDays = @TotalDays, PaidDays = @PaidDays, LwopDays = @LwopDays, UpdatedAt = GETDATE(), UpdatedBy = @UserName,
                         ApprovedAt = CASE WHEN @Approve = 1 THEN GETDATE() ELSE ApprovedAt END,
                         ApprovedBy = CASE WHEN @Approve = 1 THEN @UserName ELSE ApprovedBy END,
                         FormReceivedAt = CASE WHEN @FormReceived = 1 AND FormReceived = 0 THEN GETDATE() ELSE FormReceivedAt END,
                         FormReceivedBy = CASE WHEN @FormReceived = 1 AND FormReceived = 0 THEN @UserName ELSE FormReceivedBy END,
                         FormReceived = @FormReceived
                   WHERE ApplicationId = @ApplicationId AND Status = '{LeaveAppStatus.Pending}'"
            Const deleteDaysSql As String = "DELETE FROM dbo.tblLeaveApplicationDay WHERE ApplicationId = @ApplicationId"
            Const insertDaySql As String =
                "INSERT INTO dbo.tblLeaveApplicationDay (ApplicationId, RecordId, LeaveDate, Portion, IsCounted, Days, PaidDays, LwopDays, Note)
                 VALUES (@ApplicationId, @RecordId, @LeaveDate, @Portion, @IsCounted, @Days, @PaidDays, @LwopDays, @Note)"
            Dim cancelOldSql =
                $"UPDATE dbo.tblLeaveApplication
                     SET Status = '{LeaveAppStatus.Cancelled}', StatusReason = @StatusReason, CancelledAt = GETDATE(), CancelledBy = @UserName
                   WHERE ApplicationId = @ApplicationId AND Status = '{LeaveAppStatus.Approved}'"

            Dim status = If(input.ApproveNow, LeaveAppStatus.Approved, LeaveAppStatus.Pending)
            Dim reason = If(String.IsNullOrWhiteSpace(input.Reason), Nothing, input.Reason.Trim())
            Dim approvedBy = If(String.IsNullOrWhiteSpace(input.FormApprovedBy), Nothing, input.FormApprovedBy.Trim())

            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Try
                        ' 1. Revise: ang luma ay dapat APPROVED pa rin
                        Dim old As LockedApp = Nothing
                        If input.ReviseOfId.HasValue Then
                            old = Await LockAppAsync(conn, tx, input.ReviseOfId.Value)
                            If old Is Nothing OrElse old.Status <> LeaveAppStatus.Approved Then
                                Throw New LeaveConcurrencyException("The application you are revising is no longer APPROVED " &
                                                                    "(it may have been cancelled from another PC). Refresh and check.")
                            End If
                        End If

                        ' 2. Edit: dapat PENDING pa rin
                        Dim appNo As String = Nothing
                        If input.ApplicationId > 0 Then
                            Dim cur = Await LockAppAsync(conn, tx, input.ApplicationId)
                            If cur Is Nothing OrElse cur.Status <> LeaveAppStatus.Pending Then
                                Throw New LeaveConcurrencyException("This application is no longer PENDING (it may have been approved, " &
                                                                    "rejected or cancelled from another PC). Refresh and check.")
                            End If
                            appNo = cur.AppNo
                        End If

                        ' 3. Overlap (pananggalang kung may nai-save sa ibang PC habang bukas ang dialog)
                        For Each d In input.Days.Where(Function(x) x.IsCounted)
                            Dim hit = Await conn.QuerySingleOrDefaultAsync(Of LeaveExistingDay)(overlapSql, New With {
                                input.RecordId, .LeaveDate = d.LeaveDate.Date, d.Portion,
                                .ex = If(input.ApplicationId > 0, input.ApplicationId, -1),
                                .rev = If(input.ReviseOfId, -1)}, tx)
                            If hit IsNot Nothing Then
                                Throw New LeaveConcurrencyException(
                                    $"{d.LeaveDate:MMM d, yyyy} is already filed in {hit.AppNo} ({hit.Status}). Refresh and check.")
                            End If
                        Next

                        ' 4. Header
                        Dim header = New With {
                            .ApplicationId = input.ApplicationId, .AppNo = appNo, input.RecordId, input.LeaveTypeId,
                            .LeaveYear = CShort(input.LeaveYear), .DateFrom = input.DateFrom.Date, .DateTo = input.DateTo.Date,
                            .DateFiled = input.DateFiled.Date, input.IsEmergency, input.WithPay, .Reason = Cut(reason, 300),
                            input.FormReceived, .FormApprovedBy = Cut(approvedBy, 100), .Status = status,
                            .TotalDays = split.TotalDays, .PaidDays = split.PaidDays, .LwopDays = split.LwopDays,
                            .RevisedFromId = input.ReviseOfId, .UserName = userName, .Approve = If(input.ApproveNow, 1, 0)}

                        Dim appId As Integer
                        If input.ApplicationId > 0 Then
                            Dim n = Await conn.ExecuteAsync(updateSql, header, tx)
                            If n = 0 Then Throw New LeaveConcurrencyException("This application is no longer PENDING. Refresh and check.")
                            appId = input.ApplicationId
                            Await conn.ExecuteAsync(deleteDaysSql, New With {.ApplicationId = appId}, tx)
                        Else
                            Dim seq = Await conn.ExecuteScalarAsync(Of Integer)(seqSql, New With {.year = CShort(input.LeaveYear)}, tx)
                            appNo = GlobalShared.Helpers.LeaveApplicationRules.FormatAppNo(input.LeaveYear, seq)
                            Dim insertParams = New With {
                                .AppNo = appNo, header.RecordId, header.LeaveTypeId, header.LeaveYear, header.DateFrom, header.DateTo,
                                header.DateFiled, header.IsEmergency, header.WithPay, header.Reason, header.FormReceived, header.FormApprovedBy,
                                header.Status, header.TotalDays, header.PaidDays, header.LwopDays, header.RevisedFromId, header.UserName,
                                header.Approve}
                            appId = Await conn.ExecuteScalarAsync(Of Integer)(insertSql, insertParams, tx)
                        End If

                        ' 5. Days
                        Dim dayParams = input.Days.Select(Function(d) New With {
                            .ApplicationId = appId, input.RecordId, .LeaveDate = d.LeaveDate.Date, d.Portion, d.IsCounted,
                            d.Days, d.PaidDays, d.LwopDays, .Note = Cut(d.Note, 150)}).ToList()
                        Await conn.ExecuteAsync(insertDaySql, dayParams, tx)

                        ' 6. Revise: cancel ang luma + ibalik ang nagamit (UNUSE)
                        If old IsNot Nothing Then
                            Await conn.ExecuteAsync(cancelOldSql, New With {
                                .ApplicationId = old.ApplicationId, .StatusReason = "Revised as " & appNo, .UserName = userName}, tx)
                            If old.PaidDays > 0D Then
                                Await InsertLedgerAsync(conn, tx, old.RecordId, old.LeaveTypeId, old.LeaveYear, old.DateFrom,
                                                        LeaveEntryType.Unused, old.PaidDays, old.ApplicationId,
                                                        "Revised as " & appNo & ": " &
                                                        GlobalShared.Helpers.LeaveApplicationRules.LedgerRemarks(old.AppNo, old.DateFrom, old.DateTo, old.Reason),
                                                        userName)
                            End If
                        End If

                        ' 7. Approve: bawas sa ledger
                        If input.ApproveNow AndAlso split.PaidDays > 0D Then
                            Await InsertLedgerAsync(conn, tx, input.RecordId, input.LeaveTypeId, input.LeaveYear, input.DateFrom,
                                                    LeaveEntryType.Used, -split.PaidDays, appId,
                                                    GlobalShared.Helpers.LeaveApplicationRules.LedgerRemarks(appNo, input.DateFrom, input.DateTo, reason),
                                                    userName)
                        End If

                        tx.Commit()
                        Return (appId, appNo)
                    Catch
                        tx.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        Public Async Function ApproveApplicationAsync(app As LeaveApplicationRow, days As List(Of LeaveApplicationDay),
                                                      split As LeaveSplitResult, userName As String) As Task(Of Integer) _
            Implements ILeaveRepository.ApproveApplicationAsync
            Dim headerSql =
                $"UPDATE dbo.tblLeaveApplication
                     SET Status = '{LeaveAppStatus.Approved}', TotalDays = @TotalDays, PaidDays = @PaidDays, LwopDays = @LwopDays,
                         ApprovedAt = GETDATE(), ApprovedBy = @UserName
                   WHERE ApplicationId = @ApplicationId AND Status = '{LeaveAppStatus.Pending}'"
            Const daySql As String =
                "UPDATE dbo.tblLeaveApplicationDay SET PaidDays = @PaidDays, LwopDays = @LwopDays
                 WHERE DayId = @DayId AND ApplicationId = @ApplicationId"

            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Try
                        Dim n = Await conn.ExecuteAsync(headerSql, New With {
                            split.TotalDays, split.PaidDays, split.LwopDays, .UserName = userName, app.ApplicationId}, tx)
                        If n = 0 Then
                            tx.Rollback()
                            Return 0
                        End If

                        Await conn.ExecuteAsync(daySql, days.Select(Function(d) New With {
                            d.PaidDays, d.LwopDays, d.DayId, app.ApplicationId}).ToList(), tx)

                        If split.PaidDays > 0D Then
                            Await InsertLedgerAsync(conn, tx, app.RecordId, app.LeaveTypeId, app.LeaveYear, app.DateFrom,
                                                    LeaveEntryType.Used, -split.PaidDays, app.ApplicationId,
                                                    GlobalShared.Helpers.LeaveApplicationRules.LedgerRemarks(app.AppNo, app.DateFrom, app.DateTo, app.Reason),
                                                    userName)
                        End If
                        tx.Commit()
                        Return n
                    Catch
                        tx.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        Public Async Function RejectApplicationAsync(applicationId As Integer, reason As String, userName As String) As Task(Of Integer) _
            Implements ILeaveRepository.RejectApplicationAsync
            Dim sql =
                $"UPDATE dbo.tblLeaveApplication
                     SET Status = '{LeaveAppStatus.Rejected}', StatusReason = @reason, RejectedAt = GETDATE(), RejectedBy = @userName
                   WHERE ApplicationId = @applicationId AND Status = '{LeaveAppStatus.Pending}'"
            Using conn = GetConnection()
                Return Await conn.ExecuteAsync(sql, New With {applicationId, .reason = Cut(reason.Trim(), 300), userName})
            End Using
        End Function

        Private Class CancelOutput
            Public Property OldStatus As String
            Public Property PaidDays As Decimal
        End Class

        Public Async Function CancelApplicationAsync(app As LeaveApplicationRow, reason As String, userName As String) As Task(Of Integer) _
            Implements ILeaveRepository.CancelApplicationAsync
            Dim sql =
                $"UPDATE dbo.tblLeaveApplication
                     SET Status = '{LeaveAppStatus.Cancelled}', StatusReason = @reason, CancelledAt = GETDATE(), CancelledBy = @userName
                  OUTPUT DELETED.Status AS OldStatus, DELETED.PaidDays
                   WHERE ApplicationId = @applicationId AND Status IN ('{LeaveAppStatus.Pending}', '{LeaveAppStatus.Approved}')"

            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Try
                        Dim outRow = Await conn.QuerySingleOrDefaultAsync(Of CancelOutput)(sql, New With {
                            .applicationId = app.ApplicationId, .reason = Cut(reason.Trim(), 300), userName}, tx)
                        If outRow Is Nothing Then
                            tx.Rollback()
                            Return 0
                        End If

                        If outRow.OldStatus = LeaveAppStatus.Approved AndAlso outRow.PaidDays > 0D Then
                            Await InsertLedgerAsync(conn, tx, app.RecordId, app.LeaveTypeId, app.LeaveYear, app.DateFrom,
                                                    LeaveEntryType.Unused, outRow.PaidDays, app.ApplicationId,
                                                    "Cancelled: " & GlobalShared.Helpers.LeaveApplicationRules.LedgerRemarks(app.AppNo, app.DateFrom, app.DateTo, reason),
                                                    userName)
                        End If
                        tx.Commit()
                        Return 1
                    Catch
                        tx.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        Public Async Function MarkFormReceivedAsync(applicationId As Integer, reason As String, formApprovedBy As String,
                                                    userName As String) As Task(Of Integer) Implements ILeaveRepository.MarkFormReceivedAsync
            Dim appSql =
                $"UPDATE dbo.tblLeaveApplication
                     SET FormReceived = 1, Reason = @reason, FormApprovedBy = ISNULL(@formApprovedBy, FormApprovedBy),
                         FormReceivedAt = GETDATE(), FormReceivedBy = @userName, UpdatedAt = GETDATE(), UpdatedBy = @userName
                  OUTPUT INSERTED.AppNo, INSERTED.DateFrom, INSERTED.DateTo
                   WHERE ApplicationId = @applicationId AND FormReceived = 0
                     AND Status IN ('{LeaveAppStatus.Pending}', '{LeaveAppStatus.Approved}')"
            Dim ledgerSql =
                $"UPDATE dbo.tblLeaveLedger SET Remarks = @remarks
                   WHERE RefApplicationId = @applicationId AND EntryType = '{LeaveEntryType.Used}'"

            Dim by = If(String.IsNullOrWhiteSpace(formApprovedBy), Nothing, Cut(formApprovedBy.Trim(), 100))
            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Try
                        Dim row = Await conn.QuerySingleOrDefaultAsync(Of LockedApp)(appSql, New With {
                            applicationId, .reason = Cut(reason.Trim(), 300), .formApprovedBy = by, userName}, tx)
                        If row Is Nothing Then
                            tx.Rollback()
                            Return 0
                        End If
                        ' Ang remarks ng USE (kung approved na) ay may reason na rin ngayon.
                        Await conn.ExecuteAsync(ledgerSql, New With {
                            applicationId,
                            .remarks = Cut(GlobalShared.Helpers.LeaveApplicationRules.LedgerRemarks(row.AppNo, row.DateFrom, row.DateTo, reason), 300)}, tx)
                        tx.Commit()
                        Return 1
                    Catch
                        tx.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        Private Shared Function Cut(text As String, maxLen As Integer) As String
            If text Is Nothing OrElse text.Length <= maxLen Then Return text
            Return text.Substring(0, maxLen)
        End Function

    End Class

End Namespace
