/* =====================================================================
   2026-12-05  GO-LIVE PREFLIGHT  (Delivery 11)  -  READ-ONLY
   ---------------------------------------------------------------------
   Patakbuhin sa SERVER (at LOCAL kung gusto) PAGKATAPOS ng lahat ng SQL script.
   Walang binabago - SELECT lang. Ligtas patakbuhin kahit ilang beses.
   Compatible sa SQL Server 2008 R2.
   Hindi ito itinatala sa tblSchemaVersion (walang schema change).
   RequiredSchemaScript ng app (v1.20.0): 2026-12-11_13thMonthPay  <- kapag binago ito sa AppConstants, palitan din sa #6.

   Lalabas na results (basahin isa-isa sa Results tab):
     1. Server + database info (version, edition, compatibility level, recovery model, laki)
     2. Mga SQL script: OK / MISSING (kasama ang dapat patakbuhin)
     3. payroll_app user: nandiyan ba, naka-link ba sa login (hindi "orphaned"), may tamang roles ba
     4. Huling backup ng database na ito (galing sa msdb)
     5. Bilang ng rows ng mahahalagang table (para makita kung may laman na ang setup)
     6. BUOD: READY / HINDI PA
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

/* ---------- 1. Server + database info ---------- */
SELECT CAST(SERVERPROPERTY('ServerName')     AS NVARCHAR(128)) AS ServerName,
       CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(50))  AS ProductVersion,
       CAST(SERVERPROPERTY('ProductLevel')   AS NVARCHAR(50))  AS ProductLevel,   -- RTM / SP1 / SP2 / SP3
       CAST(SERVERPROPERTY('Edition')        AS NVARCHAR(128)) AS Edition,
       d.name                 AS DatabaseName,
       d.compatibility_level  AS CompatLevel,          -- 100 = SQL 2008 / 2008 R2
       d.recovery_model_desc  AS RecoveryModel,
       d.collation_name       AS Collation,
       (SELECT CAST(SUM(CAST(f.size AS BIGINT)) * 8 / 1024 AS INT) FROM sys.database_files f WHERE f.type = 0) AS DataMB,
       (SELECT CAST(SUM(CAST(f.size AS BIGINT)) * 8 / 1024 AS INT) FROM sys.database_files f WHERE f.type = 1) AS LogMB
FROM sys.databases d
WHERE d.name = DB_NAME();
GO

/* ---------- 2. Mga SQL script (tblSchemaVersion) ---------- */
DECLARE @scripts TABLE (SortNo INT NOT NULL, ScriptName NVARCHAR(200) NOT NULL, Kind VARCHAR(20) NOT NULL);
INSERT INTO @scripts (SortNo, ScriptName, Kind)
          SELECT  1, N'2026-10-20_PayrollResults',                 'required'
UNION ALL SELECT  2, N'2026-10-21_DaysWorked_To_Basic',            'optional'
UNION ALL SELECT  3, N'2026-11-06_Settings_DeleteCheck_Preflight', 'optional'
UNION ALL SELECT  4, N'2026-11-11_Employee_Phase3_Files',          'required'
UNION ALL SELECT  5, N'2026-11-12_Employee_Rehire',                'required'
UNION ALL SELECT  6, N'2026-11-13_Employee_EndOfContract_Salary',  'required'
UNION ALL SELECT  7, N'2026-11-23_Payroll_Post_Export',            'required'
UNION ALL SELECT  8, N'2026-11-25_Loan_InterestDefaults',          'required'
UNION ALL SELECT  9, N'2026-11-25_Loan_Offset',                    'required'
UNION ALL SELECT 10, N'2026-11-25_Loan_OpeningPaid_Check',         'optional'
UNION ALL SELECT 11, N'2026-11-26_Payslip',                        'required'
UNION ALL SELECT 12, N'2026-11-27_Employee_Contract_MinimumWage',  'required'
UNION ALL SELECT 13, N'2026-11-27_Employee_FixTransactions',       'required'
UNION ALL SELECT 14, N'2026-11-28_Employee_JobClass_Optional',     'required'
UNION ALL SELECT 15, N'2026-11-30_Create_payroll_app_Login',       'required-SERVER'
UNION ALL SELECT 16, N'2026-11-30_Employee_Import_EmailOptional',  'required'
UNION ALL SELECT 17, N'2026-12-01_SchemaVersion',                  'required'
UNION ALL SELECT 18, N'2026-12-02_AuditLog',                       'required'
UNION ALL SELECT 19, N'2026-12-03_EffectiveDated_Tables',          'required'
UNION ALL SELECT 20, N'2026-12-04_PayCycle_Prorate',               'required'
UNION ALL SELECT 21, N'2026-12-04_13thMonth_Payslip',             'required'    -- 13th month payslip email log
UNION ALL SELECT 22, N'2026-12-06_Reports_Register_Remittance',   'required'    -- D12: modules lang (Payroll Register / Remittance Summary)
UNION ALL SELECT 23, N'2026-12-07_RetroPay',                      'required'    -- D13
UNION ALL SELECT 24, N'2026-12-10_Reports_WithholdingTax',        'required'    -- D18
UNION ALL SELECT 25, N'2026-12-11_13thMonthPay',                  'required'    -- D14: ito ang tinitingnan ng app (RequiredSchemaScript)
UNION ALL SELECT 26, N'2026-12-12_Dashboard',                     'optional';   -- D19: permission na "Dashboard - Payroll amounts"

IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL
BEGIN
    SELECT s.SortNo, s.ScriptName, s.Kind, 'UNKNOWN - wala pang tblSchemaVersion. Patakbuhin ang 2026-12-01_SchemaVersion.sql' AS Status
    FROM @scripts s ORDER BY s.SortNo;
END
ELSE
BEGIN
    SELECT s.SortNo, s.ScriptName, s.Kind,
           CASE WHEN v.ScriptName IS NOT NULL THEN 'OK'
                WHEN s.Kind = 'optional' THEN 'not recorded (optional - ok lang)'
                ELSE 'MISSING - patakbuhin ang SQL\' + s.ScriptName + '.sql' END AS Status,
           v.AppliedOn, v.AppliedBy
    FROM @scripts s
    LEFT JOIN dbo.tblSchemaVersion v ON v.ScriptName = s.ScriptName
    ORDER BY s.SortNo;
END
GO

/* ---------- 3. payroll_app user ---------- */
SELECT N'payroll_app' AS DbUser,
       CASE WHEN p.name IS NULL THEN 'MISSING - patakbuhin ang 2026-11-30_Create_payroll_app_Login.sql'
            WHEN sp.sid IS NULL THEN 'ORPHANED - walang login na tugma (karaniwan pagkatapos mag-restore sa ibang server). Patakbuhin ulit ang 2026-11-30_Create_payroll_app_Login.sql'
            ELSE 'OK' END AS Status,
       ISNULL(IS_ROLEMEMBER(N'db_datareader', N'payroll_app'), 0) AS IsDataReader,
       ISNULL(IS_ROLEMEMBER(N'db_datawriter', N'payroll_app'), 0) AS IsDataWriter,
       CASE WHEN EXISTS (SELECT 1 FROM sys.database_permissions dp
                         WHERE dp.grantee_principal_id = p.principal_id
                           AND dp.permission_name = N'EXECUTE' AND dp.state IN ('G', 'W')
                           AND dp.class = 0) THEN 1 ELSE 0 END AS HasExecute
FROM (SELECT 1 AS x) dummy
LEFT JOIN sys.database_principals p  ON p.name = N'payroll_app'
LEFT JOIN sys.server_principals   sp ON sp.sid = p.sid;
GO

/* ---------- 4. Huling backup (msdb) ---------- */
SELECT DB_NAME() AS DatabaseName,
       MAX(CASE WHEN b.type = 'D' AND b.is_copy_only = 0 THEN b.backup_finish_date END) AS LastFullBackup,
       MAX(CASE WHEN b.type = 'D' AND b.is_copy_only = 1 THEN b.backup_finish_date END) AS LastCopyOnlyBackup,
       MAX(CASE WHEN b.type = 'I' THEN b.backup_finish_date END)                        AS LastDiffBackup,
       MAX(CASE WHEN b.type = 'L' THEN b.backup_finish_date END)                        AS LastLogBackup,
       CASE WHEN MAX(CASE WHEN b.type = 'D' THEN b.backup_finish_date END) IS NULL
                 THEN 'WALANG BACKUP - patakbuhin ang 2026-12-05_GoLive_Backup.sql'
            WHEN MAX(CASE WHEN b.type = 'D' THEN b.backup_finish_date END) < DATEADD(DAY, -1, GETDATE())
                 THEN 'LUMA na (mahigit 1 araw) - mag-backup muna'
            ELSE 'OK' END AS Status
FROM msdb.dbo.backupset b
WHERE b.database_name = DB_NAME();
GO

/* ---------- 5. Laman ng mahahalagang table (row count, walang column na inaasahan) ---------- */
DECLARE @t TABLE (SortNo INT NOT NULL, TableName SYSNAME NOT NULL, Purpose NVARCHAR(100) NOT NULL);
INSERT INTO @t (SortNo, TableName, Purpose)
          SELECT  1, N'tblCompany',              N'Company profile'
UNION ALL SELECT  2, N'tblUsers',                N'App users'
UNION ALL SELECT  3, N'tblUserModuleAccess',     N'Module access ng users'
UNION ALL SELECT  4, N'tblGeneralSettings',      N'General settings'
UNION ALL SELECT  5, N'tblPayCycle',             N'Pay cycles'
UNION ALL SELECT  6, N'tblCutoff',               N'Cutoffs'
UNION ALL SELECT  7, N'tblStatutorySSS',         N'SSS table'
UNION ALL SELECT  8, N'tblStatutoryPhilHealth',  N'PhilHealth table'
UNION ALL SELECT  9, N'tblStatutoryPagIbig',     N'Pag-IBIG table'
UNION ALL SELECT 10, N'tblIncomeTaxSemiMonthly', N'Withholding tax (semi-monthly)'
UNION ALL SELECT 11, N'tblMinimumWage',          N'Minimum wage rates'
UNION ALL SELECT 12, N'tblEmployee',             N'Employees'
UNION ALL SELECT 13, N'tblEmployeeLoan',         N'Employee loans (Loans > Import)'
UNION ALL SELECT 14, N'tblPayrollResult',        N'Computed payroll'
UNION ALL SELECT 15, N'tblAuditLog',             N'Audit log';

SELECT t.SortNo, t.TableName, t.Purpose,
       CASE WHEN o.object_id IS NULL THEN NULL
            ELSE (SELECT SUM(p.rows) FROM sys.partitions p
                  WHERE p.object_id = o.object_id AND p.index_id IN (0, 1)) END AS RowCountApprox,
       CASE WHEN o.object_id IS NULL THEN 'TABLE MISSING' ELSE '' END AS Note
FROM @t t
LEFT JOIN sys.objects o ON o.object_id = OBJECT_ID(N'dbo.' + t.TableName) AND o.type = 'U'
ORDER BY t.SortNo;
GO

/* ---------- 6. BUOD ---------- */
DECLARE @problems NVARCHAR(1000);
SET @problems = N'';

IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL
    SET @problems = @problems + N' [walang tblSchemaVersion]';
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-11_13thMonthPay')
    SET @problems = @problems + N' [kulang ang SQL scripts - tingnan ang result #2]';

IF NOT EXISTS (SELECT 1 FROM sys.database_principals p JOIN sys.server_principals sp ON sp.sid = p.sid
               WHERE p.name = N'payroll_app')
    SET @problems = @problems + N' [payroll_app missing/orphaned - ok lang kung LOCAL]';

IF NOT EXISTS (SELECT 1 FROM msdb.dbo.backupset b
               WHERE b.database_name = DB_NAME() AND b.type = 'D'
                 AND b.backup_finish_date >= DATEADD(DAY, -1, GETDATE()))
    SET @problems = @problems + N' [walang full backup sa nakaraang 24 oras]';

SELECT CASE WHEN @problems = N'' THEN 'READY' ELSE 'HINDI PA:' + @problems END AS GoLivePreflight;
GO

SET NOEXEC OFF;
GO
