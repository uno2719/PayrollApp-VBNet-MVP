' ============================================================
' Modules/Settings/AppSettings/Database Backup/Data/DatabaseBackupRepository.vb
' ============================================================
' D21: settings + log + pagtawag ng dbo.usp_Payroll_Backup gamit ang LOGIN NG APP (payroll_app).
' Kailangan ng payroll_app ang db_backupoperator (tingnan ang SQL/2026-12-15_DatabaseBackup.sql).
' Ang mga gawaing kailangan ng sysadmin (restore, SQL Agent job) ay nasa SqlAdminRepository.
' ============================================================
Imports System.Data.SqlClient
Imports Dapper
Imports Payroll.DatabaseBackup.Models
Imports Payroll.GlobalShared.Base

Namespace DatabaseBackup.Data

    Public Class DatabaseBackupRepository
        Inherits BaseRepository(Of BackupLogEntry)

        Private Const SettingsColumns As String =
            "SettingsId, BackupFolder, ShareFolder, AutoBackupBeforePost, NightlyEnabled, NightlyTime, RetentionDays,
             JobAppliedAt, JobAppliedBy, JobAppliedEnabled, JobAppliedTime, UpdatedAt, UpdatedBy"

        Private Const LogColumns As String =
            "BackupLogId, RunToken, Kind, StartedAt, FinishedAt, FilePath, SizeBytes, Compressed, Verified,
             Status, Message, UserName, MachineName, FileDeleted"

        ''' <summary>Ang nag-iisang row ng settings. Kapag wala pa: bagong model (defaults).</summary>
        Public Async Function GetSettingsAsync() As Task(Of BackupSettingsModel)
            Using conn = GetConnection()
                Dim row = Await conn.QueryFirstOrDefaultAsync(Of BackupSettingsModel)(
                    $"SELECT TOP 1 {SettingsColumns} FROM dbo.tblBackupSettings ORDER BY SettingsId")
                Return If(row, New BackupSettingsModel())
            End Using
        End Function

        Public Async Function SaveSettingsAsync(s As BackupSettingsModel, userName As String) As Task
            Const sql As String =
                "IF EXISTS (SELECT 1 FROM dbo.tblBackupSettings)
                     UPDATE dbo.tblBackupSettings
                     SET BackupFolder = @BackupFolder, ShareFolder = @ShareFolder,
                         AutoBackupBeforePost = @AutoBackupBeforePost, NightlyEnabled = @NightlyEnabled,
                         NightlyTime = @NightlyTime, RetentionDays = @RetentionDays,
                         UpdatedAt = GETDATE(), UpdatedBy = @UserName
                     WHERE SettingsId = (SELECT MIN(SettingsId) FROM dbo.tblBackupSettings);
                 ELSE
                     INSERT INTO dbo.tblBackupSettings (BackupFolder, ShareFolder, AutoBackupBeforePost, NightlyEnabled,
                                                        NightlyTime, RetentionDays, UpdatedAt, UpdatedBy)
                     VALUES (@BackupFolder, @ShareFolder, @AutoBackupBeforePost, @NightlyEnabled,
                             @NightlyTime, @RetentionDays, GETDATE(), @UserName);"

            Using conn = GetConnection()
                Await conn.ExecuteAsync(sql, New With {
                    .BackupFolder = s.BackupFolder,
                    .ShareFolder = If(String.IsNullOrWhiteSpace(s.ShareFolder), Nothing, s.ShareFolder),
                    .AutoBackupBeforePost = s.AutoBackupBeforePost,
                    .NightlyEnabled = s.NightlyEnabled,
                    .NightlyTime = s.NightlyTime,
                    .RetentionDays = s.RetentionDays,
                    .UserName = userName
                })
            End Using
        End Function

        Public Async Function MarkJobAppliedAsync(enabled As Boolean, nightlyTime As String, userName As String) As Task
            Using conn = GetConnection()
                Await conn.ExecuteAsync(
                    "UPDATE dbo.tblBackupSettings
                     SET JobAppliedAt = GETDATE(), JobAppliedBy = @UserName,
                         JobAppliedEnabled = @Enabled, JobAppliedTime = @NightlyTime
                     WHERE SettingsId = (SELECT MIN(SettingsId) FROM dbo.tblBackupSettings)",
                    New With {.Enabled = enabled, .NightlyTime = nightlyTime, .UserName = userName})
            End Using
        End Function

        Public Async Function GetLogAsync(maxRows As Integer) As Task(Of List(Of BackupLogEntry))
            Using conn = GetConnection()
                Dim rows = Await conn.QueryAsync(Of BackupLogEntry)(
                    $"SELECT TOP (@MaxRows) {LogColumns} FROM dbo.tblBackupLog ORDER BY StartedAt DESC, BackupLogId DESC",
                    New With {.MaxRows = maxRows})
                Return rows.ToList()
            End Using
        End Function

        ''' <summary>
        ''' EXEC dbo.usp_Payroll_Backup. connectionString = Nothing -> login ng app; iba -> hal. sa (Pre-restore backup).
        ''' Walang timeout (CommandTimeout = 0): ang backup ay puwedeng tumagal habang lumalaki ang database.
        ''' Naghahagis ng SqlException kapag pumalya ang BACKUP / VERIFY (buo ang mensahe ng SQL Server).
        ''' </summary>
        Public Async Function RunBackupAsync(kind As String, userName As String, machineName As String, runToken As Guid,
                                             Optional connectionString As String = Nothing) As Task(Of BackupLogEntry)
            Dim conn As SqlConnection = If(connectionString Is Nothing, GetConnection(), New SqlConnection(connectionString))
            Try
                If conn.State <> ConnectionState.Open Then Await conn.OpenAsync()
                Dim rows = Await conn.QueryAsync(Of BackupLogEntry)(
                    "dbo.usp_Payroll_Backup",
                    New With {.Kind = kind, .UserName = userName, .MachineName = machineName, .RunToken = runToken},
                    commandType:=CommandType.StoredProcedure,
                    commandTimeout:=0)
                Return rows.FirstOrDefault()
            Finally
                conn.Dispose()
            End Try
        End Function

        ''' <summary>Itala ang buong error message sa log row (ang procedure ay may maikling mensahe lang).</summary>
        Public Async Function MarkFailedAsync(runToken As Guid, message As String) As Task
            Using conn = GetConnection()
                Await conn.ExecuteAsync(
                    "UPDATE dbo.tblBackupLog
                     SET Message = LEFT(@Message, 2000),
                         Status = CASE WHEN Status = N'Running' THEN N'Failed' ELSE Status END,
                         FinishedAt = ISNULL(FinishedAt, GETDATE())
                     WHERE RunToken = @RunToken",
                    New With {.RunToken = runToken, .Message = message})
            End Using
        End Function

    End Class

End Namespace
