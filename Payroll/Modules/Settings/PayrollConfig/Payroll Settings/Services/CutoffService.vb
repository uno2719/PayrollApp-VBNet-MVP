Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollSettings.Data

Namespace PayrollSettings.Services

    Public Class CutoffService
        Implements ICutoffService

        Private ReadOnly _repository As ICutoffRepository
        Private ReadOnly _payCycleRepository As IPayCycleRepository

        Public Sub New(repository As ICutoffRepository, payCycleRepository As IPayCycleRepository)
            _repository = repository
            _payCycleRepository = payCycleRepository
        End Sub

        Public Function GetAllAsync() As Task(Of List(Of CutoffModel)) Implements ICutoffService.GetAllAsync
            Return _repository.GetAllAsync()
        End Function

        Public Async Function SaveAsync(item As CutoffModel, userName As String) As Task(Of PayrollSettingsSaveResult) Implements ICutoffService.SaveAsync
            If item.CutoffEnd < item.CutoffStart Then
                Return New PayrollSettingsSaveResult With {.Success = False, .ErrorMessage = "Cutoff End date cannot be earlier than Cutoff Start date."}
            End If

            If String.IsNullOrWhiteSpace(item.CycleType) Then
                Return New PayrollSettingsSaveResult With {.Success = False, .ErrorMessage = "Cycle Type is required."}
            End If

            Dim overlaps = Await _repository.OverlapExistsAsync(item.CycleType, item.CutoffStart, item.CutoffEnd, item.CutoffID)
            If overlaps Then
                Return New PayrollSettingsSaveResult With {.Success = False, .ErrorMessage = $"This date range overlaps an existing {item.CycleType} Cutoff."}
            End If

            ' D16.1: pwedeng ilipat ang Pay Date (hal. Friday kapag weekend/holiday), pero sa PAREHONG pay month lang.
            ' Ang buwan ng Pay Date ang basehan ng SSS/PhilHealth/Pag-IBIG, tax at 13th month ng cutoff.
            If item.PayDate.HasValue Then
                Dim cycle = Await _payCycleRepository.GetByTypeAsync(item.CycleType)
                Dim regular = LoanDueRules.RegularPayDate(item, cycle)
                If item.PayDate.Value.Year <> regular.Year OrElse item.PayDate.Value.Month <> regular.Month Then
                    Return New PayrollSettingsSaveResult With {.Success = False, .ErrorMessage =
                        $"Pay Date must stay in {regular:MMMM yyyy} (regular payday: {regular:MM/dd/yyyy})." & Environment.NewLine &
                        "Contributions, tax and 13th month use the month of the Pay Date."}
                End If
            End If

            ' Manual na pagpalit ng status: Draft <-> Closed lang. Ang Processed/Posted ay itinatakda ng payroll processing.
            If item.CutoffID <> 0 Then
                Dim existing = (Await _repository.GetAllAsync()).FirstOrDefault(Function(x) x.CutoffID = item.CutoffID)
                If existing IsNot Nothing AndAlso existing.Status <> item.Status Then
                    Dim manual = {CutoffStatus.Draft, CutoffStatus.Closed}
                    If Not (manual.Contains(existing.Status) AndAlso manual.Contains(item.Status)) Then
                        Return New PayrollSettingsSaveResult With {.Success = False, .ErrorMessage = "Status can only be switched manually between Draft and Closed. Processed and Posted are set by payroll processing."}
                    End If
                End If
            End If

            ' Bagong cutoff na walang PeriodInMonth (hal. manual na dagdag): hanapin ayon sa pagkakasunod sa pay month.
            If item.CutoffID = 0 AndAlso Not item.PeriodInMonth.HasValue Then
                item.PeriodInMonth = Await DerivePeriodInMonthAsync(item)
            End If

            If item.CutoffID = 0 Then
                Await _repository.InsertAsync(item, userName)
            Else
                Await _repository.UpdateAsync(item, userName)
            End If

            Return New PayrollSettingsSaveResult With {.Success = True}
        End Function

        Public Async Function GetActiveCycleTypesAsync() As Task(Of List(Of String)) _
            Implements ICutoffService.GetActiveCycleTypesAsync

            Dim cycles = Await _payCycleRepository.GetAllAsync()
            Return cycles.Where(Function(c) c.IsActive).Select(Function(c) c.PayCycleType).ToList()
        End Function

        Public Async Function GetPatternDescriptionAsync(cycleType As String) As Task(Of String) _
            Implements ICutoffService.GetPatternDescriptionAsync

            Dim cycle = Await _payCycleRepository.GetByTypeAsync(cycleType)
            If cycle Is Nothing OrElse cycle.Periods.Count = 0 Then Return ""
            Return PayCyclePatternHelper.Describe(cycle.Periods)
        End Function

        Public Async Function PreviewForYearAsync(cycleType As String, year As Integer) As Task(Of List(Of CutoffPreviewRow)) _
            Implements ICutoffService.PreviewForYearAsync

            Dim periods = Await BuildPeriodsForYearAsync(cycleType, year)
            Dim rows As New List(Of CutoffPreviewRow)()

            For i = 0 To periods.Count - 1
                Dim p = periods(i)
                Dim exists = Await _repository.OverlapExistsAsync(p.CycleType, p.CutoffStart, p.CutoffEnd, 0)
                rows.Add(New CutoffPreviewRow With {
                    .PeriodNo = i + 1,
                    .Label = p.CutoffLabel,
                    .CutoffStart = p.CutoffStart,
                    .CutoffEnd = p.CutoffEnd,
                    .PayDate = p.PayDate,
                    .AlreadyExists = exists
                })
            Next

            Return rows
        End Function

        Public Function CountClosableAsync(beforeDate As Date) As Task(Of Integer) _
            Implements ICutoffService.CountClosableAsync
            Return _repository.CountDraftEndingBeforeAsync(beforeDate)
        End Function

        Public Function CloseOlderAsync(beforeDate As Date, userName As String) As Task(Of Integer) _
            Implements ICutoffService.CloseOlderAsync
            Return _repository.CloseDraftEndingBeforeAsync(beforeDate, userName)
        End Function

        Public Async Function GenerateForYearAsync(cycleType As String, year As Integer, userName As String) As Task(Of Integer) _
            Implements ICutoffService.GenerateForYearAsync

            Dim periods = Await BuildPeriodsForYearAsync(cycleType, year)
            Return Await _repository.BulkInsertAsync(periods, userName)
        End Function

        ' ========================================================
        ' Ang pattern ng pay cycle (Pay Cycle Settings) ang pinagmumulan ng
        ' lahat ng petsa: From/To/Pay day ng bawat period, naka-anchor sa
        ' pay month. Ang CutoffYear ay ayon sa PAY DATE ng period.
        ' ========================================================
        Private Async Function BuildPeriodsForYearAsync(cycleType As String, year As Integer) As Task(Of List(Of CutoffModel))
            If String.IsNullOrWhiteSpace(cycleType) Then
                Throw New PayrollCutoffGenerateException("Select a pay cycle first.")
            End If

            Dim cycle = Await _payCycleRepository.GetByTypeAsync(cycleType)
            If cycle Is Nothing Then
                Throw New PayrollCutoffGenerateException($"Pay cycle '{cycleType}' is not set up in Pay Cycle Settings.")
            End If

            If Not cycle.IsActive Then
                Throw New PayrollCutoffGenerateException($"Pay cycle '{cycleType}' is inactive. Activate it in Pay Cycle Settings first.")
            End If

            If cycle.Periods.Count > 0 Then
                Dim problem = PayCyclePatternHelper.Validate(cycle.Periods)
                If problem IsNot Nothing Then
                    Throw New PayrollCutoffGenerateException($"The {cycleType} cutoff pattern needs fixing: {problem}")
                End If

                Return PayCyclePatternHelper.BuildForYear(cycle.Periods, year) _
                    .Select(Function(p) NewPeriod(cycleType, year, p.CutoffStart, p.CutoffEnd, p.PayDate, p.PatternRowNo)) _
                    .ToList()
            End If

            ' Weekly: every-7-days (hindi day-of-month), kaya walang pattern - lumang calendar-week generator.
            If String.Equals(cycleType, PayCycleService.WeeklyCycle, StringComparison.OrdinalIgnoreCase) Then
                Return BuildWeeklyPeriods(cycleType, year)
            End If

            Throw New PayrollCutoffGenerateException(
                $"'{cycleType}' has no cutoff pattern yet. Add its periods in Pay Cycle Settings first.")
        End Function

        Private Function BuildWeeklyPeriods(cycleType As String, year As Integer) As List(Of CutoffModel)
            Dim periods As New List(Of CutoffModel)
            Dim cursor = New Date(year, 1, 1)
            Dim weekOfMonth As New Dictionary(Of Integer, Integer)()   ' buwan -> ilang linggo na (W1, W2, ...)

            While cursor.Year <= year
                Dim weekEnd = cursor.AddDays(6)
                If cursor.Year <> year AndAlso weekEnd.Year <> year Then Exit While

                weekOfMonth(cursor.Month) = If(weekOfMonth.ContainsKey(cursor.Month), weekOfMonth(cursor.Month), 0) + 1
                periods.Add(NewPeriod(cycleType, year, cursor, weekEnd, Nothing, weekOfMonth(cursor.Month)))
                cursor = weekEnd.AddDays(1)
                If cursor.Year > year Then Exit While
            End While

            Return periods
        End Function

        ''' <summary>
        ''' Kapareho ng backfill sa SQL: 1 + bilang ng cutoff ng parehong pay cycle at pay month na nauuna ang simula.
        ''' Ang pay month ay buwan ng PayDate (kung wala, buwan ng CutoffStart).
        ''' </summary>
        Private Async Function DerivePeriodInMonthAsync(item As CutoffModel) As Task(Of Integer)
            Dim anchor = If(item.PayDate, item.CutoffStart)
            Dim all = Await _repository.GetAllAsync()

            Dim earlier = all.Where(Function(c) c.CutoffID <> item.CutoffID AndAlso
                                                String.Equals(c.CycleType, item.CycleType, StringComparison.OrdinalIgnoreCase) AndAlso
                                                If(c.PayDate, c.CutoffStart).Year = anchor.Year AndAlso
                                                If(c.PayDate, c.CutoffStart).Month = anchor.Month AndAlso
                                                c.CutoffStart < item.CutoffStart).Count()
            Return earlier + 1
        End Function

        Private Function NewPeriod(cycleType As String, year As Integer, start As Date, [end] As Date, payDate As Date?, periodInMonth As Integer) As CutoffModel
            Return New CutoffModel With {
                .CycleType = cycleType,
                .CutoffYear = year,
                .CutoffStart = start,
                .CutoffEnd = [end],
                .PayDate = payDate,
                .CutoffLabel = PayCyclePatternHelper.CutoffLabel(cycleType, periodInMonth, If(payDate, start)),
                .PeriodInMonth = periodInMonth,
                .Status = CutoffStatus.Draft
            }
        End Function

    End Class

    Public Class PayrollCutoffGenerateException
        Inherits Exception
        Public Sub New(message As String)
            MyBase.New(message)
        End Sub
    End Class

End Namespace
