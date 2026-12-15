' ============================================================
' Modules/Settings/AppSettings/Database Backup/Models/DatabaseBackupModels.vb
' ============================================================
' D21 Database Backup / Restore - mga model.
'   BackupSettingsModel = dbo.tblBackupSettings (isang row)
'   BackupLogEntry      = dbo.tblBackupLog
'   SqlAdminLogin       = "super admin" (hal. sa) na hinihingi SA ORAS ng restore / Apply schedule. HINDI sine-save.
' ============================================================
Namespace DatabaseBackup.Models

    Public NotInheritable Class BackupKind
        Private Sub New()
        End Sub
        Public Const Manual As String = "Manual"
        Public Const PrePost As String = "PrePost"
        Public Const Nightly As String = "Nightly"
        Public Const PreRestore As String = "PreRestore"
        Public Const Restore As String = "Restore"
    End Class

    Public Class BackupSettingsModel
        Public Property SettingsId As Integer
        ''' <summary>Folder sa SQL SERVER machine (hal. D:\SQLBackup\PayrollApp\).</summary>
        Public Property BackupFolder As String = ""
        ''' <summary>Opsyonal: share ng parehong folder (hal. \\SERVER\PayrollBackup\) para makopya palabas.</summary>
        Public Property ShareFolder As String
        Public Property AutoBackupBeforePost As Boolean = True
        Public Property NightlyEnabled As Boolean = True
        ''' <summary>"HH:mm" (24-hour).</summary>
        Public Property NightlyTime As String = "01:15"
        Public Property RetentionDays As Integer = 30

        Public Property JobAppliedAt As Date?
        Public Property JobAppliedBy As String
        Public Property JobAppliedEnabled As Boolean?
        Public Property JobAppliedTime As String

        Public Property UpdatedAt As Date?
        Public Property UpdatedBy As String

        Public Function Clone() As BackupSettingsModel
            Return DirectCast(Me.MemberwiseClone(), BackupSettingsModel)
        End Function
    End Class

    Public Class BackupLogEntry
        Public Property BackupLogId As Integer
        Public Property RunToken As Guid
        Public Property Kind As String
        Public Property StartedAt As Date
        Public Property FinishedAt As Date?
        Public Property FilePath As String
        Public Property SizeBytes As Long?
        Public Property Compressed As Boolean?
        Public Property Verified As Boolean?
        Public Property Status As String
        Public Property Message As String
        Public Property UserName As String
        Public Property MachineName As String
        Public Property FileDeleted As Boolean

        Public ReadOnly Property SizeText As String
            Get
                Return Global.Payroll.DatabaseBackup.Services.DatabaseBackupRules.FormatSize(SizeBytes)
            End Get
        End Property

        Public ReadOnly Property VerifiedText As String
            Get
                If Not Verified.HasValue Then Return If(String.Equals(Status, "Success", StringComparison.OrdinalIgnoreCase), "Skipped", "")
                Return If(Verified.Value, "Yes", "FAILED")
            End Get
        End Property

        Public ReadOnly Property FileName As String
            Get
                If String.IsNullOrWhiteSpace(FilePath) Then Return ""
                Dim i As Integer = FilePath.LastIndexOfAny(New Char() {"\"c, "/"c})
                Return If(i >= 0, FilePath.Substring(i + 1), FilePath)
            End Get
        End Property

        Public ReadOnly Property IsRestorable As Boolean
            Get
                Return Not FileDeleted AndAlso
                       Not String.Equals(Kind, BackupKind.Restore, StringComparison.OrdinalIgnoreCase) AndAlso
                       String.Equals(Status, "Success", StringComparison.OrdinalIgnoreCase)
            End Get
        End Property
    End Class

    Public Class BackupRunResult
        Public Property Ok As Boolean
        ''' <summary>True kapag hindi na-backup dahil naka-off (hal. Auto-backup bago Post = Off).</summary>
        Public Property Skipped As Boolean
        Public Property Entry As BackupLogEntry
        Public Property ErrorMessage As String = ""

        Public Shared Function SkippedResult(reason As String) As BackupRunResult
            Return New BackupRunResult With {.Ok = True, .Skipped = True, .ErrorMessage = reason}
        End Function
    End Class

    ''' <summary>SQL login na sysadmin. Nasa memory lang habang ginagawa ang restore / Apply schedule.</summary>
    Public Class SqlAdminLogin
        Public Property UseWindowsAuth As Boolean
        Public Property UserName As String = ""
        Public Property Password As String = ""

        Public Sub Clear()
            Password = ""
        End Sub
    End Class

    Public Class SqlAdminInfo
        Public Property ServerName As String = ""
        Public Property LoginName As String = ""
        Public Property IsSysAdmin As Boolean
        Public Property EngineEdition As Integer
        Public Property ProductVersion As String = ""
        Public Property AgentRunning As Boolean

        Public ReadOnly Property IsExpress As Boolean
            Get
                Return EngineEdition = 4
            End Get
        End Property
    End Class

    ''' <summary>Isang file sa loob ng backup (RESTORE FILELISTONLY) o ng kasalukuyang database (sys.master_files).</summary>
    Public Class DbFileEntry
        Public Property LogicalName As String = ""
        Public Property PhysicalName As String = ""
        ''' <summary>"D" = data, "L" = log (pareho sa FILELISTONLY). Iba pa (F, S) = hindi suportado.</summary>
        Public Property FileType As String = ""
    End Class

    Public Class FileMove
        Public Property LogicalName As String = ""
        Public Property TargetPath As String = ""
    End Class

    ''' <summary>Laman ng RESTORE HEADERONLY + FILELISTONLY ng napiling .bak.</summary>
    Public Class BackupFileInfo
        Public Property FilePath As String = ""
        Public Property DatabaseName As String = ""
        Public Property ServerName As String = ""
        Public Property BackupFinishDate As Date?
        Public Property BackupType As Integer       ' 1 = full
        Public Property HasChecksums As Boolean
        Public Property IsCopyOnly As Boolean
        Public Property Files As New List(Of DbFileEntry)
    End Class

    Public Class RestoreResult
        Public Property PreRestoreBackup As BackupLogEntry
        Public Property PreRestoreSkippedReason As String = ""
        Public Property RelinkedUsers As New List(Of String)
        Public Property Messages As New List(Of String)
    End Class

End Namespace
