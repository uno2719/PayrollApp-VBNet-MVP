Imports Payroll.GlobalShared.Models

Namespace StatutorySettings.Data
    Public Interface IStatutorySettingsRepository
        Function GetAllAsync(tableName As String) As Task(Of List(Of StatutoryBracketModel))
        ' #6: overlap check sa loob lang ng parehong version (EffectiveFrom)
        Function OverlapExistsAsync(tableName As String, effectiveFrom As Date, salaryFrom As Decimal, salaryTo As Decimal, excludeId As Integer) As Task(Of Boolean)
        Function InsertAsync(tableName As String, item As StatutoryBracketModel, userName As String) As Task(Of Integer)
        Function UpdateAsync(tableName As String, item As StatutoryBracketModel, userName As String) As Task(Of Boolean)
        Function SetActiveStatusAsync(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean)
        Function DeleteAsync(tableName As String, id As Integer) As Task(Of DeleteResult)

        ' #6 Effective-dated versions
        Function CopyVersionAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of Integer)
        Function ChangeVersionDateAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of Integer)
        Function CountVersionUsageAsync(tableName As String, version As Date) As Task(Of Integer)
    End Interface
End Namespace