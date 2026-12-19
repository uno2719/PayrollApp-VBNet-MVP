' ============================================================
' GlobalShared/Helpers/LeaveApplicationRules.vb
' ============================================================
' D24 (Leave L2) - PURE LOGIC ng leave application (walang database, walang UI). May xUnit: LeaveApplicationTests.
'
' Patakaran (sagot ni Accounting / Uno, 2026-12-18/19):
'   * Isang application = isang leave type, isang taon (Dec -> Jan ay dalawang application).
'   * Bawat petsa ay may row: WHOLE (1 araw) / AM / PM (0.5). Ang rest day (rotating) at holiday ay HINDI
'     binibilang: auto-uncheck ang holiday (Leave holiday calendar), manual uncheck ang rest day.
'   * Paid vs LWOP (ComputeSplit):
'       - Unpaid na leave type (hal. UL) o "Without Pay" sa Leave Form ........ LWOP lahat.
'       - Kung hindi: PAID hanggang maubos ang Available (sunod-sunod ayon sa petsa, AM bago PM);
'         ang kulang ay LWOP kapag naka-ON ang Auto-split LWOP, kung OFF ay hindi pwedeng i-approve.
'       - Available = Remaining (ledger) + (Revise: PaidDays ng luma) - PaidDays ng ibang PENDING.
'       - Non-Regular / walang credit = 0 available -> LWOP lahat.
'   * Overlap: bawal ang parehong petsa sa ibang PENDING/APPROVED na application ng parehong employee,
'     maliban kung AM vs PM (magkaibang kalahati).
'   * Reason: required kapag natanggap na ang Leave Form. "Form pending" = bawas na pero hinihintay pa ang form.
'
' Class (hindi Module) - patakaran ng D8.1.
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class LeaveApplicationRules

        Private Sub New()
        End Sub

        ''' <summary>Pinakamahabang leave (petsa mula-hanggang) sa isang application. Pananggalang sa typo ng taon/buwan.</summary>
        Public Const MaxSpanDays As Integer = 120
        Public Const ReasonMaxLength As Integer = 300
        Public Const FormApprovedByMaxLength As Integer = 100

        ' ========================================================
        ' MALILIIT NA RULE
        ' ========================================================

        ''' <summary>1 para sa WHOLE, 0.5 para sa AM/PM.</summary>
        Public Shared Function PortionDays(portion As String) As Decimal
            If String.Equals(portion, LeaveDayPortion.AM, StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(portion, LeaveDayPortion.PM, StringComparison.OrdinalIgnoreCase) Then Return 0.5D
            Return 1D
        End Function

        ''' <summary>Nagbabanggaan ba ang dalawang bahagi ng parehong araw? (WHOLE vs kahit ano, o parehong AM/PM.)</summary>
        Public Shared Function PortionsConflict(a As String, b As String) As Boolean
            If String.Equals(a, LeaveDayPortion.Whole, StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(b, LeaveDayPortion.Whole, StringComparison.OrdinalIgnoreCase) Then Return True
            Return String.Equals(a, b, StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>Pangalan ng holiday/s sa petsang ito (aktibo lang), o Nothing kung hindi holiday.</summary>
        Public Shared Function HolidayNames(day As Date, holidays As IEnumerable(Of LeaveHolidayModel)) As String
            If holidays Is Nothing Then Return Nothing
            Dim d = day.Date
            Dim names = holidays.Where(Function(h) h.IsActive AndAlso IsHolidayOn(h, d)).
                                 Select(Function(h) h.HolidayName).
                                 Where(Function(n) Not String.IsNullOrWhiteSpace(n)).
                                 Distinct().ToList()
            If names.Count = 0 Then Return Nothing
            Return String.Join(" / ", names)
        End Function

        Public Shared Function IsHolidayOn(h As LeaveHolidayModel, day As Date) As Boolean
            If h Is Nothing Then Return False
            If h.IsRecurring Then
                Return h.HolidayMonth.HasValue AndAlso h.HolidayDay.HasValue AndAlso
                       day.Month = h.HolidayMonth.Value AndAlso day.Day = h.HolidayDay.Value
            End If
            Return h.HolidayDate.HasValue AndAlso h.HolidayDate.Value.Date = day.Date
        End Function

        ''' <summary>"Dec 28, 2026", "Dec 28 - 29, 2026", "Nov 30 - Dec 2, 2026".</summary>
        Public Shared Function DescribeDates(dateFrom As Date, dateTo As Date) As String
            If dateFrom = Date.MinValue Then Return String.Empty
            Dim inv = Globalization.CultureInfo.InvariantCulture
            If dateTo.Date <= dateFrom.Date Then Return dateFrom.ToString("MMM d, yyyy", inv)
            If dateFrom.Year <> dateTo.Year Then
                Return dateFrom.ToString("MMM d, yyyy", inv) & " - " & dateTo.ToString("MMM d, yyyy", inv)
            End If
            If dateFrom.Month = dateTo.Month Then
                Return dateFrom.ToString("MMM d", inv) & " - " & dateTo.ToString("%d", inv) & ", " & dateTo.ToString("yyyy", inv)
            End If
            Return dateFrom.ToString("MMM d", inv) & " - " & dateTo.ToString("MMM d, yyyy", inv)
        End Function

        ''' <summary>LA-2026-00001.</summary>
        Public Shared Function FormatAppNo(year As Integer, sequence As Integer) As String
            Return $"LA-{year}-{sequence:00000}"
        End Function

        ' ---- anong aksyon ang pwede sa bawat status ----
        Public Shared Function CanEditPending(app As LeaveApplicationRow) As Boolean
            Return app IsNot Nothing AndAlso app.Status = LeaveAppStatus.Pending
        End Function

        Public Shared Function CanRevise(app As LeaveApplicationRow) As Boolean
            Return app IsNot Nothing AndAlso app.Status = LeaveAppStatus.Approved
        End Function

        Public Shared Function CanApprove(app As LeaveApplicationRow) As Boolean
            Return app IsNot Nothing AndAlso app.Status = LeaveAppStatus.Pending
        End Function

        Public Shared Function CanReject(app As LeaveApplicationRow) As Boolean
            Return app IsNot Nothing AndAlso app.Status = LeaveAppStatus.Pending
        End Function

        Public Shared Function CanCancel(app As LeaveApplicationRow) As Boolean
            Return app IsNot Nothing AndAlso LeaveAppStatus.Active.Contains(app.Status)
        End Function

        Public Shared Function CanMarkFormReceived(app As LeaveApplicationRow) As Boolean
            Return app IsNot Nothing AndAlso Not app.FormReceived AndAlso LeaveAppStatus.Active.Contains(app.Status)
        End Function

        ' ========================================================
        ' PER-DATE ROWS
        ' ========================================================

        ''' <summary>
        ''' Isang row bawat petsa mula dateFrom hanggang dateTo.
        '''   - Ang petsang nasa "previous" (dating laman ng grid) ay kinokopya (para hindi mawala ang uncheck / AM-PM
        '''     ni user kapag binago lang ang dulo ng range).
        '''   - Bagong petsa na holiday = hindi binibilang, Note = "Holiday: ...".
        '''   - Bagong petsa na hindi holiday = binibilang, Portion = defaultPortion.
        ''' Walang row (empty) kapag dateTo &lt; dateFrom o lampas sa MaxSpanDays.
        ''' </summary>
        Public Shared Function BuildDays(dateFrom As Date, dateTo As Date, defaultPortion As String,
                                         holidays As IEnumerable(Of LeaveHolidayModel),
                                         Optional previous As IEnumerable(Of LeaveApplicationDay) = Nothing) As List(Of LeaveApplicationDay)
            Dim result As New List(Of LeaveApplicationDay)
            Dim f = dateFrom.Date
            Dim t = dateTo.Date
            If t < f OrElse (t - f).TotalDays + 1 > MaxSpanDays Then Return result

            Dim portion = If(LeaveDayPortion.All.Contains(defaultPortion), defaultPortion, LeaveDayPortion.Whole)
            Dim prev = If(previous, Enumerable.Empty(Of LeaveApplicationDay)()).
                       GroupBy(Function(p) p.LeaveDate.Date).
                       ToDictionary(Function(g) g.Key, Function(g) g.First())

            Dim d = f
            While d <= t
                Dim old As LeaveApplicationDay = Nothing
                If prev.TryGetValue(d, old) Then
                    Dim copy = old.Clone()
                    copy.DayId = 0
                    result.Add(copy)
                Else
                    Dim names = HolidayNames(d, holidays)
                    result.Add(New LeaveApplicationDay With {
                        .LeaveDate = d,
                        .Portion = portion,
                        .IsCounted = names Is Nothing,
                        .Note = If(names Is Nothing, Nothing, "Holiday: " & names)})
                End If
                d = d.AddDays(1)
            End While
            Return result
        End Function

        ''' <summary>Kabuuang binibilang na araw.</summary>
        Public Shared Function CountedDays(days As IEnumerable(Of LeaveApplicationDay)) As Decimal
            If days Is Nothing Then Return 0D
            Return days.Where(Function(x) x.IsCounted).Sum(Function(x) x.Days)
        End Function

        ''' <summary>AM bago PM bago WHOLE sa parehong petsa (para sa pagkakasunod ng paid).</summary>
        Private Shared Function PortionOrder(portion As String) As Integer
            Select Case portion
                Case LeaveDayPortion.AM : Return 0
                Case LeaveDayPortion.PM : Return 1
                Case Else : Return 2
            End Select
        End Function

        ' ========================================================
        ' PAID / LWOP
        ' ========================================================

        ''' <summary>
        ''' Hinahati ang bawat binibilang na araw sa PaidDays at LwopDays (BINABAGO ang mga row) at ibinabalik ang buod.
        ''' Ang hindi binibilang na araw ay 0 / 0.
        ''' </summary>
        Public Shared Function ComputeSplit(days As IEnumerable(Of LeaveApplicationDay), available As Decimal,
                                            isPaidType As Boolean, withPay As Boolean, autoSplitLwop As Boolean) As LeaveSplitResult
            Dim list = If(days, Enumerable.Empty(Of LeaveApplicationDay)()).ToList()
            For Each x In list
                x.PaidDays = 0D
                x.LwopDays = 0D
            Next

            Dim counted = list.Where(Function(x) x.IsCounted).
                               OrderBy(Function(x) x.LeaveDate).ThenBy(Function(x) PortionOrder(x.Portion)).ToList()
            Dim r As New LeaveSplitResult With {.TotalDays = counted.Sum(Function(x) x.Days)}

            If Not isPaidType OrElse Not withPay Then
                For Each x In counted
                    x.LwopDays = x.Days
                Next
                r.LwopDays = r.TotalDays
                r.Message = If(Not isPaidType, "Unpaid leave type: all days are LWOP.", "Without Pay on the Leave Form: all days are LWOP.")
                Return r
            End If

            Dim left = Math.Max(0D, available)
            For Each x In counted
                Dim paid = Math.Min(left, x.Days)
                x.PaidDays = paid
                x.LwopDays = x.Days - paid
                left -= paid
            Next

            r.PaidDays = counted.Sum(Function(x) x.PaidDays)
            r.LwopDays = counted.Sum(Function(x) x.LwopDays)
            r.ShortDays = r.LwopDays

            If r.ShortDays > 0D Then
                If autoSplitLwop Then
                    r.Message = $"Only {Math.Max(0D, available):0.##} day(s) available: {r.ShortDays:0.##} day(s) will be LWOP."
                Else
                    r.Blocked = True
                    r.Message = $"Not enough balance: {Math.Max(0D, available):0.##} day(s) available, {r.TotalDays:0.##} filed. " &
                                "Auto-split LWOP is off (Leave > Settings), so this can't be approved. File the extra days as Unpaid Leave."
                End If
            End If
            Return r
        End Function

        ' ========================================================
        ' OVERLAP
        ' ========================================================

        ''' <summary>
        ''' Mensahe ng unang banggaan sa ibang buhay na application (PENDING/APPROVED) ng parehong employee, o Nothing.
        ''' Ang "existing" ay dapat HINDI na kasama ang application na ine-edit / rine-revise.
        ''' </summary>
        Public Shared Function FindOverlap(newDays As IEnumerable(Of LeaveApplicationDay),
                                           existing As IEnumerable(Of LeaveExistingDay)) As String
            If newDays Is Nothing OrElse existing Is Nothing Then Return Nothing
            Dim active = existing.Where(Function(e) LeaveAppStatus.Active.Contains(e.Status)).ToList()
            For Each n In newDays.Where(Function(x) x.IsCounted).OrderBy(Function(x) x.LeaveDate)
                Dim hit = active.FirstOrDefault(Function(e) e.LeaveDate.Date = n.LeaveDate.Date AndAlso PortionsConflict(e.Portion, n.Portion))
                If hit IsNot Nothing Then
                    Return $"{n.LeaveDate:MMM d, yyyy} ({PortionText(n.Portion)}) is already filed in {hit.AppNo} " &
                           $"({hit.Status}, {PortionText(hit.Portion)}). Cancel or revise that application first, or uncheck the date."
                End If
            Next
            Return Nothing
        End Function

        Public Shared Function PortionText(portion As String) As String
            Select Case portion
                Case LeaveDayPortion.AM : Return "AM half"
                Case LeaveDayPortion.PM : Return "PM half"
                Case Else : Return "whole day"
            End Select
        End Function

        ' ========================================================
        ' VALIDATION
        ' ========================================================

        ''' <summary>Mali sa laman ng application (Nothing = OK). Hindi kasama ang balance at overlap (kailangan ng DB).</summary>
        Public Shared Function ValidateInput(i As LeaveApplicationInput) As String
            If i Is Nothing Then Return "Nothing to save."
            If i.RecordId <= 0 Then Return "Select the employee."
            If i.LeaveTypeId <= 0 Then Return "Select the leave type."
            If i.DateFrom = Date.MinValue OrElse i.DateTo = Date.MinValue Then Return "Enter the leave dates (From and To)."
            If i.DateTo.Date < i.DateFrom.Date Then Return "The 'To' date can't be earlier than the 'From' date."
            If i.DateFrom.Year <> i.DateTo.Year Then
                Return $"A leave can't cross the year: file Dec {i.DateFrom.Year} and Jan {i.DateTo.Year} as two applications " &
                       "(each year has its own balance)."
            End If
            If (i.DateTo.Date - i.DateFrom.Date).TotalDays + 1 > MaxSpanDays Then
                Return $"The leave is longer than {MaxSpanDays} calendar days. Please check the dates."
            End If
            If i.DateFiled = Date.MinValue Then Return "Enter the date filed (the date on the Leave Form)."
            If i.DateFiled.Year < 2000 OrElse i.DateFiled.Year > 2100 Then Return "Invalid date filed."

            If i.Days Is Nothing OrElse i.Days.Count = 0 Then Return "There are no dates. Check the From and To dates."
            Dim expected = CInt((i.DateTo.Date - i.DateFrom.Date).TotalDays) + 1
            Dim distinctDates = i.Days.Select(Function(x) x.LeaveDate.Date).Distinct().ToList()
            If i.Days.Count <> expected OrElse distinctDates.Count <> expected OrElse
               distinctDates.Min() <> i.DateFrom.Date OrElse distinctDates.Max() <> i.DateTo.Date Then
                Return "The date list doesn't match the From and To dates. Change a date again to rebuild the list."
            End If
            If i.Days.Any(Function(x) Not LeaveDayPortion.All.Contains(x.Portion)) Then Return "Each date must be Whole day, AM or PM."
            If CountedDays(i.Days) <= 0D Then Return "No leave day is counted (all dates are unchecked)."

            Dim reason = If(i.Reason, "").Trim()
            If i.FormReceived AndAlso reason.Length = 0 Then
                Return "Reason is required (copy it from the Leave Form). If the form hasn't arrived yet, tick 'Form pending'."
            End If
            If reason.Length > ReasonMaxLength Then Return $"Reason is too long (max {ReasonMaxLength} characters)."
            If If(i.FormApprovedBy, "").Trim().Length > FormApprovedByMaxLength Then
                Return $"'Approved by' is too long (max {FormApprovedByMaxLength} characters)."
            End If
            Return Nothing
        End Function

        ''' <summary>Reject / Cancel / Form received: kailangan ng reason.</summary>
        Public Shared Function ValidateReason(reason As String, what As String) As String
            Dim r = If(reason, "").Trim()
            If r.Length = 0 Then Return $"Enter the reason for the {what}."
            If r.Length > ReasonMaxLength Then Return $"Reason is too long (max {ReasonMaxLength} characters)."
            Return Nothing
        End Function

        Public Shared Function ValidateHoliday(h As LeaveHolidayModel) As String
            If h Is Nothing Then Return "Nothing to save."
            If String.IsNullOrWhiteSpace(h.HolidayName) Then Return "Name is required."
            If h.HolidayName.Trim().Length > 100 Then Return "Name is too long (max 100 characters)."
            If Not LeaveHolidayType.All.Contains(h.HolidayType) Then Return "Select the holiday type (Regular or Special)."
            If h.IsRecurring Then
                If Not h.HolidayMonth.HasValue OrElse h.HolidayMonth.Value < 1 OrElse h.HolidayMonth.Value > 12 Then Return "Select the month."
                If Not h.HolidayDay.HasValue OrElse h.HolidayDay.Value < 1 OrElse
                   h.HolidayDay.Value > Date.DaysInMonth(2000, h.HolidayMonth.Value) Then Return "Invalid day for that month."
            Else
                If Not h.HolidayDate.HasValue Then Return "Enter the date."
                If h.HolidayDate.Value.Year < 2000 OrElse h.HolidayDate.Value.Year > 2100 Then Return "Invalid date."
            End If
            Return Nothing
        End Function

        ' ========================================================
        ' BALANCES
        ' ========================================================

        ''' <summary>Nilalagay ang PaidDays ng PENDING applications sa Pending column (Available = Remaining - Pending).</summary>
        Public Shared Sub ApplyPending(balances As IEnumerable(Of LeaveBalanceRow), pending As IEnumerable(Of LeavePendingRow))
            If balances Is Nothing Then Return
            Dim map = If(pending, Enumerable.Empty(Of LeavePendingRow)()).
                      GroupBy(Function(p) (p.RecordId, p.LeaveTypeId)).
                      ToDictionary(Function(g) g.Key, Function(g) g.Sum(Function(p) p.PaidDays))
            For Each b In balances
                Dim v As Decimal
                b.Pending = If(map.TryGetValue((b.RecordId, b.LeaveTypeId), v), v, 0D)
            Next
        End Sub

        ''' <summary>Remarks ng USE/UNUSE sa ledger. Hal. "LA-2026-00001 Dec 28 - 29, 2026 - Christmas Vacation".</summary>
        Public Shared Function LedgerRemarks(appNo As String, dateFrom As Date, dateTo As Date, reason As String) As String
            Dim text = $"{appNo} {DescribeDates(dateFrom, dateTo)}"
            If Not String.IsNullOrWhiteSpace(reason) Then text &= " - " & reason.Trim()
            If text.Length > 300 Then text = text.Substring(0, 300)
            Return text
        End Function

    End Class

End Namespace
