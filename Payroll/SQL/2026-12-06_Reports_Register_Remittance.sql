/* =====================================================================
   2026-12-06  Reports: Payroll Register + Remittance Summary (Delivery 12)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho). Compatible sa SQL Server 2008 R2.
   Idempotent: pwedeng patakbuhin ulit.

   WALANG bagong table o column. Ang ginagawa lang:
     1. tblModules: tinitiyak na nandoon ang 'reports_Payroll' (Payroll Register) at
        'reports_Statutory' (Remittance Summary) para mabigyan ng access sa Admin > Users Account.
        (Kung nandoon na, HINDI ginagalaw.) Kinokopya ang GroupName/SortOrder ng 'reports_Payslip'.
     2. Itinatala ang '2026-12-06_Reports_Register_Remittance' sa tblSchemaVersion
        (HINDI ito kailangan ng app sa startup - RequiredSchemaScript = 2026-12-04_PayCycle_Prorate pa rin).
     3. READ-ONLY check: mga result na hindi tugma ang lines at header (dapat WALANG lumabas).

   Pagkatapos: Admin > Users Account - i-grant ang "Payroll Register" at "Remittance Summary"
   sa Accounting/HR na gagamit (Admin ay laging may access).
   ===================================================================== */
SET NOCOUNT ON;
GO

DECLARE @db SYSNAME;
SET @db = DB_NAME();
IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database (%s). I-select muna ang Payroll database sa SSMS, tapos patakbuhin ulit.', 16, 1, @db);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.tblModules', N'U') IS NULL OR OBJECT_ID(N'dbo.tblPayrollResult', N'U') IS NULL
BEGIN
    RAISERROR('Wala pang dbo.tblModules o dbo.tblPayrollResult. Patakbuhin muna ang mga naunang script.', 16, 1);
    SET NOEXEC ON;
END
GO

/* 1) Modules (permission) */
DECLARE @GroupName NVARCHAR(200), @SortOrder INT;

SELECT TOP 1 @GroupName = GroupName, @SortOrder = SortOrder
FROM dbo.tblModules
WHERE ModuleCode IN ('reports_Payslip', 'reports_HR')
ORDER BY CASE ModuleCode WHEN 'reports_Payslip' THEN 0 ELSE 1 END;

IF NOT EXISTS (SELECT 1 FROM dbo.tblModules WHERE ModuleCode = 'reports_Payroll')
BEGIN
    INSERT INTO dbo.tblModules (ModuleCode, ModuleName, Description, GroupName, SortOrder, IsActive, CreatedAt, CreatedBy)
    VALUES ('reports_Payroll', 'Payroll Register', 'Reports > Payroll Register (Excel)', ISNULL(@GroupName, 'Reports'),
            ISNULL(@SortOrder, 0) + 1, 1, GETDATE(), 'D12');
    PRINT 'OK: idinagdag ang module na reports_Payroll (Payroll Register).';
END
ELSE PRINT 'OK: nandoon na ang reports_Payroll - hindi ginalaw.';

IF NOT EXISTS (SELECT 1 FROM dbo.tblModules WHERE ModuleCode = 'reports_Statutory')
BEGIN
    INSERT INTO dbo.tblModules (ModuleCode, ModuleName, Description, GroupName, SortOrder, IsActive, CreatedAt, CreatedBy)
    VALUES ('reports_Statutory', 'Remittance Summary', 'Reports > Remittance Summary: SSS / PhilHealth / Pag-IBIG / Tax', ISNULL(@GroupName, 'Reports'),
            ISNULL(@SortOrder, 0) + 2, 1, GETDATE(), 'D12');
    PRINT 'OK: idinagdag ang module na reports_Statutory (Remittance Summary).';
END
ELSE PRINT 'OK: nandoon na ang reports_Statutory - hindi ginalaw.';
GO

/* 2) Schema version (pang-record lang) */
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-06_Reports_Register_Remittance')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-06_Reports_Register_Remittance', N'Delivery 12: Payroll Register + Remittance Summary (modules only)');
PRINT 'OK: 2026-12-06_Reports_Register_Remittance';
GO

/* 3) READ-ONLY: dapat WALANG row. Kapag may lumabas: i-re-process ang cutoff na iyon (lalabas din ito sa "Check" column). */
SELECT c.CutoffLabel, r.EmployeeNo, r.EmployeeName,
       r.GrossPay, ISNULL(l.Earnings, 0) AS EarningLines,
       r.TotalDeduction, ISNULL(l.Deductions, 0) AS DeductionLines,
       r.NetPay
FROM dbo.tblPayrollResult r
     INNER JOIN dbo.tblCutoff c ON c.CutoffID = r.CutoffID
     OUTER APPLY (SELECT SUM(CASE WHEN x.LineType = 'EARNING' THEN x.Amount ELSE 0 END) AS Earnings,
                         SUM(CASE WHEN x.LineType = 'DEDUCTION' THEN x.Amount ELSE 0 END) AS Deductions
                  FROM dbo.tblPayrollResultLine x
                  WHERE x.ResultId = r.ResultId) l
WHERE ABS(r.GrossPay - ISNULL(l.Earnings, 0)) > 0.005
   OR ABS(r.TotalDeduction - ISNULL(l.Deductions, 0)) > 0.005
   OR ABS(r.GrossPay - r.TotalDeduction - r.NetPay) > 0.005
ORDER BY c.CutoffStart, r.EmployeeName;
GO

-- Para makita ang modules
SELECT ModuleCode, ModuleName, GroupName, SortOrder, IsActive
FROM dbo.tblModules
WHERE ModuleCode LIKE 'reports[_]%'
ORDER BY SortOrder, ModuleCode;
GO

SET NOEXEC OFF;
GO
