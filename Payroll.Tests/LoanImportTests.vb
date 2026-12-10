' ============================================================
' Payroll.Tests/LoanImportTests.vb - D16: rules ng Loan Import (gawa-gawang data lang)
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Models
Imports Payroll.Loans.Services
Imports Xunit

Public Class LoanImportTests

    Private Shared Function Row(no As Integer, empNo As String, balance As Decimal, deduction As Decimal,
                                Optional description As String = "SSS Loan", Optional frequency As String = "Both Cycle",
                                Optional term As Integer? = Nothing) As LoanImportRow
        Return New LoanImportRow With {.RowNo = no, .EmployeeNo = empNo, .Description = description, .Balance = balance,
                                       .Deduction = deduction, .FrequencyText = frequency, .Term = term}
    End Function

    Private Shared Function Reference() As LoanImportReference
        Dim ref As New LoanImportReference()
        ref.Employees.Add(New LoanImportEmployee With {.RecordId = 1, .EmployeeNo = "000001", .FullName = "Test, One", .IsActive = True, .PayrollFlag = True, .PayCycle = "SemiMonthly"})
        ref.Employees.Add(New LoanImportEmployee With {.RecordId = 2, .EmployeeNo = "000002", .FullName = "Test, Two", .IsActive = False, .PayrollFlag = True, .PayCycle = "Daily"})
        ref.Employees.Add(New LoanImportEmployee With {.RecordId = 3, .EmployeeNo = "000003", .FullName = "Test, Three", .IsActive = True, .IsDeleted = True, .PayCycle = "Daily"})
        ref.LoanCodes.Add(New LoanModel With {.Code = "SSSLOAN", .Description = "SSS Salary", .IsActive = True})
        ref.LoanCodes.Add(New LoanModel With {.Code = "HMO1", .Description = "Staff Loan - HMO", .IsActive = True})
        ref.LoanCodes.Add(New LoanModel With {.Code = "OLD", .Description = "Old", .IsActive = False})
        Return ref
    End Function

    Private Shared Function Run(rows As List(Of LoanImportRow), Optional ref As LoanImportReference = Nothing,
                                Optional skipExisting As Boolean = False) As List(Of LoanImportRow)
        If ref Is Nothing Then ref = Reference()
        Dim opt As New LoanImportOptions With {.StartDate = New Date(2026, 12, 15), .Today = New Date(2026, 12, 11), .SkipExisting = skipExisting}
        For Each m In LoanImportRules.BuildMappings(rows, ref.LoanCodes, Nothing)
            opt.Mapping(m.Description) = m.LoanCode
        Next
        LoanImportRules.Validate(rows, ref, opt, New EmployeeLoanService(Nothing))
        Return rows
    End Function

    Private Shared Function One(r As LoanImportRow, Optional ref As LoanImportReference = Nothing, Optional skipExisting As Boolean = False) As LoanImportRow
        Return Run(New List(Of LoanImportRow) From {r}, ref, skipExisting)(0)
    End Function

    <Fact>
    Public Sub GoodRow_BecomesLoanOfRemainingBalance()
        Dim r = One(Row(2, "000001", 14642.5D, 1500D, "Staff Loan - HMO", term:=10))
        Assert.Equal(LoanImportStatus.Ready, r.Status)
        Assert.Equal("HMO1", r.LoanCode)
        Assert.Equal(14642.5D, r.Loan.PrincipalAmount)
        Assert.Equal(1500D, r.Loan.TotalAmortization)
        Assert.Equal(0D, r.Loan.InterestAmount)
        Assert.Equal(LoanAmortBasis.PerDeduction, r.Loan.AmortBasis)
        Assert.Equal(10, r.Installments)
        Assert.Equal(1142.5D, r.LastAmount.Value)
        Assert.Equal(New Date(2026, 12, 15), r.FirstDate.Value)
        Assert.Equal(1500D, r.Schedule(0).AmountDue)
    End Sub

    <Fact>
    Public Sub ExcelFloatNoise_IsRounded()
        Dim r = One(Row(2, "000001", 12345.600000000001D, 1234.56D, term:=10))
        Assert.Equal(LoanImportStatus.Ready, r.Status)
        Assert.Equal(12345.6D, r.Schedule.Sum(Function(s) s.AmountDue))
        Assert.Equal(1234.56D, r.LastAmount.Value)
    End Sub

    <Fact>
    Public Sub EmployeeNo_LostLeadingZeros_StillMatches()
        Assert.Equal(1, One(Row(2, "1", 1000D, 500D)).RecordId)
    End Sub

    <Theory>
    <InlineData("999999")>
    <InlineData("")>
    <InlineData("000003")>
    Public Sub UnknownBlankOrDeletedEmployee_IsError(empNo As String)
        Assert.Equal(LoanImportStatus.Error, One(Row(2, empNo, 1000D, 500D)).Status)
    End Sub

    <Fact>
    Public Sub BadAmountsFrequencyOrCode_AreErrors()
        Assert.Equal(LoanImportStatus.Error, One(Row(2, "000001", 0D, 500D)).Status)
        Assert.Equal(LoanImportStatus.Error, One(Row(2, "000001", 1000D, 0D)).Status)
        Assert.Equal(LoanImportStatus.Error, One(Row(2, "000001", 1000D, 500D, frequency:="Weekly")).Status)
        Assert.Equal(LoanImportStatus.Error, One(Row(2, "000001", 1000D, 500D, description:="Unknown Loan")).Status)

        Dim inactiveCode = Row(2, "000001", 1000D, 500D)
        inactiveCode.LoanCodeText = "OLD"
        Assert.Equal(LoanImportStatus.Error, One(inactiveCode).Status)
    End Sub

    <Fact>
    Public Sub InactiveEmployee_OrWrongTerm_IsOnlyWarning()
        Assert.Equal(LoanImportStatus.Warning, One(Row(2, "000002", 1000D, 500D)).Status)
        Assert.Equal(LoanImportStatus.Warning, One(Row(2, "000001", 1000D, 500D, term:=5)).Status)
    End Sub

    <Fact>
    Public Sub DuplicateInFile_IsError()
        Dim rows = Run(New List(Of LoanImportRow) From {Row(2, "000001", 1000D, 500D), Row(3, "000001", 2000D, 500D)})
        Assert.Equal(LoanImportStatus.Ready, rows(0).Status)
        Assert.Equal(LoanImportStatus.Error, rows(1).Status)
    End Sub

    <Fact>
    Public Sub AlreadyActive_IsError_OrSkip()
        Dim ref = Reference()
        ref.ExistingLoans.Add(New LoanImportExistingLoan With {.LoanId = 9, .EmployeeRecordId = 1, .LoanCode = "sssloan", .Status = LoanStatus.Active})
        Assert.Equal(LoanImportStatus.Error, One(Row(2, "000001", 1000D, 500D), ref).Status)
        Assert.Equal(LoanImportStatus.Skip, One(Row(2, "000001", 1000D, 500D), ref, skipExisting:=True).Status)

        ref.ExistingLoans(0).Status = LoanStatus.Inactive
        Assert.Equal(LoanImportStatus.Warning, One(Row(2, "000001", 1000D, 500D), ref).Status)
    End Sub

    <Fact>
    Public Sub FirstDeductionInPostedOrClosedCutoff_IsError()
        Dim ref = Reference()
        ref.Cutoffs.Add(New LoanImportCutoff With {.CycleType = "Semi-Monthly", .CutoffLabel = "S1 Dec 2026", .PayDate = New Date(2026, 12, 15), .Status = CutoffStatus.Closed})
        Assert.Equal(LoanImportStatus.Error, One(Row(2, "000001", 1000D, 500D), ref).Status)

        ' Second Cycle Only: ang unang kaltas ay Dec 31 pa, kaya ayos lang.
        Assert.Equal(LoanImportStatus.Ready, One(Row(2, "000001", 1000D, 500D, frequency:="Second Cycle Only"), ref).Status)

        ref.Cutoffs(0).Status = CutoffStatus.Processed
        Assert.Equal(LoanImportStatus.Warning, One(Row(2, "000001", 1000D, 500D), ref).Status)

        ' Inilipat ang Pay Date sa Friday (Dec 11): Dec 15 pa rin ang regular na payday, kaya sakop pa rin.
        ref.Cutoffs(0).PayDate = New Date(2026, 12, 11)
        ref.Cutoffs(0).RegularPayDate = New Date(2026, 12, 15)
        Assert.Equal(LoanImportStatus.Warning, One(Row(2, "000001", 1000D, 500D), ref).Status)

        ref.Cutoffs(0).CycleType = "Daily"   ' ibang pay cycle
        Assert.Equal(LoanImportStatus.Ready, One(Row(2, "000001", 1000D, 500D), ref).Status)
    End Sub

    <Fact>
    Public Sub Totals_AreControlTotals()
        Dim rows = Run(New List(Of LoanImportRow) From {
            Row(2, "000001", 1000D, 500D),
            Row(3, "000001", 10000D, 1500D, "Staff Loan - HMO")})
        Dim t = LoanImportRules.Totals(rows)
        Assert.Equal(2, t.Loans)
        Assert.Equal(1, t.Employees)
        Assert.Equal(11000D, t.Balance)
        Assert.Equal(2000D, t.Deduction)
        Assert.Equal(1, t.ExactCount)
        Assert.Equal(1, t.SmallerLastCount)
    End Sub

    <Fact>
    Public Sub NextPayday_Is15thOrEndOfMonth()
        Assert.Equal(New Date(2026, 12, 15), LoanImportRules.NextPayday(New Date(2026, 12, 11)))
        Assert.Equal(New Date(2026, 12, 15), LoanImportRules.NextPayday(New Date(2026, 12, 15)))
        Assert.Equal(New Date(2027, 2, 28), LoanImportRules.NextPayday(New Date(2027, 2, 16)))
    End Sub

End Class
