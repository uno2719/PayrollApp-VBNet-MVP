/* =====================================================================
   2026-12-12_Backup_Before_Loan_Import.sql
   ---------------------------------------------------------------------
   Buong backup ng Payroll database BAGO mag-Loan Import (o bago ang anumang malaking pagbabago).
   COPY_ONLY: hindi nito ginugulo ang regular na backup ng server.

   Ang folder ay nasa computer ng SQL SERVER (hindi sa PC mo) at dapat ay existing na.
   Palitan ang @folder kung iba ang gusto mo.

   Pang-restore (huling opsyon lang: ibabalik ang BUONG database sa oras ng backup, kaya mawawala
   ang LAHAT ng ginawa pagkatapos, hindi lang ang loans): SSMS > Databases > (Payroll DB) > Tasks > Restore.
   Mas mainam muna ang 2026-12-12_Loan_Import_Reset.sql.
   ===================================================================== */
SET NOCOUNT ON;

DECLARE @folder NVARCHAR(260) = N'C:\PayrollBackup\';     -- <- palitan kung kailangan
DECLARE @db     SYSNAME       = DB_NAME();
DECLARE @file   NVARCHAR(400);
DECLARE @sql    NVARCHAR(MAX);

IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database. I-select muna ang Payroll database.', 16, 1);
    RETURN;
END

SET @file = @folder + @db + N'_BeforeLoanImport_'
          + CONVERT(NVARCHAR(8), GETDATE(), 112) + N'_'
          + REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N':', N'') + N'.bak';

SET @sql = N'BACKUP DATABASE ' + QUOTENAME(@db) + N' TO DISK = @f WITH COPY_ONLY, INIT, CHECKSUM, STATS = 10, NAME = N''Before Loan Import'';';
EXEC sp_executesql @sql, N'@f NVARCHAR(400)', @f = @file;

PRINT 'Backup file: ' + @file;

-- Siguradong mababasa ang backup
SET @sql = N'RESTORE VERIFYONLY FROM DISK = @f WITH CHECKSUM;';
EXEC sp_executesql @sql, N'@f NVARCHAR(400)', @f = @file;
