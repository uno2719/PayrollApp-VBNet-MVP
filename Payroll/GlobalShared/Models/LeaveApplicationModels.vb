' ============================================================
' GlobalShared/Models/LeaveApplicationModels.vb
' ============================================================
' D24 (Leave L2): mga model ng Leave Application (filing / approve / cancel / revise)
' at ng Leave Holiday calendar.
' ============================================================
Imports Payroll.GlobalShared.Constants

Namespace GlobalShared.Models

    ''' <summary>Isang leave application (header) - grid ng Applications tab at laman ng dialog.</summary>
    Public Class LeaveApplicationRow
        Public Property ApplicationId As Integer
        Public Property AppNo As String
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property EmployeeStatus As String
        Public Property LeaveTypeId As Integer
        Public Property LeaveTypeCode As String
        Public Property LeaveCategory As String
        Public Property LeaveYear As Integer
        Public Property DateFrom As Date
        Public Property DateTo As Date
        Public Property DateFiled As Date
        Public Property IsEmergency As Boolean
        Public Property WithPay As Boolean = True
        Public Property Reason As String
        Public Property FormReceived As Boolean = True
        Public Property FormApprovedBy As String
        Public Property Status As String
        Public Property TotalDays As Decimal
        Public Property PaidDays As Decimal
        Public Property LwopDays As Decimal
        Public Property RevisedFromId As Integer?
        Public Property RevisedFromAppNo As String
        Public Property StatusReason As String
        Public Property CreatedAt As DateTime
        Public Property CreatedBy As String
        Public Property ApprovedAt As DateTime?
        Public Property ApprovedBy As String
        Public Property RejectedAt As DateTime?
        Public Property RejectedBy As String
        Public Property CancelledAt As DateTime?
        Public Property CancelledBy As String

        ''' <summary>Hal. "Dec 28 - 29, 2026" (para sa grid at ledger remarks).</summary>
        Public ReadOnly Property DatesDisplay As String
            Get
                Return GlobalShared.Helpers.LeaveApplicationRules.DescribeDates(DateFrom, DateTo)
            End Get
        End Property

        Public ReadOnly Property FormDisplay As String
            Get
                Return If(FormReceived, "Received", "PENDING")
            End Get
        End Property

        Public ReadOnly Property PayDisplay As String
            Get
                Return If(WithPay, "With pay", "Without pay")
            End Get
        End Property
    End Class

    ''' <summary>Isang petsa ng leave (tblLeaveApplicationDay). Ine-edit sa per-date grid ng dialog.</summary>
    Public Class LeaveApplicationDay
        Public Property DayId As Integer
        Public Property ApplicationId As Integer
        Public Property LeaveDate As Date
        ''' <summary>WHOLE / AM / PM (LeaveDayPortion).</summary>
        Public Property Portion As String = LeaveDayPortion.Whole
        ''' <summary>False = rest day / holiday / hindi binibilang (manual uncheck o auto-uncheck ng holiday).</summary>
        Public Property IsCounted As Boolean = True
        Public Property PaidDays As Decimal
        Public Property LwopDays As Decimal
        ''' <summary>Hal. "Holiday: Christmas Day" o "Rest day".</summary>
        Public Property Note As String
        Public Property CutoffId As Integer?

        ''' <summary>1 (WHOLE) / 0.5 (AM/PM) kapag binibilang; 0 kapag hindi.</summary>
        Public ReadOnly Property Days As Decimal
            Get
                Return If(IsCounted, GlobalShared.Helpers.LeaveApplicationRules.PortionDays(Portion), 0D)
            End Get
        End Property

        Public ReadOnly Property DayName As String
            Get
                Return LeaveDate.ToString("ddd")
            End Get
        End Property

        ''' <summary>"Paid", "LWOP", "0.5 Paid + 0.5 LWOP", o "-" (hindi binibilang).</summary>
        Public ReadOnly Property PayDisplay As String
            Get
                If Not IsCounted Then Return "-"
                If LwopDays = 0D Then Return "Paid"
                If PaidDays = 0D Then Return "LWOP"
                Return $"{PaidDays:0.##} Paid + {LwopDays:0.##} LWOP"
            End Get
        End Property

        Public Function Clone() As LeaveApplicationDay
            Return DirectCast(MemberwiseClone(), LeaveApplicationDay)
        End Function
    End Class

    ''' <summary>Laman ng dialog kapag Save / Save &amp; Approve (galing sa frmLeaveApplication).</summary>
    Public Class LeaveApplicationInput
        ''' <summary>0 = bago; &gt; 0 = ine-edit na PENDING.</summary>
        Public Property ApplicationId As Integer
        ''' <summary>Kapag "Revise" ng APPROVED: ang lumang application (gagawing CANCELLED + UNUSE).</summary>
        Public Property ReviseOfId As Integer?
        Public Property RecordId As Integer
        Public Property LeaveTypeId As Integer
        Public Property DateFrom As Date
        Public Property DateTo As Date
        Public Property DateFiled As Date
        Public Property IsEmergency As Boolean
        Public Property WithPay As Boolean = True
        Public Property Reason As String
        Public Property FormReceived As Boolean = True
        Public Property FormApprovedBy As String
        Public Property Days As New List(Of LeaveApplicationDay)
        ''' <summary>True = "Save &amp; Approve" (diretsong APPROVED + USE sa ledger).</summary>
        Public Property ApproveNow As Boolean

        Public ReadOnly Property LeaveYear As Integer
            Get
                Return DateFrom.Year
            End Get
        End Property
    End Class

    ''' <summary>Balance na magagamit ng isang application (employee + leave type + taon).</summary>
    Public Class LeaveAvailability
        ''' <summary>SUM ng ledger (Remaining ng Balances).</summary>
        Public Property Remaining As Decimal
        ''' <summary>PaidDays ng ibang PENDING application (hindi kasama ang ine-edit).</summary>
        Public Property PendingOthers As Decimal
        ''' <summary>Revise: PaidDays ng lumang APPROVED na ibabalik (UNUSE) bago i-save ang bago.</summary>
        Public Property ReviseCredit As Decimal
        ''' <summary>May kahit isang linya sa ledger sa taong ito (kung wala: baka hindi pa na-run ang Year Credit).</summary>
        Public Property HasLedger As Boolean
        ''' <summary>False kapag Unpaid ang leave type (hal. UL) - LWOP lahat.</summary>
        Public Property IsPaidType As Boolean = True
        Public Property EmployeeStatus As String

        Public ReadOnly Property Available As Decimal
            Get
                Return Remaining + ReviseCredit - PendingOthers
            End Get
        End Property
    End Class

    ''' <summary>Resulta ng paghati ng araw sa Paid at LWOP.</summary>
    Public Class LeaveSplitResult
        Public Property TotalDays As Decimal
        Public Property PaidDays As Decimal
        Public Property LwopDays As Decimal
        ''' <summary>LWOP dahil KULANG ang balance (hindi dahil Without Pay / Unpaid type).</summary>
        Public Property ShortDays As Decimal
        ''' <summary>True kapag kulang ang balance at naka-OFF ang Auto-split LWOP - hindi pwedeng i-approve.</summary>
        Public Property Blocked As Boolean
        Public Property Message As String
    End Class

    ''' <summary>Araw ng ibang buhay na application (para sa overlap check).</summary>
    Public Class LeaveExistingDay
        Public Property ApplicationId As Integer
        Public Property AppNo As String
        Public Property Status As String
        Public Property LeaveDate As Date
        Public Property Portion As String
    End Class

    ''' <summary>Kabuuang PaidDays ng PENDING applications bawat employee + leave type (Pending column ng Balances).</summary>
    Public Class LeavePendingRow
        Public Property RecordId As Integer
        Public Property LeaveTypeId As Integer
        Public Property PaidDays As Decimal
    End Class

    ''' <summary>Lahat ng kailangan ng frmLeaveApplication (para isang parameter lang ang constructor).</summary>
    Public Class LeaveApplicationDialogContext
        ''' <summary>New / Edit (pending) / Revise (approved) / View (read-only).</summary>
        Public Property Mode As LeaveDialogMode = LeaveDialogMode.NewApplication
        ''' <summary>Laman ng Edit / Revise / View (Nothing kapag New).</summary>
        Public Property Existing As LeaveApplicationRow
        Public Property ExistingDays As List(Of LeaveApplicationDay)
        Public Property Employees As List(Of LeaveEmployeeItem)
        Public Property LeaveTypes As List(Of LeaveLookupItem)
        Public Property Holidays As List(Of LeaveHolidayModel)
        Public Property AutoSplitLwop As Boolean = True
        Public Property CanApprove As Boolean
        ''' <summary>Default na employee/leave type kapag New (galing sa napiling balance).</summary>
        Public Property DefaultRecordId As Integer?
        Public Property DefaultLeaveTypeId As Integer?
        Public Property DefaultYear As Integer
        ''' <summary>(RecordId, LeaveTypeId, Year) -> availability. Ang ine-edit/rine-revise ay alam na ng service.</summary>
        Public Property AvailabilityFunc As Func(Of Integer, Integer, Integer, Task(Of LeaveAvailability))
        ''' <summary>Huling check bago isara ang dialog (overlap, kulang na balance, atbp.). Nothing = OK.</summary>
        Public Property ValidateFunc As Func(Of LeaveApplicationInput, Task(Of String))
    End Class

    ''' <summary>Laman ng Leave screen para sa isang taon.</summary>
    Public Class LeaveYearData
        Public Property Balances As List(Of LeaveBalanceRow)
        Public Property Ledger As List(Of LeaveLedgerRow)
        Public Property Applications As List(Of LeaveApplicationRow)
        ''' <summary>Ilang buhay na application (lahat ng taon) ang naghihintay pa ng Leave Form.</summary>
        Public Property FormPendingCount As Integer
    End Class

    Public Enum LeaveDialogMode
        NewApplication = 0
        EditPending = 1
        Revise = 2
        ViewOnly = 3
    End Enum

    ''' <summary>Isang holiday sa Leave holiday calendar (tblLeaveHoliday).</summary>
    Public Class LeaveHolidayModel
        Public Property Id As Integer
        Public Property HolidayName As String
        Public Property HolidayType As String = LeaveHolidayType.Regular
        ''' <summary>True = bawat taon (Month + Day); False = isang petsa lang (HolidayDate).</summary>
        Public Property IsRecurring As Boolean
        Public Property HolidayMonth As Integer?
        Public Property HolidayDay As Integer?
        Public Property HolidayDate As Date?
        Public Property IsActive As Boolean = True
        Public Property CreatedAt As DateTime?
        Public Property CreatedBy As String
        Public Property UpdatedAt As DateTime?
        Public Property UpdatedBy As String

        ''' <summary>Hal. "Every Dec 25" o "04/02/2027".</summary>
        Public ReadOnly Property WhenDisplay As String
            Get
                If IsRecurring Then
                    If Not HolidayMonth.HasValue OrElse Not HolidayDay.HasValue Then Return "-"
                    Return "Every " & New Date(2000, HolidayMonth.Value, Math.Min(HolidayDay.Value, Date.DaysInMonth(2000, HolidayMonth.Value))).ToString("MMM dd")
                End If
                Return If(HolidayDate.HasValue, HolidayDate.Value.ToString(AppConstants.DisplayDateFormat), "-")
            End Get
        End Property

        ''' <summary>Para sa pag-sort: buwan*100 + araw (recurring) o petsa.</summary>
        Public ReadOnly Property SortKey As Integer
            Get
                If IsRecurring Then Return If(HolidayMonth, 0) * 100 + If(HolidayDay, 0)
                If HolidayDate.HasValue Then Return HolidayDate.Value.Month * 100 + HolidayDate.Value.Day
                Return 0
            End Get
        End Property
    End Class

End Namespace
