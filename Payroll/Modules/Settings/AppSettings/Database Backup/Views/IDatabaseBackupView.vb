' ============================================================
' Modules/Settings/AppSettings/Database Backup/Views/IDatabaseBackupView.vb
' ============================================================
Imports Payroll.DatabaseBackup.Models

Namespace DatabaseBackup.Views

    Public Interface IDatabaseBackupView

        Sub DisplayTarget(serverName As String, databaseName As String)
        Sub DisplaySettings(settings As BackupSettingsModel)
        Function ReadSettings() As BackupSettingsModel
        Sub DisplayJobStatus(text As String, needsApply As Boolean)
        Sub DisplayLog(rows As List(Of BackupLogEntry))
        Function GetSelectedLogEntry() As BackupLogEntry

        ''' <summary>Path ng .bak na ire-restore (sa SQL Server machine).</summary>
        Function GetRestorePath() As String

        ''' <summary>Hingin ang SQL admin login (dialog). Nothing = Cancel. tester = sinusubukan bago isara ang dialog.</summary>
        Function AskSqlAdminLogin(purpose As String, tester As Func(Of SqlAdminLogin, Task(Of String))) As SqlAdminLogin
        Function AskYesNo(message As String, title As String) As Boolean
        ''' <summary>Kailangang i-type ng user ang expectedText (hal. pangalan ng database) para tumuloy.</summary>
        Function AskTypedConfirmation(message As String, title As String, expectedText As String) As Boolean
        Function AskCopyDestination(defaultFileName As String) As String

        Sub ShowInfo(message As String)
        Sub ShowFailure(message As String)
        Sub SetBusy(busy As Boolean, Optional statusText As String = Nothing)

        ''' <summary>Isara at buksan ulit ang app (pagkatapos ng restore).</summary>
        Sub RestartApplication()

    End Interface

End Namespace
