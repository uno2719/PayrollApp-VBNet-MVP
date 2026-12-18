' ============================================================
' GlobalShared/Helpers/LeaveCreditRules.vb
' ============================================================
' D23 (Leave L1) - PURE LOGIC ng taunang leave credit at ng balance (walang database, walang UI).
'
' Patakaran (sagot ni Accounting, 2026-12-17/18):
'   * Regular lang ang may leave (Leave Settings > Eligible statuses).
'   * Buong credit tuwing Jan 1 (CREDIT) para sa Regular na sa o bago ang Jan 1 ng taon.
'   * Na-regular sa gitna ng taon: PRORATED sa natitirang buwan ng taong iyon (PRORATE):
'         Entitlement x buwan / 12, naka-round sa ProrateRoundTo (default 0.5 araw, half away from zero).
'         Buwan = Disyembre pababa hanggang buwan ng regularization; KASAMA ang buwan ng regularization
'         kapag ang araw nito ay <= ProrateCountMonthDay (default 15).   [HULA ang 15 at 0.5 - nasa Settings]
'         Hal.: regular Mar 10 -> 10 buwan -> 15 x 10/12 = 12.5 ; regular Mar 20 -> 9 buwan -> 11.25 -> 11.5
'         Kapag naka-off ang Prorate ng bracket: buong Entitlement.
'   * Ilang araw ang credit = bracket ng Leave Rule ayon sa YOS (YosFrom <= YOS < YosTo).
'       - YOS = buong buwan mula sa "Compute Based On" (Date Joined / Date Regularized) hanggang Jan 1
'         (o hanggang regularization date kung PRORATE), / 12, putol sa 2 decimals.
'   * Isa lang ang taunang credit bawat employee + leave type + taon (ulit-ulitin man ang run).
'   * Separated BAGO mag-Jan 1 (o bago ma-regular) = walang credit.
'   * Walang Date Regularization pero Regular = itinuturing na regular mula Date Joined.
'
' Class (hindi Module) - patakaran ng D8.1.
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class LeaveCreditRules

        Private Sub New()
        End Sub

        Private Const DateFmt As String = "MM/dd/yyyy"

        ' ========================================================
        ' MALILIIT NA RULE
        ' ========================================================

        ''' <summary>YOS = buong buwan mula basis hanggang asOf / 12, putol (hindi round) sa 2 decimals. 0 kung walang basis.</summary>
        Public Shared Function YearsOfService(basis As Date?, asOf As Date) As Decimal
            If Not basis.HasValue Then Return 0D
            Dim b = basis.Value.Date
            Dim a = asOf.Date
            If b >= a Then Return 0D
            Dim months = (a.Year - b.Year) * 12 + (a.Month - b.Month)
            If a.Day < b.Day Then months -= 1
            If months <= 0 Then Return 0D
            Return Math.Floor(CDec(months) / 12D * 100D) / 100D
        End Function

        ''' <summary>Bracket kung saan YosFrom &lt;= yos &lt; YosTo (Nothing kung wala).</summary>
        Public Shared Function FindBracket(brackets As IEnumerable(Of LeaveCreditBracket), yos As Decimal) As LeaveCreditBracket
            If brackets Is Nothing Then Return Nothing
            Return brackets.OrderBy(Function(b) b.YosFrom).
                            FirstOrDefault(Function(b) yos >= b.YosFrom AndAlso yos < b.YosTo)
        End Function

        ''' <summary>
        ''' Ilang buwan ng taon ang natitira mula sa regularization (0-12).
        ''' Kasama ang mismong buwan kapag ang araw ay &lt;= countMonthDay (31 = laging kasama, 0 = hindi kailanman).
        ''' </summary>
        Public Shared Function ProrateMonths(regularized As Date, countMonthDay As Integer) As Integer
            Dim months = 12 - regularized.Month
            If regularized.Day <= countMonthDay Then months += 1
            Return Math.Max(0, Math.Min(12, months))
        End Function

        ''' <summary>Round sa pinakamalapit na multiple ng stepValue (half away from zero). stepValue &lt;= 0: 2 decimals.</summary>
        Public Shared Function RoundToStep(value As Decimal, stepValue As Decimal) As Decimal
            If stepValue <= 0D Then Return Math.Round(value, 2, MidpointRounding.AwayFromZero)
            Dim units = Math.Round(value / stepValue, 0, MidpointRounding.AwayFromZero)
            Return Math.Round(units * stepValue, 2, MidpointRounding.AwayFromZero)
        End Function

        ''' <summary>Prorated na credit: entitlement x buwan / 12, naka-round ayon sa settings.</summary>
        Public Shared Function ProratedDays(entitlement As Decimal, months As Integer, roundTo As Decimal) As Decimal
            If months <= 0 OrElse entitlement <= 0D Then Return 0D
            If months >= 12 Then Return entitlement
            Return RoundToStep(entitlement * months / 12D, roundTo)
        End Function

        ''' <summary>Pinakamaagang petsa ng paghihiwalay (Resigned/Retired/Terminated/End of Contract), kapareho ng PayrollEligibilityRules.</summary>
        Public Shared Function SeparationDate(c As LeaveCreditCandidate) As Date?
            Dim result As Date? = Nothing
            For Each d In {c.DateResigned, c.DateRetired, c.DateTerminated, c.DateEndOfContract}
                If d.HasValue AndAlso (Not result.HasValue OrElse d.Value.Date < result.Value) Then result = d.Value.Date
            Next
            Return result
        End Function

        ''' <summary>True kung ang status ay nasa comma-separated na listahan (hindi case-sensitive).</summary>
        Public Shared Function IsEligibleStatus(status As String, eligibleCsv As String) As Boolean
            If String.IsNullOrWhiteSpace(status) OrElse String.IsNullOrWhiteSpace(eligibleCsv) Then Return False
            Return SplitStatuses(eligibleCsv).Any(Function(s) String.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase))
        End Function

        Public Shared Function SplitStatuses(csv As String) As List(Of String)
            If String.IsNullOrWhiteSpace(csv) Then Return New List(Of String)
            Return csv.Split(","c).Select(Function(s) s.Trim()).Where(Function(s) s.Length > 0).
                       Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ''' <summary>Validation ng Leave Settings. Nothing = OK.</summary>
        Public Shared Function ValidateSettings(s As LeaveSettingsModel) As String
            If s Is Nothing Then Return "No settings to save."
            If SplitStatuses(s.EligibleStatuses).Count = 0 Then Return "Select at least one eligible Employee Status."
            If s.ProrateRoundTo < 0D OrElse s.ProrateRoundTo > 1D Then Return "'Round prorated credit to' must be from 0 to 1 day (0 = 2 decimals)."
            If s.ProrateCountMonthDay < 0 OrElse s.ProrateCountMonthDay > 31 Then Return "'Count the regularization month if day is on or before' must be from 0 to 31."
            If Not s.DefaultLeaveGroupId.HasValue Then Return "Select a Default Leave Group (used when an employee has no Leave Group)."
            Return Nothing
        End Function

        ''' <summary>Validation ng manual adjustment. Nothing = OK.</summary>
        Public Shared Function ValidateAdjustment(r As LeaveAdjustRequest) As String
            If r Is Nothing Then Return "Nothing to save."
            If r.RecordId <= 0 Then Return "Select an employee."
            If r.LeaveTypeId <= 0 Then Return "Select a leave type."
            If r.LeaveYear < 2000 OrElse r.LeaveYear > 2100 Then Return "Invalid leave year."
            If r.TxnDate.Year <> r.LeaveYear Then Return $"The date must be within {r.LeaveYear}."
            If r.Days = 0D Then Return "Days can't be zero (use a negative number to deduct)."
            If Math.Abs(r.Days) > 366D Then Return "Days is too large."
            If Math.Round(r.Days, 2) <> r.Days Then Return "Days can have at most 2 decimals."
            If String.IsNullOrWhiteSpace(r.Remarks) Then Return "Remarks are required for an adjustment (reason / reference)."
            Return Nothing
        End Function

        ' ========================================================
        ' YEAR CREDIT PREVIEW
        ' ========================================================

        ''' <summary>
        ''' Bumubuo ng preview ng taunang credit. alreadyCredited = (RecordId, LeaveTypeId) na may CREDIT/PRORATE na sa taon.
        ''' Ang may Action = Post lang ang ipo-post. Isang Skip row bawat employee na hindi pasok (walang leave type),
        ''' at isang row bawat leave type para sa pasok.
        ''' </summary>
        Public Shared Function BuildPreview(candidates As IEnumerable(Of LeaveCreditCandidate),
                                            rules As IEnumerable(Of LeaveCreditRule),
                                            settings As LeaveSettingsModel,
                                            year As Integer,
                                            asOfDate As Date,
                                            alreadyCredited As ISet(Of (RecordId As Integer, LeaveTypeId As Integer))) As List(Of LeaveCreditPreviewRow)

            Dim result As New List(Of LeaveCreditPreviewRow)
            If candidates Is Nothing Then Return result
            Dim s = If(settings, New LeaveSettingsModel())
            Dim ruleList = If(rules, Enumerable.Empty(Of LeaveCreditRule)()).ToList()
            Dim credited = If(alreadyCredited, New HashSet(Of (RecordId As Integer, LeaveTypeId As Integer))())
            Dim jan1 = New Date(year, 1, 1)
            Dim dec31 = New Date(year, 12, 31)

            For Each c In candidates.OrderBy(Function(x) x.EmployeeName).ThenBy(Function(x) x.EmployeeNo)

                Dim skipReason As String = Nothing
                Dim regDate As Date? = If(c.DateRegularization, c.DateJoined)
                Dim sep = SeparationDate(c)
                Dim groupId As Integer? = If(c.LeaveGroupId, s.DefaultLeaveGroupId)

                If Not IsEligibleStatus(c.EmployeeStatus, s.EligibleStatuses) Then
                    skipReason = $"Status is {If(String.IsNullOrWhiteSpace(c.EmployeeStatus), "(blank)", c.EmployeeStatus)} (no leave)"
                ElseIf Not groupId.HasValue Then
                    skipReason = "No Leave Group (and no Default Leave Group in Leave Settings)"
                ElseIf Not regDate.HasValue Then
                    skipReason = "No Date Regularization / Date Joined"
                ElseIf sep.HasValue AndAlso sep.Value < jan1 Then
                    skipReason = $"Separated {sep.Value.ToString(DateFmt)} (before {year})"
                ElseIf regDate.Value.Date > dec31 Then
                    skipReason = $"Regularized {regDate.Value.ToString(DateFmt)} (after {year})"
                ElseIf regDate.Value.Date > asOfDate.Date Then
                    skipReason = $"Regularized {regDate.Value.ToString(DateFmt)} (after the as-of date)"
                ElseIf sep.HasValue AndAlso sep.Value < regDate.Value.Date Then
                    skipReason = $"Separated {sep.Value.ToString(DateFmt)} before regularization"
                End If

                Dim groupRules = If(skipReason Is Nothing,
                                    ruleList.Where(Function(r) r.LeaveGroupId = groupId.Value).OrderBy(Function(r) r.LeaveTypeCode).ToList(),
                                    New List(Of LeaveCreditRule))
                If skipReason Is Nothing AndAlso groupRules.Count = 0 Then
                    skipReason = "Leave Group has no active rule with credit"
                End If

                If skipReason IsNot Nothing Then
                    result.Add(NewRow(c, Nothing, LeaveCreditAction.Skip, skipReason))
                    Continue For
                End If

                Dim isFull = regDate.Value.Date <= jan1

                For Each rule In groupRules
                    If credited.Contains((c.RecordId, rule.LeaveTypeId)) Then
                        result.Add(NewRow(c, rule, LeaveCreditAction.AlreadyCredited, $"Already has a {year} credit"))
                        Continue For
                    End If

                    Dim basis As Date? = If(String.Equals(rule.ComputeBasedOn, LeaveDateBasis.DateRegularized, StringComparison.OrdinalIgnoreCase),
                                            regDate, If(c.DateJoined, regDate))
                    Dim yosAsOf = If(isFull, jan1, regDate.Value.Date)
                    Dim yos = YearsOfService(basis, yosAsOf)
                    Dim bracket = FindBracket(rule.Brackets, yos)

                    If bracket Is Nothing Then
                        result.Add(NewRow(c, rule, LeaveCreditAction.Skip, $"No YOS bracket for {yos:0.00} year(s)", yos))
                        Continue For
                    End If

                    Dim row = NewRow(c, rule, LeaveCreditAction.Post, Nothing, yos)
                    If isFull Then
                        row.EntryType = LeaveEntryType.Credit
                        row.TxnDate = jan1
                        row.Days = bracket.Entitlement
                        row.BasisNote = $"Jan 1 credit, YOS {yos:0.00}"
                    Else
                        row.EntryType = LeaveEntryType.Prorate
                        row.TxnDate = regDate.Value.Date
                        If bracket.Prorate Then
                            Dim months = ProrateMonths(regDate.Value.Date, s.ProrateCountMonthDay)
                            row.Days = ProratedDays(bracket.Entitlement, months, s.ProrateRoundTo)
                            row.BasisNote = $"Regularized {regDate.Value.ToString(DateFmt)}: {bracket.Entitlement:0.##} x {months}/12"
                        Else
                            row.Days = bracket.Entitlement
                            row.BasisNote = $"Regularized {regDate.Value.ToString(DateFmt)}: full (bracket not prorated)"
                        End If
                    End If

                    If row.Days <= 0D Then
                        row.Action = LeaveCreditAction.Skip
                        row.Reason = "0 days"
                    End If
                    result.Add(row)
                Next
            Next

            Return result
        End Function

        Private Shared Function NewRow(c As LeaveCreditCandidate, rule As LeaveCreditRule, action As String, reason As String,
                                       Optional yos As Decimal? = Nothing) As LeaveCreditPreviewRow
            Return New LeaveCreditPreviewRow With {
                .RecordId = c.RecordId,
                .EmployeeNo = c.EmployeeNo,
                .EmployeeName = c.EmployeeName,
                .EmployeeStatus = c.EmployeeStatus,
                .LeaveTypeId = If(rule Is Nothing, CType(Nothing, Integer?), rule.LeaveTypeId),
                .LeaveTypeCode = If(rule Is Nothing, Nothing, rule.LeaveTypeCode),
                .Action = action,
                .Reason = reason,
                .Yos = yos}
        End Function

        ' ========================================================
        ' BALANCES
        ' ========================================================

        ''' <summary>Pinagsasama ang mga linya ng ledger sa isang balance bawat employee + leave type + taon.</summary>
        Public Shared Function SummarizeBalances(ledger As IEnumerable(Of LeaveLedgerRow)) As List(Of LeaveBalanceRow)
            If ledger Is Nothing Then Return New List(Of LeaveBalanceRow)

            Return ledger.GroupBy(Function(l) (l.RecordId, l.LeaveTypeId, l.LeaveYear)).
                Select(Function(g)
                           Dim first = g.First()
                           Dim sumOf = Function(types As String()) g.Where(Function(l) types.Contains(l.EntryType)).Sum(Function(l) l.Days)
                           Return New LeaveBalanceRow With {
                               .RecordId = first.RecordId,
                               .EmployeeNo = first.EmployeeNo,
                               .EmployeeName = first.EmployeeName,
                               .DepartmentName = first.DepartmentName,
                               .EmployeeStatus = first.EmployeeStatus,
                               .LeaveTypeId = first.LeaveTypeId,
                               .LeaveTypeCode = first.LeaveTypeCode,
                               .LeaveYear = first.LeaveYear,
                               .Entitlement = sumOf({LeaveEntryType.Credit, LeaveEntryType.Prorate, LeaveEntryType.Anniversary}),
                               .CarriedForward = sumOf({LeaveEntryType.Opening, LeaveEntryType.CarryOver}),
                               .Adjustments = sumOf({LeaveEntryType.Adjustment}),
                               .Used = -sumOf({LeaveEntryType.Used, LeaveEntryType.Unused}),
                               .YearEnd = -sumOf({LeaveEntryType.Forfeit, LeaveEntryType.CashConversion}),
                               .Remaining = g.Sum(Function(l) l.Days)}
                       End Function).
                OrderBy(Function(b) b.EmployeeName).ThenBy(Function(b) b.EmployeeNo).ThenBy(Function(b) b.LeaveTypeCode).
                ToList()
        End Function

    End Class

End Namespace
