' ============================================================
' Payroll.Tests/LeaveCreditTests.vb - Delivery 23: Leave L1 (year credit, proration, balances)
' ============================================================
' Default settings: Eligible = Regular, Default Leave Group = 1, round 0.5, kasama ang buwan kung araw <= 15.
' Rule: group 1, VL at SL, 0-99 YOS = 15 days, Prorate = on.
'   Regular bago mag-2027                 -> CREDIT 15 (TxnDate Jan 1, 2027)
'   Regular Mar 10, 2027                  -> PRORATE 15 x 10/12 = 12.5
'   Regular Mar 20, 2027                  -> PRORATE 15 x 9/12 = 11.25 -> 11.5
'   Probationary / Separated 2026 / walang petsa -> Skip
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Xunit

Public Class LeaveCreditTests

    Private Const Y As Integer = 2027

    Private Shared Function Settings() As LeaveSettingsModel
        Return New LeaveSettingsModel With {.DefaultLeaveGroupId = 1, .EligibleStatuses = "Regular",
                                            .ProrateRoundTo = 0.5D, .ProrateCountMonthDay = 15}
    End Function

    Private Shared Function Rule(typeId As Integer, code As String, Optional prorate As Boolean = True,
                                 Optional basis As String = "Date Joined") As LeaveCreditRule
        Dim r As New LeaveCreditRule With {.LeaveRuleId = typeId, .LeaveGroupId = 1, .LeaveTypeId = typeId,
                                           .LeaveTypeCode = code, .ComputeBasedOn = basis}
        r.Brackets.Add(New LeaveCreditBracket With {.YosFrom = 0D, .YosTo = 99D, .Entitlement = 15D, .Prorate = prorate})
        Return r
    End Function

    Private Shared Function Rules() As List(Of LeaveCreditRule)
        Return New List(Of LeaveCreditRule) From {Rule(1, "VL"), Rule(2, "SL")}
    End Function

    Private Shared Function Emp(id As Integer, Optional status As String = "Regular",
                                Optional joined As Date? = Nothing, Optional regularized As Date? = Nothing) As LeaveCreditCandidate
        Return New LeaveCreditCandidate With {.RecordId = id, .EmployeeNo = "T" & id.ToString("000"),
                                              .EmployeeName = "Test, Employee " & id, .EmployeeStatus = status,
                                              .DateJoined = If(joined, New Date(2020, 6, 1)),
                                              .DateRegularization = regularized}
    End Function

    Private Shared Function Run(candidates As List(Of LeaveCreditCandidate),
                                Optional asOf As Date? = Nothing,
                                Optional credited As HashSet(Of (RecordId As Integer, LeaveTypeId As Integer)) = Nothing,
                                Optional rulesOverride As List(Of LeaveCreditRule) = Nothing,
                                Optional settingsOverride As LeaveSettingsModel = Nothing) As List(Of LeaveCreditPreviewRow)
        Return LeaveCreditRules.BuildPreview(candidates, If(rulesOverride, Rules()), If(settingsOverride, Settings()), Y,
                                             If(asOf, New Date(Y, 12, 31)), credited)
    End Function

    ' ---------------- maliliit na rule ----------------

    <Fact>
    Public Sub YearsOfService_CountsFullMonths()
        Assert.Equal(5D, LeaveCreditRules.YearsOfService(New Date(2022, 1, 1), New Date(2027, 1, 1)))
        Assert.Equal(4.91D, LeaveCreditRules.YearsOfService(New Date(2022, 1, 15), New Date(2027, 1, 1)))   ' 59 buwan
        Assert.Equal(0.5D, LeaveCreditRules.YearsOfService(New Date(2026, 7, 1), New Date(2027, 1, 1)))
        Assert.Equal(0D, LeaveCreditRules.YearsOfService(Nothing, New Date(2027, 1, 1)))
        Assert.Equal(0D, LeaveCreditRules.YearsOfService(New Date(2027, 3, 1), New Date(2027, 1, 1)))
    End Sub

    <Fact>
    Public Sub FindBracket_FromInclusive_ToExclusive()
        Dim b = New List(Of LeaveCreditBracket) From {
            New LeaveCreditBracket With {.YosFrom = 5D, .YosTo = 99D, .Entitlement = 17D},
            New LeaveCreditBracket With {.YosFrom = 0D, .YosTo = 5D, .Entitlement = 15D}}
        Assert.Equal(15D, LeaveCreditRules.FindBracket(b, 4.99D).Entitlement)
        Assert.Equal(17D, LeaveCreditRules.FindBracket(b, 5D).Entitlement)
        Assert.Null(LeaveCreditRules.FindBracket(b, 99D))
    End Sub

    <Fact>
    Public Sub ProrateMonths_CountsRegularizationMonth_UpToDay15()
        Assert.Equal(10, LeaveCreditRules.ProrateMonths(New Date(Y, 3, 10), 15))
        Assert.Equal(10, LeaveCreditRules.ProrateMonths(New Date(Y, 3, 15), 15))
        Assert.Equal(9, LeaveCreditRules.ProrateMonths(New Date(Y, 3, 16), 15))
        Assert.Equal(12, LeaveCreditRules.ProrateMonths(New Date(Y, 1, 2), 15))
        Assert.Equal(1, LeaveCreditRules.ProrateMonths(New Date(Y, 12, 1), 15))
        Assert.Equal(0, LeaveCreditRules.ProrateMonths(New Date(Y, 12, 20), 15))
        Assert.Equal(1, LeaveCreditRules.ProrateMonths(New Date(Y, 12, 31), 31))   ' 31 = laging kasama
        Assert.Equal(9, LeaveCreditRules.ProrateMonths(New Date(Y, 3, 1), 0))      ' 0 = hindi kailanman kasama
    End Sub

    <Fact>
    Public Sub ProratedDays_RoundsToHalfDay()
        Assert.Equal(12.5D, LeaveCreditRules.ProratedDays(15D, 10, 0.5D))
        Assert.Equal(11.5D, LeaveCreditRules.ProratedDays(15D, 9, 0.5D))     ' 11.25 -> 11.5 (half away from zero)
        Assert.Equal(1.5D, LeaveCreditRules.ProratedDays(15D, 1, 0.5D))      ' 1.25 -> 1.5
        Assert.Equal(11.25D, LeaveCreditRules.ProratedDays(15D, 9, 0D))      ' 0 = 2 decimals
        Assert.Equal(11D, LeaveCreditRules.ProratedDays(15D, 9, 1D))         ' 11.25 -> 11
        Assert.Equal(15D, LeaveCreditRules.ProratedDays(15D, 12, 0.5D))
        Assert.Equal(0D, LeaveCreditRules.ProratedDays(15D, 0, 0.5D))
    End Sub

    <Fact>
    Public Sub IsEligibleStatus_CaseInsensitiveList()
        Assert.True(LeaveCreditRules.IsEligibleStatus("Regular", "Regular"))
        Assert.True(LeaveCreditRules.IsEligibleStatus(" regular ", "Probationary, Regular"))
        Assert.False(LeaveCreditRules.IsEligibleStatus("Probationary", "Regular"))
        Assert.False(LeaveCreditRules.IsEligibleStatus(Nothing, "Regular"))
    End Sub

    ' ---------------- preview ----------------

    <Fact>
    Public Sub Preview_RegularBeforeYear_GetsFullJan1Credit_PerLeaveType()
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {Emp(1, regularized:=New Date(2021, 1, 1))})
        Assert.Equal(2, rows.Count)
        Assert.All(rows, Sub(r)
                             Assert.Equal(LeaveCreditAction.Post, r.Action)
                             Assert.Equal(LeaveEntryType.Credit, r.EntryType)
                             Assert.Equal(15D, r.Days)
                             Assert.Equal(New Date(Y, 1, 1), r.TxnDate.Value)
                         End Sub)
        Assert.Equal({"SL", "VL"}, rows.Select(Function(r) r.LeaveTypeCode).ToArray())
    End Sub

    <Fact>
    Public Sub Preview_RegularizedOnJan1_IsFullCredit()
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {Emp(1, regularized:=New Date(Y, 1, 1))})
        Assert.All(rows, Sub(r) Assert.Equal(LeaveEntryType.Credit, r.EntryType))
    End Sub

    <Fact>
    Public Sub Preview_RegularizedMidYear_IsProrated()
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {
                           Emp(1, regularized:=New Date(Y, 3, 10)),
                           Emp(2, regularized:=New Date(Y, 3, 20))})
        Dim e1 = rows.Where(Function(r) r.RecordId = 1).ToList()
        Dim e2 = rows.Where(Function(r) r.RecordId = 2).ToList()
        Assert.All(e1, Sub(r)
                           Assert.Equal(LeaveEntryType.Prorate, r.EntryType)
                           Assert.Equal(12.5D, r.Days)
                           Assert.Equal(New Date(Y, 3, 10), r.TxnDate.Value)
                       End Sub)
        Assert.All(e2, Sub(r) Assert.Equal(11.5D, r.Days))
    End Sub

    <Fact>
    Public Sub Preview_BracketNotProrated_GivesFullOnRegularization()
        Dim rules = New List(Of LeaveCreditRule) From {Rule(1, "VL", prorate:=False)}
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {Emp(1, regularized:=New Date(Y, 6, 1))}, rulesOverride:=rules)
        Assert.Single(rows)
        Assert.Equal(LeaveEntryType.Prorate, rows(0).EntryType)
        Assert.Equal(15D, rows(0).Days)
    End Sub

    <Fact>
    Public Sub Preview_SkipsNonEligible_Separated_NoDates_AndFutureRegularization()
        Dim probationary = Emp(1, status:="Probationary")
        Dim separated = Emp(2, regularized:=New Date(2021, 1, 1)) : separated.DateResigned = New Date(2026, 12, 20)
        Dim noDates = Emp(3) : noDates.DateJoined = Nothing
        Dim later = Emp(4, regularized:=New Date(Y, 8, 1))
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {probationary, separated, noDates, later}, asOf:=New Date(Y, 6, 30))

        Assert.Equal(4, rows.Count)
        Assert.All(rows, Sub(r) Assert.Equal(LeaveCreditAction.Skip, r.Action))
        Assert.Contains("Probationary", rows.Single(Function(r) r.RecordId = 1).Reason)
        Assert.Contains("Separated", rows.Single(Function(r) r.RecordId = 2).Reason)
        Assert.Contains("No Date", rows.Single(Function(r) r.RecordId = 3).Reason)
        Assert.Contains("as-of", rows.Single(Function(r) r.RecordId = 4).Reason)
    End Sub

    <Fact>
    Public Sub Preview_SeparatedDuringYear_StillGetsJan1Credit()
        Dim e = Emp(1, regularized:=New Date(2021, 1, 1)) : e.DateResigned = New Date(Y, 4, 30)
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {e})
        Assert.All(rows, Sub(r) Assert.Equal(LeaveCreditAction.Post, r.Action))
    End Sub

    <Fact>
    Public Sub Preview_RegularWithoutRegularizationDate_UsesDateJoined()
        Dim e = Emp(1, joined:=New Date(Y, 5, 5))   ' walang DateRegularization
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {e})
        Assert.All(rows, Sub(r)
                             Assert.Equal(LeaveEntryType.Prorate, r.EntryType)
                             Assert.Equal(10D, r.Days)   ' May 5 -> 8 buwan -> 15 x 8/12 = 10
                         End Sub)
    End Sub

    <Fact>
    Public Sub Preview_AlreadyCredited_IsNotPostedAgain()
        Dim credited As New HashSet(Of (RecordId As Integer, LeaveTypeId As Integer)) From {(1, 1)}
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {Emp(1, regularized:=New Date(2021, 1, 1))}, credited:=credited)
        Assert.Equal(LeaveCreditAction.AlreadyCredited, rows.Single(Function(r) r.LeaveTypeCode = "VL").Action)
        Assert.Equal(LeaveCreditAction.Post, rows.Single(Function(r) r.LeaveTypeCode = "SL").Action)
    End Sub

    <Fact>
    Public Sub Preview_UsesEmployeeGroup_ElseDefaultGroup()
        Dim rules = New List(Of LeaveCreditRule) From {Rule(1, "VL")}
        Dim other = Rule(2, "SL") : other.LeaveGroupId = 2
        rules.Add(other)
        Dim inGroup2 = Emp(1, regularized:=New Date(2021, 1, 1)) : inGroup2.LeaveGroupId = 2
        Dim noGroup = Emp(2, regularized:=New Date(2021, 1, 1))
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {inGroup2, noGroup}, rulesOverride:=rules)
        Assert.Equal("SL", rows.Single(Function(r) r.RecordId = 1).LeaveTypeCode)
        Assert.Equal("VL", rows.Single(Function(r) r.RecordId = 2).LeaveTypeCode)

        Dim noDefault = Settings() : noDefault.DefaultLeaveGroupId = Nothing
        Dim rows2 = Run(New List(Of LeaveCreditCandidate) From {Emp(3, regularized:=New Date(2021, 1, 1))}, settingsOverride:=noDefault)
        Assert.Equal(LeaveCreditAction.Skip, rows2.Single().Action)
    End Sub

    <Fact>
    Public Sub Preview_YosBracket_UsesJan1ForFullCredit()
        Dim r As New LeaveCreditRule With {.LeaveGroupId = 1, .LeaveTypeId = 1, .LeaveTypeCode = "VL", .ComputeBasedOn = "Date Joined"}
        r.Brackets.Add(New LeaveCreditBracket With {.YosFrom = 0D, .YosTo = 5D, .Entitlement = 15D, .Prorate = True})
        r.Brackets.Add(New LeaveCreditBracket With {.YosFrom = 5D, .YosTo = 99D, .Entitlement = 17D, .Prorate = True})
        Dim fiveYears = Emp(1, joined:=New Date(2022, 1, 1), regularized:=New Date(2022, 6, 1))
        Dim almost = Emp(2, joined:=New Date(2022, 1, 2), regularized:=New Date(2022, 6, 1))
        Dim rows = Run(New List(Of LeaveCreditCandidate) From {fiveYears, almost}, rulesOverride:=New List(Of LeaveCreditRule) From {r})
        Assert.Equal(17D, rows.Single(Function(x) x.RecordId = 1).Days)
        Assert.Equal(15D, rows.Single(Function(x) x.RecordId = 2).Days)
    End Sub

    ' ---------------- balances at validation ----------------

    Private Shared Function Entry(t As String, d As Decimal, Optional typeId As Integer = 1) As LeaveLedgerRow
        Return New LeaveLedgerRow With {
            .RecordId = 1, .EmployeeNo = "T001", .EmployeeName = "Test", .LeaveTypeId = typeId,
            .LeaveTypeCode = If(typeId = 1, "VL", "SL"), .LeaveYear = Y, .EntryType = t, .Days = d}
    End Function

    <Fact>
    Public Sub SummarizeBalances_GroupsByEmployeeTypeYear()
        Dim ledger = New List(Of LeaveLedgerRow) From {
            Entry(LeaveEntryType.Credit, 15D), Entry(LeaveEntryType.Adjustment, -1D), Entry(LeaveEntryType.Used, -3.5D),
            Entry(LeaveEntryType.Unused, 1D), Entry(LeaveEntryType.CashConversion, -5D), Entry(LeaveEntryType.Credit, 15D, 2)}
        Dim b = LeaveCreditRules.SummarizeBalances(ledger)
        Assert.Equal(2, b.Count)
        Dim vl = b.Single(Function(x) x.LeaveTypeCode = "VL")
        Assert.Equal(15D, vl.Entitlement)
        Assert.Equal(-1D, vl.Adjustments)
        Assert.Equal(2.5D, vl.Used)
        Assert.Equal(5D, vl.YearEnd)
        Assert.Equal(6.5D, vl.Remaining)
        Assert.Equal(15D, b.Single(Function(x) x.LeaveTypeCode = "SL").Remaining)
    End Sub

    <Fact>
    Public Sub ValidateAdjustment_RequiresRemarks_NonZero_SameYear()
        Dim ok As New LeaveAdjustRequest With {.RecordId = 1, .LeaveTypeId = 1, .LeaveYear = Y, .TxnDate = New Date(Y, 2, 1),
                                               .Days = -1.5D, .Remarks = "Correction per Accounting"}
        Assert.Null(LeaveCreditRules.ValidateAdjustment(ok))
        ok.Remarks = " " : Assert.NotNull(LeaveCreditRules.ValidateAdjustment(ok)) : ok.Remarks = "x"
        ok.Days = 0D : Assert.NotNull(LeaveCreditRules.ValidateAdjustment(ok)) : ok.Days = 1D
        ok.TxnDate = New Date(Y - 1, 12, 31) : Assert.NotNull(LeaveCreditRules.ValidateAdjustment(ok))
    End Sub

    <Fact>
    Public Sub ValidateSettings_NeedsStatusAndDefaultGroup()
        Assert.Null(LeaveCreditRules.ValidateSettings(Settings()))
        Dim s = Settings() : s.EligibleStatuses = " , "
        Assert.NotNull(LeaveCreditRules.ValidateSettings(s))
        s = Settings() : s.DefaultLeaveGroupId = Nothing
        Assert.NotNull(LeaveCreditRules.ValidateSettings(s))
        s = Settings() : s.ProrateRoundTo = 2D
        Assert.NotNull(LeaveCreditRules.ValidateSettings(s))
    End Sub

End Class
