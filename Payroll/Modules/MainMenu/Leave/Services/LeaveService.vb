' ============================================================
' Modules/MainMenu/Leave/Services/LeaveService.vb
' ============================================================
' D23 (Leave L1): mga patakaran + permission ng Leave module.
'   - Ang computation ay nasa LeaveCreditRules (pure, may xUnit tests).
'   - Dito ang: sino ang pwede (CanEdit / Admin), pag-post, audit trail.
'
' Sino ang pwede:
'   Year Credit, Adjustment ........ may Edit access sa main_Leave
'   Leave Module Settings ........... Admin lang (gaya ng ibang Settings)
'   Delete Entry, Undo Credit Run ... Admin lang (binubura ang history)
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Security
Imports Payroll.LeaveModule.Data

Namespace LeaveModule.Services

    ''' <summary>Resulta ng isang aksyon (Success + mensahe para kay user).</summary>
    Public Class LeaveActionResult
        Public Property Success As Boolean
        Public Property Message As String

        Public Shared Function Ok(message As String) As LeaveActionResult
            Return New LeaveActionResult With {.Success = True, .Message = message}
        End Function

        Public Shared Function Fail(message As String) As LeaveActionResult
            Return New LeaveActionResult With {.Success = False, .Message = message}
        End Function
    End Class

    Public Class LeaveService

        Private ReadOnly _repo As ILeaveRepository

        Public Sub New(repo As ILeaveRepository)
            _repo = repo
        End Sub

        Public Shared Function CanEdit() As Boolean
            Return PermissionService.CanEdit(ModuleCodes.Main_Leave)
        End Function

        Public Shared Function IsAdmin() As Boolean
            Return AppSession.IsAdmin
        End Function

        ' ========================================================
        ' LOOKUPS / LIST
        ' ========================================================
        Public Function GetSettingsAsync() As Task(Of LeaveSettingsModel)
            Return _repo.GetSettingsAsync()
        End Function

        Public Function GetLeaveGroupsAsync() As Task(Of List(Of LeaveLookupItem))
            Return _repo.GetLeaveGroupsAsync()
        End Function

        Public Function GetCreditLeaveTypesAsync() As Task(Of List(Of LeaveLookupItem))
            Return _repo.GetCreditLeaveTypesAsync()
        End Function

        Public Function GetEmployeesAsync() As Task(Of List(Of LeaveEmployeeItem))
            Return _repo.GetEmployeesAsync()
        End Function

        ''' <summary>Ledger ng taon + balances na kinuwenta mula rito.</summary>
        Public Async Function GetYearAsync(year As Integer) As Task(Of (Balances As List(Of LeaveBalanceRow), Ledger As List(Of LeaveLedgerRow)))
            Dim ledger = Await _repo.GetLedgerAsync(year)
            Return (LeaveCreditRules.SummarizeBalances(ledger), ledger)
        End Function

        ' ========================================================
        ' SETTINGS
        ' ========================================================
        Public Async Function SaveSettingsAsync(settings As LeaveSettingsModel, userName As String) As Task(Of LeaveActionResult)
            If Not IsAdmin() Then Return LeaveActionResult.Fail("Only administrators can change the Leave module settings.")

            settings.EligibleStatuses = String.Join(",", LeaveCreditRules.SplitStatuses(settings.EligibleStatuses))
            Dim err = LeaveCreditRules.ValidateSettings(settings)
            If err IsNot Nothing Then Return LeaveActionResult.Fail(err)

            Dim before = Await _repo.GetSettingsAsync()
            Await _repo.SaveSettingsAsync(settings, userName)
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Update, "Leave Settings", "1", "Leave module settings updated",
                                        AuditTrail.Changes(before, settings), userName)
            Return LeaveActionResult.Ok("Leave settings saved.")
        End Function

        ' ========================================================
        ' YEAR CREDIT
        ' ========================================================
        Public Async Function BuildCreditPreviewAsync(year As Integer, asOfDate As Date) As Task(Of List(Of LeaveCreditPreviewRow))
            Dim settingsTask = _repo.GetSettingsAsync()
            Dim candidatesTask = _repo.GetCreditCandidatesAsync()
            Dim rulesTask = _repo.GetCreditRulesAsync()
            Dim creditedTask = _repo.GetCreditedKeysAsync(year)
            Await Task.WhenAll(settingsTask, candidatesTask, rulesTask, creditedTask)

            Return LeaveCreditRules.BuildPreview(candidatesTask.Result, rulesTask.Result, settingsTask.Result,
                                                 year, asOfDate, creditedTask.Result)
        End Function

        ''' <summary>
        ''' Bumubuo ULIT ng preview (bagong data, hindi ang luma sa screen) at pino-post ang mga "Post" lang.
        ''' Ligtas ulitin: ang may credit na ay "Already credited" at hindi na papasok.
        ''' </summary>
        Public Async Function PostCreditRunAsync(year As Integer, asOfDate As Date, userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")
            If year < 2000 OrElse year > 2100 Then Return LeaveActionResult.Fail("Invalid year.")
            If asOfDate.Year > year Then Return LeaveActionResult.Fail($"The as-of date must be on or before Dec 31, {year}.")

            Dim preview = Await BuildCreditPreviewAsync(year, asOfDate)
            Dim toPost = preview.Where(Function(r) r.Action = LeaveCreditAction.Post).ToList()
            If toPost.Count = 0 Then Return LeaveActionResult.Fail($"Nothing to post: everyone eligible already has a {year} credit.")

            Dim result = Await _repo.PostCreditRunAsync(year, asOfDate, toPost, userName)
            If result.Posted = 0 Then Return LeaveActionResult.Fail("Nothing was posted (the credits may have just been posted from another PC). Refresh and check.")

            Dim employees = toPost.Select(Function(r) r.RecordId).Distinct().Count()
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Post, "Leave Credit Run", "#" & result.RunId,
                                        $"{year} leave credit: {result.Posted} line(s), {employees} employee(s), as of {asOfDate:MM/dd/yyyy}",
                                        New With {.Year = year, .AsOf = asOfDate.ToString("yyyy-MM-dd"), result.Posted,
                                                  .Days = toPost.Sum(Function(r) r.Days)},
                                        userName)
            Return LeaveActionResult.Ok($"Posted {result.Posted} leave credit line(s) for {employees} employee(s) (run #{result.RunId}).")
        End Function

        Public Async Function GetLatestRunAsync(year As Integer) As Task(Of LeaveCreditRunInfo)
            Return (Await _repo.GetActiveRunsAsync(year)).FirstOrDefault()
        End Function

        Public Async Function UndoRunAsync(run As LeaveCreditRunInfo, userName As String) As Task(Of LeaveActionResult)
            If Not IsAdmin() Then Return LeaveActionResult.Fail("Only administrators can undo a leave credit run.")
            If run Is Nothing Then Return LeaveActionResult.Fail("There is no credit run to undo for this year.")

            Dim used = Await _repo.CountUsageAffectedByRunAsync(run.RunId)
            If used > 0 Then
                Return LeaveActionResult.Fail($"Can't undo run #{run.RunId}: {used} leave usage line(s) already use these credits. " &
                                              "Use an Adjustment instead.")
            End If

            Dim deleted = Await _repo.UndoRunAsync(run.RunId, userName)
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Delete, "Leave Credit Run", "#" & run.RunId,
                                        $"Undo {run.LeaveYear} leave credit run: {deleted} line(s) removed", userName:=userName)
            Return LeaveActionResult.Ok($"Run #{run.RunId} undone: {deleted} credit line(s) removed. You can run the Year Credit again.")
        End Function

        ' ========================================================
        ' ADJUSTMENT / DELETE
        ' ========================================================
        Public Async Function AddAdjustmentAsync(request As LeaveAdjustRequest, userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")
            Dim err = LeaveCreditRules.ValidateAdjustment(request)
            If err IsNot Nothing Then Return LeaveActionResult.Fail(err)

            Dim id = Await _repo.InsertAdjustmentAsync(request, userName)
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Create, "Leave Adjustment", "#" & id,
                                        $"{request.LeaveYear} adjustment {request.Days:+0.##;-0.##} day(s): {request.Remarks}",
                                        New With {request.RecordId, request.LeaveTypeId, request.LeaveYear,
                                                  .TxnDate = request.TxnDate.ToString("yyyy-MM-dd"), request.Days},
                                        userName)
            Return LeaveActionResult.Ok("Adjustment saved.")
        End Function

        Public Async Function DeleteEntryAsync(entry As LeaveLedgerRow, userName As String) As Task(Of LeaveActionResult)
            If Not IsAdmin() Then Return LeaveActionResult.Fail("Only administrators can delete a ledger entry.")
            If entry Is Nothing Then Return LeaveActionResult.Fail("Select a ledger entry first.")
            If Not LeaveEntryType.ManualTypes.Contains(entry.EntryType) Then
                Return LeaveActionResult.Fail($"Only manual entries ({String.Join(", ", LeaveEntryType.ManualTypes)}) can be deleted. " &
                                              "Year credits are removed with 'Undo Credit Run'.")
            End If

            Dim n = Await _repo.DeleteManualEntryAsync(entry.LedgerId)
            If n = 0 Then Return LeaveActionResult.Fail("The entry was not found (it may have been deleted already). Refresh and check.")

            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Delete, "Leave Ledger", "#" & entry.LedgerId,
                                        $"Deleted {entry.EntryType} {entry.Days:+0.##;-0.##} day(s) of {entry.EmployeeNo} {entry.LeaveTypeCode} {entry.LeaveYear}",
                                        New With {entry.RecordId, entry.LeaveTypeId, entry.LeaveYear, entry.EntryType, entry.Days, entry.Remarks},
                                        userName)
            Return LeaveActionResult.Ok("Entry deleted.")
        End Function

    End Class

End Namespace
