Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Database
Imports Payroll.GlobalShared.Models

Namespace IncomeTaxTable.Data
    Public Class IncomeTaxTableRepository
        Inherits BaseRepository(Of IncomeTaxBracketModel)
        Implements IIncomeTaxTableRepository

        ' Mga column na kinokopya ng "Copy to new version" (lahat maliban sa Id, EffectiveFrom, IsActive at audit columns).
        Private Const DataColumns As String = "SalaryFrom, SalaryTo, TaxPercentage, FixTaxAmount"

        ' --- READ (lahat ng version; ang Presenter/Service ang sumasala) ---
        Public Shadows Async Function GetAllAsync(tableName As String) As Task(Of List(Of IncomeTaxBracketModel)) _
            Implements IIncomeTaxTableRepository.GetAllAsync

            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)

            Dim sql = $"
                SELECT {info.IdColumn} AS Id, EffectiveFrom, SalaryFrom, SalaryTo,
                       TaxPercentage, FixTaxAmount, IsActive
                FROM {info.TableName}
                ORDER BY EffectiveFrom DESC, SalaryFrom"

            Return Await MyBase.GetAllAsync(sql)
        End Function

        ' --- OVERLAP CHECK (used before Insert/Update) - sa loob lang ng parehong version ---
        Public Async Function OverlapExistsAsync(tableName As String, effectiveFrom As Date, salaryFrom As Decimal, salaryTo As Decimal, excludeId As Integer) As Task(Of Boolean) _
            Implements IIncomeTaxTableRepository.OverlapExistsAsync

            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)

            Dim sql = $"
                SELECT COUNT(1)
                FROM {info.TableName}
                WHERE {info.IdColumn} <> @ExcludeId
                  AND EffectiveFrom = @EffectiveFrom
                  AND SalaryFrom <= @SalaryTo
                  AND SalaryTo >= @SalaryFrom"

            Using conn = GetConnection()
                Dim count = Await conn.ExecuteScalarAsync(Of Integer)(sql, New With {.EffectiveFrom = effectiveFrom.Date, salaryFrom, salaryTo, excludeId})
                Return count > 0
            End Using
        End Function

        ' --- INSERT ---
        Public Async Function InsertAsync(tableName As String, item As IncomeTaxBracketModel, userName As String) As Task(Of Integer) _
            Implements IIncomeTaxTableRepository.InsertAsync

            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)

            Dim sql = $"
                INSERT INTO {info.TableName}
                    (EffectiveFrom, SalaryFrom, SalaryTo, TaxPercentage, FixTaxAmount, IsActive, CreatedAt, CreatedBy)
                OUTPUT INSERTED.{info.IdColumn}
                VALUES
                    (@EffectiveFrom, @SalaryFrom, @SalaryTo, @TaxPercentage, @FixTaxAmount, @IsActive, GETDATE(), @UserName)"

            Using conn = GetConnection()
                Return Await conn.ExecuteScalarAsync(Of Integer)(sql, New With {
                    .EffectiveFrom = item.EffectiveFrom.Date, item.SalaryFrom, item.SalaryTo, item.TaxPercentage, item.FixTaxAmount,
                    item.IsActive, userName
                })
            End Using
        End Function

        ' --- UPDATE (hindi binabago ang EffectiveFrom: nananatili ang row sa version niya; gamitin ang Change date) ---
        Public Async Function UpdateAsync(tableName As String, item As IncomeTaxBracketModel, userName As String) As Task(Of Boolean) _
            Implements IIncomeTaxTableRepository.UpdateAsync

            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)

            Dim sql = $"
                UPDATE {info.TableName}
                SET SalaryFrom = @SalaryFrom,
                    SalaryTo = @SalaryTo,
                    TaxPercentage = @TaxPercentage,
                    FixTaxAmount = @FixTaxAmount,
                    IsActive = @IsActive,
                    UpdatedAt = GETDATE(),
                    UpdatedBy = @UserName
                WHERE {info.IdColumn} = @Id"

            Dim rows = Await MyBase.ExecuteAsync(sql, New With {
                item.Id, item.SalaryFrom, item.SalaryTo, item.TaxPercentage, item.FixTaxAmount,
                item.IsActive, userName
            })
            Return rows > 0
        End Function

        ' --- SOFT DELETE / REACTIVATE ---
        Public Async Function SetActiveStatusAsync(tableName As String, id As Integer, isActive As Boolean, userName As String) As Task(Of Boolean) _
            Implements IIncomeTaxTableRepository.SetActiveStatusAsync

            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)

            Dim sql = $"
                UPDATE {info.TableName}
                SET IsActive = @IsActive,
                    UpdatedAt = GETDATE(),
                    UpdatedBy = @UserName
                WHERE {info.IdColumn} = @Id"

            Dim rows = Await MyBase.ExecuteAsync(sql, New With {id, isActive, userName})
            Return rows > 0
        End Function


        ' --- HARD DELETE (admin lang; may in-use check sa loob ng iisang transaction) ---
        Public Async Function DeleteAsync(tableName As String, id As Integer) As Task(Of DeleteResult) _
            Implements IIncomeTaxTableRepository.DeleteAsync

            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)

            ' Walang FK, pero naka-snapshot sa tblPayrollResultBracket (SourceTable/SourceId)
            ' ang bracket na ginamit sa processed payroll - huwag iwanang orphan.
            Dim refs As New List(Of UsageRef) From {
                New UsageRef("processed payroll record(s) that used this bracket", "tblPayrollResultBracket",
                             $"SourceTable = '{info.TableName}' AND SourceId = @Id")
            }

            Return Await RecordDeleter.DeleteAsync(
                "this bracket",
                $"DELETE FROM {info.TableName} WHERE {info.IdColumn} = @Id",
                id,
                refs:=refs)
        End Function


        ' =============================================
        ' #6 EFFECTIVE-DATED VERSIONS
        ' =============================================
        Public Function CopyVersionAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of Integer) _
            Implements IIncomeTaxTableRepository.CopyVersionAsync
            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)
            Return EffectiveVersionStore.CopyVersionAsync(info.TableName, DataColumns, fromDate, toDate, userName)
        End Function

        Public Function ChangeVersionDateAsync(tableName As String, fromDate As Date, toDate As Date, userName As String) As Task(Of Integer) _
            Implements IIncomeTaxTableRepository.ChangeVersionDateAsync
            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)
            Return EffectiveVersionStore.ChangeVersionDateAsync(info.TableName, info.IdColumn, fromDate, toDate, userName)
        End Function

        Public Function CountVersionUsageAsync(tableName As String, version As Date) As Task(Of Integer) _
            Implements IIncomeTaxTableRepository.CountVersionUsageAsync
            Dim info = IncomeTaxTableRegistry.GetInfo(tableName)
            Return EffectiveVersionStore.CountUsageAsync(info.TableName, info.IdColumn, version)
        End Function

    End Class
End Namespace