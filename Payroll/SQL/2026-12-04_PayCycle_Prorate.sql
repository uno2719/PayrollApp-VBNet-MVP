/* =====================================================================
   2026-12-04  Pay Cycle: Prorate mid-cutoff (Delivery 10)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho), PAGKATAPOS ng
   2026-12-03_EffectiveDated_Tables.sql.
   Idempotent: pwedeng patakbuhin ulit (hindi na gagalawin ang setting kapag nandiyan na ang column).
   Compatible sa SQL Server 2008 R2.

   Ang ginagawa:
     1. tblPayCycle.ProrateMidCutoff BIT NOT NULL (default 1).
        Unang beses lang: Basic Salary cycles (RateBasis = 0) = 1, Daily Rate cycles (RateBasis = 1) = 0.
        (Walang epekto ang setting sa Daily Rate - Days Worked na ang basehan ng sahod.)
     2. Itinatala ang '2026-12-04_PayCycle_Prorate' sa tblSchemaVersion.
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

IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL OR OBJECT_ID(N'dbo.tblPayCycle', N'U') IS NULL
BEGIN
    RAISERROR('Wala pang dbo.tblSchemaVersion o dbo.tblPayCycle. Patakbuhin muna ang mga naunang script.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.tblPayCycle', N'ProrateMidCutoff') IS NULL
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        ALTER TABLE dbo.tblPayCycle
            ADD ProrateMidCutoff BIT NOT NULL
                CONSTRAINT DF_tblPayCycle_ProrateMidCutoff DEFAULT (1);

        -- Daily Rate cycles: 0 (dynamic SQL kasi bago pa lang ang column sa batch na ito)
        EXEC sp_executesql N'UPDATE dbo.tblPayCycle SET ProrateMidCutoff = 0 WHERE RateBasis = 1;';

        COMMIT TRANSACTION;
        PRINT 'Added tblPayCycle.ProrateMidCutoff (Basic Salary = 1, Daily Rate = 0)';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        DECLARE @msg NVARCHAR(2048);
        SET @msg = N'Failed (walang nabago): ' + ERROR_MESSAGE();
        RAISERROR(@msg, 16, 1);
        SET NOEXEC ON;
    END CATCH
END
ELSE
    PRINT 'tblPayCycle.ProrateMidCutoff already exists - skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-04_PayCycle_Prorate')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-04_PayCycle_Prorate', N'Delivery 10: Pay Cycle ProrateMidCutoff');
PRINT 'OK: 2026-12-04_PayCycle_Prorate';
GO

-- I-check: Basic Salary = 1, Daily Rate = 0
SELECT PayCycleType, RateBasis, CASE RateBasis WHEN 0 THEN 'Basic Salary' ELSE 'Daily Rate' END AS RateBasisText,
       ProrateMidCutoff, IsActive
FROM dbo.tblPayCycle
ORDER BY PayCycleId;
GO

SET NOEXEC OFF;
GO
