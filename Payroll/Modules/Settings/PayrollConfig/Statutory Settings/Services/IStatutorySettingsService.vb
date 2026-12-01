Imports Payroll.GlobalShared.Models

Namespace StatutorySettings.Services
    Public Interface IStatutorySettingsService
        Function GetAllAsync(tableName As String) As Task(Of List(Of StatutoryBracketModel))
        Function SaveAsync(tableName As String, item As StatutoryBracketModel, userName As String) As Task(Of StatutorySettingsSaveResult)
        Function SetActiveStatusAsync(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean)
        Function DeleteAsync(tableName As String, id As Integer) As Task(Of DeleteResult)

        ' #6 Effective-dated versions
        Function CopyVersionAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of StatutorySettingsSaveResult)
        Function ChangeVersionDateAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of StatutorySettingsSaveResult)
        Function CountVersionUsageAsync(tableName As String, version As Date) As Task(Of Integer)
    End Interface

    Public Class StatutorySettingsSaveResult
        Public Property Success As Boolean
        Public Property ErrorMessage As String
    End Class
End Namespace