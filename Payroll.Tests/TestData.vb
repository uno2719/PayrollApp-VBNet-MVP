' ============================================================
' Payroll.Tests/TestData.vb
' ============================================================
' Mga "pekeng" (synthetic) na setup para sa tests: SemiMonthly pay cycle, simpleng SSS/PhilHealth/Pag-IBIG table,
' at ang semi-monthly withholding tax table (TRAIN, 2023 pataas).
'
' SINADYANG maliit at madaling kuwentahin sa papel ang mga statutory table - ang tine-test ay ang PATAKARAN
' ng engine (bracket lookup, hati ng schedule, bases, MWE, loans...), hindi ang eksaktong rates ng gobyerno.
'
' Deduction Schedule (SemiMonthly):  SSS 0% / 100%,  PhilHealth 50% / 50%,  Pag-IBIG 100% / 0%
'
' #6 (Delivery 9): lahat ng synthetic table ay iisang version, EffectiveFrom = TestData.BaseVersion (2023-01-01).
' Para sa tests ng ilang version, gamitin ang Bracket(..., effectiveFrom:=...) / Tax(..., effectiveFrom:=...).
' ============================================================
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Public Module TestData

    Public Const Cycle As String = "SemiMonthly"

    ''' <summary>EffectiveFrom ng lahat ng default na synthetic table.</summary>
    Public ReadOnly BaseVersion As New Date(2023, 1, 1)

    Public Function Cutoff(Optional periodNo As Integer = 1) As CutoffModel
        Dim start = If(periodNo = 1, New Date(2026, 11, 1), New Date(2026, 11, 16))
        Dim [end] = If(periodNo = 1, New Date(2026, 11, 15), New Date(2026, 11, 30))
        Return New CutoffModel With {
            .CutoffID = periodNo, .CycleType = Cycle, .CutoffYear = 2026,
            .CutoffStart = start, .CutoffEnd = [end], .PayDate = [end],
            .CutoffLabel = $"Nov 2026 - {periodNo}", .PeriodInMonth = periodNo, .Status = CutoffStatus.Processed}
    End Function

    Public Function Context(Optional periodNo As Integer = 1,
                            Optional basis As PayRateBasis = PayRateBasis.BasicSalary) As PayrollComputationContext
        Dim ctx As New PayrollComputationContext With {
            .Cutoff = Cutoff(periodNo),
            .PayCycle = New PayCycleModel With {
                .PayCycleType = Cycle, .RateBasis = basis, .IsActive = True,
                .Periods = New List(Of PayCyclePeriodModel) From {
                    New PayCyclePeriodModel With {.PeriodNo = 1},
                    New PayCyclePeriodModel With {.PeriodNo = 2}}},
            .Settings = New GeneralSettingsModel With {
                .SSSBasedOn = "Progressive Earnings", .PhilHealthBasedOn = "Fixed Basic", .DailyRateMonthlyFactor = 30D},
            .BasicCode = New CompensationModel With {
                .Code = "BASIC", .Description = "Basic Pay",
                .TaxFlag = True, .SSSFlag = True, .PhilHealthFlag = True, .PagIbigFlag = True},
            .TaxTableName = "tblIncomeTaxSemiMonthly"
        }

        AddCatalog(ctx, "OVERTIME", "OT", "Regular OT", PayrollInputUnit.Hours, 1.25D, tax:=True, sss:=True)
        AddCatalog(ctx, "COMPENSATION", "ALLOW", "Allowance (non-taxable)", PayrollInputUnit.Amount, 1D, tax:=False, sss:=False)
        AddCatalog(ctx, "COMPENSATION", "PERF", "Performance pay (taxable)", PayrollInputUnit.Amount, 1D, tax:=True, sss:=True)
        ' D22: may Rate na ang Compensation - ang NDIF ay 10% ng hourly rate (dati x1 = 100%, mali).
        AddCatalog(ctx, "COMPENSATION", "NDIF", "Night differential", PayrollInputUnit.Hours, 0.1D, tax:=True, sss:=True, component2316:="NDIF")
        AddCatalog(ctx, "DEDUCTION", "ABSENT", "Absent", PayrollInputUnit.Days, 1D, tax:=True, sss:=True, philHealth:=True)
        AddCatalog(ctx, "DEDUCTION", "CASHADV", "Cash advance", PayrollInputUnit.Amount, 1D, tax:=False, sss:=False)

        ctx.Schedule = New List(Of StatutoryScheduleModel) From {
            Sched(StatutoryAgency.SSS, 1, 0D), Sched(StatutoryAgency.SSS, 2, 100D),
            Sched(StatutoryAgency.PhilHealth, 1, 50D), Sched(StatutoryAgency.PhilHealth, 2, 50D),
            Sched(StatutoryAgency.PagIbig, 1, 100D), Sched(StatutoryAgency.PagIbig, 2, 0D)}

        ctx.SssBrackets = New List(Of StatutoryBracketModel) From {
            Bracket(1, 0D, 9999.99D, "Amount", 450D, 950D, ecc:=10D),
            Bracket(2, 10000D, 19999.99D, "Amount", 900D, 1900D, ecc:=30D),
            Bracket(3, 20000D, 99999999D, "Amount", 1000D, 2000D, ecc:=30D, eeMpf:=500D, erMpf:=1000D)}
        ctx.PhilHealthBrackets = New List(Of StatutoryBracketModel) From {
            Bracket(11, 0D, 99999999D, "Percentage", 2.5D, 2.5D)}
        ctx.PagIbigBrackets = New List(Of StatutoryBracketModel) From {
            Bracket(21, 0D, 1500D, "Percentage", 1D, 2D),
            Bracket(22, 1500.01D, 99999999D, "Amount", 200D, 200D)}

        ctx.TaxBrackets = SemiMonthlyTax()
        Return ctx
    End Function

    ''' <summary>Semi-monthly withholding tax table (TRAIN, 2023 pataas).</summary>
    Public Function SemiMonthlyTax() As List(Of IncomeTaxBracketModel)
        Return New List(Of IncomeTaxBracketModel) From {
            Tax(1, 0D, 10416.99D, 0D, 0D),
            Tax(2, 10417D, 16666.99D, 15D, 0D),
            Tax(3, 16667D, 33332.99D, 20D, 937.5D),
            Tax(4, 33333D, 83332.99D, 25D, 4270.7D),
            Tax(5, 83333D, 333332.99D, 30D, 16770.7D),
            Tax(6, 333333D, 999999999D, 35D, 91770.7D)}
    End Function

    Public Function Employee(Optional basicSalary As Decimal? = 30000D, Optional dailyRate As Decimal? = Nothing,
                             Optional hourlyRate As Decimal? = Nothing, Optional minimumWage As Boolean = False) As PayrollEmployeeInput
        Return New PayrollEmployeeInput With {
            .RecordId = 100, .EmployeeNo = "E100", .EmployeeName = "Dela Cruz, Juan", .PayCycle = Cycle,
            .BasicSalary = basicSalary, .DailyRate = dailyRate, .HourlyRate = hourlyRate, .MinimumWage = minimumWage,
            .DateJoined = New Date(2020, 1, 6)}
    End Function

    Public Function Txn(category As String, code As String, qty As Decimal, Optional rate As Decimal = 1D) As PayrollTxnInput
        Return New PayrollTxnInput With {.RecordId = 100, .TxnCategory = category, .TxnCode = code, .Qty = qty, .Rate = rate}
    End Function

    ''' <summary>Hanapin ang linya ayon sa code (Nothing kung wala).</summary>
    Public Function LineOf(r As PayrollEmployeeResult, code As String) As PayrollResultLineModel
        Return r.Lines.FirstOrDefault(Function(l) String.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))
    End Function

    ' ---------------------------------------------------------------- builders

    Private Sub AddCatalog(ctx As PayrollComputationContext, category As String, code As String, description As String,
                           unit As PayrollInputUnit, multiplier As Decimal,
                           Optional tax As Boolean = False, Optional sss As Boolean = False,
                           Optional philHealth As Boolean = False, Optional pagIbig As Boolean = False,
                           Optional component2316 As String = Nothing)
        ctx.Catalog(PayrollComputationRules.CatalogKey(category, code)) = New PayrollCatalogItem With {
            .Category = category, .Code = code, .Description = description, .InputUnit = unit, .Multiplier = multiplier,
            .TaxFlag = tax, .SSSFlag = sss, .PhilHealthFlag = philHealth, .PagIbigFlag = pagIbig,
            .IsActive = True, .Component2316 = component2316}
    End Sub

    Private Function Sched(agency As String, periodNo As Integer, share As Decimal) As StatutoryScheduleModel
        Return New StatutoryScheduleModel With {.PayCycleType = Cycle, .Agency = agency, .PeriodNo = periodNo, .SharePercent = share}
    End Function

    Public Function Bracket(id As Integer, salaryFrom As Decimal, salaryTo As Decimal, contriType As String,
                            ee As Decimal, er As Decimal, Optional ecc As Decimal = 0D,
                            Optional eeMpf As Decimal = 0D, Optional erMpf As Decimal = 0D,
                            Optional effectiveFrom As Date? = Nothing) As StatutoryBracketModel
        Return New StatutoryBracketModel With {
            .Id = id, .EffectiveFrom = If(effectiveFrom, BaseVersion), .SalaryFrom = salaryFrom, .SalaryTo = salaryTo,
            .EEShare = ee, .EEContriType = contriType, .ERShare = er, .ERContriType = contriType,
            .ECCAmount = ecc, .EEMPF = eeMpf, .ERMPF = erMpf, .IsActive = True}
    End Function

    Public Function Tax(id As Integer, salaryFrom As Decimal, salaryTo As Decimal, pct As Decimal, fix As Decimal,
                        Optional effectiveFrom As Date? = Nothing) As IncomeTaxBracketModel
        Return New IncomeTaxBracketModel With {.Id = id, .EffectiveFrom = If(effectiveFrom, BaseVersion),
                                               .SalaryFrom = salaryFrom, .SalaryTo = salaryTo,
                                               .TaxPercentage = pct, .FixTaxAmount = fix, .IsActive = True}
    End Function

End Module
