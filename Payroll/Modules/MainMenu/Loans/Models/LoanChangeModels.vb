' ============================================================
' Modules/MainMenu/Loans/Models/LoanChangeModels.vb
' ============================================================
' D17: Change deduction - palitan ang kaltas ng natitirang hulog ng loan.
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace Loans.Models

    Public Enum LoanChangeMode
        ''' <summary>Bagong halaga/frequency mula sa payday na pinili hanggang matapos ang loan.</summary>
        UntilPaid = 0
        ''' <summary>Isang payday lang ang iba; balik sa dati ang kasunod.</summary>
        OneTime = 1
    End Enum

    Public Class LoanChangeRequest
        Public Property Mode As LoanChangeMode
        Public Property EffectiveDate As Date
        ''' <summary>Kabuuang kaltas kada payday (UntilPaid), o sa payday na iyon lang (OneTime; 0 = laktawan).</summary>
        Public Property Amount As Decimal
        ''' <summary>LoanFrequency.* (UntilPaid lang).</summary>
        Public Property Frequency As String
        ''' <summary>Isama ang mga hulog na lampas na ang petsa at hindi pa bayad (UntilPaid lang).</summary>
        Public Property MoveOverdue As Boolean
        Public Property Reason As String
    End Class

    ''' <summary>Ang kalalabasan ng pagbabago - ginagamit ng preview at ng pag-save.</summary>
    Public Class LoanChangePlan
        Public Property Success As Boolean
        Public Property ErrorMessage As String

        Public Property RemoveIds As New List(Of Integer)
        Public Property NewRows As New List(Of EmployeeLoanScheduleModel)

        ''' <summary>Kabuuan ng mga hulog na papalitan (= kabuuan ng bago).</summary>
        Public Property Total As Decimal
        Public Property OldCount As Integer
        Public Property OldLastDate As Date
        Public Property NewLastDate As Date
        ''' <summary>Mga hindi pa bayad na hulog na lampas na ang petsa at hindi kasama sa pagbabago.</summary>
        Public Property OverdueLeft As Integer

        ' --- Bagong laman ng tblEmployeeLoan ---
        Public Property Frequency As String
        Public Property AmortizationMethod As String
        Public Property AmortBasis As String
        Public Property Terms As Integer
        Public Property TotalAmortization As Decimal
        Public Property PrincipalAmortization As Decimal
        Public Property InterestAmortization As Decimal
        Public Property Remark As String
        Public Property Summary As String
    End Class

End Namespace
