Imports Payroll.GlobalShared.Models
Imports System.Data
Imports Payroll.PayrollProcessing.Models

Namespace PayrollProcessing.Services

    Public Interface IPayrollInputService
        Function GetCutoffsAsync() As Task(Of List(Of CutoffModel))
        Function GetColumnsAsync() As Task(Of List(Of PayrollInputColumnModel))

        ''' <summary>True kung Daily Rate ang basis ng pay cycle ng Cutoff - kailangan ng Days Worked column.</summary>
        Function RequiresDaysWorkedAsync(cutoffId As Integer) As Task(Of Boolean)

        ''' <summary>
        ''' Ang BASIC (Basic Salary Code +) bilang Days Worked column ng Daily Rate cutoff.
        ''' Nothing kung hindi pa naka-set ang Basic Salary Code (+) sa General Settings.
        ''' </summary>
        Function GetBasicDaysColumnAsync() As Task(Of PayrollInputColumnModel)
        Function GetRetroDaysColumnAsync() As Task(Of PayrollInputColumnModel)

        Function GetInputDataAsync(cutoffId As Integer, columns As List(Of PayrollInputColumnModel)) As Task(Of PayrollInputSheet)

        ''' <summary>Validates, then saves. Throws PayrollInputValidationException on failure.</summary>
        Function SaveInputDataAsync(cutoffId As Integer, table As DataTable, columns As List(Of PayrollInputColumnModel), modifiedBy As String) As Task

        ''' <summary>
        ''' Isinasara ang Draft na cutoff na walang empleyadong lalabas sa grid (hal. lahat ng Daily ay nilipat na sa SemiMonthly).
        ''' Sinusuri ulit sa server: walang empleyado, walang babala sa setup, walang results o naka-save na input.
        ''' </summary>
        Function CloseEmptyCutoffAsync(cutoffId As Integer, columns As List(Of PayrollInputColumnModel), closedBy As String) As Task

    End Interface

    Public Class PayrollInputValidationException
        Inherits Exception

        Public Sub New(message As String)
            MyBase.New(message)
        End Sub
    End Class

End Namespace