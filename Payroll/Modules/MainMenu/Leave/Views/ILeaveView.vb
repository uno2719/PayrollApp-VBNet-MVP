' ============================================================
' Modules/MainMenu/Leave/Views/ILeaveView.vb
' ============================================================
' D23 (Leave L1): kontrata ng ucLeave para sa LeavePresenter.
' Ang mga dialog (Year Credit, Adjustment, Settings) ay binubuksan ng View
' (may owner na form), pero ang data at ang pag-save ay nasa Presenter/Service.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace LeaveModule.Views

    Public Interface ILeaveView

        ' Kapareho ng IBaseView, pero hiwalay na idineklara: ang ucBase ang may ShowError/ShowLoading, kaya
        ' ipinapatupad ito ng ucLeave sa ibang pangalan (DisplayError, atbp.) - gaya ng ucRemittanceSummary.
        Sub ShowLoading()
        Sub HideLoading()
        Sub ShowError(message As String)
        Sub ShowMessage(message As String)

        ''' <summary>Taon na naka-pili sa itaas ng screen.</summary>
        Property SelectedYear As Integer

        ReadOnly Property SelectedBalance As LeaveBalanceRow
        ReadOnly Property SelectedLedgerEntry As LeaveLedgerRow

        ''' <summary>Balances, Ledger, Applications ng taon + bilang ng "Form pending" (reminder).</summary>
        Sub BindYear(data As LeaveYearData)

        ' ---- D24 (L2) applications ----
        ReadOnly Property SelectedApplication As LeaveApplicationRow

        ''' <summary>
        ''' Leave Application dialog (New / Edit / Revise / View). Ibinabalik ang input kapag Save o Save &amp; Approve;
        ''' Nothing kapag Cancel/Close (laging Nothing sa View).
        ''' </summary>
        Function ShowApplicationDialog(context As LeaveApplicationDialogContext) As LeaveApplicationInput

        ''' <summary>
        ''' Humihingi ng reason (Reject / Cancel / Form Received). askApprovedBy = ipakita rin ang "Approved by (on the form)".
        ''' Nothing = Cancel.
        ''' </summary>
        Function AskReason(title As String, prompt As String, initialReason As String,
                           askApprovedBy As Boolean, initialApprovedBy As String) As (Reason As String, ApprovedBy As String)?

        Function Confirm(message As String) As Boolean

        ''' <summary>
        ''' Year Credit dialog. previewFunc = bumubuo ng preview para sa (taon, as-of). Ibinabalik ang taon at as-of
        ''' na pinili kapag pinindot ang Post; Nothing kapag Cancel.
        ''' </summary>
        Function ShowCreditRunDialog(year As Integer,
                                     previewFunc As Func(Of Integer, Date, Task(Of List(Of LeaveCreditPreviewRow)))) As (Year As Integer, AsOf As Date)?

        ''' <summary>Adjustment dialog. Nothing = Cancel.</summary>
        Function ShowAdjustDialog(employees As List(Of LeaveEmployeeItem), leaveTypes As List(Of LeaveLookupItem),
                                  year As Integer, recordId As Integer?, leaveTypeId As Integer?) As LeaveAdjustRequest

        ''' <summary>Leave Module Settings dialog. Nothing = Cancel.</summary>
        Function ShowSettingsDialog(settings As LeaveSettingsModel, groups As List(Of LeaveLookupItem)) As LeaveSettingsModel

    End Interface

End Namespace
