/* =====================================================================
   2026-12-18  LEAVE MODULE - L1  (Delivery 23, v1.23.0)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pareho), naka-select ang PAYROLL database.
   Idempotent: pwedeng ulitin. SQL Server 2008 R2. db_owner / ddladmin ng Payroll DB ay sapat.

   KAILANGAN ITO NG APP v1.23.0 (RequiredSchemaScript = 2026-12-18_Leave_L1).

   Ang ginagawa:
     1. tblLeaveSettings (1 row lang)  - Default Leave Group, eligible status, proration, auto-split LWOP (L2).
     2. tblLeaveCreditRun              - log ng bawat "Year Credit" run (para sa Undo).
     3. tblLeaveLedger                 - SOURCE OF TRUTH ng leave balance (credit/debit bawat linya).
          - filtered UNIQUE: isang CREDIT/PRORATE lang bawat (employee, leave type, taon) -> hindi madodoble
            kahit ilang beses i-run ang Year Credit.
     4. SEED ng CONFIG (hindi employee data):
          - Leave Group 'REG' (Regular Employees), kung wala pa.
          - Rule REG + VL at REG + SL: Lumpsum, YOS base sa Date Joined, Days, VL Monetize = 1.
          - Bracket 0-99 YOS = 15 days, Prorate = 1, ForfeitOnMonth = 12 (forfeit sa dulo ng taon).
          - tblLeaveSettings.DefaultLeaveGroupId = REG (ginagamit kapag walang Leave Group ang employee).
        HINDI ginagalaw ang rule/bracket na nandiyan na. Baguhin sa Settings > Leave Settings kung iba.
     5. tblModules: main_Leave (para maibigay sa user sa Module Management).
     6. tblSchemaVersion.

   ROLLBACK (bago gamitin ang bagong app, at kung WALA pang totoong credit na naka-post):
     DROP TABLE dbo.tblLeaveLedger; DROP TABLE dbo.tblLeaveCreditRun; DROP TABLE dbo.tblLeaveSettings;
     DELETE FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-18_Leave_L1';
     (ang seed na REG group/rules at ang main_Leave module ay ligtas iwan.)
   ===================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

DECLARE @db SYSNAME;
SET @db = DB_NAME();
IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database (%s). I-select muna ang Payroll database sa SSMS, tapos patakbuhin ulit.', 16, 1, @db);
    SET NOEXEC ON;
END
ELSE IF OBJECT_ID(N'dbo.tblLeaveType', N'U') IS NULL OR OBJECT_ID(N'dbo.tblLeaveRule', N'U') IS NULL
     OR OBJECT_ID(N'dbo.tblEmployee', N'U') IS NULL
BEGIN
    RAISERROR('Mukhang hindi ito ang Payroll database (walang dbo.tblLeaveType / dbo.tblLeaveRule / dbo.tblEmployee).', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. tblLeaveSettings ---------- */
IF OBJECT_ID(N'dbo.tblLeaveSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLeaveSettings (
        LeaveSettingsId          INT           NOT NULL CONSTRAINT PK_tblLeaveSettings PRIMARY KEY,
        DefaultLeaveGroupId      INT           NULL,
        EligibleStatuses         VARCHAR(200)  NOT NULL CONSTRAINT DF_tblLeaveSettings_Eligible DEFAULT ('Regular'),
        ProrateRoundTo           DECIMAL(4,2)  NOT NULL CONSTRAINT DF_tblLeaveSettings_RoundTo DEFAULT (0.5),
        ProrateCountMonthDay     TINYINT       NOT NULL CONSTRAINT DF_tblLeaveSettings_CountDay DEFAULT (15),
        AutoSplitLwop            BIT           NOT NULL CONSTRAINT DF_tblLeaveSettings_AutoSplit DEFAULT (1),
        UpdatedAt                DATETIME      NULL,
        UpdatedBy                NVARCHAR(50)  NULL,
        CONSTRAINT CK_tblLeaveSettings_OneRow   CHECK (LeaveSettingsId = 1),
        CONSTRAINT CK_tblLeaveSettings_RoundTo  CHECK (ProrateRoundTo >= 0 AND ProrateRoundTo <= 1),
        CONSTRAINT CK_tblLeaveSettings_CountDay CHECK (ProrateCountMonthDay <= 31),
        CONSTRAINT FK_tblLeaveSettings_Group FOREIGN KEY (DefaultLeaveGroupId) REFERENCES dbo.tblLeaveGroup (LeaveGroupId)
    );
    PRINT 'Created: tblLeaveSettings';
END
ELSE PRINT 'OK: tblLeaveSettings already exists';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.tblLeaveSettings WHERE LeaveSettingsId = 1)
BEGIN
    INSERT INTO dbo.tblLeaveSettings (LeaveSettingsId, UpdatedAt, UpdatedBy) VALUES (1, GETDATE(), N'D23 script');
    PRINT 'OK: default row ng tblLeaveSettings';
END
GO

/* ---------- 2. tblLeaveCreditRun ---------- */
IF OBJECT_ID(N'dbo.tblLeaveCreditRun', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLeaveCreditRun (
        RunId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblLeaveCreditRun PRIMARY KEY,
        LeaveYear    SMALLINT       NOT NULL,
        AsOfDate     DATE           NOT NULL,
        PostedCount  INT            NOT NULL CONSTRAINT DF_tblLeaveCreditRun_Posted DEFAULT (0),
        RunAt        DATETIME       NOT NULL CONSTRAINT DF_tblLeaveCreditRun_RunAt DEFAULT (GETDATE()),
        RunBy        NVARCHAR(50)   NULL,
        UndoneAt     DATETIME       NULL,
        UndoneBy     NVARCHAR(50)   NULL
    );
    CREATE NONCLUSTERED INDEX IX_tblLeaveCreditRun_Year ON dbo.tblLeaveCreditRun (LeaveYear, RunId);
    PRINT 'Created: tblLeaveCreditRun';
END
ELSE PRINT 'OK: tblLeaveCreditRun already exists';
GO

/* ---------- 3. tblLeaveLedger ---------- */
IF OBJECT_ID(N'dbo.tblLeaveLedger', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLeaveLedger (
        LedgerId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblLeaveLedger PRIMARY KEY,
        RecordId          INT            NOT NULL,
        LeaveTypeId       INT            NOT NULL,
        LeaveYear         SMALLINT       NOT NULL,
        TxnDate           DATE           NOT NULL,
        EntryType         VARCHAR(10)    NOT NULL,
        Days              DECIMAL(6,2)   NOT NULL,
        RunId             INT            NULL,
        RefApplicationId  INT            NULL,
        YosUsed           DECIMAL(5,2)   NULL,
        BasisNote         NVARCHAR(200)  NULL,
        Remarks           NVARCHAR(300)  NULL,
        CreatedAt         DATETIME       NOT NULL CONSTRAINT DF_tblLeaveLedger_CreatedAt DEFAULT (GETDATE()),
        CreatedBy         NVARCHAR(50)   NULL,
        CONSTRAINT CK_tblLeaveLedger_EntryType CHECK (EntryType IN
            ('CREDIT','PRORATE','ANNIV','OPEN','ADJ','USE','UNUSE','CARRY','FORFEIT','CASHCONV')),
        CONSTRAINT CK_tblLeaveLedger_Days CHECK (Days <> 0 AND Days BETWEEN -366 AND 366),
        CONSTRAINT FK_tblLeaveLedger_Employee FOREIGN KEY (RecordId)    REFERENCES dbo.tblEmployee (RecordId),
        CONSTRAINT FK_tblLeaveLedger_Type     FOREIGN KEY (LeaveTypeId) REFERENCES dbo.tblLeaveType (LeaveTypeId),
        CONSTRAINT FK_tblLeaveLedger_Run      FOREIGN KEY (RunId)       REFERENCES dbo.tblLeaveCreditRun (RunId)
    );
    PRINT 'Created: tblLeaveLedger';
END
ELSE PRINT 'OK: tblLeaveLedger already exists';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveLedger_YearEmp' AND object_id = OBJECT_ID(N'dbo.tblLeaveLedger'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveLedger_YearEmp
        ON dbo.tblLeaveLedger (LeaveYear, RecordId, LeaveTypeId) INCLUDE (EntryType, Days);
    PRINT 'OK: IX_tblLeaveLedger_YearEmp';
END
GO

/* Isang taunang credit lang bawat employee + leave type (CREDIT o PRORATE). */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_tblLeaveLedger_YearCredit' AND object_id = OBJECT_ID(N'dbo.tblLeaveLedger'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_tblLeaveLedger_YearCredit
        ON dbo.tblLeaveLedger (RecordId, LeaveTypeId, LeaveYear)
        WHERE (EntryType IN ('CREDIT', 'PRORATE'));
    PRINT 'OK: UX_tblLeaveLedger_YearCredit (filtered unique)';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveLedger_Run' AND object_id = OBJECT_ID(N'dbo.tblLeaveLedger'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveLedger_Run ON dbo.tblLeaveLedger (RunId) WHERE (RunId IS NOT NULL);
    PRINT 'OK: IX_tblLeaveLedger_Run';
END
GO

/* ---------- 4. SEED ng config (REG group + VL/SL rules) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblLeaveGroup WHERE LeaveGroupCode = 'REG')
BEGIN
    INSERT INTO dbo.tblLeaveGroup (LeaveGroupCode, LeaveGroupName, IsActive, CreatedAt, CreatedBy)
    VALUES ('REG', 'REGULAR EMPLOYEES', 1, GETDATE(), 'D23');
    PRINT 'OK: Leave Group REG';
END
GO

DECLARE @groupId INT, @vlId INT, @slId INT, @ruleId INT;
SELECT @groupId = LeaveGroupId FROM dbo.tblLeaveGroup WHERE LeaveGroupCode = 'REG';
SELECT @vlId = LeaveTypeId FROM dbo.tblLeaveType WHERE LeaveTypeCode = 'VL';
SELECT @slId = LeaveTypeId FROM dbo.tblLeaveType WHERE LeaveTypeCode = 'SL';

IF @vlId IS NULL OR @slId IS NULL
    PRINT 'BABALA: walang VL o SL sa tblLeaveType - hindi ginawa ang seed rule. Idagdag sa Leave Settings > Leave Type.';
ELSE
BEGIN
    /* VL */
    IF NOT EXISTS (SELECT 1 FROM dbo.tblLeaveRule WHERE LeaveGroupId = @groupId AND LeaveTypeId = @vlId)
    BEGIN
        INSERT INTO dbo.tblLeaveRule (LeaveGroupId, LeaveTypeId, EntitlementMethod, ComputeBasedOn, PlotBasedOn, AnniversaryPlotOn,
                                      UnitOfMeasure, HolidayIncluded, RequireAttachment, Monetize, ShowEntitlement, IsActive, CreatedAt, CreatedBy)
        VALUES (@groupId, @vlId, 'Lumpsum', 'Date Joined', 'Date Regularized', 'Date Joined', 'Days', 0, 0, 1, 1, 1, GETDATE(), 'D23');
        SET @ruleId = SCOPE_IDENTITY();
        INSERT INTO dbo.tblLeaveRuleBracket (LeaveRuleId, YosFrom, YosTo, Entitlement, AnniversaryCredit, Prorate, ForfeitOnMonth, BF, BFMax, CreatedAt, CreatedBy)
        VALUES (@ruleId, 0, 99, 15, 0, 1, 12, 0, 0, GETDATE(), 'D23');
        PRINT 'OK: Rule REG + VL (0-99 YOS = 15 days)';
    END

    /* SL */
    IF NOT EXISTS (SELECT 1 FROM dbo.tblLeaveRule WHERE LeaveGroupId = @groupId AND LeaveTypeId = @slId)
    BEGIN
        INSERT INTO dbo.tblLeaveRule (LeaveGroupId, LeaveTypeId, EntitlementMethod, ComputeBasedOn, PlotBasedOn, AnniversaryPlotOn,
                                      UnitOfMeasure, HolidayIncluded, RequireAttachment, Monetize, ShowEntitlement, IsActive, CreatedAt, CreatedBy)
        VALUES (@groupId, @slId, 'Lumpsum', 'Date Joined', 'Date Regularized', 'Date Joined', 'Days', 0, 0, 0, 1, 1, GETDATE(), 'D23');
        SET @ruleId = SCOPE_IDENTITY();
        INSERT INTO dbo.tblLeaveRuleBracket (LeaveRuleId, YosFrom, YosTo, Entitlement, AnniversaryCredit, Prorate, ForfeitOnMonth, BF, BFMax, CreatedAt, CreatedBy)
        VALUES (@ruleId, 0, 99, 15, 0, 1, 12, 0, 0, GETDATE(), 'D23');
        PRINT 'OK: Rule REG + SL (0-99 YOS = 15 days)';
    END

    UPDATE dbo.tblLeaveSettings
       SET DefaultLeaveGroupId = @groupId, UpdatedAt = GETDATE(), UpdatedBy = N'D23 script'
     WHERE LeaveSettingsId = 1 AND DefaultLeaveGroupId IS NULL;
END
GO

/* ---------- 5. Module ---------- */
DECLARE @GroupName VARCHAR(50), @SortOrder INT;
SELECT TOP 1 @GroupName = GroupName, @SortOrder = SortOrder FROM dbo.tblModules WHERE ModuleCode = 'main_Loan';

IF NOT EXISTS (SELECT 1 FROM dbo.tblModules WHERE ModuleCode = 'main_Leave')
BEGIN
    INSERT INTO dbo.tblModules (ModuleCode, ModuleName, Description, GroupName, SortOrder, IsActive, CreatedAt, CreatedBy)
    VALUES ('main_Leave', 'Leave', 'Main > Leave (balances, ledger, year credit, adjustments)',
            @GroupName, ISNULL(@SortOrder, 0) + 1, 1, GETDATE(), 'D23');
    PRINT 'OK: idinagdag ang module na main_Leave.';
END
ELSE PRINT 'OK: main_Leave module already exists';
GO

/* ---------- 6. Schema version ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-18_Leave_L1')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-18_Leave_L1', N'Delivery 23: Leave module L1 (ledger, year credit, settings)');
GO

/* ---------- Buod ---------- */
SELECT s.EligibleStatuses, s.ProrateRoundTo, s.ProrateCountMonthDay, s.AutoSplitLwop, g.LeaveGroupCode AS DefaultLeaveGroup
FROM dbo.tblLeaveSettings s LEFT JOIN dbo.tblLeaveGroup g ON g.LeaveGroupId = s.DefaultLeaveGroupId;

SELECT g.LeaveGroupCode, t.LeaveTypeCode, r.ComputeBasedOn, r.Monetize, r.IsActive,
       b.YosFrom, b.YosTo, b.Entitlement, b.Prorate, b.ForfeitOnMonth
FROM dbo.tblLeaveRule r
     INNER JOIN dbo.tblLeaveGroup g ON g.LeaveGroupId = r.LeaveGroupId
     INNER JOIN dbo.tblLeaveType t  ON t.LeaveTypeId  = r.LeaveTypeId
     LEFT JOIN dbo.tblLeaveRuleBracket b ON b.LeaveRuleId = r.LeaveRuleId
ORDER BY g.LeaveGroupCode, t.LeaveTypeCode, b.YosFrom;

SELECT ModuleCode, ModuleName, GroupName, SortOrder FROM dbo.tblModules WHERE ModuleCode IN ('main_Loan', 'main_Leave');
PRINT 'OK: 2026-12-18_Leave_L1';
GO

SET NOEXEC OFF;
GO
