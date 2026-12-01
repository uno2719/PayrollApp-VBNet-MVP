' File: GlobalShared/Database/EffectiveVersionStore.vb
' ============================================================
' #6 Delivery 9 - mga operasyon sa buong VERSION ng effective-dated table (SSS/PhilHealth/Pag-IBIG at 5 income tax tables).
' Iisang code para sa StatutorySettingsRepository at IncomeTaxTableRepository (magkapareho ang patakaran).
'
' tableName / idColumn / dataColumns: galing LAMANG sa registry/constant ng repository (whitelist) -
' hindi kailanman galing sa user, kaya ligtas na isingit sa SQL.
' ============================================================
Imports System.Data
Imports Dapper

Namespace GlobalShared.Database

    Public NotInheritable Class EffectiveVersionStore

        Private Sub New()
        End Sub

        ''' <summary>
        ''' Kinokopya ang LAHAT ng row ng version na fromDate (kasama ang IsActive nila) bilang bagong version na toDate.
        ''' Isang transaction; tinatanggihan kung may version na toDate na (may lock para hindi magdoble kapag sabay).
        ''' Ibinabalik ang bilang ng nakopyang row.
        ''' </summary>
        Public Shared Async Function CopyVersionAsync(tableName As String, dataColumns As String,
                                                      fromDate As Date, toDate As Date, userName As String) As Task(Of Integer)
            Using conn = DbConnectionFactory.CreateConnection()
                If conn.State <> ConnectionState.Open Then conn.Open()
                Using tx = conn.BeginTransaction()

                    Dim exists = Await conn.ExecuteScalarAsync(Of Integer)(
                        $"SELECT COUNT(1) FROM {tableName} WITH (UPDLOCK, HOLDLOCK) WHERE EffectiveFrom = @toDate",
                        New With {.toDate = toDate.Date}, tx)
                    If exists > 0 Then
                        Throw New InvalidOperationException($"A version effective {toDate:yyyy-MM-dd} already exists in this table.")
                    End If

                    Dim copied = Await conn.ExecuteAsync(
                        $"INSERT INTO {tableName} (EffectiveFrom, {dataColumns}, IsActive, CreatedAt, CreatedBy)
                          SELECT @toDate, {dataColumns}, IsActive, GETDATE(), @userName
                          FROM {tableName}
                          WHERE EffectiveFrom = @fromDate",
                        New With {.toDate = toDate.Date, .fromDate = fromDate.Date, userName}, tx)

                    If copied = 0 Then
                        Throw New InvalidOperationException($"The version effective {fromDate:yyyy-MM-dd} has no rows to copy (it may have been changed by another user - click Refresh).")
                    End If

                    tx.Commit()
                    Return copied
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Ilang naka-save na payroll result (tblPayrollResultBracket) ang gumamit ng kahit isang row ng version na ito.
        ''' </summary>
        Public Shared Async Function CountUsageAsync(tableName As String, idColumn As String, version As Date) As Task(Of Integer)
            Using conn = DbConnectionFactory.CreateConnection()
                If conn.State <> ConnectionState.Open Then conn.Open()
                Return Await conn.ExecuteScalarAsync(Of Integer)(UsageSql(tableName, idColumn), New With {.version = version.Date})
            End Using
        End Function

        ''' <summary>
        ''' Pinapalitan ang EffectiveFrom ng buong version (fromDate -> toDate). Para sa maling petsa lang ito:
        ''' tinatanggihan kapag may naka-save na payroll result na gumamit ng version (gamitin ang Copy to new version),
        ''' o kapag may version na toDate na. Isang transaction. Ibinabalik ang bilang ng row na nabago.
        ''' </summary>
        Public Shared Async Function ChangeVersionDateAsync(tableName As String, idColumn As String,
                                                            fromDate As Date, toDate As Date, userName As String) As Task(Of Integer)
            Using conn = DbConnectionFactory.CreateConnection()
                If conn.State <> ConnectionState.Open Then conn.Open()
                Using tx = conn.BeginTransaction()

                    Dim exists = Await conn.ExecuteScalarAsync(Of Integer)(
                        $"SELECT COUNT(1) FROM {tableName} WITH (UPDLOCK, HOLDLOCK) WHERE EffectiveFrom = @toDate",
                        New With {.toDate = toDate.Date}, tx)
                    If exists > 0 Then
                        Throw New InvalidOperationException($"A version effective {toDate:yyyy-MM-dd} already exists in this table.")
                    End If

                    Dim used = Await conn.ExecuteScalarAsync(Of Integer)(UsageSql(tableName, idColumn), New With {.version = fromDate.Date}, tx)
                    If used > 0 Then
                        Throw New InvalidOperationException(
                            $"The version effective {fromDate:yyyy-MM-dd} was already used by {used:N0} processed payroll record(s), so its date can no longer be changed. " &
                            "Use 'Copy to new version' instead and enter the new rates there.")
                    End If

                    Dim changed = Await conn.ExecuteAsync(
                        $"UPDATE {tableName}
                          SET EffectiveFrom = @toDate, UpdatedAt = GETDATE(), UpdatedBy = @userName
                          WHERE EffectiveFrom = @fromDate",
                        New With {.toDate = toDate.Date, .fromDate = fromDate.Date, userName}, tx)

                    tx.Commit()
                    Return changed
                End Using
            End Using
        End Function

        ' OBJECT_ID guard: hindi mag-eerror kung wala pa ang tblPayrollResultBracket (bagong DB).
        Private Shared Function UsageSql(tableName As String, idColumn As String) As String
            Return $"IF OBJECT_ID(N'dbo.tblPayrollResultBracket', N'U') IS NULL
                         SELECT 0
                     ELSE
                         SELECT COUNT(1)
                         FROM dbo.tblPayrollResultBracket b
                         WHERE b.SourceTable = '{tableName}'
                           AND b.SourceId IN (SELECT t.{idColumn} FROM {tableName} t WHERE t.EffectiveFrom = @version)"
        End Function

    End Class

End Namespace
