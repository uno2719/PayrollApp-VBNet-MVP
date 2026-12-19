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

        ''' <summary>Ledger ng taon + balances na kinuwenta mula rito (D24: may Pending) + applications + bilang ng Form pending.</summary>
        Public Async Function GetYearAsync(year As Integer) As Task(Of LeaveYearData)
            Dim ledgerTask = _repo.GetLedgerAsync(year)
            Dim pendingTask = _repo.GetPendingPaidAsync(year)
            Dim appsTask = _repo.GetApplicationsAsync(year)
            Dim formTask = _repo.CountFormPendingAsync()
            Await Task.WhenAll(ledgerTask, pendingTask, appsTask, formTask)

            Dim balances = LeaveCreditRules.SummarizeBalances(ledgerTask.Result)
            LeaveApplicationRules.ApplyPending(balances, pendingTask.Result)
            Return New LeaveYearData With {
                .Balances = balances, .Ledger = ledgerTask.Result,
                .Applications = appsTask.Result, .FormPendingCount = formTask.Result}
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

        ' ========================================================
        ' D24 (L2) APPLICATIONS
        ' ========================================================
        Public Function GetApplicationLeaveTypesAsync() As Task(Of List(Of LeaveLookupItem))
            Return _repo.GetApplicationLeaveTypesAsync()
        End Function

        Public Function GetActiveHolidaysAsync() As Task(Of List(Of LeaveHolidayModel))
            Return _repo.GetActiveHolidaysAsync()
        End Function

        Public Function GetApplicationAsync(applicationId As Integer) As Task(Of LeaveApplicationRow)
            Return _repo.GetApplicationAsync(applicationId)
        End Function

        Public Function GetApplicationDaysAsync(applicationId As Integer) As Task(Of List(Of LeaveApplicationDay))
            Return _repo.GetApplicationDaysAsync(applicationId)
        End Function

        Public Function GetAvailabilityAsync(recordId As Integer, leaveTypeId As Integer, year As Integer,
                                             excludeAppId As Integer?, reviseOfId As Integer?) As Task(Of LeaveAvailability)
            Return _repo.GetAvailabilityAsync(recordId, leaveTypeId, year, excludeAppId, reviseOfId)
        End Function

        ''' <summary>
        ''' Lahat ng check bago i-save (laman, status ng ine-edit/rine-revise, overlap, balance -> Paid/LWOP).
        ''' BINABAGO ang PaidDays/LwopDays ng input.Days (ang split na ise-save).
        ''' </summary>
        Public Async Function CheckApplicationAsync(input As LeaveApplicationInput) As Task(Of (ErrorMessage As String, Split As LeaveSplitResult))
            Dim err = LeaveApplicationRules.ValidateInput(input)
            If err IsNot Nothing Then Return (err, CType(Nothing, LeaveSplitResult))

            If input.ApplicationId > 0 Then
                Dim cur = Await _repo.GetApplicationAsync(input.ApplicationId)
                If cur Is Nothing OrElse cur.Status <> LeaveAppStatus.Pending Then
                    Return ("This application is no longer PENDING. Close this window and refresh.", CType(Nothing, LeaveSplitResult))
                End If
                If cur.LeaveYear <> input.LeaveYear Then
                    Return ($"{cur.AppNo} is a {cur.LeaveYear} leave. To move it to {input.LeaveYear}, cancel it and file a new one.", CType(Nothing, LeaveSplitResult))
                End If
            End If

            If input.ReviseOfId.HasValue Then
                Dim old = Await _repo.GetApplicationAsync(input.ReviseOfId.Value)
                If old Is Nothing OrElse old.Status <> LeaveAppStatus.Approved Then
                    Return ("The application you are revising is no longer APPROVED. Close this window and refresh.", CType(Nothing, LeaveSplitResult))
                End If
            End If

            Dim excludeId As Integer? = If(input.ApplicationId > 0, input.ApplicationId, CType(Nothing, Integer?))
            Dim availTask = _repo.GetAvailabilityAsync(input.RecordId, input.LeaveTypeId, input.LeaveYear, excludeId, input.ReviseOfId)
            Dim settingsTask = _repo.GetSettingsAsync()
            Dim existingTask = _repo.GetActiveDaysAsync(input.RecordId, input.DateFrom, input.DateTo,
                                                        New Integer() {If(excludeId, -1), If(input.ReviseOfId, -1)})
            Await Task.WhenAll(availTask, settingsTask, existingTask)

            Dim overlap = LeaveApplicationRules.FindOverlap(input.Days, existingTask.Result)
            If overlap IsNot Nothing Then Return (overlap, CType(Nothing, LeaveSplitResult))

            Dim avail = availTask.Result
            Dim split = LeaveApplicationRules.ComputeSplit(input.Days, avail.Available, avail.IsPaidType, input.WithPay,
                                                           settingsTask.Result.AutoSplitLwop)
            If input.ApproveNow AndAlso split.Blocked Then Return (split.Message, split)
            Return (CType(Nothing, String), split)
        End Function

        Public Async Function SaveApplicationAsync(input As LeaveApplicationInput, userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")

            Dim check = Await CheckApplicationAsync(input)
            If check.ErrorMessage IsNot Nothing Then Return LeaveActionResult.Fail(check.ErrorMessage)
            Dim split = check.Split

            Dim saved As (ApplicationId As Integer, AppNo As String)
            Try
                saved = Await _repo.SaveApplicationAsync(input, split, userName)
            Catch ex As LeaveConcurrencyException
                Return LeaveActionResult.Fail(ex.Message)
            End Try

            Dim isNew = input.ApplicationId = 0
            Dim action = If(input.ApproveNow, AuditAction.Approve, If(isNew, AuditAction.Create, AuditAction.Update))
            Dim what = If(input.ReviseOfId.HasValue, "revision", If(isNew, "new", "edited"))
            Await AuditTrail.WriteAsync(AuditModule.Leave, action, "Leave Application", saved.AppNo,
                                        $"{saved.AppNo} ({what}) {LeaveApplicationRules.DescribeDates(input.DateFrom, input.DateTo)}: " &
                                        $"{split.TotalDays:0.##} day(s), paid {split.PaidDays:0.##}, LWOP {split.LwopDays:0.##}" &
                                        If(input.ApproveNow, " - APPROVED", " - PENDING"),
                                        New With {input.RecordId, input.LeaveTypeId, .DateFrom = input.DateFrom.ToString("yyyy-MM-dd"),
                                                  .DateTo = input.DateTo.ToString("yyyy-MM-dd"), input.WithPay, input.IsEmergency,
                                                  input.FormReceived, input.ReviseOfId, split.TotalDays, split.PaidDays, split.LwopDays},
                                        userName)

            Dim msg = If(input.ApproveNow,
                         $"{saved.AppNo} approved: {split.PaidDays:0.##} day(s) paid" &
                             If(split.LwopDays > 0D, $", {split.LwopDays:0.##} day(s) LWOP.", "."),
                         $"{saved.AppNo} saved as PENDING ({split.TotalDays:0.##} day(s)). Approve it when ready.")
            If input.ReviseOfId.HasValue Then msg &= Environment.NewLine & "The old application was cancelled and its paid days returned to the balance."
            If Not input.FormReceived Then msg &= Environment.NewLine & "Form pending: click 'Form Received' when the Leave Form arrives."
            Return LeaveActionResult.Ok(msg)
        End Function

        ''' <summary>Bagong kuwenta ng Paid/LWOP para sa pag-approve ng PENDING (gamit ang balance ngayon).</summary>
        Public Async Function PreviewApproveAsync(app As LeaveApplicationRow) As Task(Of LeaveApprovePreview)
            Dim result As New LeaveApprovePreview()
            If app Is Nothing Then
                result.ErrorMessage = "Select an application first."
                Return result
            End If

            Dim fresh = Await _repo.GetApplicationAsync(app.ApplicationId)
            If Not LeaveApplicationRules.CanApprove(fresh) Then
                result.ErrorMessage = $"{app.AppNo} is no longer PENDING. Refresh and check."
                Return result
            End If

            Dim daysTask = _repo.GetApplicationDaysAsync(fresh.ApplicationId)
            Dim availTask = _repo.GetAvailabilityAsync(fresh.RecordId, fresh.LeaveTypeId, fresh.LeaveYear, fresh.ApplicationId, Nothing)
            Dim settingsTask = _repo.GetSettingsAsync()
            Await Task.WhenAll(daysTask, availTask, settingsTask)

            result.Fresh = fresh
            result.Days = daysTask.Result
            result.Availability = availTask.Result
            result.Split = LeaveApplicationRules.ComputeSplit(result.Days, result.Availability.Available, result.Availability.IsPaidType,
                                                              fresh.WithPay, settingsTask.Result.AutoSplitLwop)
            If result.Split.Blocked Then result.ErrorMessage = result.Split.Message
            Return result
        End Function

        Public Async Function ApproveAsync(app As LeaveApplicationRow, userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")
            Dim p = Await PreviewApproveAsync(app)
            If p.ErrorMessage IsNot Nothing Then Return LeaveActionResult.Fail(p.ErrorMessage)

            Dim n = Await _repo.ApproveApplicationAsync(p.Fresh, p.Days, p.Split, userName)
            If n = 0 Then Return LeaveActionResult.Fail($"{app.AppNo} is no longer PENDING. Refresh and check.")

            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Approve, "Leave Application", p.Fresh.AppNo,
                                        $"{p.Fresh.AppNo} approved: paid {p.Split.PaidDays:0.##}, LWOP {p.Split.LwopDays:0.##}",
                                        New With {p.Fresh.RecordId, p.Fresh.LeaveTypeId, p.Split.TotalDays, p.Split.PaidDays, p.Split.LwopDays},
                                        userName)
            Return LeaveActionResult.Ok($"{p.Fresh.AppNo} approved: {p.Split.PaidDays:0.##} day(s) paid" &
                                        If(p.Split.LwopDays > 0D, $", {p.Split.LwopDays:0.##} day(s) LWOP.", "."))
        End Function

        Public Async Function RejectAsync(app As LeaveApplicationRow, reason As String, userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")
            If Not LeaveApplicationRules.CanReject(app) Then Return LeaveActionResult.Fail("Only PENDING applications can be rejected.")
            Dim err = LeaveApplicationRules.ValidateReason(reason, "rejection")
            If err IsNot Nothing Then Return LeaveActionResult.Fail(err)

            Dim n = Await _repo.RejectApplicationAsync(app.ApplicationId, reason, userName)
            If n = 0 Then Return LeaveActionResult.Fail($"{app.AppNo} is no longer PENDING. Refresh and check.")
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Reject, "Leave Application", app.AppNo,
                                        $"{app.AppNo} rejected: {reason.Trim()}", userName:=userName)
            Return LeaveActionResult.Ok($"{app.AppNo} rejected.")
        End Function

        Public Async Function CancelAsync(app As LeaveApplicationRow, reason As String, userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")
            If Not LeaveApplicationRules.CanCancel(app) Then Return LeaveActionResult.Fail("Only PENDING or APPROVED applications can be cancelled.")
            Dim err = LeaveApplicationRules.ValidateReason(reason, "cancellation")
            If err IsNot Nothing Then Return LeaveActionResult.Fail(err)

            Dim n = Await _repo.CancelApplicationAsync(app, reason, userName)
            If n = 0 Then Return LeaveActionResult.Fail($"{app.AppNo} is no longer PENDING/APPROVED. Refresh and check.")
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Cancel, "Leave Application", app.AppNo,
                                        $"{app.AppNo} cancelled (was {app.Status}): {reason.Trim()}",
                                        New With {app.RecordId, app.LeaveTypeId, app.Status, app.PaidDays}, userName)
            Dim msg = $"{app.AppNo} cancelled."
            If app.Status = LeaveAppStatus.Approved AndAlso app.PaidDays > 0D Then
                msg &= $" {app.PaidDays:0.##} day(s) returned to the {app.LeaveTypeCode} balance."
            End If
            Return LeaveActionResult.Ok(msg)
        End Function

        Public Async Function MarkFormReceivedAsync(app As LeaveApplicationRow, reason As String, formApprovedBy As String,
                                                    userName As String) As Task(Of LeaveActionResult)
            If Not CanEdit() Then Return LeaveActionResult.Fail("You have View Only access to the Leave module.")
            If Not LeaveApplicationRules.CanMarkFormReceived(app) Then
                Return LeaveActionResult.Fail("Only PENDING/APPROVED applications that are still 'Form pending' can be updated.")
            End If
            Dim err = LeaveApplicationRules.ValidateReason(reason, "leave (copy it from the Leave Form)")
            If err IsNot Nothing Then Return LeaveActionResult.Fail(err)

            Dim n = Await _repo.MarkFormReceivedAsync(app.ApplicationId, reason, formApprovedBy, userName)
            If n = 0 Then Return LeaveActionResult.Fail($"{app.AppNo} was already updated. Refresh and check.")
            Await AuditTrail.WriteAsync(AuditModule.Leave, AuditAction.Update, "Leave Application", app.AppNo,
                                        $"{app.AppNo} Leave Form received: {reason.Trim()}", userName:=userName)
            Return LeaveActionResult.Ok($"{app.AppNo}: Leave Form received.")
        End Function

    End Class

    ''' <summary>Resulta ng PreviewApproveAsync.</summary>
    Public Class LeaveApprovePreview
        ''' <summary>Nothing = pwedeng i-approve.</summary>
        Public Property ErrorMessage As String
        Public Property Fresh As LeaveApplicationRow
        Public Property Days As List(Of LeaveApplicationDay)
        Public Property Availability As LeaveAvailability
        Public Property Split As LeaveSplitResult
    End Class

End Namespace
