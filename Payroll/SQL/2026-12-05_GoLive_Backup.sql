/* =====================================================================
   2026-12-05  GO-LIVE BACKUP  (Delivery 11)
   ---------------------------------------------------------------------
   Patakbuhin sa SERVER BAGO magpatakbo ng kahit anong bagong SQL script o bagong version ng app.
   Puwede rin sa LOCAL. Ligtas patakbuhin ulit: bawat takbo = bagong .bak file (may petsa at oras).
   Compatible sa SQL Server 2008 R2.

   Ang ginagawa:
     1. COPY_ONLY full backup ng NAKA-SELECT na database (hindi nito ginugulo ang regular na backup chain).
        COMPRESSION kapag Standard/Enterprise (ang SERVER ay 2008 R2 Standard = puwede); wala kapag Express.
     2. RESTORE VERIFYONLY - sinusuri kung mababasa talaga ang backup file.
     3. Ipinapakita kung saan naka-save ang file.

   TANDAAN: ang folder ay nasa disk ng SQL SERVER mismo (hindi sa PC mo).
   Default = ang "Backup" folder ng SQL Server. Para iba: palitan ang @BackupFolder sa ibaba (hal. N'D:\PayrollBackup').
   Pagkatapos: KOPYAHIN ang .bak sa ibang lugar (USB / ibang PC) - ang backup na nasa parehong disk ay hindi sapat.
   ===================================================================== */
SET NOCOUNT ON;
GO

DECLARE @BackupFolder NVARCHAR(260);
SET @BackupFolder = NULL;          -- NULL = default Backup folder ng SQL Server

DECLARE @db SYSNAME;
SET @db = DB_NAME();
IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database (%s). I-select muna ang Payroll database sa SSMS, tapos patakbuhin ulit.', 16, 1, @db);
    RETURN;
END

IF @BackupFolder IS NULL
    EXEC master.dbo.xp_instance_regread
         N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'BackupDirectory',
         @BackupFolder OUTPUT;

IF @BackupFolder IS NULL OR @BackupFolder = N''
BEGIN
    RAISERROR('Hindi makita ang default Backup folder. Ilagay ang folder sa @BackupFolder (hal. N''D:\PayrollBackup''), tapos patakbuhin ulit.', 16, 1);
    RETURN;
END

IF RIGHT(@BackupFolder, 1) <> N'\' SET @BackupFolder = @BackupFolder + N'\';

-- hal. PayrollDB_GoLive_20261205_143015.bak
DECLARE @stamp NVARCHAR(20);
SET @stamp = CONVERT(NVARCHAR(8), GETDATE(), 112) + N'_' + REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N':', N'');

DECLARE @file NVARCHAR(400);
SET @file = @BackupFolder + @db + N'_GoLive_' + @stamp + N'.bak';

DECLARE @name NVARCHAR(128);
SET @name = @db + N' copy-only backup (Payroll go-live) ' + @stamp;

-- EngineEdition 4 = Express (walang COMPRESSION)
IF CAST(SERVERPROPERTY('EngineEdition') AS INT) = 4
    BACKUP DATABASE @db TO DISK = @file
        WITH COPY_ONLY, CHECKSUM, INIT, NAME = @name, STATS = 10;
ELSE
    BACKUP DATABASE @db TO DISK = @file
        WITH COPY_ONLY, COMPRESSION, CHECKSUM, INIT, NAME = @name, STATS = 10;

RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;

PRINT '';
PRINT 'OK: backup + verify. File (nasa SQL Server machine):';
PRINT '    ' + @file;
PRINT 'Kopyahin ito sa ibang lugar bago magpatuloy.';

SELECT @db AS DatabaseName, @file AS BackupFile, GETDATE() AS BackupTime;
GO
