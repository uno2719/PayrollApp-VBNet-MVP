' ============================================================
' Modules/Settings/AppSettings/Database Backup/Services/DatabaseBackupService.vb
' ============================================================
' D21 Database Backup / Restore.
'   Backup  : login ng app (payroll_app = db_backupoperator) -> dbo.usp_Payroll_Backup.
'   Restore + SQL Agent job : "super admin" (sysadmin, hal. sa) na hinihingi sa oras; hindi sine-save.
' ============================================================
Imports System.Data.SqlClient
Imports Payroll.DatabaseBackup.Data
Imports Payroll.DatabaseBackup.Models
Imports Payroll.GlobalShared.Logging

Namespace DatabaseBackup.Services

    Public Class DatabaseBackupService
        Implements IDatabaseBackupService

        Private ReadOnly _repo As DatabaseBackupRepository
        Private ReadOnly _admin As SqlAdminRepository

        Public Sub New(repo As DatabaseBackupRepository, admin As SqlAdminRepository)
            _repo = repo
            _admin = admin
        End Sub

        ' ---------------------------------------------------------------- target database

        Private Shared Function AppBuilder() As SqlConnectionStringBuilder
            Return New SqlConnectionStringBuilder(AppConfiguration.ConnectionString)
        End Function

        Public ReadOnly Property DatabaseName As String Implements IDatabaseBackupService.DatabaseName
            Get
                Return AppBuilder().InitialCatalog
            End Get
        End Property

        Public ReadOnly Property ServerName As String Implements IDatabaseBackupService.ServerName
            Get
                Return AppBuilder().DataSource
            End Get
        End Property

        ''' <summary>Parehong server/settings ng app, pero ang login ay ang SQL admin. Pooling = False.</summary>
        Private Shared Function AdminConnectionString(login As SqlAdminLogin, catalog As String) As String
            If login Is Nothing Then Throw New InvalidOperationException("SQL admin login is required.")

            Dim b = AppBuilder()
            b.InitialCatalog = catalog
            If login.UseWindowsAuth Then
                b.IntegratedSecurity = True
                b.UserID = ""
                b.Password = ""
            Else
                If String.IsNullOrWhiteSpace(login.UserName) Then Throw New InvalidOperationException("Enter the SQL login name.")
                b.IntegratedSecurity = False
                b.UserID = login.UserName.Trim()
                b.Password = login.Password
            End If
            b.Pooling = False
            b.PersistSecurityInfo = False
            b.ConnectTimeout = 15
            b.ApplicationName = "Pacsports Payroll (admin)"
            Return b.ConnectionString
        End Function

        ' ---------------------------------------------------------------- settings / log

        Public Async Function GetSettingsAsync() As Task(Of BackupSettingsModel) Implements IDatabaseBackupService.GetSettingsAsync
            Return Await _repo.GetSettingsAsync()
        End Function

        Public Async Function SaveSettingsAsync(settings As BackupSettingsModel, userName As String) As Task(Of List(Of String)) _
            Implements IDatabaseBackupService.SaveSettingsAsync

            Dim s = settings.Clone()
            s.BackupFolder = DatabaseBackupRules.NormalizeFolder(s.BackupFolder)
            s.ShareFolder = If(String.IsNullOrWhiteSpace(s.ShareFolder), Nothing, DatabaseBackupRules.NormalizeFolder(s.ShareFolder))
            s.NightlyTime = If(DatabaseBackupRules.NormalizeTime(s.NightlyTime), s.NightlyTime)

            Dim errors = DatabaseBackupRules.Validate(s)
            If errors.Count > 0 Then Return errors

            Dim before = Await _repo.GetSettingsAsync()
            Await _repo.SaveSettingsAsync(s, userName)

            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Update, "Database Backup", DatabaseName,
                                        "Database backup settings changed", AuditTrail.Changes(before, s))
            Return errors
        End Function

        Public Async Function GetLogAsync(maxRows As Integer) As Task(Of List(Of BackupLogEntry)) Implements IDatabaseBackupService.GetLogAsync
            Return Await _repo.GetLogAsync(maxRows)
        End Function

        ' ---------------------------------------------------------------- backup

        Public Async Function BackupNowAsync(kind As String, userName As String) As Task(Of BackupRunResult) _
            Implements IDatabaseBackupService.BackupNowAsync
            Return Await RunBackupAsync(kind, userName, Nothing)
        End Function

        Private Async Function RunBackupAsync(kind As String, userName As String, connectionString As String) As Task(Of BackupRunResult)
            Dim token = Guid.NewGuid()
            Dim failure As Exception = Nothing
            Dim entry As BackupLogEntry = Nothing

            Try
                entry = Await _repo.RunBackupAsync(kind, userName, Environment.MachineName, token, connectionString)
            Catch ex As Exception
                failure = ex
            End Try

            ' (VB: bawal ang Await sa loob ng Catch, kaya dito sa labas ang pagsulat ng log.)
            If failure IsNot Nothing Then
                AppLog.Error(failure, $"Database Backup ({kind})")
                Try
                    Await _repo.MarkFailedAsync(token, failure.Message)
                Catch logEx As Exception
                    AppLog.Warn("Could not update tblBackupLog: " & logEx.Message, "Database Backup")
                End Try
                Return New BackupRunResult With {.Ok = False, .ErrorMessage = failure.Message}
            End If

            Dim result As New BackupRunResult With {.Ok = entry IsNot Nothing, .Entry = entry}
            If entry Is Nothing Then result.ErrorMessage = "The backup procedure returned no result."

            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Backup, "Database", DatabaseName,
                                        $"{kind} backup: {If(entry?.Status, "?")} - {entry?.FileName} {entry?.SizeText}".Trim())
            Return result
        End Function

        Public Async Function BackupBeforePostAsync(userName As String) As Task(Of BackupRunResult) _
            Implements IDatabaseBackupService.BackupBeforePostAsync

            Dim s As BackupSettingsModel
            Try
                s = Await _repo.GetSettingsAsync()
            Catch ex As SqlException When ex.Number = 208      ' Invalid object name: hindi pa na-run ang D21 script
                AppLog.Warn("Backup before Post skipped: tblBackupSettings not found (run SQL/2026-12-15_DatabaseBackup.sql).", "Database Backup")
                Return BackupRunResult.SkippedResult("Backup tables not found.")
            End Try

            If Not s.AutoBackupBeforePost Then Return BackupRunResult.SkippedResult("Auto-backup before Post is off.")
            Return Await RunBackupAsync(BackupKind.PrePost, userName, Nothing)
        End Function

        ' ---------------------------------------------------------------- SQL admin

        Public Async Function TestAdminLoginAsync(login As SqlAdminLogin) As Task(Of SqlAdminInfo) _
            Implements IDatabaseBackupService.TestAdminLoginAsync

            Dim info = Await _admin.GetInfoAsync(AdminConnectionString(login, "master"))
            If Not info.IsSysAdmin Then
                Throw New InvalidOperationException($"The login '{info.LoginName}' is not a sysadmin on {info.ServerName}. Use sa (or another sysadmin login).")
            End If
            Return info
        End Function

        Public Async Function ApplyNightlyJobAsync(login As SqlAdminLogin, userName As String) As Task(Of String) _
            Implements IDatabaseBackupService.ApplyNightlyJobAsync

            Dim s = Await _repo.GetSettingsAsync()
            Dim errors = DatabaseBackupRules.Validate(s)
            If errors.Count > 0 Then Throw New InvalidOperationException(String.Join(Environment.NewLine, errors))

            Dim info = Await TestAdminLoginAsync(login)
            If info.IsExpress Then
                Throw New InvalidOperationException("This SQL Server is Express edition - it has no SQL Agent, so there is no nightly job. Use ""Backup now"" or Windows Task Scheduler.")
            End If

            Dim cs = AdminConnectionString(login, "master")
            Dim folder = DatabaseBackupRules.NormalizeFolder(s.BackupFolder)
            Await _admin.EnsureFolderAsync(cs, folder)

            Dim time = DatabaseBackupRules.NormalizeTime(s.NightlyTime)
            Dim jobName = DatabaseBackupRules.JobName(DatabaseName)
            Await _admin.ApplyJobAsync(cs, DatabaseName, jobName, s.NightlyEnabled, DatabaseBackupRules.ToAgentTime(time))
            Await _repo.MarkJobAppliedAsync(s.NightlyEnabled, time, userName)

            Dim summary = $"SQL Agent job ""{jobName}"": {If(s.NightlyEnabled, "ON, daily at " & time, "OFF (disabled)")}." &
                          Environment.NewLine & $"Backup folder (created if missing): {folder}" &
                          Environment.NewLine & $"Keep backups: {If(s.RetentionDays = 0, "all (no cleanup)", s.RetentionDays & " day(s)")}"
            If Not info.AgentRunning Then
                summary &= Environment.NewLine & Environment.NewLine &
                           "WARNING: SQL Server Agent does not seem to be running on the server. The job will not run until it is started (and set to Automatic)."
            End If

            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Update, "Database Backup", DatabaseName,
                                        $"Nightly backup job applied: {If(s.NightlyEnabled, "ON " & time, "OFF")} (SQL login {info.LoginName})")
            AppLog.Info($"Nightly backup job applied by {userName} using SQL login {info.LoginName}: {If(s.NightlyEnabled, "ON " & time, "OFF")}", "Database Backup")
            Return summary
        End Function

        ' ---------------------------------------------------------------- restore

        Public Async Function ReadBackupFileAsync(login As SqlAdminLogin, filePath As String) As Task(Of BackupFileInfo) _
            Implements IDatabaseBackupService.ReadBackupFileAsync

            If String.IsNullOrWhiteSpace(filePath) Then Throw New InvalidOperationException("Select a backup file first.")
            Dim info = Await _admin.ReadBackupFileAsync(AdminConnectionString(login, "master"), filePath.Trim())
            If info.BackupType <> 1 Then
                Throw New InvalidOperationException("This is not a FULL database backup. Only full backups can be restored here.")
            End If
            Return info
        End Function

        Public Async Function PreRestoreBackupAsync(login As SqlAdminLogin, userName As String) As Task(Of BackupRunResult) _
            Implements IDatabaseBackupService.PreRestoreBackupAsync
            Return Await RunBackupAsync(BackupKind.PreRestore, userName, AdminConnectionString(login, DatabaseName))
        End Function

        Public Async Function RestoreAsync(login As SqlAdminLogin, info As BackupFileInfo, userName As String,
                                           preRestoreNote As String, progress As IProgress(Of String)) As Task(Of RestoreResult) _
            Implements IDatabaseBackupService.RestoreAsync

            Dim db = DatabaseName
            Dim cs = AdminConnectionString(login, "master")
            Dim result As New RestoreResult()
            Dim started = Date.Now

            progress?.Report("Checking database files...")
            Dim current = Await _admin.GetDatabaseFilesAsync(cs, db)
            Dim moveError As String = ""
            Dim moves = DatabaseBackupRules.BuildMoves(info.Files, current, moveError)
            If moves Is Nothing Then Throw New InvalidOperationException(moveError)

            AppLog.Info($"RESTORE started by {userName}: [{db}] from {info.FilePath} (backup of {info.DatabaseName} @ {info.ServerName}, {info.BackupFinishDate})", "Database Backup")

            ' Isara ang mga naka-pool na connection ng app sa PC na ito bago mag-SINGLE_USER.
            SqlConnection.ClearAllPools()

            progress?.Report("Restoring... (other PCs are being disconnected)")
            Dim restoreError As Exception = Nothing
            Try
                Await _admin.RestoreAsync(cs, db, info.FilePath, moves, info.HasChecksums)
            Catch ex As Exception
                restoreError = ex
            End Try

            ' Pumalya man o hindi: siguraduhing MULTI_USER ulit ang database.
            Try
                Await _admin.SetMultiUserAsync(cs, db)
            Catch ex As Exception
                AppLog.Warn($"SET MULTI_USER after restore failed: {ex.Message}", "Database Backup")
                result.Messages.Add("Could not set the database back to MULTI_USER: " & ex.Message)
            End Try

            If restoreError IsNot Nothing Then
                AppLog.Error(restoreError, $"RESTORE of [{db}] from {info.FilePath}")
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(restoreError).Throw()
            End If

            progress?.Report("Re-linking database users...")
            Try
                result.RelinkedUsers = Await _admin.RelinkUsersAsync(cs, db)
            Catch ex As Exception
                AppLog.Warn($"Re-link users after restore failed: {ex.Message}", "Database Backup")
                result.Messages.Add("Could not re-link database users (run the payroll_app login script if the app cannot connect): " & ex.Message)
            End Try

            Dim note = $"Restored from backup of {info.DatabaseName} @ {info.ServerName} taken {info.BackupFinishDate:MM/dd/yyyy HH:mm}. {preRestoreNote}".Trim()
            Try
                Await _admin.LogRestoreAsync(cs, db, info.FilePath, started, note, userName, Environment.MachineName)
            Catch ex As Exception
                AppLog.Warn($"Restore log write failed: {ex.Message}", "Database Backup")
            End Try

            SqlConnection.ClearAllPools()
            AppLog.Info($"RESTORE finished: [{db}] from {info.FilePath}. {note}", "Database Backup")
            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Restore, "Database", db, note,
                                        New With {.File = info.FilePath, .Relinked = result.RelinkedUsers})
            Return result
        End Function

        ' ---------------------------------------------------------------- copy out

        Public Async Function CopyOutAsync(entry As BackupLogEntry, settings As BackupSettingsModel, destinationPath As String) As Task _
            Implements IDatabaseBackupService.CopyOutAsync

            If entry Is Nothing Then Throw New InvalidOperationException("Select a backup first.")
            If String.IsNullOrWhiteSpace(settings?.ShareFolder) Then
                Throw New InvalidOperationException("Set the ""Share path"" first (a Windows share of the backup folder, e.g. \\SERVER\PayrollBackup\).")
            End If

            Dim source = DatabaseBackupRules.MapToShare(entry.FilePath, settings.BackupFolder, settings.ShareFolder)
            If source Is Nothing Then
                Throw New InvalidOperationException("This backup is not in the current backup folder, so its share path is unknown." &
                                                    Environment.NewLine & entry.FilePath)
            End If

            Await Task.Run(Sub()
                               If Not System.IO.File.Exists(source) Then
                                   Throw New System.IO.FileNotFoundException($"File not found (or no access to the share): {source}")
                               End If
                               System.IO.File.Copy(source, destinationPath, True)
                           End Sub)

            AppLog.Info($"Backup copied out: {source} -> {destinationPath}", "Database Backup")
        End Function

    End Class

End Namespace
