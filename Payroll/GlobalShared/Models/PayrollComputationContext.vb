' File: GlobalShared/Models/PayrollComputationContext.vb
Namespace GlobalShared.Models

    ''' <summary>Isang row ng catalog (Overtime/Holiday/Compensation/Bonus/Deduction) na kailangan ng computation.</summary>
    Public Class PayrollCatalogItem
        Public Property Category As String          ' ResultCategory.Overtime, ...
        Public Property Code As String
        Public Property Description As String
        Public Property InputUnit As PayrollInputUnit
        Public Property Multiplier As Decimal = 1D  ' Overtime/Holiday/Compensation "Rate" (D22); 1 sa Bonus/Deduction
        Public Property TaxFlag As Boolean
        Public Property SSSFlag As Boolean
        Public Property PhilHealthFlag As Boolean
        Public Property PagIbigFlag As Boolean
        Public Property IsActive As Boolean = True

        ''' <summary>tblCompensation.Component2316 (COLA, NDIF, HOLI, ...). Para sa MWE: NDIF/HOLI/COLA ay exempt.</summary>
        Public Property Component2316 As String

        ''' <summary>D22: ito ang Night Diff. Code sa General Settings > Code Mapping.</summary>
        Public Property IsNightDiff As Boolean
    End Class

    ''' <summary>Isang entry mula sa tblPayrollInputTxn (Input Entry), o mula sa Employee > Fix Transactions (may FixTxnId).</summary>
    Public Class PayrollTxnInput
        Public Property RecordId As Integer
        Public Property TxnCategory As String
        Public Property TxnCode As String
        Public Property Qty As Decimal
        Public Property Rate As Decimal

        ''' <summary>Nothing = galing sa Input Entry; may laman = galing sa tblEmployeeFixTxn (FixTransactionRules.MergeTxns).</summary>
        Public Property FixTxnId As Integer?
    End Class

    ''' <summary>Isang hulog ng loan na pwedeng kaltasin sa cutoff na ito.</summary>
    Public Class PayrollLoanDue
        Public Property RecordId As Integer
        Public Property ScheduleId As Integer
        Public Property EmployeeLoanId As Integer
        Public Property LoanCode As String
        Public Property LoanDescription As String
        Public Property InstallmentNo As Integer
        Public Property ScheduledDate As Date
        Public Property BalanceDue As Decimal

        ''' <summary>True kung lampas na ang petsa bago ang window ng cutoff na ito: hindi awtomatikong kakaltasin, babala lang.</summary>
        Public Property IsOverdue As Boolean
    End Class

    ''' <summary>Kabuuan ng mga base ng mga naunang cutoff sa parehong pay month (galing sa naka-save na results).</summary>
    Public Class PayrollPriorBases
        Public Property RecordId As Integer
        Public Property SSSBase As Decimal
        Public Property PhilHealthBase As Decimal
        Public Property PagIbigBase As Decimal
    End Class

    ''' <summary>
    ''' D13: ang nakaltas na/kinita sa cutoff ng IBANG pay cycle sa parehong pay month (hal. Daily bago ma-regularize).
    ''' Isang beses lang ang statutory kada buwan: ibinabawas ito sa buwanang halaga ng cutoff na ito.
    ''' </summary>
    Public Class PayrollOtherCycleTotals
        Public Property RecordId As Integer
        Public Property SSSBase As Decimal
        Public Property PhilHealthBase As Decimal
        Public Property SSSEE As Decimal
        Public Property SSSMPFEE As Decimal
        Public Property SSSER As Decimal
        Public Property SSSMPFER As Decimal
        Public Property ECC As Decimal
        Public Property PhilHealthEE As Decimal
        Public Property PhilHealthER As Decimal
        Public Property PagIbigEE As Decimal
        Public Property PagIbigER As Decimal

        Public ReadOnly Property HasAny As Boolean
            Get
                Return SSSBase <> 0D OrElse PhilHealthBase <> 0D OrElse SSSEE <> 0D OrElse SSSER <> 0D OrElse
                       PhilHealthEE <> 0D OrElse PhilHealthER <> 0D OrElse PagIbigEE <> 0D OrElse PagIbigER <> 0D
            End Get
        End Property
    End Class

    ''' <summary>Lahat ng datos ng isang empleyado na kailangan ng computation (isang row bawat empleyadong kasama).</summary>
    Public Class PayrollEmployeeInput
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property PayCycle As String

        Public Property BasicSalary As Decimal?
        Public Property DailyRate As Decimal?
        Public Property HourlyRate As Decimal?
        Public Property DaysInYear As Integer?
        Public Property WorkHourPer As Decimal?
        Public Property MinimumWage As Boolean

        Public Property PagIBIGVoluntary As Decimal?
        Public Property FixTax As Decimal?         ' hindi pa ginagamit (naka-snapshot lang sa hinaharap)

        Public Property DateJoined As Date?
        Public Property DateResigned As Date?
        Public Property DateRetired As Date?
        Public Property DateTerminated As Date?
        Public Property DateEndOfContract As Date?

        ''' <summary>Input Entry lang (tblPayrollInputTxn). Ang Fix Transactions ay idinudugtong ng engine (MergeTxns).</summary>
        Public Property Txns As List(Of PayrollTxnInput) = New List(Of PayrollTxnInput)()

        ''' <summary>Lahat ng ACTIVE na Fix Transaction ng empleyado (sinasala ng engine ayon sa cutoff).</summary>
        Public Property FixTxns As List(Of EmployeeFixTxnModel) = New List(Of EmployeeFixTxnModel)()
        Public Property Loans As List(Of PayrollLoanDue) = New List(Of PayrollLoanDue)()
        Public Property Prior As PayrollPriorBases = New PayrollPriorBases()

        ' ---- D13 Retro Pay ----
        ''' <summary>Lahat ng row ng tblEmployeeRateHistory ng empleyado (lahat ng pay cycle).</summary>
        Public Property RateHistory As List(Of RateHistoryRow) = New List(Of RateHistoryRow)()

        ''' <summary>BASIC ng mga Posted na cutoff na pwedeng tinamaan ng backdated na rate change.</summary>
        Public Property PostedBasics As List(Of PostedBasicRow) = New List(Of PostedBasicRow)()

        ''' <summary>Retro na naibayad na sa IBANG cutoff (tblRetroPay) - para hindi madoble.</summary>
        Public Property RetroPaid As List(Of RetroPaidRow) = New List(Of RetroPaidRow)()

        ''' <summary>Kabuuan sa cutoff ng ibang pay cycle sa parehong pay month (paglipat ng cycle).</summary>
        Public Property OtherCycle As PayrollOtherCycleTotals = New PayrollOtherCycleTotals()
    End Class

    ''' <summary>Lahat ng kailangan ng PayrollComputationRules para mag-compute ng isang cutoff (walang database sa loob ng engine).</summary>
    Public Class PayrollComputationContext
        Public Property Cutoff As CutoffModel
        Public Property PayCycle As PayCycleModel
        Public Property Settings As GeneralSettingsModel
        Public Property BasicCode As CompensationModel

        ''' <summary>D13: ang Compensation code na RETRO (Nothing kung wala pa - hindi pa napatakbo ang SQL).</summary>
        Public Property RetroCode As CompensationModel

        ' Key = PayrollComputationRules.CatalogKey(category, code)
        Public Property Catalog As Dictionary(Of String, PayrollCatalogItem) = New Dictionary(Of String, PayrollCatalogItem)(StringComparer.OrdinalIgnoreCase)

        Public Property Schedule As List(Of StatutoryScheduleModel) = New List(Of StatutoryScheduleModel)()
        ' #6: pwedeng maglaman ng ilang version (EffectiveFrom); ang engine ang pumipili ayon sa Pay Date
        ' (EffectiveTableRules.ForCutoff). Ang PayrollProcessService ay nagpapasa na ng tamang version lang.
        Public Property SssBrackets As List(Of StatutoryBracketModel) = New List(Of StatutoryBracketModel)()
        Public Property PhilHealthBrackets As List(Of StatutoryBracketModel) = New List(Of StatutoryBracketModel)()
        Public Property PagIbigBrackets As List(Of StatutoryBracketModel) = New List(Of StatutoryBracketModel)()

        Public Property TaxTableName As String
        Public Property TaxBrackets As List(Of IncomeTaxBracketModel) = New List(Of IncomeTaxBracketModel)()

        Public Property Employees As List(Of PayrollEmployeeInput) = New List(Of PayrollEmployeeInput)()

        ''' <summary>
        ''' #6: mababaw na kopya (parehong mga listahan) - ginagamit ng EffectiveTableRules.ForCutoff para palitan
        ''' lang ang bracket lists ng version na umiiral sa Pay Date, nang hindi ginagalaw ang orihinal na context.
        ''' </summary>
        Public Function ShallowCopy() As PayrollComputationContext
            Return DirectCast(MemberwiseClone(), PayrollComputationContext)
        End Function
    End Class

End Namespace
