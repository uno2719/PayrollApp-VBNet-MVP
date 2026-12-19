' ============================================================
' GlobalShared/Models/LeaveCreditModels.vb
' ============================================================
' D23 (Leave L1): mga model ng Leave Ledger / Year Credit / Balances.
' Nasa GlobalShared para magamit ng LeaveCreditRules (pure logic) at ng
' Payroll.Tests nang walang UI.
' ============================================================
Namespace GlobalShared.Models

    ''' <summary>Ang nag-iisang row ng tblLeaveSettings.</summary>
    Public Class LeaveSettingsModel
        Public Property DefaultLeaveGroupId As Integer?
        ''' <summary>Comma-separated na Employee Status na may leave (hal. "Regular").</summary>
        Public Property EligibleStatuses As String = "Regular"
        ''' <summary>Pag-round ng prorated credit: 0.5 = sa pinakamalapit na kalahating araw; 0 = 2 decimals.</summary>
        Public Property ProrateRoundTo As Decimal = 0.5D
        ''' <summary>Kasama ang buwan ng regularization kung ang araw nito ay hanggang dito (15). 31 = laging kasama, 0 = hindi kasama.</summary>
        Public Property ProrateCountMonthDay As Integer = 15
        ''' <summary>L2: kulang na balance -> ang sobra ay LWOP (true) o bawal mag-file (false).</summary>
        Public Property AutoSplitLwop As Boolean = True
        Public Property UpdatedAt As DateTime?
        Public Property UpdatedBy As String
    End Class

    ''' <summary>Employee na sinusuri ng Year Credit (galing tblEmployee + tblEmployeeEmployment).</summary>
    Public Class LeaveCreditCandidate
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property EmployeeStatus As String
        Public Property IsActive As Boolean = True
        Public Property LeaveGroupId As Integer?
        Public Property DateJoined As Date?
        Public Property DateRegularization As Date?
        Public Property DateResigned As Date?
        Public Property DateRetired As Date?
        Public Property DateTerminated As Date?
        Public Property DateEndOfContract As Date?
    End Class

    Public Class LeaveCreditBracket
        Public Property YosFrom As Decimal
        Public Property YosTo As Decimal
        Public Property Entitlement As Decimal
        Public Property Prorate As Boolean
    End Class

    ''' <summary>Isang aktibong Leave Rule (group + type) na may credit (hindi Unpaid category).</summary>
    Public Class LeaveCreditRule
        Public Property LeaveRuleId As Integer
        Public Property LeaveGroupId As Integer
        Public Property LeaveTypeId As Integer
        Public Property LeaveTypeCode As String
        Public Property ComputeBasedOn As String
        Public Property Brackets As New List(Of LeaveCreditBracket)
    End Class

    ''' <summary>Isang linya ng Year Credit preview (Post / Already credited / Skip).</summary>
    Public Class LeaveCreditPreviewRow
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property EmployeeStatus As String
        Public Property LeaveTypeId As Integer?
        Public Property LeaveTypeCode As String
        Public Property Action As String
        Public Property EntryType As String
        Public Property TxnDate As Date?
        Public Property Days As Decimal
        Public Property Yos As Decimal?
        Public Property BasisNote As String
        Public Property Reason As String
    End Class

    ''' <summary>Isang linya ng tblLeaveLedger (kasama ang employee at leave type para sa grid).</summary>
    Public Class LeaveLedgerRow
        Public Property LedgerId As Integer
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property EmployeeStatus As String
        Public Property LeaveTypeId As Integer
        Public Property LeaveTypeCode As String
        Public Property LeaveYear As Integer
        Public Property TxnDate As Date
        Public Property EntryType As String
        Public Property Days As Decimal
        Public Property RunId As Integer?
        Public Property RefApplicationId As Integer?
        Public Property YosUsed As Decimal?
        Public Property BasisNote As String
        Public Property Remarks As String
        Public Property CreatedAt As DateTime
        Public Property CreatedBy As String
    End Class

    ''' <summary>Balance ng isang employee + leave type sa isang taon (kinukuwenta mula sa ledger).</summary>
    Public Class LeaveBalanceRow
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property DepartmentName As String
        Public Property EmployeeStatus As String
        Public Property LeaveTypeId As Integer
        Public Property LeaveTypeCode As String
        Public Property LeaveYear As Integer
        ''' <summary>CREDIT + PRORATE + ANNIV.</summary>
        Public Property Entitlement As Decimal
        ''' <summary>OPEN + CARRY.</summary>
        Public Property CarriedForward As Decimal
        ''' <summary>ADJ (pwedeng negatibo).</summary>
        Public Property Adjustments As Decimal
        ''' <summary>Nagamit (positibo) = -(USE + UNUSE).</summary>
        Public Property Used As Decimal
        ''' <summary>L2: naka-file pero hindi pa approved (0 muna sa L1).</summary>
        Public Property Pending As Decimal
        ''' <summary>Forfeit + cash conversion (positibo) = -(FORFEIT + CASHCONV).</summary>
        Public Property YearEnd As Decimal
        ''' <summary>Kabuuan ng lahat ng linya ng ledger.</summary>
        Public Property Remaining As Decimal
        ''' <summary>Remaining - Pending (L2).</summary>
        Public ReadOnly Property Available As Decimal
            Get
                Return Remaining - Pending
            End Get
        End Property
    End Class

    ''' <summary>Isang Year Credit run (para sa Undo).</summary>
    Public Class LeaveCreditRunInfo
        Public Property RunId As Integer
        Public Property LeaveYear As Integer
        Public Property AsOfDate As Date
        Public Property PostedCount As Integer
        Public Property RunAt As DateTime
        Public Property RunBy As String
    End Class

    ''' <summary>Manual na adjustment (galing sa frmLeaveAdjust).</summary>
    Public Class LeaveAdjustRequest
        Public Property RecordId As Integer
        Public Property LeaveTypeId As Integer
        Public Property LeaveYear As Integer
        Public Property TxnDate As Date
        Public Property Days As Decimal
        Public Property Remarks As String
    End Class

    ''' <summary>Simpleng Id + Code + Name para sa mga dropdown ng Leave module.</summary>
    Public Class LeaveLookupItem
        Public Property Id As Integer
        Public Property Code As String
        Public Property Name As String
        ''' <summary>D24: LeaveCategory ng leave type (Annual/Unpaid/...). Nothing sa ibang lookup (Leave Group).</summary>
        Public Property Category As String
        Public ReadOnly Property Display As String
            Get
                Return If(String.IsNullOrWhiteSpace(Name), Code, Code & " - " & Name)
            End Get
        End Property
    End Class

    ''' <summary>Employee sa dropdown ng Adjustment.</summary>
    Public Class LeaveEmployeeItem
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property EmployeeStatus As String
        Public ReadOnly Property Display As String
            Get
                Return EmployeeNo & " - " & EmployeeName
            End Get
        End Property
    End Class

End Namespace
