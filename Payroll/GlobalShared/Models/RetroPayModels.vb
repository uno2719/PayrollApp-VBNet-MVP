' File: GlobalShared/Models/RetroPayModels.vb
' D13 Retro Pay: rate history, ang mga naunang Posted na BASIC, at ang ledger ng retro.
Namespace GlobalShared.Models

    ''' <summary>Isang row ng tblEmployeeRateHistory: ang rate na umiiral mula sa EffectiveDate.</summary>
    Public Class RateHistoryRow
        Public Property RateHistoryId As Integer
        Public Property RecordId As Integer
        Public Property EffectiveDate As Date
        Public Property PayCycle As String
        Public Property BasicSalary As Decimal?
        Public Property DailyRate As Decimal?
        Public Property HourlyRate As Decimal?
        Public Property Source As String
        Public Property MovementId As Integer?

        ''' <summary>Galing sa SQL seed (rate bago ang D13): hindi pinagmumulan ng retro.</summary>
        Public ReadOnly Property IsSeed As Boolean
            Get
                Return String.Equals(If(Source, "").Trim(), RateHistorySource.Seed, StringComparison.OrdinalIgnoreCase)
            End Get
        End Property
    End Class

    ''' <summary>Mga halaga ng tblEmployeeRateHistory.Source na may sariling kahulugan.</summary>
    Public NotInheritable Class RateHistorySource

        Private Sub New()
        End Sub

        Public Const Seed As String = "Seed"
        Public Const EarningsTab As String = "Earnings"
        Public Const Import As String = "Import"
    End Class

    ''' <summary>BASIC ng isang Posted na cutoff ng empleyado (galing sa tblPayrollResult) - batayan ng backdated retro.</summary>
    Public Class PostedBasicRow
        Public Property CutoffID As Integer
        Public Property RecordId As Integer
        Public Property CycleType As String
        Public Property CutoffLabel As String
        Public Property CutoffStart As Date
        Public Property CutoffEnd As Date
        Public Property BasicPay As Decimal
        Public Property BasicSalary As Decimal?
    End Class

    ''' <summary>Retro na naibayad na (tblRetroPay) sa IBANG cutoff - para hindi madoble.</summary>
    Public Class RetroPaidRow
        Public Property RecordId As Integer
        Public Property SourceCutoffId As Integer?
        Public Property RateHistoryId As Integer?
        Public Property Amount As Decimal
    End Class

    ''' <summary>Isang retro na babayaran sa cutoff na ito (isusulat sa tblRetroPay kapag na-save ang Process).</summary>
    Public Class RetroPayEntry
        Public Property RecordId As Integer
        Public Property SourceCutoffId As Integer?
        Public Property RateHistoryId As Integer?
        Public Property RetroDays As Decimal?
        Public Property OldRate As Decimal
        Public Property NewRate As Decimal
        Public Property Amount As Decimal
        Public Property Remark As String

        ' Pinupunan ng repository bago i-insert.
        Public Property PaidInCutoffId As Integer
        Public Property CreatedBy As String
    End Class

End Namespace
