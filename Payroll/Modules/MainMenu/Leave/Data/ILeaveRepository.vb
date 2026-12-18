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

    End Interface

End Namespace
