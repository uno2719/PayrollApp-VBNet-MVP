' ============================================================
' GlobalShared/Models/PayrollVarianceModels.vb
' ============================================================
' #3 Variance check bago mag-Post: ikinukumpara ang Net Pay ng bawat employee sa cutoff na ipo-post
' laban sa huling POSTED na cutoff ng parehong pay cycle (mas gusto ang parehong period, hal. 1st half vs 1st half).
' ============================================================
Imports System.ComponentModel

Namespace GlobalShared.Models

    Public NotInheritable Class VarianceReason
        Public Const BigChange As String = "Big change"
        Public Const NewInPayroll As String = "New in this payroll"
        Public Const NotInPayroll As String = "Not in this payroll"
    End Class

    ''' <summary>Isang employee na dapat tingnan bago mag-Post.</summary>
    Public Class PayrollVarianceItem
        <DisplayName("Cutoff")>
        Public Property CutoffLabel As String
        <DisplayName("Employee No")>
        Public Property EmployeeNo As String
        <DisplayName("Employee")>
        Public Property EmployeeName As String
        <DisplayName("Why")>
        Public Property Reason As String
        <DisplayName("Previous Net")>
        Public Property PreviousNet As Decimal?
        <DisplayName("This Net")>
        Public Property CurrentNet As Decimal?
        <DisplayName("Change")>
        Public Property Change As Decimal
        ''' <summary>Hal. 35.5 = +35.5%. Nothing kapag walang naunang halaga (o 0 ang nauna).</summary>
        <DisplayName("Change %")>
        Public Property ChangePercent As Decimal?
    End Class

    ''' <summary>Resulta ng paghahambing ng isang cutoff.</summary>
    Public Class PayrollVarianceReport
        Public Property CutoffID As Integer
        Public Property CutoffLabel As String
        ''' <summary>Ang cutoff na pinaghambingan; Nothing kapag walang naunang Posted (unang payroll ng pay cycle).</summary>
        Public Property BaselineLabel As String
        Public Property PreviousTotalNet As Decimal
        Public Property CurrentTotalNet As Decimal
        Public Property TotalChangePercent As Decimal?
        Public Property TotalIsFlagged As Boolean
        Public Property Items As List(Of PayrollVarianceItem) = New List(Of PayrollVarianceItem)()

        Public ReadOnly Property HasFindings As Boolean
            Get
                Return Items.Count > 0 OrElse TotalIsFlagged
            End Get
        End Property
    End Class

End Namespace
