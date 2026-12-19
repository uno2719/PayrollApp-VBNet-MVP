' ============================================================
' Modules/MainMenu/Leave/Data/ILeaveRepository.vb
' ============================================================
' D23 (Leave L1): database access ng Leave module (tblLeaveSettings, tblLeaveLedger, tblLeaveCreditRun).
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace LeaveModule.Data

    Public Interface ILeaveRepository

        ' ---- settings / lookups ----
        Function GetSettingsAsync() As Task(Of LeaveSettingsModel)
        Function SaveSettingsAsync(settings As LeaveSettingsModel, userName As String) As Task
        Function GetLeaveGroupsAsync() As Task(Of List(Of LeaveLookupItem))
        Function GetCreditLeaveTypesAsync() As Task(Of List(Of LeaveLookupItem))
        Function GetEmployeesAsync() As Task(Of List(Of LeaveEmployeeItem))

        ' ---- year credit ----
        Function GetCreditCandidatesAsync() As Task(Of List(Of LeaveCreditCandidate))
        Function GetCreditRulesAsync() As Task(Of List(Of LeaveCreditRule))
        Function GetCreditedKeysAsync(year As Integer) As Task(Of HashSet(Of (RecordId As Integer, LeaveTypeId As Integer)))
        ''' <summary>Isang transaction: bagong run + mga CREDIT/PRORATE na wala pa. Ibinabalik ang (RunId, ilang na-post). RunId = 0 kung walang na-post.</summary>
        Function PostCreditRunAsync(year As Integer, asOfDate As Date, rows As List(Of LeaveCreditPreviewRow),
                                    userName As String) As Task(Of (RunId As Integer, Posted As Integer))
        Function GetActiveRunsAsync(year As Integer) As Task(Of List(Of LeaveCreditRunInfo))
        ''' <summary>Ilang USE (nagamit na leave) ang tatamaan kung i-undo ang run (L2+).</summary>
        Function CountUsageAffectedByRunAsync(runId As Integer) As Task(Of Integer)
        ''' <summary>Binubura ang mga credit ng run at minamarkahang Undone. Ibinabalik kung ilang linya ang nabura.</summary>
        Function UndoRunAsync(runId As Integer, userName As String) As Task(Of Integer)

        ' ---- ledger ----
        Function GetLedgerAsync(year As Integer) As Task(Of List(Of LeaveLedgerRow))
        Function InsertAdjustmentAsync(request As LeaveAdjustRequest, userName As String) As Task(Of Integer)
        ''' <summary>Manual na linya lang (ADJ/OPEN) ang nabubura. Ibinabalik kung ilang row ang nabura (0 o 1).</summary>
        Function DeleteManualEntryAsync(ledgerId As Integer) As Task(Of Integer)

        ' ---- D24 (L2) applications ----
        ''' <summary>Lahat ng aktibong leave type (kasama ang Unpaid) + Category.</summary>
        Function GetApplicationLeaveTypesAsync() As Task(Of List(Of LeaveLookupItem))
        Function GetActiveHolidaysAsync() As Task(Of List(Of LeaveHolidayModel))
        Function GetApplicationsAsync(year As Integer) As Task(Of List(Of LeaveApplicationRow))
        Function GetApplicationAsync(applicationId As Integer) As Task(Of LeaveApplicationRow)
        Function GetApplicationDaysAsync(applicationId As Integer) As Task(Of List(Of LeaveApplicationDay))
        ''' <summary>Ilang buhay na application (lahat ng taon) ang "Form pending" pa.</summary>
        Function CountFormPendingAsync() As Task(Of Integer)
        Function GetPendingPaidAsync(year As Integer) As Task(Of List(Of LeavePendingRow))
        ''' <summary>
        ''' Balance para sa application. excludeAppId = ang ine-edit (hindi kasama sa PendingOthers);
        ''' reviseOfId = ang approved na rine-revise (ang PaidDays nito ay ReviseCredit).
        ''' </summary>
        Function GetAvailabilityAsync(recordId As Integer, leaveTypeId As Integer, year As Integer,
                                      excludeAppId As Integer?, reviseOfId As Integer?) As Task(Of LeaveAvailability)
        ''' <summary>Mga petsa ng ibang PENDING/APPROVED application ng employee sa range (para sa overlap).</summary>
        Function GetActiveDaysAsync(recordId As Integer, dateFrom As Date, dateTo As Date,
                                    excludeIds As IEnumerable(Of Integer)) As Task(Of List(Of LeaveExistingDay))
        ''' <summary>
        ''' Isang transaction: (Revise: cancel luma + UNUSE) -> insert/update header + days -> (Approve: USE).
        ''' Naghahagis ng LeaveConcurrencyException kapag nagbago ang status o may overlap na nai-save sa ibang PC.
        ''' </summary>
        Function SaveApplicationAsync(input As LeaveApplicationInput, split As LeaveSplitResult,
                                      userName As String) As Task(Of (ApplicationId As Integer, AppNo As String))
        ''' <summary>PENDING -> APPROVED + USE. Ibinabalik kung ilang application ang na-approve (0 = hindi na PENDING).</summary>
        Function ApproveApplicationAsync(app As LeaveApplicationRow, days As List(Of LeaveApplicationDay),
                                         split As LeaveSplitResult, userName As String) As Task(Of Integer)
        Function RejectApplicationAsync(applicationId As Integer, reason As String, userName As String) As Task(Of Integer)
        ''' <summary>PENDING/APPROVED -> CANCELLED (+ UNUSE kung approved at may PaidDays).</summary>
        Function CancelApplicationAsync(app As LeaveApplicationRow, reason As String, userName As String) As Task(Of Integer)
        Function MarkFormReceivedAsync(applicationId As Integer, reason As String, formApprovedBy As String,
                                       userName As String) As Task(Of Integer)

    End Interface

    ''' <summary>Nagbago ang data habang nagse-save (ibang PC / ibang user). Ang Message ay para kay user.</summary>
    Public Class LeaveConcurrencyException
        Inherits Exception

        Public Sub New(message As String)
            MyBase.New(message)
        End Sub
    End Class

End Namespace
