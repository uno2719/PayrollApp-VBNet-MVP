' File: GlobalShared/Database/RateHistoryStore.vb
' ============================================================
' D13 Retro Pay - pagbasa at pagsulat ng tblEmployeeRateHistory.
'
' Patakaran: ang PINAKAHULING row ng isang empleyado ay laging kapareho ng tblEmployeeEarnings.
'   * Actions (Salary adjustment, Pay cycle change, Regularize/Promote na may bagong rate):
'       EnsureBaselineAsync bago baguhin ang Earnings, tapos RecordChangeAsync pagkatapos (bagong row sa Effective Date).
'   * Earnings tab / Employee import: CorrectLatestAsync (walang bagong Effective Date - itinatama lang ang huling row).
' Lahat ay sa loob ng transaction ng tumatawag.
' ============================================================
Imports System.Data
Imports Dapper
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Database

    Public NotInheritable Class RateHistoryStore

        Private Sub New()
        End Sub

        Private Const SelectSql As String =
            "SELECT RateHistoryId, RecordId, EffectiveDate, PayCycle, BasicSalary, DailyRate, HourlyRate, Source, MovementId
             FROM tblEmployeeRateHistory"

        Private Const CurrentSql As String =
            "SELECT ee.RecordId, ee.PayCycle, ee.BasicSalary, ee.DailyRate, ee.HourlyRate,
                    ISNULL(CAST(em.DateJoined AS DATE), CAST('19000101' AS DATE)) AS EffectiveDate
             FROM tblEmployeeEarnings ee
                  LEFT JOIN tblEmployeeEmployment em ON em.RecordId = ee.RecordId
             WHERE ee.RecordId = @RecordId"

        Private Const InsertSql As String =
            "INSERT INTO tblEmployeeRateHistory
                (RecordId, EffectiveDate, PayCycle, BasicSalary, DailyRate, HourlyRate, Source, MovementId, CreatedAt, CreatedBy)
             VALUES
                (@RecordId, @EffectiveDate, @PayCycle, @BasicSalary, @DailyRate, @HourlyRate, @Source, @MovementId, GETDATE(), @UserName)"

        Private Shared ReadOnly NoDate As New Date(1900, 1, 1)

        ''' <summary>Lahat ng row (maliit na table - iisang query para sa buong payroll).</summary>
        Public Shared Async Function LoadAllAsync(conn As IDbConnection, Optional tran As IDbTransaction = Nothing) As Task(Of List(Of RateHistoryRow))
            Dim rows = Await conn.QueryAsync(Of RateHistoryRow)(SelectSql & " ORDER BY RecordId, EffectiveDate, RateHistoryId", Nothing, tran)
            Return rows.ToList()
        End Function

        Private Shared Async Function LoadForAsync(conn As IDbConnection, tran As IDbTransaction, recordId As Integer) As Task(Of List(Of RateHistoryRow))
            Dim rows = Await conn.QueryAsync(Of RateHistoryRow)(
                SelectSql & " WITH (UPDLOCK, ROWLOCK) WHERE RecordId = @RecordId ORDER BY EffectiveDate, RateHistoryId",
                New With {.RecordId = recordId}, tran)
            Return rows.ToList()
        End Function

        Private Shared Function SameRates(a As RateHistoryRow, b As RateHistoryRow) As Boolean
            Return String.Equals(PayCycleChoices.Normalize(a.PayCycle), PayCycleChoices.Normalize(b.PayCycle), StringComparison.OrdinalIgnoreCase) AndAlso
                   a.BasicSalary.GetValueOrDefault() = b.BasicSalary.GetValueOrDefault() AndAlso
                   a.DailyRate.GetValueOrDefault() = b.DailyRate.GetValueOrDefault() AndAlso
                   a.HourlyRate.GetValueOrDefault() = b.HourlyRate.GetValueOrDefault()
        End Function

        Private Shared Function HasAnyRate(r As RateHistoryRow) As Boolean
            Return r.BasicSalary.GetValueOrDefault() > 0D OrElse r.DailyRate.GetValueOrDefault() > 0D
        End Function

        Private Shared Async Function InsertAsync(conn As IDbConnection, tran As IDbTransaction, cur As RateHistoryRow,
                                                  effectiveDate As Date, source As String, movementId As Integer?,
                                                  userName As String) As Task
            Await conn.ExecuteAsync(InsertSql, New With {
                .RecordId = cur.RecordId,
                .EffectiveDate = effectiveDate.Date,
                .PayCycle = cur.PayCycle,
                .BasicSalary = cur.BasicSalary,
                .DailyRate = cur.DailyRate,
                .HourlyRate = cur.HourlyRate,
                .Source = Clip(source, 30),
                .MovementId = movementId,
                .UserName = Clip(userName, 50)
            }, tran)
        End Function

        Private Shared Async Function UpdateValuesAsync(conn As IDbConnection, tran As IDbTransaction, rateHistoryId As Integer,
                                                        cur As RateHistoryRow, source As String, movementId As Integer?,
                                                        userName As String) As Task
            Await conn.ExecuteAsync(
                "UPDATE tblEmployeeRateHistory SET
                    PayCycle    = @PayCycle,
                    BasicSalary = @BasicSalary,
                    DailyRate   = @DailyRate,
                    HourlyRate  = @HourlyRate,
                    Source      = ISNULL(@Source, Source),
                    MovementId  = ISNULL(@MovementId, MovementId),
                    UpdatedAt   = GETDATE(),
                    UpdatedBy   = @UserName
                 WHERE RateHistoryId = @RateHistoryId",
                New With {
                    .PayCycle = cur.PayCycle,
                    .BasicSalary = cur.BasicSalary,
                    .DailyRate = cur.DailyRate,
                    .HourlyRate = cur.HourlyRate,
                    .Source = If(source Is Nothing, Nothing, Clip(source, 30)),
                    .MovementId = movementId,
                    .UserName = Clip(userName, 50),
                    .RateHistoryId = rateHistoryId
                }, tran)
        End Function

        ''' <summary>
        ''' Bago baguhin ng isang Action ang Earnings: kung wala pang history ang empleyado, itala muna ang KASALUKUYANG rate
        ''' bilang Seed (effective Date Joined) para may "lumang rate" na mapaghahambingan.
        ''' </summary>
        Public Shared Async Function EnsureBaselineAsync(conn As IDbConnection, tran As IDbTransaction, recordId As Integer,
                                                         userName As String) As Task
            Dim cur = Await conn.QuerySingleOrDefaultAsync(Of RateHistoryRow)(CurrentSql, New With {.RecordId = recordId}, tran)
            If cur Is Nothing Then Return
            Dim rows = Await LoadForAsync(conn, tran, recordId)
            If rows.Count > 0 Then Return
            Await InsertAsync(conn, tran, cur, If(cur.EffectiveDate < NoDate, NoDate, cur.EffectiveDate),
                              RateHistorySource.Seed, Nothing, userName)
        End Function

        ''' <summary>
        ''' Pagkatapos baguhin ng isang Action ang Earnings: kung nagbago ang rate/pay cycle, bagong row sa effectiveDate
        ''' (o ina-update ang row ng parehong petsa). Hindi pwedeng mas maaga sa huling rate change.
        ''' </summary>
        Public Shared Async Function RecordChangeAsync(conn As IDbConnection, tran As IDbTransaction, recordId As Integer,
                                                       effectiveDate As Date, source As String, movementId As Integer?,
                                                       userName As String) As Task
            Dim cur = Await conn.QuerySingleOrDefaultAsync(Of RateHistoryRow)(CurrentSql, New With {.RecordId = recordId}, tran)
            If cur Is Nothing Then Return
            cur.RecordId = recordId

            Dim rows = Await LoadForAsync(conn, tran, recordId)
            If rows.Count = 0 Then
                Await InsertAsync(conn, tran, cur, effectiveDate, source, movementId, userName)
                Return
            End If

            Dim latest = rows.Last()
            If SameRates(latest, cur) Then Return     ' walang nagbago sa rate (hal. Promote na walang bagong pay cycle)

            Dim eff = effectiveDate.Date
            If eff < latest.EffectiveDate.Date Then
                Throw New InvalidOperationException(
                    $"The effective date ({eff:MM/dd/yyyy}) can't be earlier than the last rate change ({latest.EffectiveDate:MM/dd/yyyy}). " &
                    "Use an effective date on or after it.")
            End If

            If eff = latest.EffectiveDate.Date Then
                Await UpdateValuesAsync(conn, tran, latest.RateHistoryId, cur, source, movementId, userName)
            Else
                Await InsertAsync(conn, tran, cur, eff, source, movementId, userName)
            End If
        End Function

        ''' <summary>
        ''' Earnings tab / Employee import: walang Effective Date. Kung wala pang history = unang row (effective Date Joined);
        ''' kung mayroon na at iba ang rate = itinatama ang HULING row (hindi bagong rate change).
        ''' </summary>
        Public Shared Async Function CorrectLatestAsync(conn As IDbConnection, tran As IDbTransaction, recordId As Integer,
                                                        source As String, userName As String) As Task
            Dim cur = Await conn.QuerySingleOrDefaultAsync(Of RateHistoryRow)(CurrentSql, New With {.RecordId = recordId}, tran)
            If cur Is Nothing Then Return
            cur.RecordId = recordId

            Dim rows = Await LoadForAsync(conn, tran, recordId)
            If rows.Count = 0 Then
                If Not HasAnyRate(cur) Then Return    ' wala pang rate: itatala kapag nilagyan na
                Await InsertAsync(conn, tran, cur, If(cur.EffectiveDate < NoDate, NoDate, cur.EffectiveDate),
                                  source, Nothing, userName)
                Return
            End If

            Dim latest = rows.Last()
            If SameRates(latest, cur) Then Return
            Await UpdateValuesAsync(conn, tran, latest.RateHistoryId, cur, Nothing, Nothing, userName)
        End Function

        ''' <summary>MovementId ng pinakahuling History row ng empleyado (kakasulat lang sa parehong transaction).</summary>
        Public Shared Async Function LastMovementIdAsync(conn As IDbConnection, tran As IDbTransaction, recordId As Integer) As Task(Of Integer?)
            Return Await conn.ExecuteScalarAsync(Of Integer?)(
                "SELECT MAX(MovementId) FROM tblEmployeeMovement WHERE RecordId = @RecordId", New With {.RecordId = recordId}, tran)
        End Function

        Private Shared Function Clip(value As String, max As Integer) As String
            If value Is Nothing Then Return Nothing
            Return If(value.Length > max, value.Substring(0, max), value)
        End Function

    End Class

End Namespace
