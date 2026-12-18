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

        Private Shared Function Cut(text As String, maxLen As Integer) As String
            If text Is Nothing OrElse text.Length <= maxLen Then Return text
            Return text.Substring(0, maxLen)
        End Function

    End Class

End Namespace
