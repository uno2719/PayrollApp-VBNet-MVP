/* =====================================================================
   2026-12-19  LEAVE MODULE - L2 APPLICATIONS  (Delivery 24, v1.24.0)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pareho), naka-select ang PAYROLL database.
   Idempotent: pwedeng ulitin. SQL Server 2008 R2. db_owner / ddladmin ng Payroll DB ay sapat.
   KAILANGAN MUNA ang 2026-12-18_Leave_L1.

   KAILANGAN ITO NG APP v1.24.0 (RequiredSchemaScript = 2026-12-19_Leave_L2).

   Ang ginagawa:
     1. tblLeaveApplication      - header ng leave (galing sa hard-copy Leave Form).
          Status: PENDING / APPROVED / REJECTED / CANCELLED. AppNo = LA-<taon>-<5 digits>.
          FormReceived = 0 -> "Form pending": bawas na sa balance pero wala pang form/reason (REMINDER).
          RevisedFromId  -> kapag "Revise" ng approved: ang luma ay CANCELLED, ang bago ay nakaturo sa luma.
     2. tblLeaveApplicationDay   - isang row bawat petsa ng leave (WHOLE / AM / PM, IsCounted = uncheck ng
          rest day / holiday). PaidDays + LwopDays = Days. CutoffId = para sa L3 (payroll).
     3. tblLeaveHoliday          - holiday calendar ng Leave (recurring Month/Day o one-time na petsa).
          SEED: fixed-date PH holidays bilang recurring (HULA - baguhin sa Settings > Leave Settings > Holidays).
     4. FK ng tblLeaveLedger.RefApplicationId -> tblLeaveApplication.
     5. tblSchemaVersion.
     6. CHECK lang (walang binabago): Absent code ng General Settings (para sa LWOP sa L3).

   ROLLBACK (kung WALA pang totoong application na naka-save):
     ALTER TABLE dbo.tblLeaveLedger DROP CONSTRAINT FK_tblLeaveLedger_Application;
     DROP TABLE dbo.tblLeaveApplicationDay; DROP TABLE dbo.tblLeaveApplication; DROP TABLE dbo.tblLeaveHoliday;
     DELETE FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-19_Leave_L2';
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
ELSE IF OBJECT_ID(N'dbo.tblLeaveLedger', N'U') IS NULL OR OBJECT_ID(N'dbo.tblLeaveSettings', N'U') IS NULL
BEGIN
    RAISERROR('Wala pa ang Leave L1 (dbo.tblLeaveLedger / dbo.tblLeaveSettings). Patakbuhin muna ang 2026-12-18_Leave_L1.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. tblLeaveApplication ---------- */
IF OBJECT_ID(N'dbo.tblLeaveApplication', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLeaveApplication (
        ApplicationId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblLeaveApplication PRIMARY KEY,
        AppNo             VARCHAR(20)    NOT NULL,
        RecordId          INT            NOT NULL,
        LeaveTypeId       INT            NOT NULL,
        LeaveYear         SMALLINT       NOT NULL,
        DateFrom          DATE           NOT NULL,
        DateTo            DATE           NOT NULL,
        DateFiled         DATE           NOT NULL,
        IsEmergency       BIT            NOT NULL CONSTRAINT DF_tblLeaveApplication_Emergency DEFAULT (0),
        WithPay           BIT            NOT NULL CONSTRAINT DF_tblLeaveApplication_WithPay DEFAULT (1),
        Reason            NVARCHAR(300)  NULL,
        FormReceived      BIT            NOT NULL CONSTRAINT DF_tblLeaveApplication_FormReceived DEFAULT (1),
        FormApprovedBy    NVARCHAR(100)  NULL,
        Status            VARCHAR(10)    NOT NULL CONSTRAINT DF_tblLeaveApplication_Status DEFAULT ('PENDING'),
        TotalDays         DECIMAL(6,2)   NOT NULL CONSTRAINT DF_tblLeaveApplication_Total DEFAULT (0),
        PaidDays          DECIMAL(6,2)   NOT NULL CONSTRAINT DF_tblLeaveApplication_Paid DEFAULT (0),
        LwopDays          DECIMAL(6,2)   NOT NULL CONSTRAINT DF_tblLeaveApplication_Lwop DEFAULT (0),
        RevisedFromId     INT            NULL,
        StatusReason      NVARCHAR(300)  NULL,
        CreatedAt         DATETIME       NOT NULL CONSTRAINT DF_tblLeaveApplication_CreatedAt DEFAULT (GETDATE()),
        CreatedBy         NVARCHAR(50)   NULL,
        UpdatedAt         DATETIME       NULL,
        UpdatedBy         NVARCHAR(50)   NULL,
        ApprovedAt        DATETIME       NULL,
        ApprovedBy        NVARCHAR(50)   NULL,
        RejectedAt        DATETIME       NULL,
        RejectedBy        NVARCHAR(50)   NULL,
        CancelledAt       DATETIME       NULL,
        CancelledBy       NVARCHAR(50)   NULL,
        FormReceivedAt    DATETIME       NULL,
        FormReceivedBy    NVARCHAR(50)   NULL,
        CONSTRAINT UQ_tblLeaveApplication_AppNo UNIQUE (AppNo),
        CONSTRAINT CK_tblLeaveApplication_Status CHECK (Status IN ('PENDING','APPROVED','REJECTED','CANCELLED')),
        CONSTRAINT CK_tblLeaveApplication_Dates  CHECK (DateTo >= DateFrom),
        CONSTRAINT CK_tblLeaveApplication_Year   CHECK (YEAR(DateFrom) = LeaveYear AND YEAR(DateTo) = LeaveYear),
        CONSTRAINT CK_tblLeaveApplication_Days   CHECK (PaidDays >= 0 AND LwopDays >= 0 AND PaidDays + LwopDays = TotalDays),
        CONSTRAINT CK_tblLeaveApplication_Reason CHECK (FormReceived = 0 OR (Reason IS NOT NULL AND LEN(LTRIM(RTRIM(Reason))) > 0)),
        CONSTRAINT FK_tblLeaveApplication_Employee FOREIGN KEY (RecordId)      REFERENCES dbo.tblEmployee (RecordId),
        CONSTRAINT FK_tblLeaveApplication_Type     FOREIGN KEY (LeaveTypeId)   REFERENCES dbo.tblLeaveType (LeaveTypeId),
        CONSTRAINT FK_tblLeaveApplication_Revised  FOREIGN KEY (RevisedFromId) REFERENCES dbo.tblLeaveApplication (ApplicationId)
    );
    PRINT 'Created: tblLeaveApplication';
END
ELSE PRINT 'OK: tblLeaveApplication already exists';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveApplication_Year' AND object_id = OBJECT_ID(N'dbo.tblLeaveApplication'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveApplication_Year
        ON dbo.tblLeaveApplication (LeaveYear, Status) INCLUDE (RecordId, LeaveTypeId, PaidDays);
    PRINT 'OK: IX_tblLeaveApplication_Year';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveApplication_Emp' AND object_id = OBJECT_ID(N'dbo.tblLeaveApplication'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveApplication_Emp
        ON dbo.tblLeaveApplication (RecordId, LeaveTypeId, LeaveYear) INCLUDE (Status, PaidDays);
    PRINT 'OK: IX_tblLeaveApplication_Emp';
END
GO

/* Reminder ng "Form pending" (bawas na pero wala pang Leave Form / reason). */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveApplication_FormPending' AND object_id = OBJECT_ID(N'dbo.tblLeaveApplication'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveApplication_FormPending
        ON dbo.tblLeaveApplication (ApplicationId) WHERE (FormReceived = 0);
    PRINT 'OK: IX_tblLeaveApplication_FormPending';
END
GO

/* ---------- 2. tblLeaveApplicationDay ---------- */
IF OBJECT_ID(N'dbo.tblLeaveApplicationDay', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLeaveApplicationDay (
        DayId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblLeaveApplicationDay PRIMARY KEY,
        ApplicationId  INT            NOT NULL,
        RecordId       INT            NOT NULL,
        LeaveDate      DATE           NOT NULL,
        Portion        VARCHAR(5)     NOT NULL CONSTRAINT DF_tblLeaveApplicationDay_Portion DEFAULT ('WHOLE'),
        IsCounted      BIT            NOT NULL CONSTRAINT DF_tblLeaveApplicationDay_Counted DEFAULT (1),
        Days           DECIMAL(4,2)   NOT NULL,
        PaidDays       DECIMAL(4,2)   NOT NULL CONSTRAINT DF_tblLeaveApplicationDay_Paid DEFAULT (0),
        LwopDays       DECIMAL(4,2)   NOT NULL CONSTRAINT DF_tblLeaveApplicationDay_Lwop DEFAULT (0),
        Note           NVARCHAR(150)  NULL,
        CutoffId       INT            NULL,
        CONSTRAINT UQ_tblLeaveApplicationDay_Date UNIQUE (ApplicationId, LeaveDate),
        CONSTRAINT CK_tblLeaveApplicationDay_Portion CHECK (Portion IN ('WHOLE','AM','PM')),
        CONSTRAINT CK_tblLeaveApplicationDay_Days CHECK (
            (IsCounted = 0 AND Days = 0) OR
            (IsCounted = 1 AND ((Portion = 'WHOLE' AND Days = 1) OR (Portion IN ('AM','PM') AND Days = 0.5)))),
        CONSTRAINT CK_tblLeaveApplicationDay_Split CHECK (PaidDays >= 0 AND LwopDays >= 0 AND PaidDays + LwopDays = Days),
        CONSTRAINT FK_tblLeaveApplicationDay_App      FOREIGN KEY (ApplicationId) REFERENCES dbo.tblLeaveApplication (ApplicationId),
        CONSTRAINT FK_tblLeaveApplicationDay_Employee FOREIGN KEY (RecordId)      REFERENCES dbo.tblEmployee (RecordId)
    );
    PRINT 'Created: tblLeaveApplicationDay';
END
ELSE PRINT 'OK: tblLeaveApplicationDay already exists';
GO

/* Overlap check (parehong employee + petsa) at sa L3 (petsa ng cutoff). */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveApplicationDay_EmpDate' AND object_id = OBJECT_ID(N'dbo.tblLeaveApplicationDay'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveApplicationDay_EmpDate
        ON dbo.tblLeaveApplicationDay (RecordId, LeaveDate) INCLUDE (ApplicationId, Portion, IsCounted);
    PRINT 'OK: IX_tblLeaveApplicationDay_EmpDate';
END
GO

/* ---------- 3. tblLeaveHoliday ---------- */
IF OBJECT_ID(N'dbo.tblLeaveHoliday', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLeaveHoliday (
        LeaveHolidayId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblLeaveHoliday PRIMARY KEY,
        HolidayName     NVARCHAR(100)  NOT NULL,
        HolidayType     VARCHAR(10)    NOT NULL CONSTRAINT DF_tblLeaveHoliday_Type DEFAULT ('Regular'),
        IsRecurring     BIT            NOT NULL CONSTRAINT DF_tblLeaveHoliday_Recurring DEFAULT (0),
        HolidayMonth    TINYINT        NULL,
        HolidayDay      TINYINT        NULL,
        HolidayDate     DATE           NULL,
        IsActive        BIT            NOT NULL CONSTRAINT DF_tblLeaveHoliday_Active DEFAULT (1),
        CreatedAt       DATETIME       NOT NULL CONSTRAINT DF_tblLeaveHoliday_CreatedAt DEFAULT (GETDATE()),
        CreatedBy       NVARCHAR(50)   NULL,
        UpdatedAt       DATETIME       NULL,
        UpdatedBy       NVARCHAR(50)   NULL,
        CONSTRAINT CK_tblLeaveHoliday_Type CHECK (HolidayType IN ('Regular','Special')),
        CONSTRAINT CK_tblLeaveHoliday_When CHECK (
            (IsRecurring = 1 AND HolidayMonth BETWEEN 1 AND 12 AND HolidayDay BETWEEN 1 AND 31 AND HolidayDate IS NULL) OR
            (IsRecurring = 0 AND HolidayDate IS NOT NULL AND HolidayMonth IS NULL AND HolidayDay IS NULL))
    );
    PRINT 'Created: tblLeaveHoliday';
END
ELSE PRINT 'OK: tblLeaveHoliday already exists';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_tblLeaveHoliday_Recurring' AND object_id = OBJECT_ID(N'dbo.tblLeaveHoliday'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_tblLeaveHoliday_Recurring
        ON dbo.tblLeaveHoliday (HolidayMonth, HolidayDay) WHERE (IsRecurring = 1);
    PRINT 'OK: UX_tblLeaveHoliday_Recurring';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_tblLeaveHoliday_Date' AND object_id = OBJECT_ID(N'dbo.tblLeaveHoliday'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_tblLeaveHoliday_Date
        ON dbo.tblLeaveHoliday (HolidayDate) WHERE (IsRecurring = 0);
    PRINT 'OK: UX_tblLeaveHoliday_Date';
END
GO

/* SEED: fixed-date na PH holidays (recurring). HULA base sa karaniwang listahan - i-check sa proclamation bawat taon.
   Ang Holy Week, National Heroes Day, Eid, Chinese New Year, Nov 2, Dec 24, atbp. ay nag-iiba ang petsa:
   idagdag bilang ONE-TIME sa Settings > Leave Settings > Holidays. Hindi ginagalaw ang nandiyan na. */
DECLARE @seed TABLE (M TINYINT, D TINYINT, N NVARCHAR(100), T VARCHAR(10));
INSERT INTO @seed (M, D, N, T)
SELECT 1, 1,  N'New Year''s Day', 'Regular' UNION ALL
SELECT 4, 9,  N'Araw ng Kagitingan', 'Regular' UNION ALL
SELECT 5, 1,  N'Labor Day', 'Regular' UNION ALL
SELECT 6, 12, N'Independence Day', 'Regular' UNION ALL
SELECT 8, 21, N'Ninoy Aquino Day', 'Special' UNION ALL
SELECT 11, 1, N'All Saints'' Day', 'Special' UNION ALL
SELECT 11, 30, N'Bonifacio Day', 'Regular' UNION ALL
SELECT 12, 8, N'Feast of the Immaculate Conception', 'Special' UNION ALL
SELECT 12, 25, N'Christmas Day', 'Regular' UNION ALL
SELECT 12, 30, N'Rizal Day', 'Regular' UNION ALL
SELECT 12, 31, N'Last Day of the Year', 'Special';

INSERT INTO dbo.tblLeaveHoliday (HolidayName, HolidayType, IsRecurring, HolidayMonth, HolidayDay, IsActive, CreatedAt, CreatedBy)
SELECT s.N, s.T, 1, s.M, s.D, 1, GETDATE(), N'D24'
FROM @seed s
WHERE NOT EXISTS (SELECT 1 FROM dbo.tblLeaveHoliday h WHERE h.IsRecurring = 1 AND h.HolidayMonth = s.M AND h.HolidayDay = s.D);
IF @@ROWCOUNT > 0 PRINT 'OK: seed ng recurring holidays';
GO

/* ---------- 4. FK ng ledger papunta sa application ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_tblLeaveLedger_Application')
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.tblLeaveLedger l
               WHERE l.RefApplicationId IS NOT NULL
                 AND NOT EXISTS (SELECT 1 FROM dbo.tblLeaveApplication a WHERE a.ApplicationId = l.RefApplicationId))
        PRINT 'BABALA: may RefApplicationId sa tblLeaveLedger na walang application - hindi naidagdag ang FK. Sabihan si Claude.';
    ELSE
    BEGIN
        ALTER TABLE dbo.tblLeaveLedger WITH CHECK
            ADD CONSTRAINT FK_tblLeaveLedger_Application FOREIGN KEY (RefApplicationId) REFERENCES dbo.tblLeaveApplication (ApplicationId);
        PRINT 'OK: FK_tblLeaveLedger_Application';
    END
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_tblLeaveLedger_App' AND object_id = OBJECT_ID(N'dbo.tblLeaveLedger'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLeaveLedger_App ON dbo.tblLeaveLedger (RefApplicationId) WHERE (RefApplicationId IS NOT NULL);
    PRINT 'OK: IX_tblLeaveLedger_App';
END
GO

/* ---------- 5. Schema version ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-19_Leave_L2')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-19_Leave_L2', N'Delivery 24: Leave module L2 (applications, per-date days, holiday calendar)');
GO

/* ---------- 6. Buod / CHECK ---------- */
SELECT LeaveTypeCode, LeaveTypeName, LeaveCategory, IsActive,
       CASE WHEN LeaveCategory = 'Unpaid' THEN 'LWOP lahat (walang bawas sa balance)' ELSE 'Bawas sa balance (kulang = LWOP)' END AS SaApplication
FROM dbo.tblLeaveType ORDER BY LeaveTypeCode;

/* Absent code (LWOP sa L3). Ang ID ay pwedeng magkaiba sa LOCAL at SERVER - ang CODE ang dapat pareho. */
SELECT g.AbsentCodeId, d.Code AS AbsentCode, d.Description AS AbsentDescription
FROM dbo.tblGeneralSettings g LEFT JOIN dbo.tblDeduction d ON d.DeductionId = g.AbsentCodeId;

SELECT HolidayName, HolidayType, IsRecurring, HolidayMonth, HolidayDay, HolidayDate, IsActive
FROM dbo.tblLeaveHoliday ORDER BY IsRecurring DESC, HolidayMonth, HolidayDay, HolidayDate;

SELECT AutoSplitLwop FROM dbo.tblLeaveSettings WHERE LeaveSettingsId = 1;
PRINT 'OK: 2026-12-19_Leave_L2';
GO

SET NOEXEC OFF;
GO
