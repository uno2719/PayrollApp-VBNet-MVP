/* =====================================================================
   2026-12-07  Retro Pay  (Delivery 13)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho), PAGKATAPOS ng
   2026-12-06_Reports_Register_Remittance.sql.
   Idempotent: pwedeng patakbuhin ulit nang walang sira. Compatible sa SQL Server 2008 R2.

   Ang ginagawa:
     1. tblEmployeeRateHistory - kasaysayan ng rate (Pay Cycle, Basic, Daily, Hourly) kada empleyado
        kada Effective Date. Isinusulat ng app tuwing may Salary adjustment / Pay cycle change /
        Regularize o Promote na may bagong rate / Earnings tab / Employee import.
     2. Seed: isang row kada empleyadong may Earnings = KASALUKUYANG rate, effective sa Date Joined
        (Source = 'Seed'). Hindi pinagmumulan ng retro ang Seed row (kaya walang lalabas na retro
        para sa mga pagbabago ng sahod BAGO ang D13).
     3. tblRetroPay - ledger ng naibayad na retro (para hindi madoble kahit i-re-process).
     4. Compensation code RETRO (Retro Pay): Tax + SSS on, PhilHealth/Pag-IBIG off, Input unit = Days
        (ang "Retro days" column ng Daily Rate cutoff). Hindi ginagalaw kung mayroon na.
     5. Itinatala ang '2026-12-07_RetroPay' sa tblSchemaVersion (kailangan ito ng app v1.13).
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

/* ---------- 1. tblEmployeeRateHistory ---------- */
IF OBJECT_ID(N'dbo.tblEmployeeRateHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblEmployeeRateHistory
    (
        RateHistoryId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblEmployeeRateHistory PRIMARY KEY,
        RecordId        INT            NOT NULL,
        EffectiveDate   DATE           NOT NULL,
        PayCycle        VARCHAR(20)    NULL,
        BasicSalary     DECIMAL(18,2)  NULL,
        DailyRate       DECIMAL(18,2)  NULL,
        HourlyRate      DECIMAL(18,2)  NULL,
        Source          VARCHAR(30)    NOT NULL,
        MovementId      INT            NULL,
        CreatedAt       DATETIME       NOT NULL CONSTRAINT DF_tblEmployeeRateHistory_CreatedAt DEFAULT (GETDATE()),
        CreatedBy       VARCHAR(50)    NULL,
        UpdatedAt       DATETIME       NULL,
        UpdatedBy       VARCHAR(50)    NULL
    );
    PRINT 'Created: tblEmployeeRateHistory';
END
GO

-- Isang row lang kada empleyado kada Effective Date (ang app ay nag-a-update kapag parehong petsa).
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'UX_tblEmployeeRateHistory_Record_Date' AND object_id = OBJECT_ID('dbo.tblEmployeeRateHistory'))
    CREATE UNIQUE INDEX UX_tblEmployeeRateHistory_Record_Date ON dbo.tblEmployeeRateHistory (RecordId, EffectiveDate);
GO

/* ---------- 2. Seed (kasalukuyang rate, effective Date Joined) ---------- */
INSERT INTO dbo.tblEmployeeRateHistory
    (RecordId, EffectiveDate, PayCycle, BasicSalary, DailyRate, HourlyRate, Source, CreatedBy)
SELECT ee.RecordId,
       ISNULL(CAST(em.DateJoined AS DATE), CAST('19000101' AS DATE)),
       ee.PayCycle, ee.BasicSalary, ee.DailyRate, ee.HourlyRate,
       'Seed', 'D13 script'
FROM dbo.tblEmployeeEarnings ee
     LEFT JOIN dbo.tblEmployeeEmployment em ON em.RecordId = ee.RecordId
WHERE NOT EXISTS (SELECT 1 FROM dbo.tblEmployeeRateHistory h WHERE h.RecordId = ee.RecordId);
PRINT 'Seeded rate history rows: ' + CAST(@@ROWCOUNT AS VARCHAR(10));
GO

/* ---------- 3. tblRetroPay (ledger) ---------- */
IF OBJECT_ID(N'dbo.tblRetroPay', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblRetroPay
    (
        RetroPayId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblRetroPay PRIMARY KEY,
        RecordId        INT            NOT NULL,
        PaidInCutoffId  INT            NOT NULL CONSTRAINT FK_tblRetroPay_PaidIn REFERENCES dbo.tblCutoff (CutoffID),
        SourceCutoffId  INT            NULL,      -- Basic Salary basis: ang cutoff na kinulang (NULL = Daily retro days)
        RateHistoryId   INT            NULL,      -- ang rate change na pinagmulan
        RetroDays       DECIMAL(9,4)   NULL,      -- Daily Rate basis: ang Retro days na inilagay
        OldRate         DECIMAL(18,2)  NOT NULL CONSTRAINT DF_tblRetroPay_OldRate DEFAULT (0),
        NewRate         DECIMAL(18,2)  NOT NULL CONSTRAINT DF_tblRetroPay_NewRate DEFAULT (0),
        Amount          DECIMAL(18,2)  NOT NULL,
        Remark          NVARCHAR(200)  NULL,
        CreatedAt       DATETIME       NOT NULL CONSTRAINT DF_tblRetroPay_CreatedAt DEFAULT (GETDATE()),
        CreatedBy       NVARCHAR(100)  NULL
    );
    PRINT 'Created: tblRetroPay';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tblRetroPay_Record' AND object_id = OBJECT_ID('dbo.tblRetroPay'))
    CREATE INDEX IX_tblRetroPay_Record ON dbo.tblRetroPay (RecordId, SourceCutoffId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tblRetroPay_PaidIn' AND object_id = OBJECT_ID('dbo.tblRetroPay'))
    CREATE INDEX IX_tblRetroPay_PaidIn ON dbo.tblRetroPay (PaidInCutoffId);
GO

/* ---------- 4. Compensation code RETRO ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblCompensation WHERE Code = 'RETRO')
BEGIN
    INSERT INTO dbo.tblCompensation
        (Code, Description, TaxFlag, SSSFlag, PhilHealthFlag, PagIbigFlag, Component2316,
         DeminimisFlag, CeilingAmount, Frequency, IsActive, CreatedAt, CreatedBy,
         IsEssential, InputUnit, IsPayslipAllowance)
    VALUES
        ('RETRO', 'Retro Pay', 1, 1, 0, 0, NULL,
         0, 0, NULL, 1, GETDATE(), 'D13 script',
         1, 2 /* Days */, 0);
    PRINT 'Created: Compensation code RETRO (Retro Pay)';
END
ELSE
BEGIN
    -- Kailangang Days ang unit (Retro days ng Daily). Pinapalitan lang kung hindi pa nagagamit sa Input Entry.
    IF EXISTS (SELECT 1 FROM dbo.tblCompensation WHERE Code = 'RETRO' AND InputUnit <> 2)
       AND NOT EXISTS (SELECT 1 FROM dbo.tblPayrollInputTxn WHERE TxnCategory = 'COMPENSATION' AND TxnCode = 'RETRO')
    BEGIN
        UPDATE dbo.tblCompensation SET InputUnit = 2, UpdatedAt = GETDATE(), UpdatedBy = 'D13 script' WHERE Code = 'RETRO';
        PRINT 'Updated: RETRO Input unit -> Days';
    END
    ELSE IF EXISTS (SELECT 1 FROM dbo.tblCompensation WHERE Code = 'RETRO' AND InputUnit <> 2)
        PRINT 'PAALALA: may RETRO code na hindi Days ang Input unit at nagamit na sa Input Entry. Hindi lalabas ang Retro days column hangga''t hindi Days.';
    ELSE
        PRINT 'OK: RETRO code exists';
END
GO

/* ---------- 5. Schema version ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-07_RetroPay')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-07_RetroPay', N'D13 Retro Pay: tblEmployeeRateHistory, tblRetroPay, RETRO code');
GO

/* ---------- Buod ---------- */
SELECT (SELECT COUNT(1) FROM dbo.tblEmployeeRateHistory) AS RateHistoryRows,
       (SELECT COUNT(1) FROM dbo.tblRetroPay)            AS RetroPayRows,
       (SELECT TOP 1 Description + ' / unit ' + CAST(InputUnit AS VARCHAR(3)) FROM dbo.tblCompensation WHERE Code = 'RETRO') AS RetroCode;
PRINT 'OK: 2026-12-07_RetroPay';
GO

SET NOEXEC OFF;
GO
