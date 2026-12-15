' ============================================================
' Modules/Settings/AppSettings/Database Backup/Data/SqlAdminRepository.vb
' ============================================================
' D21: mga gawaing kailangan ng SYSADMIN (hal. sa). Ang connection string ay ginagawa ng service mula sa
' login na hiningi SA ORAS (frmSqlAdminLogin) - hindi sine-save, at Pooling=False para walang maiwang
' bukas na sa-connection.
'   - info ng server (sysadmin ba, edition, tumatakbo ba ang SQL Agent)
'   - gumawa ng backup folder (xp_create_subdir)
'   - gumawa / palitan ang nightly SQL Agent job
'   - basahin ang .bak (HEADERONLY + FILELISTONLY)
'   - RESTORE (SINGLE_USER WITH ROLLBACK IMMEDIATE -> RESTORE WITH REPLACE -> MULTI_USER)
'   - ikabit ulit ang mga SQL user sa login (kapag galing sa ibang server ang backup)
' ============================================================
Imports System.Data.SqlClient
Imports Dapper
Imports Payroll.DatabaseBackup.Models
Imports Payroll.DatabaseBackup.Services

Namespace DatabaseBackup.Data

    Public Class SqlAdminRepository

        Private Shared Async Function OpenAsync(connectionString As String) As Task(Of SqlConnection)
            Dim conn As New SqlConnection(connectionString)
            Await conn.OpenAsync()
            Return conn
        End Function

        Public Async Function GetInfoAsync(connectionString As String) As Task(Of SqlAdminInfo)
            Const sql As String =
                "SELECT CAST(@@SERVERNAME AS NVARCHAR(256)) AS ServerName,
                        SUSER_SNAME() AS LoginName,
                        CAST(ISNULL(IS_SRVROLEMEMBER(N'sysadmin'), 0) AS BIT) AS IsSysAdmin,
                        CAST(SERVERPROPERTY('EngineEdition') AS INT) AS EngineEdition,
                        CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(50)) AS ProductVersion,
                        CAST(CASE WHEN EXISTS (SELECT 1 FROM master.dbo.sysprocesses WHERE program_name LIKE N'SQLAgent%')
                                  THEN 1 ELSE 0 END AS BIT) AS AgentRunning"

            Using conn = Await OpenAsync(connectionString)
                Return Await conn.QueryFirstAsync(Of SqlAdminInfo)(sql)
            End Using
        End Function

        ''' <summary>Gumawa ng folder sa SQL Server machine (OK lang kung nandoon na). Sysadmin.</summary>
        Public Async Function EnsureFolderAsync(connectionString As String, folder As String) As Task
            Using conn = Await OpenAsync(connectionString)
                Await conn.ExecuteAsync("EXEC master.dbo.xp_create_subdir @Folder", New With {.Folder = folder})
            End Using
        End Function

        ''' <summary>
        ''' Burahin (kung meron) at gawin ulit ang nightly job. enabled = False -> naka-disable ang job (nakikita pa rin
        ''' sa SSMS). Owner = sa (SUSER_SNAME(0x01)) para makapag-verify at makapagbura ng lumang .bak.
        ''' </summary>
        Public Async Function ApplyJobAsync(connectionString As String, databaseName As String, jobName As String,
                                            enabled As Boolean, agentStartTime As Integer) As Task
            Const sql As String =
                "SET XACT_ABORT ON;
                 DECLARE @jobId UNIQUEIDENTIFIER, @owner SYSNAME, @cmd NVARCHAR(MAX), @desc NVARCHAR(512), @sched SYSNAME;
                 SET @owner = SUSER_SNAME(0x01);
                 SET @cmd = N'EXEC dbo.usp_Payroll_Backup @Kind = N''Nightly'', @UserName = N''SQL Agent'';';
                 SET @desc = N'Created by the Payroll app (Application Settings > Database Backup). COPY_ONLY backup + verify + retention. Change it from the app.';
                 SET @sched = LEFT(@JobName + N' - daily', 128);

                 BEGIN TRY
                     BEGIN TRANSACTION;

                     IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = @JobName)
                         EXEC msdb.dbo.sp_delete_job @job_name = @JobName, @delete_unused_schedule = 1;

                     EXEC msdb.dbo.sp_add_job
                          @job_name = @JobName, @enabled = @Enabled, @description = @desc,
                          @category_name = N'Database Maintenance', @owner_login_name = @owner, @job_id = @jobId OUTPUT;

                     EXEC msdb.dbo.sp_add_jobstep
                          @job_id = @jobId, @step_name = N'Backup', @subsystem = N'TSQL', @database_name = @Db,
                          @command = @cmd, @retry_attempts = 1, @retry_interval = 5,
                          @on_success_action = 1, @on_fail_action = 2;

                     EXEC msdb.dbo.sp_add_jobschedule
                          @job_id = @jobId, @name = @sched, @enabled = 1, @freq_type = 4, @freq_interval = 1,
                          @freq_subday_type = 1, @freq_subday_interval = 0, @active_start_time = @StartTime;

                     EXEC msdb.dbo.sp_add_jobserver @job_id = @jobId, @server_name = N'(local)';

                     COMMIT TRANSACTION;
                 END TRY
                 BEGIN CATCH
                     IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                     DECLARE @m NVARCHAR(2048);
                     SET @m = ERROR_MESSAGE();
                     RAISERROR(N'%s', 16, 1, @m);
                 END CATCH"

            Using conn = Await OpenAsync(connectionString)
                Await conn.ExecuteAsync(sql, New With {
                    .JobName = jobName,
                    .Enabled = enabled,
                    .Db = databaseName,
                    .StartTime = agentStartTime
                })
            End Using
        End Function

        ''' <summary>RESTORE HEADERONLY + FILELISTONLY (unang backup set sa file).</summary>
        Public Async Function ReadBackupFileAsync(connectionString As String, filePath As String) As Task(Of BackupFileInfo)
            Dim info As New BackupFileInfo With {.FilePath = filePath}

            Using conn = Await OpenAsync(connectionString)
                Dim header As New DataTable()
                Using cmd As New SqlCommand("RESTORE HEADERONLY FROM DISK = @Path", conn)
                    cmd.CommandTimeout = 0
                    cmd.Parameters.Add("@Path", SqlDbType.NVarChar, 600).Value = filePath
                    Using reader = Await cmd.ExecuteReaderAsync()
                        header.Load(reader)
                    End Using
                End Using

                If header.Rows.Count = 0 Then Throw New InvalidOperationException("The file has no backup sets.")
                Dim h As DataRow = header.Rows(0)
                info.DatabaseName = ReadText(header, h, "DatabaseName")
                info.ServerName = ReadText(header, h, "ServerName")
                info.BackupType = ReadInt(header, h, "BackupType")
                info.HasChecksums = ReadInt(header, h, "HasBackupChecksums") = 1
                info.IsCopyOnly = ReadInt(header, h, "IsCopyOnly") = 1
                If header.Columns.Contains("BackupFinishDate") AndAlso Not IsDBNull(h("BackupFinishDate")) Then
                    info.BackupFinishDate = CDate(h("BackupFinishDate"))
                End If

                Dim files As New DataTable()
                Using cmd As New SqlCommand("RESTORE FILELISTONLY FROM DISK = @Path", conn)
                    cmd.CommandTimeout = 0
                    cmd.Parameters.Add("@Path", SqlDbType.NVarChar, 600).Value = filePath
                    Using reader = Await cmd.ExecuteReaderAsync()
                        files.Load(reader)
                    End Using
                End Using

                For Each r As DataRow In files.Rows
                    info.Files.Add(New DbFileEntry With {
                        .LogicalName = ReadText(files, r, "LogicalName"),
                        .PhysicalName = ReadText(files, r, "PhysicalName"),
                        .FileType = ReadText(files, r, "Type")
                    })
                Next
            End Using

            Return info
        End Function

        ''' <summary>Mga file ng kasalukuyang database (D = data, L = log).</summary>
        Public Async Function GetDatabaseFilesAsync(connectionString As String, databaseName As String) As Task(Of List(Of DbFileEntry))
            Using conn = Await OpenAsync(connectionString)
                Dim rows = Await conn.QueryAsync(Of DbFileEntry)(
                    "SELECT name AS LogicalName, physical_name AS PhysicalName,
                            CASE type WHEN 0 THEN 'D' WHEN 1 THEN 'L' ELSE 'X' END AS FileType
                     FROM sys.master_files
                     WHERE database_id = DB_ID(@Db)
                     ORDER BY file_id",
                    New With {.Db = databaseName})
                Return rows.ToList()
            End Using
        End Function

        ''' <summary>
        ''' SINGLE_USER WITH ROLLBACK IMMEDIATE + RESTORE WITH REPLACE sa IISANG batch (para walang ibang PC na
        ''' makasingit sa pagitan). Ang connection ay nasa master (hindi sa database na nire-restore).
        ''' Ang MULTI_USER ay hiwalay (SetMultiUserAsync) at laging tinatawag ng service, pumalya man o hindi.
        ''' </summary>
        Public Async Function RestoreAsync(connectionString As String, databaseName As String, filePath As String,
                                           moves As List(Of FileMove), withChecksum As Boolean) As Task
            Dim q = DatabaseBackupRules.QuoteName(databaseName)
            Dim sb As New System.Text.StringBuilder()
            sb.AppendLine($"ALTER DATABASE {q} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;")
            sb.Append($"RESTORE DATABASE {q} FROM DISK = @Path WITH REPLACE")
            If withChecksum Then sb.Append(", CHECKSUM")
            For i As Integer = 0 To moves.Count - 1
                sb.Append($", MOVE @L{i} TO @P{i}")
            Next
            sb.AppendLine(", STATS = 10;")

            Using conn = Await OpenAsync(connectionString)
                Using cmd As New SqlCommand(sb.ToString(), conn)
                    cmd.CommandTimeout = 0
                    cmd.Parameters.Add("@Path", SqlDbType.NVarChar, 600).Value = filePath
                    For i As Integer = 0 To moves.Count - 1
                        cmd.Parameters.Add($"@L{i}", SqlDbType.NVarChar, 128).Value = moves(i).LogicalName
                        cmd.Parameters.Add($"@P{i}", SqlDbType.NVarChar, 600).Value = moves(i).TargetPath
                    Next
                    Await cmd.ExecuteNonQueryAsync()
                End Using
            End Using
        End Function

        Public Async Function SetMultiUserAsync(connectionString As String, databaseName As String) As Task
            Dim q = DatabaseBackupRules.QuoteName(databaseName)
            Dim sql = "IF DB_ID(@Db) IS NOT NULL AND CAST(DATABASEPROPERTYEX(@Db, 'UserAccess') AS NVARCHAR(20)) <> N'MULTI_USER' " &
                      $"ALTER DATABASE {q} SET MULTI_USER;"
            Using conn = Await OpenAsync(connectionString)
                Await conn.ExecuteAsync(sql, New With {.Db = databaseName}, commandTimeout:=0)
            End Using
        End Function

        ''' <summary>
        ''' Kapag galing sa ibang server ang backup, "orphaned" ang mga SQL user (iba ang SID). Ikabit ulit sa login na
        ''' kapareho ng pangalan (hal. payroll_app). Ibinabalik ang mga user na naikabit.
        ''' </summary>
        Public Async Function RelinkUsersAsync(connectionString As String, databaseName As String) As Task(Of List(Of String))
            Dim sql = $"USE {DatabaseBackupRules.QuoteName(databaseName)};
                DECLARE @u SYSNAME, @s NVARCHAR(600);
                DECLARE @fixed TABLE (UserName SYSNAME);
                DECLARE c CURSOR LOCAL FAST_FORWARD FOR
                    SELECT dp.name
                    FROM sys.database_principals dp
                         INNER JOIN sys.server_principals sp ON sp.name = dp.name AND sp.type = 'S'
                    WHERE dp.type = 'S' AND dp.principal_id > 4 AND dp.sid <> sp.sid;
                OPEN c;
                FETCH NEXT FROM c INTO @u;
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    SET @s = N'ALTER USER ' + QUOTENAME(@u) + N' WITH LOGIN = ' + QUOTENAME(@u) + N';';
                    EXEC (@s);
                    INSERT INTO @fixed (UserName) VALUES (@u);
                    FETCH NEXT FROM c INTO @u;
                END
                CLOSE c;
                DEALLOCATE c;
                SELECT UserName FROM @fixed;"

            Using conn = Await OpenAsync(connectionString)
                Dim rows = Await conn.QueryAsync(Of String)(sql)
                Return rows.ToList()
            End Using
        End Function

        ''' <summary>Itala ang restore sa tblBackupLog ng NA-RESTORE na database (kung may table na roon).</summary>
        Public Async Function LogRestoreAsync(connectionString As String, databaseName As String, filePath As String,
                                              startedAt As Date, message As String, userName As String, machineName As String) As Task
            Dim sql = $"USE {DatabaseBackupRules.QuoteName(databaseName)};
                IF OBJECT_ID(N'dbo.tblBackupLog', N'U') IS NOT NULL
                    EXEC sp_executesql
                        N'INSERT INTO dbo.tblBackupLog (RunToken, Kind, StartedAt, FinishedAt, FilePath, Status, Message, UserName, MachineName)
                          VALUES (NEWID(), N''Restore'', @s, GETDATE(), @f, N''Success'', @m, @u, @h);',
                        N'@s DATETIME, @f NVARCHAR(600), @m NVARCHAR(2000), @u NVARCHAR(128), @h NVARCHAR(128)',
                        @s = @Started, @f = @File, @m = @Message, @u = @UserName, @h = @Machine;"

            Using conn = Await OpenAsync(connectionString)
                Await conn.ExecuteAsync(sql, New With {
                    .Started = startedAt,
                    .File = filePath,
                    .Message = If(message, ""),
                    .UserName = userName,
                    .Machine = machineName
                })
            End Using
        End Function

        ' ---------------------------------------------------------------- helpers

        Private Shared Function ReadText(table As DataTable, row As DataRow, column As String) As String
            If Not table.Columns.Contains(column) OrElse IsDBNull(row(column)) Then Return ""
            Return Convert.ToString(row(column))
        End Function

        Private Shared Function ReadInt(table As DataTable, row As DataRow, column As String) As Integer
            If Not table.Columns.Contains(column) OrElse IsDBNull(row(column)) Then Return 0
            Return Convert.ToInt32(row(column))
        End Function

    End Class

End Namespace
