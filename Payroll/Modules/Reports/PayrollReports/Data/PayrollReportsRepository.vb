Imports Dapper
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Data

    ''' <summary>
    ''' D12: data ng Reports > Payroll Register at Reports > Remittance Summary.
    ''' AMOUNTS = snapshot (tblPayrollResult / tblPayrollResultLine) kaya hindi nagbabago kahit magbago ang settings.
    ''' Pangalan, Department/Branch/Position at gov't IDs = LIVE (galing sa Employee module).
    ''' </summary>
    Public Class PayrollReportsRepository
        Inherits BaseRepository(Of PayrollResultModel)
        Implements IPayrollReportsRepository

        ' =============================================
        ' SQL
        ' =============================================

        Private Const CutoffsWithResultsSql As String =
            "SELECT c.*
             FROM tblCutoff c
             WHERE c.Status IN @statuses
               AND EXISTS (SELECT 1 FROM tblPayrollResult r WHERE r.CutoffID = c.CutoffID)
             ORDER BY ISNULL(c.PayDate, c.CutoffEnd) DESC, c.CutoffStart DESC, c.CycleType"

        Private Const DraftCutoffsSql As String =
            "SELECT c.* FROM tblCutoff c WHERE c.Status = @draft ORDER BY c.CutoffStart"

        Private Const EmployeeInfoSql As String =
            "SELECT e.RecordId, e.LastName, e.FirstName, e.MiddleName, e.Suffix,
                    d.DepartmentName, b.BranchName, p.PositionName,
                    st.SSSNo, st.PhilHealthNo, st.PagIBIGNo, st.TIN
             FROM tblEmployee e
                  LEFT JOIN tblEmployeeEmployment em ON em.RecordId = e.RecordId
                  LEFT JOIN tblDepartment d ON d.DepartmentId = em.DepartmentId
                  LEFT JOIN tblBranch b ON b.BranchId = em.BranchId
                  LEFT JOIN tblPosition p ON p.PositionId = em.PositionId
                  LEFT JOIN tblEmployeeStatutory st ON st.RecordId = e.RecordId
             WHERE e.RecordId IN (SELECT DISTINCT r.RecordId FROM tblPayrollResult r WHERE r.CutoffID IN @cutoffIds)"

        ' D14: Posted na 13th month ayon sa buwan ng Pay Date (YYYYMM)
        Private Const ThirteenthMonthSql As String =
            "SELECT x.RecordId, MAX(x.EmployeeNo) AS EmployeeNo, MAX(x.EmployeeName) AS EmployeeName,
                    CAST(MAX(CAST(x.IsMinimumWage AS INT)) AS BIT) AS IsMinimumWage,
                    SUM(x.Gross - x.Lwop - x.Late) AS Amount, SUM(x.NonTaxable) AS NonTaxable,
                    SUM(x.Taxable) AS Taxable, SUM(x.Tax) AS Tax
             FROM tbl13thMonthResult x
                  INNER JOIN tbl13thMonthRelease r ON r.ReleaseId = x.ReleaseId
             WHERE r.Status = 1 AND x.IsIncluded = 1
               AND (YEAR(r.PayDate) * 100 + MONTH(r.PayDate)) IN @keys
             GROUP BY x.RecordId"

        Private Const EmployeeInfoByIdSql As String =
            "SELECT e.RecordId, e.LastName, e.FirstName, e.MiddleName, e.Suffix,
                    d.DepartmentName, b.BranchName, p.PositionName,
                    st.SSSNo, st.PhilHealthNo, st.PagIBIGNo, st.TIN
             FROM tblEmployee e
                  LEFT JOIN tblEmployeeEmployment em ON em.RecordId = e.RecordId
                  LEFT JOIN tblDepartment d ON d.DepartmentId = em.DepartmentId
                  LEFT JOIN tblBranch b ON b.BranchId = em.BranchId
                  LEFT JOIN tblPosition p ON p.PositionId = em.PositionId
                  LEFT JOIN tblEmployeeStatutory st ON st.RecordId = e.RecordId
             WHERE e.RecordId IN @ids"

        Private Shared Async Function LoadThirteenthMonthAsync(conn As System.Data.IDbConnection, monthKeys As List(Of Integer),
                                                              employees As List(Of ReportEmployeeInfo)) As Task(Of List(Of ThirteenthMonthTaxRow))
            If monthKeys.Count = 0 Then Return New List(Of ThirteenthMonthTaxRow)()
            Dim rows = (Await conn.QueryAsync(Of ThirteenthMonthTaxRow)(ThirteenthMonthSql, New With {.keys = monthKeys})).ToList()
            Dim known = New HashSet(Of Integer)(employees.Select(Function(e) e.RecordId))
            Dim missing = rows.Select(Function(r) r.RecordId).Where(Function(id) Not known.Contains(id)).ToList()
            If missing.Count > 0 Then
                employees.AddRange(Await conn.QueryAsync(Of ReportEmployeeInfo)(EmployeeInfoByIdSql, New With {.ids = missing}))
            End If
            Return rows
        End Function

        Private Const CompanySql As String =
            "SELECT TOP 1 CompanyName, Address1, Address2, Address3, PostCode
             FROM tblCompany
             ORDER BY CASE WHEN IsActive = 1 THEN 0 ELSE 1 END, CompanyId"

        Private Const AgencyNumbersSql As String =
            "SELECT AgencyType, RegistrationNo FROM tblCompanyAgencyRegistration"

        Private Class CompanyRow
            Public Property CompanyName As String
            Public Property Address1 As String
            Public Property Address2 As String
            Public Property Address3 As String
            Public Property PostCode As String
        End Class

        Private Class AgencyRow
            Public Property AgencyType As String
            Public Property RegistrationNo As String
        End Class

        ' =============================================
        ' CUTOFFS
        ' =============================================

        Public Async Function GetCutoffsWithResultsAsync() As Task(Of List(Of CutoffModel)) _
            Implements IPayrollReportsRepository.GetCutoffsWithResultsAsync

            Dim statuses = New Integer() {CInt(CutoffStatus.Processed), CInt(CutoffStatus.Posted)}   ' Integer[] (hindi Byte[]: varbinary ang Byte[] sa Dapper)
            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of CutoffModel)(CutoffsWithResultsSql, New With {statuses})).ToList()
            End Using
        End Function

        Public Async Function GetDraftCutoffsAsync() As Task(Of List(Of CutoffModel)) _
            Implements IPayrollReportsRepository.GetDraftCutoffsAsync

            Using conn = GetConnection()
                Return (Await conn.QueryAsync(Of CutoffModel)(DraftCutoffsSql, New With {.draft = CInt(CutoffStatus.Draft)})).ToList()
            End Using
        End Function

        ' =============================================
        ' REGISTER
        ' =============================================

        Public Async Function LoadRegisterSourceAsync(cutoffIds As IList(Of Integer)) As Task(Of RegisterSource) _
            Implements IPayrollReportsRepository.LoadRegisterSourceAsync

            Dim src As New RegisterSource()
            Dim ids = If(cutoffIds, New List(Of Integer)()).Distinct().ToList()
            If ids.Count = 0 Then Return src

            Using conn = GetConnection()
                src.Cutoffs = (Await conn.QueryAsync(Of CutoffModel)(
                    "SELECT * FROM tblCutoff WHERE CutoffID IN @ids", New With {ids})).ToList()
                src.Headers = (Await conn.QueryAsync(Of PayrollResultModel)(
                    "SELECT * FROM tblPayrollResult WHERE CutoffID IN @ids ORDER BY EmployeeName, EmployeeNo", New With {ids})).ToList()
                src.Lines = (Await conn.QueryAsync(Of PayrollResultLineModel)(
                    "SELECT * FROM tblPayrollResultLine WHERE CutoffID IN @ids ORDER BY ResultId, SeqNo", New With {ids})).ToList()
                src.Employees = (Await conn.QueryAsync(Of ReportEmployeeInfo)(EmployeeInfoSql, New With {.cutoffIds = ids})).ToList()
                src.Company = Await LoadCompanyAsync(conn)
                ' Parehong pinagkukunan ng Payslip ("Allowance (Payslip)" sa Compensation)
                src.AllowanceCodes = New HashSet(Of String)(
                    Await conn.QueryAsync(Of String)("SELECT Code FROM tblCompensation WHERE IsPayslipAllowance = 1"),
                    StringComparer.OrdinalIgnoreCase)
            End Using

            Return src
        End Function

        ' =============================================
        ' REMITTANCE
        ' =============================================

        Public Async Function LoadRemittanceSourceAsync(month As RemittanceMonthModel) As Task(Of RemittanceSource) _
            Implements IPayrollReportsRepository.LoadRemittanceSourceAsync

            Dim src As New RemittanceSource With {.Month = month}
            If month Is Nothing Then Return src
            Dim ids = month.Cutoffs.Select(Function(c) c.CutoffID).Distinct().ToList()

            Using conn = GetConnection()
                src.Company = Await LoadCompanyAsync(conn)
                If ids.Count = 0 Then Return src
                src.Headers = (Await conn.QueryAsync(Of PayrollResultModel)(
                    "SELECT * FROM tblPayrollResult WHERE CutoffID IN @ids", New With {ids})).ToList()
                src.Employees = (Await conn.QueryAsync(Of ReportEmployeeInfo)(EmployeeInfoSql, New With {.cutoffIds = ids})).ToList()
                src.ThirteenthMonth = Await LoadThirteenthMonthAsync(conn, New List(Of Integer) From {month.MonthKey}, src.Employees)
            End Using

            Return src
        End Function

        ' =============================================
        ' WITHHOLDING TAX (D15)
        ' =============================================

        Public Async Function LoadWithholdingTaxSourceAsync(months As IList(Of RemittanceMonthModel)) As Task(Of WithholdingTaxSource) _
            Implements IPayrollReportsRepository.LoadWithholdingTaxSourceAsync

            Dim src As New WithholdingTaxSource With {.Months = If(months, New List(Of RemittanceMonthModel)()).ToList()}
            Dim ids = src.Months.SelectMany(Function(m) m.Cutoffs).Select(Function(c) c.CutoffID).Distinct().ToList()

            Using conn = GetConnection()
                src.Company = Await LoadCompanyAsync(conn)
                If ids.Count = 0 Then Return src
                src.Headers = (Await conn.QueryAsync(Of PayrollResultModel)(
                    "SELECT * FROM tblPayrollResult WHERE CutoffID IN @ids", New With {ids})).ToList()
                src.Lines = (Await conn.QueryAsync(Of PayrollResultLineModel)(
                    "SELECT * FROM tblPayrollResultLine WHERE CutoffID IN @ids ORDER BY ResultId, SeqNo", New With {ids})).ToList()
                src.Employees = (Await conn.QueryAsync(Of ReportEmployeeInfo)(EmployeeInfoSql, New With {.cutoffIds = ids})).ToList()
                src.ThirteenthMonth = Await LoadThirteenthMonthAsync(conn, src.Months.Select(Function(m) m.MonthKey).Distinct().ToList(), src.Employees)
                src.DeminimisCodes = New HashSet(Of String)(
                    Await conn.QueryAsync(Of String)("SELECT Code FROM tblCompensation WHERE DeminimisFlag = 1"),
                    StringComparer.OrdinalIgnoreCase)
            End Using

            Return src
        End Function

        ' =============================================
        ' COMPANY
        ' =============================================

        Private Shared Async Function LoadCompanyAsync(conn As System.Data.IDbConnection) As Task(Of ReportCompanyInfo)
            Dim info As New ReportCompanyInfo()
            Dim row = Await conn.QuerySingleOrDefaultAsync(Of CompanyRow)(CompanySql)
            If row Is Nothing Then
                info.CompanyName = "(Set up the company in Settings > Company Profile)"
            Else
                info.CompanyName = row.CompanyName
                Dim parts = {row.Address1, row.Address2, row.Address3, row.PostCode}.
                    Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Select(Function(s) s.Trim())
                info.AddressText = String.Join(", ", parts)
            End If

            Try
                For Each a In Await conn.QueryAsync(Of AgencyRow)(AgencyNumbersSql)
                    If Not String.IsNullOrWhiteSpace(a.AgencyType) Then info.AgencyNumbers(a.AgencyType.Trim()) = If(a.RegistrationNo, "").Trim()
                Next
            Catch ex As Exception
                ' Walang tblCompanyAgencyRegistration sa lumang DB: blangko na lang ang Employer No.
                Debug.WriteLine($"Agency numbers not readable: {ex.Message}")
            End Try

            Return info
        End Function

    End Class

End Namespace
