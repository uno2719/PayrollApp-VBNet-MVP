' ============================================================
' Payroll.Tests/DatabaseBackupTests.vb - D21: Database Backup / Restore (pure rules lang, walang database)
' ============================================================
Imports Payroll.DatabaseBackup.Models
Imports Payroll.DatabaseBackup.Services
Imports Xunit

Public Class DatabaseBackupTests

    Private Shared Function ValidSettings() As BackupSettingsModel
        Return New BackupSettingsModel With {
            .BackupFolder = "D:\SQLBackup\PayrollApp\",
            .ShareFolder = "\\SERVER\PayrollBackup\",
            .NightlyEnabled = True,
            .NightlyTime = "01:15",
            .RetentionDays = 30
        }
    End Function

    ' ---------------------------------------------------------------- oras

    <Theory>
    <InlineData("1:5", "01:05")>
    <InlineData("01:15", "01:15")>
    <InlineData(" 23:59 ", "23:59")>
    <InlineData("00:00", "00:00")>
    Public Sub NormalizeTime_Valid(input As String, expected As String)
        Assert.Equal(expected, DatabaseBackupRules.NormalizeTime(input))
    End Sub

    <Theory>
    <InlineData("")>
    <InlineData("24:00")>
    <InlineData("12:60")>
    <InlineData("1215")>
    <InlineData("ab:cd")>
    Public Sub NormalizeTime_Invalid(input As String)
        Assert.Null(DatabaseBackupRules.NormalizeTime(input))
    End Sub

    <Fact>
    Public Sub ToAgentTime_IsHHMMSS()
        Assert.Equal(11500, DatabaseBackupRules.ToAgentTime("01:15"))
        Assert.Equal(233000, DatabaseBackupRules.ToAgentTime("23:30"))
        Assert.Equal(0, DatabaseBackupRules.ToAgentTime("00:00"))
    End Sub

    <Fact>
    Public Sub NightlyTimeChoices_Every15Minutes()
        Dim choices = DatabaseBackupRules.NightlyTimeChoices()
        Assert.Equal(96, choices.Count)
        Assert.Equal("00:00", choices(0))
        Assert.Equal("23:45", choices(95))
        Assert.Contains("01:15", choices)
    End Sub

    ' ---------------------------------------------------------------- folder / validation

    <Fact>
    Public Sub NormalizeFolder_AddsTrailingBackslash()
        Assert.Equal("D:\Backup\", DatabaseBackupRules.NormalizeFolder("  D:\Backup "))
        Assert.Equal("D:\Backup\", DatabaseBackupRules.NormalizeFolder("D:/Backup/"))
        Assert.Equal("", DatabaseBackupRules.NormalizeFolder("   "))
    End Sub

    <Theory>
    <InlineData("D:\SQLBackup\PayrollApp\", True)>
    <InlineData("C:\", True)>
    <InlineData("\\SERVER\Share\Payroll", True)>
    <InlineData("Backup\Payroll", False)>
    <InlineData("D:SQLBackup", False)>
    <InlineData("D:\Back*up", False)>
    <InlineData("\\SERVER", False)>
    Public Sub IsValidFolderPath(path As String, expected As Boolean)
        Assert.Equal(expected, DatabaseBackupRules.IsValidFolderPath(path))
    End Sub

    <Fact>
    Public Sub Validate_ValidSettings_NoErrors()
        Assert.Empty(DatabaseBackupRules.Validate(ValidSettings()))
    End Sub

    <Fact>
    Public Sub Validate_ShareMustBeUnc_AndOptional()
        Dim s = ValidSettings()
        s.ShareFolder = "D:\Share\"
        Assert.Single(DatabaseBackupRules.Validate(s))

        s.ShareFolder = Nothing
        Assert.Empty(DatabaseBackupRules.Validate(s))
    End Sub

    <Fact>
    Public Sub Validate_MissingFolder_BadTime_BadRetention()
        Dim s = ValidSettings()
        s.BackupFolder = ""
        s.NightlyTime = "25:00"
        s.RetentionDays = -1
        Assert.Equal(3, DatabaseBackupRules.Validate(s).Count)
    End Sub

    ' ---------------------------------------------------------------- SQL Agent job

    <Fact>
    Public Sub NeedsJobApply_NotAppliedYet()
        Dim s = ValidSettings()
        Assert.True(DatabaseBackupRules.NeedsJobApply(s))

        s.NightlyEnabled = False
        Assert.False(DatabaseBackupRules.NeedsJobApply(s))     ' naka-off at walang job = ok lang
    End Sub

    <Fact>
    Public Sub NeedsJobApply_ComparesEnabledAndTime()
        Dim s = ValidSettings()
        s.JobAppliedAt = #12/15/2026 10:00:00 AM#
        s.JobAppliedEnabled = True
        s.JobAppliedTime = "01:15"
        Assert.False(DatabaseBackupRules.NeedsJobApply(s))

        s.NightlyTime = "02:00"
        Assert.True(DatabaseBackupRules.NeedsJobApply(s))

        s.NightlyTime = "01:15"
        s.NightlyEnabled = False
        Assert.True(DatabaseBackupRules.NeedsJobApply(s))
    End Sub

    <Fact>
    Public Sub JobName_IncludesDatabase()
        Assert.Equal("Payroll App - Nightly Backup (PayrollDB)", DatabaseBackupRules.JobName("PayrollDB"))
    End Sub

    ' ---------------------------------------------------------------- share path

    <Fact>
    Public Sub MapToShare_ReplacesFolderPrefix()
        Assert.Equal("\\SERVER\PayrollBackup\PayrollDB_20261215_011500_Nightly.bak",
                     DatabaseBackupRules.MapToShare("D:\SQLBackup\PayrollApp\PayrollDB_20261215_011500_Nightly.bak",
                                                    "d:\sqlbackup\payrollapp", "\\SERVER\PayrollBackup"))
    End Sub

    <Fact>
    Public Sub MapToShare_OtherFolderOrNoShare_IsNothing()
        Assert.Null(DatabaseBackupRules.MapToShare("E:\Other\x.bak", "D:\SQLBackup\PayrollApp\", "\\SERVER\PayrollBackup\"))
        Assert.Null(DatabaseBackupRules.MapToShare("D:\SQLBackup\PayrollApp\x.bak", "D:\SQLBackup\PayrollApp\", ""))
    End Sub

    ' ---------------------------------------------------------------- restore

    <Fact>
    Public Sub QuoteName_EscapesBracket()
        Assert.Equal("[Payroll]]DB]", DatabaseBackupRules.QuoteName("Payroll]DB"))
    End Sub

    Private Shared Function F(logical As String, physical As String, kind As String) As DbFileEntry
        Return New DbFileEntry With {.LogicalName = logical, .PhysicalName = physical, .FileType = kind}
    End Function

    <Fact>
    Public Sub BuildMoves_SameLogicalNames()
        Dim backupFiles As New List(Of DbFileEntry) From {F("PayrollDB", "C:\Local\PayrollDB.mdf", "D"), F("PayrollDB_log", "C:\Local\PayrollDB_log.ldf", "L")}
        Dim current As New List(Of DbFileEntry) From {F("PayrollDB", "E:\Data\PayrollDB.mdf", "D"), F("PayrollDB_log", "F:\Log\PayrollDB_log.ldf", "L")}

        Dim err As String = ""
        Dim moves = DatabaseBackupRules.BuildMoves(backupFiles, current, err)

        Assert.Equal("", err)
        Assert.Equal(2, moves.Count)
        Assert.Equal("E:\Data\PayrollDB.mdf", moves(0).TargetPath)
        Assert.Equal("F:\Log\PayrollDB_log.ldf", moves(1).TargetPath)
    End Sub

    <Fact>
    Public Sub BuildMoves_DifferentNames_OneFileEach()
        ' hal. backup galing sa LOCAL na ibang pangalan ang database
        Dim backupFiles As New List(Of DbFileEntry) From {F("PayrollLocal", "C:\x.mdf", "D"), F("PayrollLocal_log", "C:\x.ldf", "L")}
        Dim current As New List(Of DbFileEntry) From {F("PayrollDB", "E:\Data\PayrollDB.mdf", "D"), F("PayrollDB_log", "F:\Log\PayrollDB_log.ldf", "L")}

        Dim err As String = ""
        Dim moves = DatabaseBackupRules.BuildMoves(backupFiles, current, err)

        Assert.NotNull(moves)
        Assert.Equal("PayrollLocal", moves(0).LogicalName)
        Assert.Equal("E:\Data\PayrollDB.mdf", moves(0).TargetPath)
        Assert.Equal("F:\Log\PayrollDB_log.ldf", moves(1).TargetPath)
    End Sub

    <Fact>
    Public Sub BuildMoves_Unmatchable_ReturnsNothingWithError()
        Dim backupFiles As New List(Of DbFileEntry) From {F("A", "C:\a.mdf", "D"), F("B", "C:\b.ndf", "D"), F("L", "C:\l.ldf", "L")}
        Dim current As New List(Of DbFileEntry) From {F("PayrollDB", "E:\PayrollDB.mdf", "D"), F("PayrollDB_log", "F:\PayrollDB_log.ldf", "L")}

        Dim err As String = ""
        Assert.Null(DatabaseBackupRules.BuildMoves(backupFiles, current, err))
        Assert.NotEqual("", err)
    End Sub

    <Fact>
    Public Sub BuildMoves_FullTextFile_NotSupported()
        Dim backupFiles As New List(Of DbFileEntry) From {F("PayrollDB", "C:\a.mdf", "D"), F("ft", "C:\ft", "F")}
        Dim current As New List(Of DbFileEntry) From {F("PayrollDB", "E:\PayrollDB.mdf", "D")}

        Dim err As String = ""
        Assert.Null(DatabaseBackupRules.BuildMoves(backupFiles, current, err))
        Assert.Contains("SSMS", err)
    End Sub

    ' ---------------------------------------------------------------- display

    <Fact>
    Public Sub FormatSize()
        Assert.Equal("", DatabaseBackupRules.FormatSize(Nothing))
        Assert.Equal("512 B", DatabaseBackupRules.FormatSize(512))
        Assert.Equal("2.0 KB", DatabaseBackupRules.FormatSize(2048))
        Assert.Equal("11.0 MB", DatabaseBackupRules.FormatSize(11L * 1024 * 1024))
    End Sub

    <Fact>
    Public Sub LogEntry_IsRestorable_OnlySuccessfulBackupsWithFile()
        Dim ok As New BackupLogEntry With {.Kind = BackupKind.Nightly, .Status = "Success", .FilePath = "D:\B\x.bak"}
        Assert.True(ok.IsRestorable)
        Assert.Equal("x.bak", ok.FileName)

        Dim failed As New BackupLogEntry With {.Kind = BackupKind.Manual, .Status = "Failed"}
        Dim deleted As New BackupLogEntry With {.Kind = BackupKind.Manual, .Status = "Success", .FileDeleted = True}
        Dim restoreRow As New BackupLogEntry With {.Kind = BackupKind.Restore, .Status = "Success"}
        Assert.False(failed.IsRestorable)
        Assert.False(deleted.IsRestorable)
        Assert.False(restoreRow.IsRestorable)
    End Sub

End Class
