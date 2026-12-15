' ============================================================
' Modules/Settings/AppSettings/Database Backup/Presenters/DatabaseBackupPresenter.vb
' ============================================================
' D21 Application Settings > Database Backup (Admin lang).
'   Save settings  -> kapag nagbago ang nightly (on/off o oras): alok na i-Apply sa SQL Agent (SQL admin login)
'   Backup now     -> login ng app
'   Copy out       -> galing sa share papunta sa napiling folder (USB / ibang PC)
'   Restore        -> SQL admin login -> basahin ang .bak -> i-type ang pangalan ng DB -> safety backup
'                     -> SINGLE_USER / RESTORE WITH REPLACE / MULTI_USER -> restart ng app
' ============================================================
Imports Payroll.DatabaseBackup.Models
Imports Payroll.DatabaseBackup.Services
Imports Payroll.DatabaseBackup.Views
Imports Payroll.GlobalShared.Logging

Namespace DatabaseBackup.Presenters

    Public Class DatabaseBackupPresenter

        Private Const MaxLogRows As Integer = 300

        Private ReadOnly _view As IDatabaseBackupView
        Private ReadOnly _service As IDatabaseBackupService
        Private ReadOnly _userName As String
        Private _settings As BackupSettingsModel

        Public Sub New(view As IDatabaseBackupView, service As IDatabaseBackupService, userName As String)
            _view = view
            _service = service
            _userName = userName
        End Sub

        Public Async Function LoadAsync() As Task
            _view.DisplayTarget(_service.ServerName, _service.DatabaseName)
            Await ReloadSettingsAsync()
            Await ReloadLogAsync()
        End Function

        Private Async Function ReloadSettingsAsync() As Task
            _settings = Await _service.GetSettingsAsync()
            _view.DisplaySettings(_settings)
            _view.DisplayJobStatus(DatabaseBackupRules.JobStatusText(_settings), DatabaseBackupRules.NeedsJobApply(_settings))
        End Function

        Public Async Function ReloadLogAsync() As Task
            _view.DisplayLog(Await _service.GetLogAsync(MaxLogRows))
        End Function

        ' ---------------------------------------------------------------- settings

        Public Async Function SaveAsync() As Task
            Dim edited = _view.ReadSettings()

            _view.SetBusy(True, "Saving...")
            Dim errors As List(Of String) = Nothing
            Try
                errors = Await _service.SaveSettingsAsync(edited, _userName)
            Finally
                _view.SetBusy(False)
            End Try

            If errors.Count > 0 Then
                _view.ShowFailure(String.Join(Environment.NewLine, errors))
                Return
            End If

            Await ReloadSettingsAsync()

            If DatabaseBackupRules.NeedsJobApply(_settings) Then
                If _view.AskYesNo("Settings saved." & Environment.NewLine & Environment.NewLine &
                                  "The nightly backup schedule must also be applied to SQL Server Agent." & Environment.NewLine &
                                  "This needs a SQL admin login (e.g. sa). Apply it now?",
                                  "Database Backup") Then
                    Await ApplyJobAsync()
                End If
            Else
                _view.ShowInfo("Settings saved.")
            End If
        End Function

        Public Async Function ApplyJobAsync() As Task
            If _settings Is Nothing Then Return

            Dim login = _view.AskSqlAdminLogin("Apply the nightly backup schedule to SQL Server Agent", AddressOf TestLoginAsync)
            If login Is Nothing Then Return

            _view.SetBusy(True, "Applying the SQL Agent job...")
            Dim summary As String = Nothing
            Dim failure As String = Nothing
            Try
                summary = Await _service.ApplyNightlyJobAsync(login, _userName)
            Catch ex As Exception
                failure = ex.Message
                AppLog.Error(ex, "Database Backup > Apply schedule")
            Finally
                login.Clear()
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                _view.ShowFailure("Could not apply the nightly backup job:" & Environment.NewLine & Environment.NewLine & failure)
                Return
            End If

            Await ReloadSettingsAsync()
            _view.ShowInfo(summary)
        End Function

        ''' <summary>Para sa login dialog: Nothing = OK; text = ang mali (mananatiling bukas ang dialog).</summary>
        Private Async Function TestLoginAsync(login As SqlAdminLogin) As Task(Of String)
            Try
                Await _service.TestAdminLoginAsync(login)
                Return Nothing
            Catch ex As Exception
                Return ex.Message
            End Try
        End Function

        ' ---------------------------------------------------------------- backup

        Public Async Function BackupNowAsync() As Task
            _view.SetBusy(True, "Backing up...")
            Dim result As BackupRunResult = Nothing
            Try
                result = Await _service.BackupNowAsync(BackupKind.Manual, _userName)
            Finally
                _view.SetBusy(False)
            End Try

            Await ReloadLogAsync()

            If Not result.Ok Then
                _view.ShowFailure("Backup FAILED:" & Environment.NewLine & Environment.NewLine & result.ErrorMessage &
                                  Environment.NewLine & Environment.NewLine &
                                  "Check: the backup folder exists on the SQL Server machine, the SQL Server service account can write to it, " &
                                  "and payroll_app is db_backupoperator (D21 SQL script).")
                Return
            End If

            _view.ShowInfo(BackupResultText(result.Entry))
        End Function

        Public Shared Function BackupResultText(e As BackupLogEntry) As String
            If e Is Nothing Then Return "Backup done."
            Dim nl = Environment.NewLine
            Dim text = $"Backup {If(String.Equals(e.Status, "Success", StringComparison.OrdinalIgnoreCase), "done", e.Status)}." & nl & nl &
                       $"File (on the SQL Server): {e.FilePath}" & nl &
                       $"Size: {If(e.SizeText = "", "?", e.SizeText)}   Verified: {If(e.VerifiedText = "", "?", e.VerifiedText)}"
            If Not String.IsNullOrWhiteSpace(e.Message) Then text &= nl & nl & e.Message
            text &= nl & nl & "Tip: copy backups to another place too (USB / another PC) - a backup on the same disk is not enough."
            Return text
        End Function

        Public Async Function CopyOutAsync() As Task
            Dim entry = _view.GetSelectedLogEntry()
            If entry Is Nothing OrElse Not entry.IsRestorable Then
                _view.ShowFailure("Select a successful backup (not deleted) in the list first.")
                Return
            End If

            Dim destination = _view.AskCopyDestination(entry.FileName)
            If String.IsNullOrWhiteSpace(destination) Then Return

            _view.SetBusy(True, "Copying...")
            Dim failure As String = Nothing
            Try
                Await _service.CopyOutAsync(entry, _settings, destination)
            Catch ex As Exception
                failure = ex.Message
            Finally
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                _view.ShowFailure("Copy failed:" & Environment.NewLine & Environment.NewLine & failure)
            Else
                _view.ShowInfo("Copied to:" & Environment.NewLine & destination)
            End If
        End Function

        ' ---------------------------------------------------------------- restore

        Public Async Function RestoreAsync() As Task
            Dim path = _view.GetRestorePath()
            If String.IsNullOrWhiteSpace(path) Then
                _view.ShowFailure("Select a backup in the list (or type the path of the .bak file on the SQL Server).")
                Return
            End If

            Dim login = _view.AskSqlAdminLogin("Restore the Payroll database (super admin)", AddressOf TestLoginAsync)
            If login Is Nothing Then Return

            Try
                Await RestoreWithLoginAsync(login, path.Trim())
            Finally
                login.Clear()
            End Try
        End Function

        Private Async Function RestoreWithLoginAsync(login As SqlAdminLogin, path As String) As Task
            Dim db = _service.DatabaseName

            ' 1) Basahin ang backup file
            _view.SetBusy(True, "Reading the backup file...")
            Dim info As BackupFileInfo = Nothing
            Dim failure As String = Nothing
            Try
                info = Await _service.ReadBackupFileAsync(login, path)
            Catch ex As Exception
                failure = ex.Message
            Finally
                _view.SetBusy(False)
            End Try
            If failure IsNot Nothing Then
                _view.ShowFailure("Cannot read the backup file:" & Environment.NewLine & Environment.NewLine & failure)
                Return
            End If

            ' 2) Kumpirmasyon: i-type ang pangalan ng database
            Dim confirmText = DatabaseBackupRules.RestoreConfirmText(info, _service.ServerName, db) &
                              Environment.NewLine & Environment.NewLine & $"Type the database name ({db}) to continue:"
            If Not _view.AskTypedConfirmation(confirmText, "Restore database", db) Then Return

            ' 3) Safety backup (gamit ang SQL admin login)
            _view.SetBusy(True, "Taking a safety backup first...")
            Dim pre As BackupRunResult = Nothing
            Try
                pre = Await _service.PreRestoreBackupAsync(login, _userName)
            Finally
                _view.SetBusy(False)
            End Try

            Dim preNote As String
            If pre.Ok AndAlso pre.Entry IsNot Nothing Then
                preNote = $"Safety backup: {pre.Entry.FilePath}"
            Else
                If Not _view.AskYesNo("The safety backup before restore FAILED:" & Environment.NewLine & Environment.NewLine &
                                      pre.ErrorMessage & Environment.NewLine & Environment.NewLine &
                                      "Continue the restore WITHOUT a safety backup?", "Restore database") Then
                    Return
                End If
                preNote = "Safety backup FAILED (continued anyway)."
            End If

            ' 4) Restore
            _view.SetBusy(True, "Restoring...")
            Dim result As RestoreResult = Nothing
            failure = Nothing
            Try
                Dim progress As New Progress(Of String)(Sub(msg) _view.SetBusy(True, msg))
                result = Await _service.RestoreAsync(login, info, _userName, preNote, progress)
            Catch ex As Exception
                failure = ex.Message
            Finally
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                _view.ShowFailure("RESTORE FAILED - the database was not replaced (or only partly)." & Environment.NewLine & Environment.NewLine &
                                  failure & Environment.NewLine & Environment.NewLine & preNote & Environment.NewLine &
                                  "Check the database in SSMS before letting users back in.")
                Try
                    Await ReloadLogAsync()
                Catch
                    ' baka hindi pa bukas ang database - ok lang
                End Try
                Return
            End If

            Dim nl = Environment.NewLine
            Dim doneText = $"Restore completed: [{db}] is now as of {info.BackupFinishDate:MM/dd/yyyy HH:mm}." & nl & nl & preNote
            If result.RelinkedUsers.Count > 0 Then doneText &= nl & "Re-linked users: " & String.Join(", ", result.RelinkedUsers)
            If result.Messages.Count > 0 Then doneText &= nl & nl & String.Join(nl, result.Messages)
            doneText &= nl & nl & "The app will now restart. Other PCs must re-open the app."

            _view.ShowInfo(doneText)
            _view.RestartApplication()
        End Function

    End Class

End Namespace
