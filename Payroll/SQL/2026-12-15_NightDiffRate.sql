/* =====================================================================
   2026-12-15  NIGHT DIFF RATE  (Delivery 22, v1.22.0)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pareho), naka-select ang PAYROLL database.
   Idempotent: pwedeng ulitin. SQL Server 2008 R2. Hindi kailangan ng sysadmin
   (db_owner / ddladmin ng Payroll DB ay sapat).

   KAILANGAN ITO NG APP v1.22.0 (RequiredSchemaScript = 2026-12-15_NightDiffRate).

   Ang ginagawa:
     1. tblCompensation.Rate   DECIMAL(9,4) NOT NULL DEFAULT 1
          - multiplier ng Hourly/Daily Rate ng empleyado (gaya ng Rate ng Overtime/Holiday).
          - 1 = 100% (lahat ng lumang code ay 1 -> walang nagbabago sa computation nila).
          - NDIF = 0.10 (10%). I-set ito ni Ma'am sa Payroll Settings > Compensation.
     2. tblOvertime.Rate at tblHoliday.Rate: DECIMAL(18,2) -> DECIMAL(18,4)
          - para sa ND sa OT/holiday na may 3 decimals (hal. NDOT 0.125, ND sa OT ng special holiday 0.169).
          - Dati: ang 0.125 ay nagiging 0.13 sa pag-save. Walang nababago sa mga lumang value.
     3. tblGeneralSettings.NightDiffCodeId INT NULL + FK sa tblCompensation (Code Mapping > Night Diff. Code).
     4. tblSchemaVersion.

   HINDI ginagalaw: ang mga naka-save na Payroll Results (snapshot ang RateUsed/Amount doon).

   ROLLBACK (kung kailangan, BAGO gamitin ang bagong app):
     ALTER TABLE dbo.tblGeneralSettings DROP CONSTRAINT FK_GeneralSettings_NightDiffCode;
     ALTER TABLE dbo.tblGeneralSettings DROP COLUMN NightDiffCodeId;
     ALTER TABLE dbo.tblCompensation DROP CONSTRAINT DF_tblCompensation_Rate;
     ALTER TABLE dbo.tblCompensation DROP CONSTRAINT CK_tblCompensation_Rate;
     ALTER TABLE dbo.tblCompensation DROP COLUMN Rate;
     DELETE FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-15_NightDiffRate';
     (ang DECIMAL(18,4) ng Overtime/Holiday ay ligtas iwan.)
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
ELSE IF OBJECT_ID(N'dbo.tblCompensation', N'U') IS NULL OR OBJECT_ID(N'dbo.tblGeneralSettings', N'U') IS NULL
BEGIN
    RAISERROR('Mukhang hindi ito ang Payroll database (walang dbo.tblCompensation / dbo.tblGeneralSettings).', 16, 1);
    SET NOEXEC ON;
END
GO

/* 1) tblCompensation.Rate */
IF COL_LENGTH('dbo.tblCompensation', 'Rate') IS NULL
BEGIN
    ALTER TABLE dbo.tblCompensation
        ADD Rate DECIMAL(9,4) NOT NULL CONSTRAINT DF_tblCompensation_Rate DEFAULT (1);
    PRINT 'OK: added tblCompensation.Rate (lahat ng row = 1)';
END
ELSE PRINT 'OK: tblCompensation.Rate already exists';
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_tblCompensation_Rate' AND parent_object_id = OBJECT_ID(N'dbo.tblCompensation'))
BEGIN
    ALTER TABLE dbo.tblCompensation WITH CHECK
        ADD CONSTRAINT CK_tblCompensation_Rate CHECK (Rate > 0 AND Rate <= 10);
    PRINT 'OK: CK_tblCompensation_Rate (0 < Rate <= 10)';
END
GO

/* 2) tblOvertime.Rate / tblHoliday.Rate -> 4 decimals (precision/scale lang, parehong DECIMAL) */
IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'dbo.tblOvertime') AND name = N'Rate' AND scale < 4)
BEGIN
    ALTER TABLE dbo.tblOvertime ALTER COLUMN Rate DECIMAL(18,4) NOT NULL;
    PRINT 'OK: tblOvertime.Rate = DECIMAL(18,4)';
END
ELSE PRINT 'OK: tblOvertime.Rate already 4 decimals';
GO

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'dbo.tblHoliday') AND name = N'Rate' AND scale < 4)
BEGIN
    ALTER TABLE dbo.tblHoliday ALTER COLUMN Rate DECIMAL(18,4) NOT NULL;
    PRINT 'OK: tblHoliday.Rate = DECIMAL(18,4)';
END
ELSE PRINT 'OK: tblHoliday.Rate already 4 decimals';
GO

/* 3) tblGeneralSettings.NightDiffCodeId (opsyonal na mapping) */
IF COL_LENGTH('dbo.tblGeneralSettings', 'NightDiffCodeId') IS NULL
BEGIN
    ALTER TABLE dbo.tblGeneralSettings ADD NightDiffCodeId INT NULL;
    PRINT 'OK: added tblGeneralSettings.NightDiffCodeId';
END
ELSE PRINT 'OK: tblGeneralSettings.NightDiffCodeId already exists';
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_GeneralSettings_NightDiffCode' AND parent_object_id = OBJECT_ID(N'dbo.tblGeneralSettings'))
BEGIN
    ALTER TABLE dbo.tblGeneralSettings WITH CHECK
        ADD CONSTRAINT FK_GeneralSettings_NightDiffCode FOREIGN KEY (NightDiffCodeId)
        REFERENCES dbo.tblCompensation (CompensationId);
    PRINT 'OK: FK_GeneralSettings_NightDiffCode';
END
GO

/* 4) tblSchemaVersion */
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NOT NULL
BEGIN
    EXEC (N'IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N''2026-12-15_NightDiffRate'')
              INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
              VALUES (N''2026-12-15_NightDiffRate'', N''D22 Night Diff: tblCompensation.Rate, OT/Holiday Rate 4 decimals, tblGeneralSettings.NightDiffCodeId'');');
END
PRINT 'OK: 2026-12-15_NightDiffRate';
GO

SET NOEXEC OFF;
GO

/* CHECK 1: mga Compensation na mukhang Night Diff (dapat Hours, Rate 0.10) */
SELECT CompensationId, Code, Description, Component2316,
       CASE InputUnit WHEN 0 THEN 'Hours' WHEN 1 THEN 'Minutes' WHEN 2 THEN 'Days' ELSE 'Amount' END AS InputUnit,
       Rate, IsActive
FROM dbo.tblCompensation
WHERE Component2316 = 'NDIF' OR Code LIKE 'ND%' OR Description LIKE '%NIGHT%'
ORDER BY Code;

/* CHECK 2: Rate ng Overtime / Holiday (4 decimals na) */
SELECT 'OVERTIME' AS Catalog, Code, Description, Rate, IsActive FROM dbo.tblOvertime
UNION ALL
SELECT 'HOLIDAY', Code, Description, Rate, IsActive FROM dbo.tblHoliday
ORDER BY 1, 2;

/* CHECK 3: column types */
SELECT OBJECT_NAME(object_id) AS TableName, name, TYPE_NAME(user_type_id) AS DataType, [precision], scale
FROM sys.columns
WHERE (object_id = OBJECT_ID(N'dbo.tblCompensation') AND name = N'Rate')
   OR (object_id IN (OBJECT_ID(N'dbo.tblOvertime'), OBJECT_ID(N'dbo.tblHoliday')) AND name = N'Rate')
   OR (object_id = OBJECT_ID(N'dbo.tblGeneralSettings') AND name = N'NightDiffCodeId');

/* CHECK 4 (MAHALAGA): Rate na naka-PERCENT (hal. 125) imbes na multiplier (1.25).
   Ang Process ay nagmu-multiply nang direkta: 8 hrs x 80 x 125 = 80,000 (dapat 800). Dapat 0 rows dito. */
SELECT 'OVERTIME' AS Catalog, Code, Description, Rate,
       (SELECT COUNT(*) FROM dbo.tblPayrollResultLine l WHERE l.Category = 'OVERTIME' AND l.Code = o.Code) AS ResultLines
FROM dbo.tblOvertime o WHERE Rate > 10
UNION ALL
SELECT 'HOLIDAY', Code, Description, Rate,
       (SELECT COUNT(*) FROM dbo.tblPayrollResultLine l WHERE l.Category = 'HOLIDAY' AND l.Code = h.Code)
FROM dbo.tblHoliday h WHERE Rate > 10;

/* AYUSIN (kung may lumabas sa CHECK 4) - gawing multiplier. Pagkatapos, i-Process ULIT ang mga cutoff na hindi pa Posted
   na may OT/Holiday. Kung may POSTED na apektado (ResultLines > 0 at Posted), sabihan muna si Claude bago galawin.
   UPDATE dbo.tblOvertime SET Rate = Rate / 100, UpdatedAt = GETDATE(), UpdatedBy = N'D22 fix' WHERE Rate > 10;
   UPDATE dbo.tblHoliday  SET Rate = Rate / 100, UpdatedAt = GETDATE(), UpdatedBy = N'D22 fix' WHERE Rate > 10;
*/

/* OPSYONAL - kung may NDIF code na at Hours ang unit, pwedeng i-set dito ang 10%
   (mas mabuti sa app: Payroll Settings > Compensation > Edit > Rate = 0.10):
   UPDATE dbo.tblCompensation SET Rate = 0.10, UpdatedAt = GETDATE(), UpdatedBy = N'D22 script'
   WHERE Code = N'NDIF' AND InputUnit IN (0, 1);
*/
