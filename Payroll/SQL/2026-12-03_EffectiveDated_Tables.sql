/* =====================================================================
   2026-12-03  Effective-dated statutory at tax tables  (Delivery 9 - #6)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho), PAGKATAPOS ng
   2026-12-02_AuditLog.sql.
   Idempotent: pwedeng patakbuhin ulit nang walang sira (hindi na gagalawin
   ang mga row na may EffectiveFrom na).
   Compatible sa SQL Server 2008 R2.

   Ang ginagawa:
     1. EffectiveFrom DATE NOT NULL sa 8 table:
          tblStatutorySSS, tblStatutoryPhilHealth, tblStatutoryPagIbig,
          tblIncomeTaxYearly/Monthly/SemiMonthly/Weekly/Daily.
        Ang mga KASALUKUYANG row ay nilalagyan ng petsa sa ibaba (@Start...).
        Lahat ng row na may parehong EffectiveFrom = iisang "version" ng table.
     2. Tax tables: ang lumang unique index (SalaryFrom, active lang) ay pinalitan ng
        (EffectiveFrom, SalaryFrom) - para pwedeng may parehong SalaryFrom ang magkaibang version.
        Statutory tables: index (EffectiveFrom, SalaryFrom) para sa bilis.
     3. tblPayrollResultBracket.EffectiveFrom (snapshot ng version na ginamit sa processed payroll);
        ang mga lumang snapshot ay pinupunan mula sa source row.
     4. Itinatala ang '2026-12-03_EffectiveDated_Tables' sa tblSchemaVersion.
     5. Ipinapakita ang buod (bawat table: version at bilang ng row) para ma-check.

   >>> MGA PETSA NG KASALUKUYANG TABLES (palitan kung iba ang rates na naka-encode sa DB ninyo) <<<
        SSS         2025-01-01  (15% rate, MSC 5,000 - 35,000 - SSS Circular 2024-006)
        PhilHealth  2024-01-01  (5% premium, floor 10,000 / ceiling 100,000)
        Pag-IBIG    2024-02-01  (max Fund Salary 10,000 -> 200 EE / 200 ER)
        BIR tax     2023-01-01  (TRAIN 2nd schedule, lahat ng 5 tax tables)
   Kapag mali pala ang petsa, pwede rin itong itama sa app: Settings > Statutory / Income Tax Table >
   "Change date..." (hangga't hindi pa nagagamit ang version sa processed payroll).
   ===================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

DECLARE @db SYSNAME;
SET @db = DB_NAME();
IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database (%s). I-select muna ang Payroll database sa SSMS, tapos patakbuhin ulit.', 16, 1, @db);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL
BEGIN
    RAISERROR('Wala pang dbo.tblSchemaVersion. Patakbuhin muna ang 2026-12-01_SchemaVersion.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. EffectiveFrom sa 8 table ---------- */
DECLARE @StartSSS        DATE; SET @StartSSS        = '2025-01-01';
DECLARE @StartPhilHealth DATE; SET @StartPhilHealth = '2024-01-01';
DECLARE @StartPagIbig    DATE; SET @StartPagIbig    = '2024-02-01';
DECLARE @StartTax        DATE; SET @StartTax        = '2023-01-01';

DECLARE @t TABLE (Seq INT IDENTITY(1,1), TableName SYSNAME, StartDate DATE);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblStatutorySSS',          @StartSSS);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblStatutoryPhilHealth',   @StartPhilHealth);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblStatutoryPagIbig',      @StartPagIbig);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblIncomeTaxYearly',       @StartTax);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblIncomeTaxMonthly',      @StartTax);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblIncomeTaxSemiMonthly',  @StartTax);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblIncomeTaxWeekly',       @StartTax);
INSERT INTO @t (TableName, StartDate) VALUES (N'tblIncomeTaxDaily',        @StartTax);

DECLARE @i INT, @n INT, @tbl SYSNAME, @start DATE, @sql NVARCHAR(MAX), @rows INT;
SELECT @i = 1, @n = COUNT(*) FROM @t;

BEGIN TRY
    BEGIN TRANSACTION;

    WHILE @i <= @n
    BEGIN
        SELECT @tbl = TableName, @start = StartDate FROM @t WHERE Seq = @i;

        IF OBJECT_ID(N'dbo.' + @tbl, N'U') IS NULL
        BEGIN
            PRINT 'Skip (wala ang table): ' + @tbl;
        END
        ELSE
        BEGIN
            -- a) column (NULL muna, para malagyan ang mga lumang row)
            IF COL_LENGTH(N'dbo.' + @tbl, N'EffectiveFrom') IS NULL
            BEGIN
                SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@tbl) + N' ADD EffectiveFrom DATE NULL;';
                EXEC sp_executesql @sql;
                PRINT 'Added EffectiveFrom: ' + @tbl;
            END

            -- b) lagyan ng petsa ang mga row na wala pa
            SET @sql = N'UPDATE dbo.' + QUOTENAME(@tbl) + N' SET EffectiveFrom = @start WHERE EffectiveFrom IS NULL; SET @rows = @@ROWCOUNT;';
            EXEC sp_executesql @sql, N'@start DATE, @rows INT OUTPUT', @start = @start, @rows = @rows OUTPUT;
            IF @rows > 0 PRINT '  ' + @tbl + ': ' + CAST(@rows AS VARCHAR(10)) + ' row(s) set to ' + CONVERT(VARCHAR(10), @start, 120);

            -- c) NOT NULL na
            IF EXISTS (SELECT 1 FROM sys.columns
                       WHERE object_id = OBJECT_ID(N'dbo.' + @tbl) AND name = N'EffectiveFrom' AND is_nullable = 1)
            BEGIN
                SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@tbl) + N' ALTER COLUMN EffectiveFrom DATE NOT NULL;';
                EXEC sp_executesql @sql;
            END
        END

        SET @i = @i + 1;
    END

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @msg NVARCHAR(2048);
    SET @msg = N'Step 1 failed (walang nabago): ' + ERROR_MESSAGE();
    RAISERROR(@msg, 16, 1);
    SET NOEXEC ON;
END CATCH
GO

/* ---------- 2. Indexes ---------- */
-- Tax tables: unique (EffectiveFrom, SalaryFrom) para sa active rows; tanggal ang lumang unique (SalaryFrom).
DECLARE @tax TABLE (Seq INT IDENTITY(1,1), TableName SYSNAME);
INSERT INTO @tax (TableName) VALUES (N'tblIncomeTaxYearly');
INSERT INTO @tax (TableName) VALUES (N'tblIncomeTaxMonthly');
INSERT INTO @tax (TableName) VALUES (N'tblIncomeTaxSemiMonthly');
INSERT INTO @tax (TableName) VALUES (N'tblIncomeTaxWeekly');
INSERT INTO @tax (TableName) VALUES (N'tblIncomeTaxDaily');

DECLARE @i INT, @n INT, @tbl SYSNAME, @oldIx SYSNAME, @newIx SYSNAME, @sql NVARCHAR(MAX);
SELECT @i = 1, @n = COUNT(*) FROM @tax;
WHILE @i <= @n
BEGIN
    SELECT @tbl = TableName FROM @tax WHERE Seq = @i;
    SET @oldIx = N'UX_' + @tbl + N'_SalaryFrom';
    SET @newIx = N'UX_' + @tbl + N'_Eff_SalaryFrom';

    IF OBJECT_ID(N'dbo.' + @tbl, N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.' + @tbl) AND name = @oldIx)
        BEGIN
            SET @sql = N'DROP INDEX ' + QUOTENAME(@oldIx) + N' ON dbo.' + QUOTENAME(@tbl) + N';';
            EXEC sp_executesql @sql;
            PRINT 'Dropped ' + @oldIx;
        END

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.' + @tbl) AND name = @newIx)
        BEGIN
            SET @sql = N'CREATE UNIQUE NONCLUSTERED INDEX ' + QUOTENAME(@newIx) + N' ON dbo.' + QUOTENAME(@tbl) +
                       N' (EffectiveFrom ASC, SalaryFrom ASC) WHERE (IsActive = 1);';
            EXEC sp_executesql @sql;
            PRINT 'Created ' + @newIx;
        END
    END
    SET @i = @i + 1;
END
GO

-- Statutory tables: hindi unique (walang ganoong index dati), para sa bilis lang.
DECLARE @st TABLE (Seq INT IDENTITY(1,1), TableName SYSNAME);
INSERT INTO @st (TableName) VALUES (N'tblStatutorySSS');
INSERT INTO @st (TableName) VALUES (N'tblStatutoryPhilHealth');
INSERT INTO @st (TableName) VALUES (N'tblStatutoryPagIbig');

DECLARE @i INT, @n INT, @tbl SYSNAME, @ix SYSNAME, @sql NVARCHAR(MAX);
SELECT @i = 1, @n = COUNT(*) FROM @st;
WHILE @i <= @n
BEGIN
    SELECT @tbl = TableName FROM @st WHERE Seq = @i;
    SET @ix = N'IX_' + @tbl + N'_Eff_SalaryFrom';
    IF OBJECT_ID(N'dbo.' + @tbl, N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.' + @tbl) AND name = @ix)
    BEGIN
        SET @sql = N'CREATE NONCLUSTERED INDEX ' + QUOTENAME(@ix) + N' ON dbo.' + QUOTENAME(@tbl) + N' (EffectiveFrom ASC, SalaryFrom ASC);';
        EXEC sp_executesql @sql;
        PRINT 'Created ' + @ix;
    END
    SET @i = @i + 1;
END
GO

/* ---------- 3. Snapshot sa processed payroll ---------- */
IF OBJECT_ID(N'dbo.tblPayrollResultBracket', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.tblPayrollResultBracket', N'EffectiveFrom') IS NULL
BEGIN
    ALTER TABLE dbo.tblPayrollResultBracket ADD EffectiveFrom DATE NULL;
    PRINT 'Added tblPayrollResultBracket.EffectiveFrom';
END
GO

-- Punan ang mga lumang snapshot mula sa source row (kung umiiral pa ang row).
IF OBJECT_ID(N'dbo.tblPayrollResultBracket', N'U') IS NOT NULL
BEGIN
    DECLARE @src TABLE (Seq INT IDENTITY(1,1), TableName SYSNAME, IdColumn SYSNAME);
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblStatutorySSS', N'SSSId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblStatutoryPhilHealth', N'PhilHealthId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblStatutoryPagIbig', N'PagIbigId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblIncomeTaxYearly', N'IncomeTaxYearlyId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblIncomeTaxMonthly', N'IncomeTaxMonthlyId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblIncomeTaxSemiMonthly', N'IncomeTaxSemiMonthlyId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblIncomeTaxWeekly', N'IncomeTaxWeeklyId');
    INSERT INTO @src (TableName, IdColumn) VALUES (N'tblIncomeTaxDaily', N'IncomeTaxDailyId');

    DECLARE @i INT, @n INT, @tbl SYSNAME, @idc SYSNAME, @sql NVARCHAR(MAX);
    SELECT @i = 1, @n = COUNT(*) FROM @src;
    WHILE @i <= @n
    BEGIN
        SELECT @tbl = TableName, @idc = IdColumn FROM @src WHERE Seq = @i;
        IF OBJECT_ID(N'dbo.' + @tbl, N'U') IS NOT NULL AND COL_LENGTH(N'dbo.' + @tbl, N'EffectiveFrom') IS NOT NULL
        BEGIN
            SET @sql = N'UPDATE b SET b.EffectiveFrom = s.EffectiveFrom
                         FROM dbo.tblPayrollResultBracket b
                              INNER JOIN dbo.' + QUOTENAME(@tbl) + N' s ON s.' + QUOTENAME(@idc) + N' = b.SourceId
                         WHERE b.SourceTable = @tbl AND b.EffectiveFrom IS NULL;';
            EXEC sp_executesql @sql, N'@tbl SYSNAME', @tbl = @tbl;
        END
        SET @i = @i + 1;
    END
END
GO

/* ---------- 4. Schema version ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-03_EffectiveDated_Tables')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-03_EffectiveDated_Tables', N'Delivery 9: EffectiveFrom sa statutory/tax tables (#6)');
PRINT 'OK: 2026-12-03_EffectiveDated_Tables';
GO

/* ---------- 5. Buod (i-check: tama ba ang mga petsa at bilang ng row?) ---------- */
SELECT 'tblStatutorySSS' AS TableName, EffectiveFrom, COUNT(*) AS [RowCount], SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) AS ActiveRows FROM dbo.tblStatutorySSS GROUP BY EffectiveFrom
UNION ALL SELECT 'tblStatutoryPhilHealth', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblStatutoryPhilHealth GROUP BY EffectiveFrom
UNION ALL SELECT 'tblStatutoryPagIbig', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblStatutoryPagIbig GROUP BY EffectiveFrom
UNION ALL SELECT 'tblIncomeTaxYearly', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblIncomeTaxYearly GROUP BY EffectiveFrom
UNION ALL SELECT 'tblIncomeTaxMonthly', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblIncomeTaxMonthly GROUP BY EffectiveFrom
UNION ALL SELECT 'tblIncomeTaxSemiMonthly', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblIncomeTaxSemiMonthly GROUP BY EffectiveFrom
UNION ALL SELECT 'tblIncomeTaxWeekly', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblIncomeTaxWeekly GROUP BY EffectiveFrom
UNION ALL SELECT 'tblIncomeTaxDaily', EffectiveFrom, COUNT(*), SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) FROM dbo.tblIncomeTaxDaily GROUP BY EffectiveFrom
ORDER BY TableName, EffectiveFrom DESC;
GO

SET NOEXEC OFF;
GO
