/* =====================================================================
   2026-12-02  tblAuditLog  (Delivery 8 - #5 Audit trail)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho), PAGKATAPOS ng
   2026-12-01_SchemaVersion.sql.
   Idempotent: pwedeng patakbuhin ulit nang walang sira.
   Compatible sa SQL Server 2008 R2.

   Ang ginagawa:
     1. dbo.tblAuditLog: sino / kailan / saang PC / anong module at aksyon / anong record / buod / detalye (JSON).
        EventTime = oras ng SQL Server (hindi ng PC ng user, para hindi madaya ang oras).
     2. Mga index para sa Audit Log screen (petsa) at sa paghahanap ng record.
     3. DENY UPDATE, DELETE sa payroll_app: ang app ay makakapagdagdag lang, hindi makakapagbago o makakabura.
        (Ang sa / sysadmin ay hindi apektado ng DENY - kaya mahalagang payroll_app ang gamit ng app sa SERVER.)
     4. Itinatala ang '2026-12-02_AuditLog' sa tblSchemaVersion.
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

IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL
BEGIN
    RAISERROR('Wala pang dbo.tblSchemaVersion. Patakbuhin muna ang 2026-12-01_SchemaVersion.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. Table ---------- */
IF OBJECT_ID(N'dbo.tblAuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblAuditLog
    (
        AuditId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblAuditLog PRIMARY KEY CLUSTERED,
        EventTime   DATETIME      NOT NULL CONSTRAINT DF_tblAuditLog_EventTime DEFAULT (GETDATE()),
        UserName    NVARCHAR(100) NOT NULL,
        MachineName NVARCHAR(100) NULL,
        ModuleName  NVARCHAR(50)  NOT NULL,
        ActionName  NVARCHAR(50)  NOT NULL,
        EntityType  NVARCHAR(50)  NULL,
        EntityKey   NVARCHAR(100) NULL,
        Summary     NVARCHAR(500) NULL,
        Details     NVARCHAR(MAX) NULL
    );
    PRINT 'Created dbo.tblAuditLog.';
END
GO

/* ---------- 2. Indexes ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.tblAuditLog') AND name = N'IX_tblAuditLog_EventTime')
    CREATE NONCLUSTERED INDEX IX_tblAuditLog_EventTime ON dbo.tblAuditLog (EventTime DESC) INCLUDE (ModuleName);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.tblAuditLog') AND name = N'IX_tblAuditLog_Entity')
    CREATE NONCLUSTERED INDEX IX_tblAuditLog_Entity ON dbo.tblAuditLog (EntityType, EntityKey);
GO

/* ---------- 3. Append-only para sa app login ---------- */
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'payroll_app')
BEGIN
    DENY UPDATE, DELETE ON dbo.tblAuditLog TO [payroll_app];
    PRINT 'payroll_app: UPDATE/DELETE on tblAuditLog denied (insert/select only).';
END
ELSE
    PRINT 'Note: walang payroll_app user sa database na ito - nilaktawan ang DENY (OK lang sa LOCAL).';
GO

/* ---------- 4. Schema version ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-02_AuditLog')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note) VALUES (N'2026-12-02_AuditLog', N'Delivery 8: tblAuditLog (#5)');
PRINT 'OK: 2026-12-02_AuditLog';
GO

SET NOEXEC OFF;
GO
