/* =====================================================================
   2026-12-04  13th Month Payslip (from Excel) - email log
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho). Compatible sa SQL Server 2008 R2.
   Idempotent: pwedeng patakbuhin ulit.

   1) tbl13thMonthEmailLog - bawat pagpapadala ng 13th month payslip (pumalya man o hindi),
      kasama ang amounts na ipinadala (pang-audit, dahil hindi pa naka-save sa payroll ang 13th month).
      Ito ang "Status" (Sent / Failed) sa grid ng 13th Month dialog.
   2) Itinatala sa tblSchemaVersion (HINDI kailangan ng app sa startup).

   WALANG ginagalaw na ibang table.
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

IF OBJECT_ID(N'dbo.tbl13thMonthEmailLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl13thMonthEmailLog
    (
        EmailLogId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tbl13thMonthEmailLog PRIMARY KEY,
        PayYear         INT               NOT NULL,
        RecordId        INT               NOT NULL,
        EmployeeNo      NVARCHAR(50)      NULL,
        EmailAddress    NVARCHAR(200)     NULL,
        ThirteenthMonth DECIMAL(18,2)     NOT NULL CONSTRAINT DF_tbl13thMonthEmailLog_13th DEFAULT (0),
        Lwop            DECIMAL(18,2)     NOT NULL CONSTRAINT DF_tbl13thMonthEmailLog_Lwop DEFAULT (0),
        WithholdingTax  DECIMAL(18,2)     NOT NULL CONSTRAINT DF_tbl13thMonthEmailLog_Tax DEFAULT (0),
        NetPay          DECIMAL(18,2)     NOT NULL CONSTRAINT DF_tbl13thMonthEmailLog_Net DEFAULT (0),
        PayDate         DATE              NULL,
        IsSuccess       BIT               NOT NULL,
        ErrorMessage    NVARCHAR(1000)    NULL,
        SourceFile      NVARCHAR(260)     NULL,
        SentBy          NVARCHAR(200)     NULL,
        SentDate        DATETIME2(0)      NOT NULL CONSTRAINT DF_tbl13thMonthEmailLog_SentDate DEFAULT (SYSDATETIME())
    );
    PRINT 'Created: tbl13thMonthEmailLog';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_tbl13thMonthEmailLog_Year' AND object_id = OBJECT_ID('dbo.tbl13thMonthEmailLog'))
    CREATE INDEX IX_tbl13thMonthEmailLog_Year ON dbo.tbl13thMonthEmailLog (PayYear, RecordId, SentDate);
GO

-- Hiwalay na IF + EXEC: walang tblSchemaVersion sa SERVER DB, at hindi garantisadong
-- titigil ang AND sa unang false (Msg 208 noong 2026-12-04).
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NOT NULL
BEGIN
    EXEC (N'IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N''2026-12-04_13thMonth_Payslip'')
              INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
              VALUES (N''2026-12-04_13thMonth_Payslip'', N''13th month payslip from Excel: tbl13thMonthEmailLog'');');
END
PRINT 'OK: 2026-12-04_13thMonth_Payslip';
GO

SET NOEXEC OFF;
GO
