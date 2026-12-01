Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Logging

Namespace IncomeTaxTable.Services
    Public Class IncomeTaxTableService
        Implements IIncomeTaxTableService

        Private ReadOnly _repository As Data.IIncomeTaxTableRepository

        Public Sub New(repository As Data.IIncomeTaxTableRepository)
            _repository = repository
        End Sub

        Public Async Function GetAllAsync(tableName As String) As Task(Of List(Of IncomeTaxBracketModel)) _
            Implements IIncomeTaxTableService.GetAllAsync

            Return Await _repository.GetAllAsync(tableName)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SaveAsyncCore. Itinatala ang luma at bagong halaga ng bracket.
        Public Async Function SaveAsync(tableName As String, item As IncomeTaxBracketModel, userName As String) As Task(Of IncomeTaxTableSaveResult) _
            Implements IIncomeTaxTableService.SaveAsync
            Dim before As IncomeTaxBracketModel = Nothing
            If item.Id > 0 Then
                before = (Await GetAllAsync(tableName)).FirstOrDefault(Function(x) x.Id = item.Id)
            End If
            Dim r = Await SaveAsyncCore(tableName, item, userName)
            If r IsNot Nothing AndAlso r.Success Then
                Dim changed = AuditTrail.Changes(before, item)
                If changed.Count > 0 Then
                    Await AuditTrail.WriteAsync(AuditModule.Settings, If(before Is Nothing, AuditAction.Create, AuditAction.Update), "Tax bracket",
                                                $"{tableName} #{item.Id}", $"{tableName} (eff. {item.EffectiveFrom:yyyy-MM-dd}): {item.SalaryFrom:N2} - {item.SalaryTo:N2}",
                                                changed, userName:=userName)
                End If
            End If
            Return r
        End Function

        Private Async Function SaveAsyncCore(tableName As String, item As IncomeTaxBracketModel, userName As String) As Task(Of IncomeTaxTableSaveResult)

            If item.SalaryFrom < 0 OrElse item.SalaryTo < 0 Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = "Salary From/To cannot be negative."}
            End If

            If item.SalaryTo <= item.SalaryFrom Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = "Salary To must be greater than Salary From."}
            End If

            If item.TaxPercentage < 0 OrElse item.TaxPercentage > 100 Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = "Tax Percentage must be between 0 and 100."}
            End If

            If item.FixTaxAmount < 0 Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = "Fix Tax Amount cannot be negative."}
            End If

            ' Enforced gaya ng Statutory Settings - iwas mangyari yung
            ' overlapping-range quirk na nakita natin sa C1Pay Daily tab.
            ' #6: bawat row ay kabilang sa isang version (EffectiveFrom); ang overlap check ay sa loob lang ng version na iyon.
            Dim dateError = EffectiveTableRules.ValidateEffectiveFrom(item.EffectiveFrom)
            If dateError IsNot Nothing Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = dateError}
            End If

            Dim isOverlapping = Await _repository.OverlapExistsAsync(tableName, item.EffectiveFrom, item.SalaryFrom, item.SalaryTo, item.Id)
            If isOverlapping Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = "This salary range overlaps with an existing bracket in the same version (Effective From)."}
            End If

            If item.Id = 0 Then
                Await _repository.InsertAsync(tableName, item, userName)
            Else
                Await _repository.UpdateAsync(tableName, item, userName)
            End If

            Return New IncomeTaxTableSaveResult With {.Success = True}
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SetActiveStatusAsyncCore.
        Public Async Function SetActiveStatusAsync(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean) _
            Implements IIncomeTaxTableService.SetActiveStatusAsync
            Dim ok = Await SetActiveStatusAsyncCore(tableName, id, isActive, userName)
            If ok Then
                Await AuditTrail.WriteAsync(AuditModule.Settings, If(isActive, AuditAction.Activate, AuditAction.Deactivate), "Tax bracket",
                                            $"{tableName} #{id}", If(isActive, "Set active", "Set inactive"), userName:=userName)
            End If
            Return ok
        End Function

        Private Async Function SetActiveStatusAsyncCore(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean)

            Return Await _repository.SetActiveStatusAsync(tableName, id, isActive, userName)
        End Function


        ' Totoong pagbura - admin lang at may in-use check (nasa repository/RecordDeleter).
        ' #5 Audit: wrapper lang - ang totoong logic ay nasa DeleteAsyncCore. Itinatala ang buong row na binura.
        Public Async Function DeleteAsync(tableName As String, id As Integer) As Task(Of DeleteResult) _
            Implements IIncomeTaxTableService.DeleteAsync
            Dim before = (Await GetAllAsync(tableName)).FirstOrDefault(Function(x) x.Id = id)
            Dim r = Await DeleteAsyncCore(tableName, id)
            If r IsNot Nothing AndAlso r.Success Then
                Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Delete, "Tax bracket", $"{tableName} #{id}",
                                            "Bracket deleted", AuditTrail.Changes(Nothing, before))
            End If
            Return r
        End Function

        Private Async Function DeleteAsyncCore(tableName As String, id As Integer) As Task(Of DeleteResult)

            If Not AppSession.IsAdmin Then
                Return DeleteResult.Fail("Only administrators can delete records.")
            End If

            Return Await _repository.DeleteAsync(tableName, id)
        End Function


        ' =============================================
        ' #6 EFFECTIVE-DATED VERSIONS
        ' =============================================

        ''' <summary>Kinokopya ang buong version (lahat ng row) bilang bagong version na may ibang Effective From.</summary>
        Public Async Function CopyVersionAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of IncomeTaxTableSaveResult) _
            Implements IIncomeTaxTableService.CopyVersionAsync

            Dim all = Await _repository.GetAllAsync(tableName)
            Dim versions = EffectiveTableRules.Versions(all)
            If Not versions.Contains(fromDate.Date) Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = $"The version effective {fromDate:yyyy-MM-dd} no longer exists. Click Refresh."}
            End If
            Dim err = EffectiveTableRules.ValidateNewVersionDate(versions, toDate)
            If err IsNot Nothing Then Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = err}

            Dim copied As Integer
            Try
                copied = Await _repository.CopyVersionAsync(tableName, fromDate, toDate, userName)
            Catch ex As InvalidOperationException
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = ex.Message}
            End Try

            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.CopyVersion, "Tax table version",
                                        $"{tableName} {toDate:yyyy-MM-dd}",
                                        $"{tableName}: copied {copied} row(s) from version {fromDate:yyyy-MM-dd} to new version {toDate:yyyy-MM-dd}",
                                        userName:=userName)
            Return New IncomeTaxTableSaveResult With {.Success = True}
        End Function

        ''' <summary>
        ''' Para sa maling petsa lang: inililipat ang buong version sa ibang Effective From.
        ''' Hindi pwede kapag nagamit na ng naka-save na payroll result (sa repository ang huling check, nasa transaction).
        ''' </summary>
        Public Async Function ChangeVersionDateAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of IncomeTaxTableSaveResult) _
            Implements IIncomeTaxTableService.ChangeVersionDateAsync

            Dim all = Await _repository.GetAllAsync(tableName)
            Dim versions = EffectiveTableRules.Versions(all)
            If Not versions.Contains(fromDate.Date) Then
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = $"The version effective {fromDate:yyyy-MM-dd} no longer exists. Click Refresh."}
            End If
            Dim err = EffectiveTableRules.ValidateNewVersionDate(versions, toDate)
            If err IsNot Nothing Then Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = err}

            Dim changed As Integer
            Try
                changed = Await _repository.ChangeVersionDateAsync(tableName, fromDate, toDate, userName)
            Catch ex As InvalidOperationException
                Return New IncomeTaxTableSaveResult With {.Success = False, .ErrorMessage = ex.Message}
            End Try

            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.ChangeVersionDate, "Tax table version",
                                        $"{tableName} {toDate:yyyy-MM-dd}",
                                        $"{tableName}: Effective From changed {fromDate:yyyy-MM-dd} -> {toDate:yyyy-MM-dd} ({changed} row(s))",
                                        userName:=userName)
            Return New IncomeTaxTableSaveResult With {.Success = True}
        End Function

        ''' <summary>Ilang naka-save na payroll result ang gumamit ng version (para sa babala bago mag-edit).</summary>
        Public Function CountVersionUsageAsync(tableName As String, version As Date) As Task(Of Integer) _
            Implements IIncomeTaxTableService.CountVersionUsageAsync
            Return _repository.CountVersionUsageAsync(tableName, version)
        End Function

    End Class
End Namespace