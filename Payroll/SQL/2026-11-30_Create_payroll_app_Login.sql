/* ============================================================
   2026-11-30_Create_payroll_app_Login.sql
   ------------------------------------------------------------
   Sariling SQL login ng Payroll app (para HINDI na "sa" ang gamit ng app).
   Puwedeng patakbuhin nang paulit-ulit (idempotent). Patakbuhin sa LOCAL at sa SERVER.

   PAANO:
     1. Palitan ang password sa @Password sa ibaba (malakas, 12+ characters).
        HUWAG i-commit sa git ang file na may totoong password.
     2. Kumonekta sa SQL Server bilang sysadmin (hal. sa) sa SSMS.
     3. Siguraduhing ang PAYROLL DATABASE ang naka-select (dropdown sa SSMS / USE).
        Hal.  USE PayrollDB;  (palitan kung iba ang pangalan sa LOCAL)
     4. Execute.
     5. Sa bawat PC: Database Settings -> SQL Username = payroll_app, Password = ang nilagay mo.

   PERMISSIONS: basa + sulat sa tables (db_datareader + db_datawriter) at EXECUTE.
   Walang DDL (CREATE/ALTER/DROP): ang mga SQL script ng delivery ay patakbuhin pa rin
   gamit ang sa / admin login, hindi ang payroll_app.

   KUNG MAY MALI (rollback):
       USE <PayrollDB>;  DROP USER payroll_app;
       USE master;       DROP LOGIN payroll_app;
   ============================================================ */
SET NOCOUNT ON;

DECLARE @Password NVARCHAR(128) = N'CHANGE_ME_Strong#Password1';   -- <<< PALITAN

IF @Password = N'CHANGE_ME_Strong#Password1'
BEGIN
    RAISERROR(N'Palitan muna ang @Password bago patakbuhin.', 16, 1);
    RETURN;
END

IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR(N'I-select muna ang Payroll database (USE <PayrollDB>) bago patakbuhin.', 16, 1);
    RETURN;
END

IF OBJECT_ID(N'dbo.tblEmployee', N'U') IS NULL
BEGIN
    RAISERROR(N'Mukhang hindi ito ang Payroll database (walang dbo.tblEmployee).', 16, 1);
    RETURN;
END

DECLARE @sql NVARCHAR(MAX);

/* 1. LOGIN (server level) */
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'payroll_app')
BEGIN
    SET @sql = N'CREATE LOGIN [payroll_app] WITH PASSWORD = ' + QUOTENAME(@Password, '''') +
               N', DEFAULT_DATABASE = ' + QUOTENAME(DB_NAME()) +
               N', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;';
    EXEC (@sql);
    PRINT N'Created LOGIN payroll_app.';
END
ELSE
BEGIN
    -- Nandiyan na: i-update lang ang password at siguraduhing naka-enable.
    SET @sql = N'ALTER LOGIN [payroll_app] WITH PASSWORD = ' + QUOTENAME(@Password, '''') + N';';
    EXEC (@sql);
    ALTER LOGIN [payroll_app] ENABLE;
    PRINT N'LOGIN payroll_app already exists - password updated.';
END

/* 2. USER sa Payroll database */
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'payroll_app')
BEGIN
    CREATE USER [payroll_app] FOR LOGIN [payroll_app] WITH DEFAULT_SCHEMA = [dbo];
    PRINT N'Created USER payroll_app in ' + DB_NAME() + N'.';
END
ELSE
BEGIN
    -- Kung na-restore ang DB galing sa ibang server, puwedeng "orphaned" ang user: ikabit ulit sa login.
    ALTER USER [payroll_app] WITH LOGIN = [payroll_app];
    PRINT N'USER payroll_app already exists - re-linked to the login.';
END

/* 3. PERMISSIONS */
IF ISNULL(IS_ROLEMEMBER(N'db_datareader', N'payroll_app'), 0) = 0 EXEC sp_addrolemember N'db_datareader', N'payroll_app';   -- (sp_addrolemember: gumagana pati SQL 2008 R2)
IF ISNULL(IS_ROLEMEMBER(N'db_datawriter', N'payroll_app'), 0) = 0 EXEC sp_addrolemember N'db_datawriter', N'payroll_app';
GRANT EXECUTE TO [payroll_app];

/* 4. CHECK */
SELECT  DB_NAME()                                        AS DatabaseName,
        dp.name                                          AS UserName,
        IS_ROLEMEMBER(N'db_datareader', dp.name)         AS IsDataReader,
        IS_ROLEMEMBER(N'db_datawriter', dp.name)         AS IsDataWriter,
        sp.is_disabled                                   AS LoginDisabled
FROM sys.database_principals dp
JOIN sys.server_principals sp ON sp.sid = dp.sid
WHERE dp.name = N'payroll_app';

PRINT N'Done. Next: Database Settings sa bawat PC -> SQL Username = payroll_app.';
