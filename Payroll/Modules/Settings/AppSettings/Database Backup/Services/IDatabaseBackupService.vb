' ============================================================
' Modules/Settings/AppSettings/Database Backup/Services/IDatabaseBackupService.vb
' ============================================================
Imports Payroll.DatabaseBackup.Models

Namespace DatabaseBackup.Services

    Public Interface IDatabaseBackupService

        ''' <summary>Pangalan ng database na gamit ng app (galing sa connection settings).</summary>
        ReadOnly Property DatabaseName As String
        ''' <summary>SQL Server na gamit ng app.</summary>
        ReadOnly Property ServerName As String

        Function GetSettingsAsync() As Task(Of BackupSettingsModel)
        ''' <summary>Ibinabalik ang mga mali (walang laman = na-save).</summary>
        Function SaveSettingsAsync(settings As BackupSettingsModel, userName As String) As Task(Of List(Of String))
        Function GetLogAsync(maxRows As Integer) As Task(Of List(Of BackupLogEntry))

        ''' <summary>Backup gamit ang login ng app. Hindi naghahagis: Ok = False + ErrorMessage kapag pumalya.</summary>
        Function BackupNowAsync(kind As String, userName As String) As Task(Of BackupRunResult)
        ''' <summary>Tinatawag ng Payroll > Output > Post. Skipped kapag Off ang "Auto-backup before Post".</summary>
        Function BackupBeforePostAsync(userName As String) As Task(Of BackupRunResult)

        ''' <summary>Sinusubukan ang SQL admin login (dapat sysadmin). Naghahagis kapag hindi puwede.</summary>
        Function TestAdminLoginAsync(login As SqlAdminLogin) As Task(Of SqlAdminInfo)
        ''' <summary>Gumawa ng folder + gumawa/palitan ang nightly SQL Agent job. Ibinabalik ang buod.</summary>
        Function ApplyNightlyJobAsync(login As SqlAdminLogin, userName As String) As Task(Of String)

        Function ReadBackupFileAsync(login As SqlAdminLogin, filePath As String) As Task(Of BackupFileInfo)
        ''' <summary>Safety backup bago mag-restore (gamit ang SQL admin login).</summary>
        Function PreRestoreBackupAsync(login As SqlAdminLogin, userName As String) As Task(Of BackupRunResult)
        Function RestoreAsync(login As SqlAdminLogin, info As BackupFileInfo, userName As String,
                              preRestoreNote As String, progress As IProgress(Of String)) As Task(Of RestoreResult)

        ''' <summary>Kopyahin ang backup mula sa share papunta sa destination (hal. USB / ibang folder).</summary>
        Function CopyOutAsync(entry As BackupLogEntry, settings As BackupSettingsModel, destinationPath As String) As Task

    End Interface

End Namespace
