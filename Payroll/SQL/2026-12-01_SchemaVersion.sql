/* =====================================================================
   2026-12-01  tblSchemaVersion  (Delivery 7)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho).
   Idempotent: pwedeng patakbuhin ulit nang walang sira.
   Compatible sa SQL Server 2008 R2.

   Ang ginagawa:
     1. Gumagawa ng dbo.tblSchemaVersion: listahan ng mga SQL script na na-apply na sa DB na ito.
     2. BACKFILL: sinusuri ang bawat lumang script sa Payroll/SQL kung NANDITO na ang epekto nito
        (hal. may tblPayslipEmailLog na ba?). Ang mga nandiyan na lang ang itatala.
        Hindi ito nanghuhula - kapag kulang, ipi-print ang "MISSING" at kung anong script ang dapat patakbuhin.
     3. Itinatala ang sarili nito ('2026-12-01_SchemaVersion') KUNG kumpleto ang lahat.
        Ito ang hinahanap ng app sa startup; kapag wala, may babala bago ang Login.

   Para sa MGA SUSUNOD na script, ilagay sa dulo (palitan ang pangalan):
       IF OBJECT_ID(N'dbo.tblSchemaVersion') IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-xx_Pangalan')
           INSERT INTO dbo.tblSchemaVersion (ScriptName, Note) VALUES (N'2026-12-xx_Pangalan', N'maikling paliwanag');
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

/* ---------- 1. Table ---------- */
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblSchemaVersion
    (
        SchemaVersionId INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_tblSchemaVersion PRIMARY KEY CLUSTERED,
        ScriptName      NVARCHAR(200) NOT NULL,
        AppliedOn       DATETIME      NOT NULL CONSTRAINT DF_tblSchemaVersion_AppliedOn DEFAULT (GETDATE()),
        AppliedBy       NVARCHAR(128) NOT NULL CONSTRAINT DF_tblSchemaVersion_AppliedBy DEFAULT (SUSER_SNAME()),
        Note            NVARCHAR(300) NULL,
        CONSTRAINT UQ_tblSchemaVersion_ScriptName UNIQUE NONCLUSTERED (ScriptName)
    );
    PRINT 'Created dbo.tblSchemaVersion.';
END
GO

/* ---------- 2. Backfill ng mga lumang script (ayon sa ebidensya sa DB) ---------- */
DECLARE @check TABLE
(
    ScriptName NVARCHAR(200) NOT NULL,
    IsPresent  BIT           NOT NULL,
    IsOptional BIT           NOT NULL,   -- 1 = hindi kailangan para sa app (hal. report-only, o login na baka wala sa LOCAL)
    Note       NVARCHAR(300) NULL
);

INSERT INTO @check (ScriptName, IsPresent, IsOptional, Note)
SELECT N'2026-10-20_PayrollResults',
       CASE WHEN OBJECT_ID(N'dbo.tblPayrollResultBracket', N'U') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblPayrollResult / Line / Bracket'
UNION ALL SELECT N'2026-10-21_DaysWorked_To_Basic', 1, 1, N'data migration lang (baseline)'
UNION ALL SELECT N'2026-11-06_Settings_DeleteCheck_Preflight', 1, 1, N'read-only check (baseline)'
UNION ALL SELECT N'2026-11-11_Employee_Phase3_Files',
       CASE WHEN COL_LENGTH(N'dbo.tblEmployee', N'PhotoPath') IS NOT NULL
             AND OBJECT_ID(N'dbo.tblEmployeeDocument', N'U') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'PhotoPath, tblDocumentCategory, tblEmployeeDocument'
UNION ALL SELECT N'2026-11-12_Employee_Rehire',
       CASE WHEN COL_LENGTH(N'dbo.tblEmployeeEmployment', N'OriginalDateJoined') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'OriginalDateJoined'
UNION ALL SELECT N'2026-11-13_Employee_EndOfContract_Salary',
       CASE WHEN COL_LENGTH(N'dbo.tblEmployeeEmployment', N'DateEndOfContract') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'DateEndOfContract'
UNION ALL SELECT N'2026-11-23_Payroll_Post_Export',
       CASE WHEN OBJECT_ID(N'dbo.tblPayrollExportLog', N'U') IS NOT NULL
             AND COL_LENGTH(N'dbo.tblCutoff', N'PostedDate') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblPayrollExportLog, tblCutoff.PostedBy/PostedDate'
UNION ALL SELECT N'2026-11-25_Loan_InterestDefaults',
       CASE WHEN COL_LENGTH(N'dbo.tblLoan', N'DefaultRatePeriod') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblLoan.Default*'
UNION ALL SELECT N'2026-11-25_Loan_Offset',
       CASE WHEN COL_LENGTH(N'dbo.tblEmployeeLoan', N'OffsetRefundTxnId') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblEmployeeLoan.Offset*'
UNION ALL SELECT N'2026-11-25_Loan_OpeningPaid_Check', 1, 1, N'read-only check (baseline)'
UNION ALL SELECT N'2026-11-26_Payslip',
       CASE WHEN OBJECT_ID(N'dbo.tblPayslipEmailLog', N'U') IS NOT NULL
             AND COL_LENGTH(N'dbo.tblCompensation', N'IsPayslipAllowance') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblPayslipEmailLog, IsPayslipAllowance'
UNION ALL SELECT N'2026-11-27_Employee_Contract_MinimumWage',
       CASE WHEN OBJECT_ID(N'dbo.tblMinimumWage', N'U') IS NOT NULL
             AND COL_LENGTH(N'dbo.tblBranch', N'WageArea') IS NOT NULL
             AND COL_LENGTH(N'dbo.tblGeneralSettings', N'ContractMonths') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblMinimumWage, WageArea, ContractMonths'
UNION ALL SELECT N'2026-11-27_Employee_FixTransactions',
       CASE WHEN OBJECT_ID(N'dbo.tblEmployeeFixTxn', N'U') IS NOT NULL THEN 1 ELSE 0 END, 0,
       N'tblEmployeeFixTxn'
UNION ALL SELECT N'2026-11-28_Employee_JobClass_Optional',
       CASE WHEN EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.tblEmployeeEmployment')
                                                     AND name = N'JobClassId' AND is_nullable = 1) THEN 1 ELSE 0 END, 0,
       N'JobClassId NULL allowed'
UNION ALL SELECT N'2026-11-30_Create_payroll_app_Login',
       CASE WHEN EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'payroll_app') THEN 1 ELSE 0 END, 1,
       N'payroll_app user (optional sa LOCAL)'
UNION ALL SELECT N'2026-11-30_Employee_Import_EmailOptional',
       CASE WHEN EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.tblEmployee')
                                                     AND name = N'EmailAddress' AND is_nullable = 1) THEN 1 ELSE 0 END, 0,
       N'EmailAddress NULL allowed';

-- Itala ang mga nandiyan na (hindi pa nakatala)
INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
SELECT c.ScriptName, N'backfill: ' + ISNULL(c.Note, N'')
FROM @check c
WHERE c.IsPresent = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion v WHERE v.ScriptName = c.ScriptName);

PRINT CAST(@@ROWCOUNT AS VARCHAR(10)) + ' script(s) recorded by backfill.';

-- Report: ano ang kulang?
SELECT c.ScriptName,
       CASE WHEN c.IsPresent = 1 THEN 'OK'
            WHEN c.IsOptional = 1 THEN 'MISSING (optional)'
            ELSE 'MISSING - patakbuhin ang SQL\' + c.ScriptName + '.sql' END AS Status,
       c.Note
FROM @check c
ORDER BY c.ScriptName;

/* ---------- 3. Itala ang sarili KUNG kumpleto ang lahat ng required ---------- */
DECLARE @missing NVARCHAR(2000);
SELECT @missing = STUFF((SELECT N', ' + c.ScriptName
                         FROM @check c
                         WHERE c.IsPresent = 0 AND c.IsOptional = 0
                         ORDER BY c.ScriptName
                         FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(2000)'), 1, 2, N'');

IF @missing IS NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-01_SchemaVersion')
        INSERT INTO dbo.tblSchemaVersion (ScriptName, Note) VALUES (N'2026-12-01_SchemaVersion', N'Delivery 7: tblSchemaVersion');
    PRINT 'OK: kumpleto ang schema. Naitala ang 2026-12-01_SchemaVersion.';
END
ELSE
BEGIN
    RAISERROR('KULANG pa ang mga script na ito: %s. Patakbuhin muna ang mga iyon, tapos patakbuhin ulit ITO.', 16, 1, @missing);
END
GO

SET NOEXEC OFF;
GO
