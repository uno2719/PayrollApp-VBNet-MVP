' ============================================================
' GlobalShared/Constants/LeaveLedgerConstants.vb
' ============================================================
' D23 (Leave L1): mga fixed value ng Leave Ledger at Leave module.
' NotInheritable Class + Const (hindi Public Module - patakaran mula D8.1).
' Ang mga value ng LeaveEntryType ay KAPAREHO ng CHECK constraint sa
' SQL/2026-12-18_Leave_L1.sql (CK_tblLeaveLedger_EntryType) - kapag nagdagdag
' dito, dagdagan din doon.
' ============================================================
Namespace GlobalShared.Constants

    ''' <summary>Uri ng linya sa tblLeaveLedger. Positibo ang Days ng credit, negatibo ang debit.</summary>
    Public NotInheritable Class LeaveEntryType
        Private Sub New()
        End Sub

        ''' <summary>Taunang credit (buo) tuwing Jan 1 - para sa Regular na bago o sa mismong Jan 1 ng taon.</summary>
        Public Const Credit As String = "CREDIT"
        ''' <summary>Taunang credit ng na-regular sa gitna ng taon (prorated).</summary>
        Public Const Prorate As String = "PRORATE"
        ''' <summary>Anniversary credit (L4 / kung gagamitin balang araw).</summary>
        Public Const Anniversary As String = "ANNIV"
        ''' <summary>Opening balance (import, kung kailanganin).</summary>
        Public Const Opening As String = "OPEN"
        ''' <summary>Manual na dagdag/bawas ni HR (may Remarks).</summary>
        Public Const Adjustment As String = "ADJ"
        ''' <summary>Nagamit na leave (L2, galing sa approved application).</summary>
        Public Const Used As String = "USE"
        ''' <summary>Pagbalik ng nagamit (L2, cancelled application).</summary>
        Public Const Unused As String = "UNUSE"
        ''' <summary>Dala mula sa nakaraang taon (L4; wala ngayon dahil forfeit lahat).</summary>
        Public Const CarryOver As String = "CARRY"
        ''' <summary>Forfeit sa dulo ng taon (L4).</summary>
        Public Const Forfeit As String = "FORFEIT"
        ''' <summary>Cash conversion ng hindi nagamit na VL (L4).</summary>
        Public Const CashConversion As String = "CASHCONV"

        Public Shared ReadOnly All As String() =
            {Credit, Prorate, Anniversary, Opening, Adjustment, Used, Unused, CarryOver, Forfeit, CashConversion}

        ''' <summary>Ang mga uri na binubura ng "Delete Entry" (manual lang; ang iba ay may sariling undo).</summary>
        Public Shared ReadOnly ManualTypes As String() = {Adjustment, Opening}

        ''' <summary>Taunang credit - isa lang bawat employee + leave type + taon (UX_tblLeaveLedger_YearCredit).</summary>
        Public Shared ReadOnly YearCreditTypes As String() = {Credit, Prorate}
    End Class

    ''' <summary>Resulta ng bawat linya sa Year Credit preview.</summary>
    Public NotInheritable Class LeaveCreditAction
        Private Sub New()
        End Sub

        Public Const Post As String = "Post"
        Public Const AlreadyCredited As String = "Already credited"
        Public Const Skip As String = "Skip"
    End Class

    ''' <summary>Mga Employee Status (kapareho ng listahan sa Employee > Employment tab).</summary>
    Public NotInheritable Class LeaveEmployeeStatus
        Private Sub New()
        End Sub

        Public Const Regular As String = "Regular"

        Public Shared ReadOnly All As String() =
            {"Contractual", "Probationary", "Regular", "Project-based", "Casual", "Seasonal"}
    End Class

    ' ============================================================
    ' D24 (Leave L2): Applications
    ' Ang mga value ay KAPAREHO ng CHECK constraints sa SQL/2026-12-19_Leave_L2.sql.
    ' ============================================================

    ''' <summary>Status ng tblLeaveApplication.</summary>
    Public NotInheritable Class LeaveAppStatus
        Private Sub New()
        End Sub

        ''' <summary>Naka-file, hindi pa approved. Hindi pa bawas sa ledger (pero kita sa "Pending" ng Balances).</summary>
        Public Const Pending As String = "PENDING"
        ''' <summary>Approved: may USE sa ledger (PaidDays). Hindi na ine-edit - "Revise" o "Cancel".</summary>
        Public Const Approved As String = "APPROVED"
        Public Const Rejected As String = "REJECTED"
        ''' <summary>Cancelled: kung approved dati, may UNUSE sa ledger (ibinalik ang PaidDays).</summary>
        Public Const Cancelled As String = "CANCELLED"

        Public Shared ReadOnly All As String() = {Pending, Approved, Rejected, Cancelled}
        ''' <summary>Mga status na "buhay" pa (kasama sa overlap check at sa reminder).</summary>
        Public Shared ReadOnly Active As String() = {Pending, Approved}
    End Class

    ''' <summary>Bahagi ng araw ng leave (tblLeaveApplicationDay.Portion).</summary>
    Public NotInheritable Class LeaveDayPortion
        Private Sub New()
        End Sub

        Public Const Whole As String = "WHOLE"
        Public Const AM As String = "AM"
        Public Const PM As String = "PM"

        Public Shared ReadOnly All As String() = {Whole, AM, PM}
    End Class

    ''' <summary>Uri ng holiday sa tblLeaveHoliday (display lang - parehong hindi binibilang sa leave).</summary>
    Public NotInheritable Class LeaveHolidayType
        Private Sub New()
        End Sub

        Public Const Regular As String = "Regular"
        Public Const Special As String = "Special"

        Public Shared ReadOnly All As String() = {Regular, Special}
    End Class

    ''' <summary>Filter ng Applications tab.</summary>
    Public NotInheritable Class LeaveAppFilter
        Private Sub New()
        End Sub

        Public Const Active As String = "Pending + Approved"
        Public Const Pending As String = "Pending"
        Public Const Approved As String = "Approved"
        Public Const FormPending As String = "Form pending (reminder)"
        Public Const Rejected As String = "Rejected"
        Public Const Cancelled As String = "Cancelled"
        Public Const All As String = "All"

        Public Shared ReadOnly Items As String() = {Active, Pending, Approved, FormPending, Rejected, Cancelled, All}
    End Class

End Namespace
