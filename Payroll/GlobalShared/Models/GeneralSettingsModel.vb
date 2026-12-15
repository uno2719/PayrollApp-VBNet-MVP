' File: GlobalShared/Models/GeneralSettingsModel.vb
Namespace GlobalShared.Models

    ''' <summary>
    ''' Isang row lang palagi mula sa tblGeneralSettings (parehong pattern
    ''' ng CompanyModel) - ang mga core payroll calculation parameters na
    ''' hindi kabilang sa Payroll Settings (Compensation/Deduction/Overtime/
    ''' Holiday/Bonus/Loan) at hindi rin kabilang sa Company Profile.
    '''
    ''' GeneralSettingsId = 0 ang ibig sabihin ay wala pang na-Insert
    ''' kailanman (bagong install) - ang Service ang bahalang magdesisyon
    ''' kung Insert o Update ang tatawagin sa Save.
    ''' </summary>
    Public Class GeneralSettingsModel
        Public Property GeneralSettingsId As Integer

        ' --- Payroll Parameters ---
        Public Property BonusCeiling As Decimal
        Public Property TotalDaysPerYear As Integer = 365
        Public Property WorkHourPerDay As Decimal = 8D
        Public Property AmountPrecision As Integer = 2
        Public Property PercentPrecision As Integer = 2

        ''' <summary>
        ''' Ilang araw ang katumbas ng isang buwan para sa Daily-rate employee: Daily Rate x factor = buwanang
        ''' katumbas (30 ang default). Ito ang "Fixed Basic" ng Daily-rate employee sa PhilHealth.
        ''' </summary>
        Public Property DailyRateMonthlyFactor As Decimal = 30D

        ' --- Employment ---
        ''' <summary>
        ''' Haba ng probation sa buwan. Ginagamit ng Employee header para sa regularization reminder
        ''' (DateJoined + ProbationMonths). Nasa settings dahil nagbabago ang polisiya ng kompanya.
        ''' </summary>
        Public Property ProbationMonths As Integer = 5

        ''' <summary>Default na haba ng kontrata ng Contractual (buwan). Contract End = Date Joined + ContractMonths - 1 araw.</summary>
        Public Property ContractMonths As Integer = 3

        ' --- Files ---
        ''' <summary>
        ''' Shared folder (UNC path, hal. \\server\share\PayrollFiles) kung saan nakalagay ang Employee 201 Files at Photo.
        ''' Dapat maabot at masulatan ng LAHAT ng PC na gumagamit ng system. Blangko = hindi pa naka-set.
        ''' </summary>
        Public Property FileStorageRoot As String

        ' --- Code Mapping (FK papunta sa tblCompensation / tblDeduction) ---
        ' Nullable dahil pwedeng hindi pa naka-set sa bagong install, o
        ' hindi talaga ginagamit ng company (hal. walang Early Out policy).
        Public Property BasicSalaryCodePlusId As Integer?
        Public Property BasicSalaryCodeMinusId As Integer?
        Public Property AbsentCodeId As Integer?
        Public Property LateInCodeId As Integer?
        Public Property EarlyOutCodeId As Integer?

        ' Compensation (Input unit = Amount) na gagamitin kapag ang credit ng Loan Offset ay ibinalik sa payroll.
        Public Property LoanRefundCodeId As Integer?

        ''' <summary>
        ''' D22: Compensation na Night Differential (Hours/Minutes, Rate &lt; 1, hal. 0.10). Opsyonal.
        ''' Ginagamit ng Process: exempt sa MWE tax kahit walang NDIF sa 2316 Component, at may Warning kapag 100% pa ang Rate.
        ''' </summary>
        Public Property NightDiffCodeId As Integer?

        ' --- Statutory Basis ---
        Public Property SSSBasedOn As String = "Progressive Earnings"
        Public Property PhilHealthBasedOn As String = "Fixed Basic"

        ' --- Audit ---
        Public Property CreatedAt As DateTime?
        Public Property CreatedBy As String
        Public Property UpdatedAt As DateTime?
        Public Property UpdatedBy As String
    End Class
End Namespace