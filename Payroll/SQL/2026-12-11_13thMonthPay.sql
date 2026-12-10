/* =====================================================================
   2026-12-11  13th Month Pay  (Delivery 14)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pareho), PAGKATAPOS ng 2026-12-10_Reports_WithholdingTax.sql.
   Idempotent: pwedeng ulitin. SQL Server 2008 R2.

     1. tbl13thMonthSettings   - minimum service, LWOP/late, estimate (isang row)
     2. tblBonus.CountsToCeiling - kasama sa 90k ceiling. Unang takbo lang: naka-ON sa Bonus na naka-OFF ang Tax.
     3. tblGeneralSettings.BonusCeiling - 90,000 KUNG 0 pa lang (hindi ginagalaw kapag may laman)
     4. tbl13thMonthRelease / tbl13thMonthResult / tbl13thMonthOpening / tbl13thMonthExportLog
     5. Module 'reports_13thMonth'
     6. tblSchemaVersion (KAILANGAN ng app v1.16)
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
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL OR OBJECT_ID(N'dbo.tblEmployeeRateHistory', N'U') IS NULL
BEGIN
    RAISERROR('Kulang ang naunang scripts. Patakbuhin muna hanggang 2026-12-07_RetroPay.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. Settings ---------- */
IF OBJECT_ID(N'dbo.tbl13thMonthSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl13thMonthSettings
    (
        SettingsId        INT           NOT NULL CONSTRAINT PK_tbl13thMonthSettings PRIMARY KEY,
        MinServiceMonths  DECIMAL(5,2)  NOT NULL CONSTRAINT DF_tbl13thMonthSettings_Min DEFAULT (1),
        DeductLwop        BIT           NOT NULL CONSTRAINT DF_tbl13thMonthSettings_Lwop DEFAULT (1),
        DeductLate        BIT           NOT NULL CONSTRAINT DF_tbl13thMonthSettings_Late DEFAULT (0),
        EstimateCutoffs   INT           NOT NULL CONSTRAINT DF_tbl13thMonthSettings_Est DEFAULT (6),
        UpdatedAt         DATETIME      NULL,
        UpdatedBy         NVARCHAR(100) NULL,
        CONSTRAINT CK_tbl13thMonthSettings_One CHECK (SettingsId = 1)
    );
    PRINT 'Created: tbl13thMonthSettings';
END
GO
IF NOT EXISTS (SELECT 1 FROM dbo.tbl13thMonthSettings)
    INSERT INTO dbo.tbl13thMonthSettings (SettingsId) VALUES (1);
GO

/* ---------- 2. Bonus: kasama sa 90k ---------- */
IF COL_LENGTH('dbo.tblBonus', 'CountsToCeiling') IS NULL
BEGIN
    ALTER TABLE dbo.tblBonus ADD CountsToCeiling BIT NOT NULL CONSTRAINT DF_tblBonus_CountsToCeiling DEFAULT (0);
    EXEC (N'UPDATE dbo.tblBonus SET CountsToCeiling = 1 WHERE TaxFlag = 0;');
    PRINT 'Added: tblBonus.CountsToCeiling';
END
GO

/* ---------- 3. Ceiling ---------- */
UPDATE dbo.tblGeneralSettings SET BonusCeiling = 90000 WHERE BonusCeiling = 0;
IF @@ROWCOUNT > 0 PRINT 'Updated: Bonus Ceiling -> 90,000 (dating 0)';
GO

/* ---------- 4. Release ---------- */
IF OBJECT_ID(N'dbo.tbl13thMonthRelease', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl13thMonthRelease
    (
        ReleaseId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tbl13thMonthRelease PRIMARY KEY,
        PayYear           INT            NOT NULL,
        Title             NVARCHAR(100)  NOT NULL,
        PayDate           DATE           NOT NULL,
        CoverTo           DATE           NOT NULL,   -- hanggang kailan binibilang ang buwan (default Dec 31)
        PercentToDate     DECIMAL(7,4)   NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Pct DEFAULT (100),
        PayWithPayroll    BIT            NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Pay DEFAULT (0),
        Status            TINYINT        NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Status DEFAULT (0), -- 0 Draft, 1 Posted
        -- snapshot ng settings sa huling Compute
        Ceiling           DECIMAL(18,2)  NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Ceiling DEFAULT (0),
        MinServiceMonths  DECIMAL(5,2)   NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Min DEFAULT (1),
        DeductLwop        BIT            NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Lwop DEFAULT (1),
        DeductLate        BIT            NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Late DEFAULT (0),
        ComputedBy        NVARCHAR(100)  NULL,
        ComputedDate      DATETIME       NULL,
        PostedBy          NVARCHAR(100)  NULL,
        PostedDate        DATETIME       NULL,
        CreatedBy         NVARCHAR(100)  NULL,
        CreatedDate       DATETIME       NOT NULL CONSTRAINT DF_tbl13thMonthRelease_Created DEFAULT (GETDATE())
    );
    PRINT 'Created: tbl13thMonthRelease';
END
GO

IF OBJECT_ID(N'dbo.tbl13thMonthResult', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl13thMonthResult
    (
        ResultId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tbl13thMonthResult PRIMARY KEY,
        ReleaseId         INT            NOT NULL CONSTRAINT FK_tbl13thMonthResult_Release
                                         REFERENCES dbo.tbl13thMonthRelease (ReleaseId) ON DELETE CASCADE,
        RecordId          INT            NOT NULL,
        EmployeeNo        NVARCHAR(50)   NULL,
        EmployeeName      NVARCHAR(200)  NULL,
        DepartmentName    NVARCHAR(100)  NULL,
        PayCycle          NVARCHAR(50)   NULL,
        RateType          VARCHAR(10)    NULL,       -- Monthly / Daily / Mixed
        IsMinimumWage     BIT            NOT NULL CONSTRAINT DF_tbl13thMonthResult_Mwe DEFAULT (0),
        DateJoined        DATE           NULL,
        DateSeparated     DATE           NULL,
        ServiceMonths     DECIMAL(9,4)   NOT NULL,
        MonthlyFrom       DATE           NULL,
        MonthlyTo         DATE           NULL,
        MonthlyMonths     DECIMAL(18,8)  NOT NULL,
        LatestBasic       DECIMAL(18,2)  NOT NULL,
        MonthlyPart       DECIMAL(18,2)  NOT NULL,
        LatestDailyRate   DECIMAL(18,2)  NOT NULL,
        DailyActual       DECIMAL(18,2)  NOT NULL,   -- BASIC + RETRO sa payroll ng taon
        DailyOpening      DECIMAL(18,2)  NOT NULL,
        EstimateCount     INT            NOT NULL,
        DailyEstimateAuto DECIMAL(18,2)  NOT NULL,
        DailyEstimateOverride DECIMAL(18,2) NULL,
        DailyPart         DECIMAL(18,2)  NOT NULL,
        FullAmount        DECIMAL(18,2)  NOT NULL,   -- buong taon, bago ang LWOP
        LwopTotal         DECIMAL(18,2)  NOT NULL,
        LateTotal         DECIMAL(18,2)  NOT NULL,
        PriorGross        DECIMAL(18,2)  NOT NULL,
        PriorLwop         DECIMAL(18,2)  NOT NULL,
        PriorLate         DECIMAL(18,2)  NOT NULL,
        OtherBenefits     DECIMAL(18,2)  NOT NULL,
        Gross             DECIMAL(18,2)  NOT NULL,   -- sa release na ito
        Lwop              DECIMAL(18,2)  NOT NULL,
        Late              DECIMAL(18,2)  NOT NULL,
        NonTaxable        DECIMAL(18,2)  NOT NULL,
        Taxable           DECIMAL(18,2)  NOT NULL,
        TaxBaseCycle      NVARCHAR(50)   NULL,
        TaxBase           DECIMAL(18,2)  NOT NULL,
        TaxBaseDays       DECIMAL(9,2)   NULL,
        TaxAuto           DECIMAL(18,2)  NOT NULL,
        TaxOverride       DECIMAL(18,2)  NULL,
        Tax               DECIMAL(18,2)  NOT NULL,
        NetPay            DECIMAL(18,2)  NOT NULL,
        IsIncluded        BIT            NOT NULL,
        IncludeOverride   BIT            NULL,
        AutoExcludeReason NVARCHAR(200)  NULL,
        SourceWarning     NVARCHAR(1000) NULL,
        Remarks           NVARCHAR(200)  NULL,
        M01 DECIMAL(18,2) NOT NULL, M02 DECIMAL(18,2) NOT NULL, M03 DECIMAL(18,2) NOT NULL, M04 DECIMAL(18,2) NOT NULL,
        M05 DECIMAL(18,2) NOT NULL, M06 DECIMAL(18,2) NOT NULL, M07 DECIMAL(18,2) NOT NULL, M08 DECIMAL(18,2) NOT NULL,
        M09 DECIMAL(18,2) NOT NULL, M10 DECIMAL(18,2) NOT NULL, M11 DECIMAL(18,2) NOT NULL, M12 DECIMAL(18,2) NOT NULL,
        -- Excel ng Accounting (Compare) - pang-test lang
        RefGross          DECIMAL(18,2)  NULL,
        RefLwop           DECIMAL(18,2)  NULL,
        RefTax            DECIMAL(18,2)  NULL,
        RefNet            DECIMAL(18,2)  NULL,
        CONSTRAINT UQ_tbl13thMonthResult UNIQUE (ReleaseId, RecordId)
    );
    PRINT 'Created: tbl13thMonthResult';
END
GO

IF OBJECT_ID(N'dbo.tbl13thMonthOpening', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl13thMonthOpening
    (
        PayYear        INT           NOT NULL,
        RecordId       INT           NOT NULL,
        DailyBasic     DECIMAL(18,2) NOT NULL CONSTRAINT DF_tbl13thMonthOpening_Basic DEFAULT (0),
        MonthlySince   DATE          NULL,          -- kailan naging Monthly-rated (kung lumipat bago ang app)
        Lwop           DECIMAL(18,2) NOT NULL CONSTRAINT DF_tbl13thMonthOpening_Lwop DEFAULT (0),
        Late           DECIMAL(18,2) NOT NULL CONSTRAINT DF_tbl13thMonthOpening_Late DEFAULT (0),
        OtherBenefits  DECIMAL(18,2) NOT NULL CONSTRAINT DF_tbl13thMonthOpening_Ben DEFAULT (0),
        Paid13th       DECIMAL(18,2) NOT NULL CONSTRAINT DF_tbl13thMonthOpening_Paid DEFAULT (0),
        UpdatedAt      DATETIME      NULL,
        UpdatedBy      NVARCHAR(100) NULL,
        CONSTRAINT PK_tbl13thMonthOpening PRIMARY KEY (PayYear, RecordId)
    );
    PRINT 'Created: tbl13thMonthOpening';
END
GO

IF OBJECT_ID(N'dbo.tbl13thMonthExportLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl13thMonthExportLog
    (
        ExportId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tbl13thMonthExportLog PRIMARY KEY,
        ReleaseId      INT            NOT NULL,
        Format         VARCHAR(20)    NOT NULL,
        FileName       NVARCHAR(260)  NULL,
        EmployeeCount  INT            NOT NULL,
        TotalAmount    DECIMAL(18,2)  NOT NULL,
        ExportedBy     NVARCHAR(100)  NULL,
        ExportedDate   DATETIME       NOT NULL CONSTRAINT DF_tbl13thMonthExportLog_Date DEFAULT (GETDATE())
    );
    PRINT 'Created: tbl13thMonthExportLog';
END
GO

/* ---------- 5. Module + access ---------- */
DECLARE @GroupName NVARCHAR(100), @SortOrder INT;
SELECT TOP 1 @GroupName = GroupName, @SortOrder = SortOrder FROM dbo.tblModules WHERE ModuleCode = 'reports_Payroll';

IF NOT EXISTS (SELECT 1 FROM dbo.tblModules WHERE ModuleCode = 'reports_13thMonth')
BEGIN
    INSERT INTO dbo.tblModules (ModuleCode, ModuleName, Description, GroupName, SortOrder, IsActive, CreatedAt, CreatedBy)
    VALUES ('reports_13thMonth', '13th Month Pay', 'Reports > 13th Month Pay (compute, post, bank file, register)',
            ISNULL(@GroupName, 'Reports'), ISNULL(@SortOrder, 0) + 1, 1, GETDATE(), 'D14');
    PRINT 'OK: idinagdag ang module na reports_13thMonth.';
END
GO

/* ---------- 6. Schema version ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-11_13thMonthPay')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-11_13thMonthPay', N'Delivery 14: 13th Month Pay');
GO

/* ---------- Buod ---------- */
SELECT (SELECT TOP 1 BonusCeiling FROM dbo.tblGeneralSettings) AS BonusCeiling,
       (SELECT TOP 1 d.Code FROM dbo.tblGeneralSettings g INNER JOIN dbo.tblDeduction d ON d.DeductionId = g.AbsentCodeId) AS LwopCode_dapat_may_laman,
       (SELECT MinServiceMonths FROM dbo.tbl13thMonthSettings) AS MinServiceMonths;
SELECT Code, Description, TaxFlag, CountsToCeiling FROM dbo.tblBonus ORDER BY Code;
PRINT 'OK: 2026-12-11_13thMonthPay';
GO

SET NOEXEC OFF;
GO
