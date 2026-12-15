/* =====================================================================
   2026-12-15  DATABASE BACKUP / RESTORE  (Delivery 21, v1.21.0)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pareho), gamit ang sa / sysadmin login, at naka-select ang
   PAYROLL database. Idempotent: pwedeng ulitin. SQL Server 2008 R2.

   KAILANGAN ITO NG APP v1.21.0 (RequiredSchemaScript = 2026-12-15_DatabaseBackup).

   Ang ginagawa:
     1. dbo.tblBackupSettings  - isang row: backup folder (sa SQL Server machine), share path, auto-backup
                                 bago Post, nightly job (on/off + oras), ilang araw itatago.
     2. dbo.tblBackupLog       - bawat backup / restore (sino, kailan, file, laki, verified, status).
     3. Seed ng settings: folder = <default Backup folder ng SQL Server>\PayrollApp\ (ginagawa ang folder).
        Hindi ginagalaw kapag may row na (para hindi mabura ang settings mo kapag inulit ang script).
     4. dbo.usp_Payroll_Backup - COPY_ONLY + CHECKSUM (+ COMPRESSION kung Standard/Enterprise) + VERIFYONLY,
        may log. Ito rin ang tinatawag ng nightly SQL Agent job (ginagawa ng app: Apply schedule).
        Ang retention (pagbura ng lumang .bak) ay sa NIGHTLY job lang (kailangan ng sysadmin = owner ng job).
     5. payroll_app: db_backupoperator (para makapag-backup ang app) + EXECUTE sa procedure.
        Opsyonal (@GrantVerify = 1, default): CREATE DATABASE sa master para gumana ang RESTORE VERIFYONLY
        sa app (kailangan iyon ng SQL 2008+). Kung ayaw mo: gawing 0 - "Verify skipped" ang lalabas sa app,
        pero ang nightly job (sa) ay laging nagve-verify.
     6. tblSchemaVersion.

   TANDAAN: ang backup folder ay nasa disk ng SQL SERVER (hindi sa PC mo), at dapat may write access ang
   service account ng SQL Server doon. Ang default Backup folder ay meron na niyon.
   Gumamit ng HIWALAY na folder para sa Payroll: ang retention ay bumubura ng LAHAT ng lumang .bak sa folder.

   ROLLBACK (kung kailangan):
     DROP PROCEDURE dbo.usp_Payroll_Backup; DROP TABLE dbo.tblBackupLog; DROP TABLE dbo.tblBackupSettings;
     DELETE FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-15_DatabaseBackup';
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
ELSE IF OBJECT_ID(N'dbo.tblEmployee', N'U') IS NULL
BEGIN
    RAISERROR('Mukhang hindi ito ang Payroll database (walang dbo.tblEmployee).', 16, 1);
    SET NOEXEC ON;
END
ELSE IF IS_SRVROLEMEMBER(N'sysadmin') <> 1
BEGIN
    RAISERROR('Patakbuhin ito gamit ang sa / sysadmin login (kailangan para sa folder at permissions).', 16, 1);
    SET NOEXEC ON;
END
GO

/* 1) tblBackupSettings */
IF OBJECT_ID(N'dbo.tblBackupSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblBackupSettings (
        SettingsId            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblBackupSettings PRIMARY KEY,
        BackupFolder          NVARCHAR(400) NOT NULL CONSTRAINT DF_tblBackupSettings_Folder DEFAULT (N''),
        ShareFolder           NVARCHAR(400) NULL,
        AutoBackupBeforePost  BIT NOT NULL CONSTRAINT DF_tblBackupSettings_AutoPost DEFAULT (1),
        NightlyEnabled        BIT NOT NULL CONSTRAINT DF_tblBackupSettings_Nightly DEFAULT (1),
        NightlyTime           NVARCHAR(5) NOT NULL CONSTRAINT DF_tblBackupSettings_Time DEFAULT (N'01:15'),
        RetentionDays         INT NOT NULL CONSTRAINT DF_tblBackupSettings_Retention DEFAULT (30),
        JobAppliedAt          DATETIME NULL,
        JobAppliedBy          NVARCHAR(128) NULL,
        JobAppliedEnabled     BIT NULL,
        JobAppliedTime        NVARCHAR(5) NULL,
        UpdatedAt             DATETIME NULL,
        UpdatedBy             NVARCHAR(128) NULL,
        CONSTRAINT CK_tblBackupSettings_Retention CHECK (RetentionDays BETWEEN 0 AND 3650)
    );
    PRINT 'OK: created dbo.tblBackupSettings';
END
ELSE PRINT 'OK: dbo.tblBackupSettings already exists';
GO

/* 2) tblBackupLog */
IF OBJECT_ID(N'dbo.tblBackupLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblBackupLog (
        BackupLogId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblBackupLog PRIMARY KEY,
        RunToken      UNIQUEIDENTIFIER NOT NULL,
        Kind          NVARCHAR(20) NOT NULL,           -- Manual / PrePost / Nightly / PreRestore / Restore
        StartedAt     DATETIME NOT NULL CONSTRAINT DF_tblBackupLog_Started DEFAULT (GETDATE()),
        FinishedAt    DATETIME NULL,
        FilePath      NVARCHAR(600) NOT NULL,
        SizeBytes     BIGINT NULL,
        Compressed    BIT NULL,
        Verified      BIT NULL,                        -- NULL = hindi na-verify (walang permission)
        Status        NVARCHAR(20) NOT NULL,           -- Running / Success / Failed / VerifyFailed
        Message       NVARCHAR(2000) NULL,
        UserName      NVARCHAR(128) NULL,
        MachineName   NVARCHAR(128) NULL,
        FileDeleted   BIT NOT NULL CONSTRAINT DF_tblBackupLog_Deleted DEFAULT (0)
    );
    CREATE INDEX IX_tblBackupLog_StartedAt ON dbo.tblBackupLog (StartedAt DESC);
    CREATE INDEX IX_tblBackupLog_RunToken ON dbo.tblBackupLog (RunToken);
    PRINT 'OK: created dbo.tblBackupLog';
END
ELSE PRINT 'OK: dbo.tblBackupLog already exists';
GO

/* 3) Seed: isang row, folder = <default Backup folder>\PayrollApp\ */
IF NOT EXISTS (SELECT 1 FROM dbo.tblBackupSettings)
BEGIN
    DECLARE @dir NVARCHAR(400);
    EXEC master.dbo.xp_instance_regread
         N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'BackupDirectory', @dir OUTPUT;

    IF ISNULL(@dir, N'') = N''
    BEGIN
        INSERT INTO dbo.tblBackupSettings (BackupFolder, UpdatedAt, UpdatedBy) VALUES (N'', GETDATE(), N'D21 script');
        PRINT 'PANSIN: hindi makita ang default Backup folder. Itakda ang folder sa app: Application Settings > Database Backup.';
    END
    ELSE
    BEGIN
        IF RIGHT(@dir, 1) <> N'\' SET @dir = @dir + N'\';
        SET @dir = @dir + N'PayrollApp\';
        EXEC master.dbo.xp_create_subdir @dir;       -- OK lang kung nandoon na
        INSERT INTO dbo.tblBackupSettings (BackupFolder, UpdatedAt, UpdatedBy) VALUES (@dir, GETDATE(), N'D21 script');
        PRINT 'OK: backup folder = ' + @dir;
    END
END
ELSE PRINT 'OK: may settings na (hindi ginalaw).';
GO

/* 4) usp_Payroll_Backup (stub + ALTER para hindi mawala ang GRANT kapag inulit ang script) */
IF OBJECT_ID(N'dbo.usp_Payroll_Backup', N'P') IS NULL
    EXEC (N'CREATE PROCEDURE dbo.usp_Payroll_Backup AS RETURN 0;');
GO

ALTER PROCEDURE dbo.usp_Payroll_Backup
    @Kind        NVARCHAR(20)     = N'Manual',      -- Manual / PrePost / Nightly / PreRestore
    @UserName    NVARCHAR(128)    = NULL,
    @MachineName NVARCHAR(128)    = NULL,
    @RunToken    UNIQUEIDENTIFIER = NULL
AS
BEGIN
    /* D21: COPY_ONLY full backup ng database na ito (hindi ginugulo ang ibang backup chain / maintenance plan).
       Ang mga error ng BACKUP/VERIFY ay ipinapasa sa tumawag (app / SQL Agent) - buo ang mensahe roon. */
    SET NOCOUNT ON;

    DECLARE @db SYSNAME, @folder NVARCHAR(400), @retention INT, @now DATETIME, @stamp NVARCHAR(20),
            @file NVARCHAR(600), @bkName NVARCHAR(128), @logId INT, @err INT, @compress BIT,
            @canVerify BIT, @verified BIT, @size BIGINT, @status NVARCHAR(20), @msg NVARCHAR(2000),
            @edition INT, @ver NVARCHAR(50), @major INT, @minor INT,
            @cutoff DATETIME, @cutoffText NVARCHAR(19), @likeFolder NVARCHAR(410);

    SET @db = DB_NAME();
    SET @now = GETDATE();
    SET @msg = N'';
    IF @RunToken IS NULL SET @RunToken = NEWID();

    IF @Kind IS NULL OR @Kind NOT IN (N'Manual', N'PrePost', N'Nightly', N'PreRestore')
    BEGIN
        RAISERROR(N'Unknown backup kind.', 16, 1);
        RETURN 1;
    END

    SELECT TOP 1 @folder = LTRIM(RTRIM(BackupFolder)), @retention = RetentionDays
    FROM dbo.tblBackupSettings
    ORDER BY SettingsId;

    IF ISNULL(@folder, N'') = N''
    BEGIN
        RAISERROR(N'The backup folder is not set. Open Application Settings > Database Backup.', 16, 1);
        RETURN 1;
    END
    IF RIGHT(@folder, 1) <> N'\' SET @folder = @folder + N'\';

    -- hal. PayrollDB_20261215_013000_Nightly.bak
    SET @stamp = CONVERT(NVARCHAR(8), @now, 112) + N'_' + REPLACE(CONVERT(NVARCHAR(8), @now, 108), N':', N'');
    SET @file = @folder + @db + N'_' + @stamp + N'_' + @Kind + N'.bak';
    SET @bkName = LEFT(@db + N' ' + @Kind + N' copy-only ' + @stamp, 128);

    -- COMPRESSION: Enterprise/Developer (EngineEdition 3), o Standard (2) na 2008 R2 (10.50) pataas. Wala sa Express.
    SET @edition = CAST(SERVERPROPERTY('EngineEdition') AS INT);
    SET @ver = CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(50));
    SET @major = CAST(PARSENAME(@ver, 4) AS INT);
    SET @minor = CAST(PARSENAME(@ver, 3) AS INT);
    SET @compress = CASE WHEN @edition = 3 THEN 1
                         WHEN @edition = 2 AND (@major > 10 OR (@major = 10 AND @minor >= 50)) THEN 1
                         ELSE 0 END;

    INSERT INTO dbo.tblBackupLog (RunToken, Kind, StartedAt, FilePath, Compressed, Status, UserName, MachineName)
    VALUES (@RunToken, @Kind, @now, @file, @compress, N'Running',
            ISNULL(@UserName, SUSER_SNAME()), ISNULL(@MachineName, HOST_NAME()));
    SET @logId = SCOPE_IDENTITY();

    IF @compress = 1
    BEGIN
        BACKUP DATABASE @db TO DISK = @file WITH COPY_ONLY, CHECKSUM, COMPRESSION, INIT, NAME = @bkName;
        SET @err = @@ERROR;
    END
    ELSE
    BEGIN
        BACKUP DATABASE @db TO DISK = @file WITH COPY_ONLY, CHECKSUM, INIT, NAME = @bkName;
        SET @err = @@ERROR;
    END

    IF @err <> 0
    BEGIN
        UPDATE dbo.tblBackupLog
        SET Status = N'Failed', FinishedAt = GETDATE(),
            Message = N'BACKUP failed (error ' + CAST(@err AS NVARCHAR(10)) +
                      N'). Check the folder path and that the SQL Server service account can write there.'
        WHERE BackupLogId = @logId;
        RETURN 1;
    END

    -- Laki ng file (galing sa msdb). Kapag walang permission sa msdb: blangko lang.
    BEGIN TRY
        SELECT TOP 1 @size = CAST(ISNULL(bs.compressed_backup_size, bs.backup_size) AS BIGINT)
        FROM msdb.dbo.backupset bs
             INNER JOIN msdb.dbo.backupmediafamily mf ON mf.media_set_id = bs.media_set_id
        WHERE bs.database_name = @db AND mf.physical_device_name = @file
        ORDER BY bs.backup_set_id DESC;
    END TRY
    BEGIN CATCH
        SET @size = NULL;
    END CATCH

    -- RESTORE VERIFYONLY: kailangan ng CREATE DATABASE permission (SQL 2008+).
    SET @status = N'Success';
    SET @canVerify = CASE WHEN IS_SRVROLEMEMBER(N'sysadmin') = 1
                            OR IS_SRVROLEMEMBER(N'dbcreator') = 1
                            OR HAS_PERMS_BY_NAME(NULL, NULL, N'CREATE ANY DATABASE') = 1
                            OR HAS_PERMS_BY_NAME(N'master', N'DATABASE', N'CREATE DATABASE') = 1
                          THEN 1 ELSE 0 END;

    IF @canVerify = 1
    BEGIN
        RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;
        SET @err = @@ERROR;
        IF @err = 0
            SET @verified = 1;
        ELSE
        BEGIN
            SET @verified = 0;
            SET @status = N'VerifyFailed';
            SET @msg = N'RESTORE VERIFYONLY failed (error ' + CAST(@err AS NVARCHAR(10)) + N'). Do not rely on this file.';
        END
    END
    ELSE
        SET @msg = N'Verify skipped: this login has no CREATE DATABASE permission (see the D21 SQL script).';

    -- Retention: nightly lang, at kapag sysadmin (owner ng job). Binubura ang LAHAT ng .bak sa folder na mas luma.
    IF @Kind = N'Nightly' AND ISNULL(@retention, 0) > 0
    BEGIN
        IF IS_SRVROLEMEMBER(N'sysadmin') = 1
        BEGIN
            SET @cutoff = DATEADD(DAY, -@retention, @now);
            SET @cutoffText = CONVERT(NVARCHAR(19), @cutoff, 126);
            SET @likeFolder = REPLACE(REPLACE(@folder, N'[', N'[[]'), N'_', N'[_]') + N'%';
            BEGIN TRY
                EXEC master.dbo.xp_delete_file 0, @folder, N'bak', @cutoffText, 0;
                UPDATE dbo.tblBackupLog
                SET FileDeleted = 1
                WHERE FileDeleted = 0 AND StartedAt < @cutoff AND FilePath LIKE @likeFolder;
            END TRY
            BEGIN CATCH
                SET @msg = LTRIM(@msg + N' Cleanup failed: ' + ERROR_MESSAGE());
            END CATCH
        END
        ELSE
            SET @msg = LTRIM(@msg + N' Cleanup skipped (needs sysadmin).');
    END

    UPDATE dbo.tblBackupLog
    SET FinishedAt = GETDATE(), SizeBytes = @size, Verified = @verified, Status = @status,
        Message = NULLIF(LEFT(@msg, 2000), N'')
    WHERE BackupLogId = @logId;

    SELECT BackupLogId, RunToken, Kind, StartedAt, FinishedAt, FilePath, SizeBytes, Compressed, Verified,
           Status, Message, UserName, MachineName, FileDeleted
    FROM dbo.tblBackupLog
    WHERE BackupLogId = @logId;

    RETURN CASE WHEN @status = N'Success' THEN 0 ELSE 1 END;
END
GO

/* 5) Permissions ng payroll_app */
DECLARE @GrantVerify BIT;
SET @GrantVerify = 1;        -- 1 = payroll_app makakapag-RESTORE VERIFYONLY (CREATE DATABASE sa master). 0 = huwag.

IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'payroll_app')
BEGIN
    IF ISNULL(IS_ROLEMEMBER(N'db_backupoperator', N'payroll_app'), 0) = 0
        EXEC sp_addrolemember N'db_backupoperator', N'payroll_app';
    GRANT EXECUTE ON dbo.usp_Payroll_Backup TO [payroll_app];
    PRINT 'OK: payroll_app = db_backupoperator + EXECUTE usp_Payroll_Backup';

    IF @GrantVerify = 1 AND EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'payroll_app')
    BEGIN
        EXEC (N'USE master;
                IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N''payroll_app'')
                    CREATE USER [payroll_app] FOR LOGIN [payroll_app];
                GRANT CREATE DATABASE TO [payroll_app];');
        PRINT 'OK: payroll_app = CREATE DATABASE sa master (para sa RESTORE VERIFYONLY)';
    END
END
ELSE PRINT 'PANSIN: walang user na payroll_app dito (hal. Windows login ang gamit sa LOCAL) - nilaktawan ang permissions.';
GO

/* 6) tblSchemaVersion */
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NOT NULL
BEGIN
    EXEC (N'IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N''2026-12-15_DatabaseBackup'')
              INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
              VALUES (N''2026-12-15_DatabaseBackup'', N''D21 Database Backup/Restore: tblBackupSettings, tblBackupLog, usp_Payroll_Backup'');');
END
PRINT 'OK: 2026-12-15_DatabaseBackup';
GO

SET NOEXEC OFF;
GO

/* CHECK */
SELECT BackupFolder, ShareFolder, AutoBackupBeforePost, NightlyEnabled, NightlyTime, RetentionDays
FROM dbo.tblBackupSettings;

SELECT IS_ROLEMEMBER(N'db_backupoperator', N'payroll_app') AS payroll_app_is_backupoperator;   -- dapat 1 (NULL kung walang user)

/* SUBUKAN (opsyonal): gagawa ng isang Manual backup at ipapakita ang resulta.
   EXEC dbo.usp_Payroll_Backup @Kind = N'Manual', @UserName = N'D21 test';
*/
