' ============================================================
' Modules/Settings/AppSettings/Database Backup/Views/ucDatabaseBackup.vb
' ============================================================
' D21 Settings > Application Settings > Database Backup (Admin lang - walang row sa tblModules).
'   Itaas : settings (folder sa SQL Server, share, auto-backup bago Post, nightly job + oras, retention)
'   Gitna : listahan ng backups (tblBackupLog) + Backup now / Copy out
'   Ibaba : Restore (super admin: SQL sysadmin login sa oras ng restore)
' ============================================================
Imports DevExpress.XtraEditors
Imports DevExpress.XtraGrid.Columns
Imports Payroll.DatabaseBackup.Models
Imports Payroll.DatabaseBackup.Presenters
Imports Payroll.DatabaseBackup.Views

Public Class ucDatabaseBackup
    Implements IDatabaseBackupView
    Implements IAsyncLoadable

    Private Const DialogTitle As String = "Database Backup"

    Private _presenter As DatabaseBackupPresenter
    Private _serverText As String = ""
    Private _idleStatusText As String = ""
    Private _isBusy As Boolean

    Public Sub SetPresenter(presenter As DatabaseBackupPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return GlobalShared.Constants.ModuleCodes.Settings_DatabaseBackup
        End Get
    End Property

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Settings > Application Settings > Database Backup"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Database Backup"
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        SetupControls()
        SetupGrid()
        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            ShowFailure("Could not load the backup settings:" & Environment.NewLine & Environment.NewLine & ex.Message &
                        Environment.NewLine & Environment.NewLine & "Did you run SQL\2026-12-15_DatabaseBackup.sql on this database?")
        End Try
    End Function

    Private Sub SetupControls()
        cboNightlyTime.Properties.Items.Clear()
        cboNightlyTime.Properties.Items.AddRange(Global.Payroll.DatabaseBackup.Services.DatabaseBackupRules.NightlyTimeChoices().ToArray())
        spnRetention.Properties.MinValue = 0D
        spnRetention.Properties.MaxValue = CDec(Global.Payroll.DatabaseBackup.Services.DatabaseBackupRules.MaxRetentionDays)
        lblStatus.Text = String.Empty
    End Sub

    Private Sub SetupGrid()
        With gvLog
            .OptionsBehavior.Editable = False
            .OptionsBehavior.AutoPopulateColumns = False
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ColumnAutoWidth = False
            .OptionsSelection.EnableAppearanceFocusedCell = False
            .FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.RowFocus
            .Columns.Clear()
        End With

        AddColumn("StartedAt", "Started", 120, "MM/dd/yyyy HH:mm")
        AddColumn("Kind", "Kind", 80)
        AddColumn("Status", "Status", 90)
        AddColumn("SizeText", "Size", 75)
        AddColumn("VerifiedText", "Verified", 65)
        AddColumn("UserName", "By", 100)
        AddColumn("MachineName", "PC", 110)
        AddColumn("FileName", "File", 300)
        AddColumn("Message", "Message", 450)
    End Sub

    Private Sub AddColumn(fieldName As String, caption As String, width As Integer, Optional dateFormat As String = Nothing)
        Dim col As GridColumn = gvLog.Columns.AddVisible(fieldName, caption)
        col.Width = width
        col.OptionsColumn.AllowEdit = False
        If dateFormat IsNot Nothing Then
            col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
            col.DisplayFormat.FormatString = dateFormat
        End If
    End Sub

    ' ---------------------------------------------------------------- IDatabaseBackupView

    Public Sub DisplayTarget(serverName As String, databaseName As String) Implements IDatabaseBackupView.DisplayTarget
        _serverText = $"{serverName}  /  database {databaseName}"
        lblTarget.Text = $"Server: {serverName}     Database: {databaseName}"
    End Sub

    Public Sub DisplaySettings(settings As BackupSettingsModel) Implements IDatabaseBackupView.DisplaySettings
        txtFolder.Text = If(settings.BackupFolder, "")
        txtShare.Text = If(settings.ShareFolder, "")
        chkAutoBeforePost.Checked = settings.AutoBackupBeforePost
        chkNightly.Checked = settings.NightlyEnabled
        cboNightlyTime.EditValue = settings.NightlyTime
        spnRetention.EditValue = CDec(settings.RetentionDays)
        btnOpenShare.Enabled = Not String.IsNullOrWhiteSpace(settings.ShareFolder)
    End Sub

    Public Function ReadSettings() As BackupSettingsModel Implements IDatabaseBackupView.ReadSettings
        Return New BackupSettingsModel With {
            .BackupFolder = txtFolder.Text,
            .ShareFolder = txtShare.Text,
            .AutoBackupBeforePost = chkAutoBeforePost.Checked,
            .NightlyEnabled = chkNightly.Checked,
            .NightlyTime = If(cboNightlyTime.EditValue?.ToString(), ""),
            .RetentionDays = CInt(spnRetention.Value)
        }
    End Function

    Public Sub DisplayJobStatus(text As String, needsApply As Boolean) Implements IDatabaseBackupView.DisplayJobStatus
        lblJobStatus.Text = text
        lblJobStatus.Appearance.ForeColor = If(needsApply, Color.Firebrick, Color.Empty)
        lblJobStatus.Appearance.Options.UseForeColor = needsApply
    End Sub

    Public Sub DisplayLog(rows As List(Of BackupLogEntry)) Implements IDatabaseBackupView.DisplayLog
        gridLog.DataSource = rows

        Dim lastOk = rows?.FirstOrDefault(Function(r) String.Equals(r.Status, "Success", StringComparison.OrdinalIgnoreCase) AndAlso
                                                      Not String.Equals(r.Kind, BackupKind.Restore, StringComparison.OrdinalIgnoreCase))
        _idleStatusText = If(lastOk Is Nothing,
                             "No successful backup yet.",
                             $"Last good backup: {lastOk.StartedAt:MM/dd/yyyy HH:mm} ({lastOk.Kind}, {lastOk.SizeText})")
        If Not _isBusy Then lblStatus.Text = _idleStatusText
    End Sub

    Public Function GetSelectedLogEntry() As BackupLogEntry Implements IDatabaseBackupView.GetSelectedLogEntry
        Return TryCast(gvLog.GetFocusedRow(), BackupLogEntry)
    End Function

    Public Function GetRestorePath() As String Implements IDatabaseBackupView.GetRestorePath
        Return txtRestorePath.Text
    End Function

    Public Function AskSqlAdminLogin(purpose As String, tester As Func(Of SqlAdminLogin, Task(Of String))) As SqlAdminLogin _
        Implements IDatabaseBackupView.AskSqlAdminLogin

        Using dlg As New frmSqlAdminLogin(purpose, _serverText)
            dlg.Tester = tester
            If dlg.ShowDialog(Me) = DialogResult.OK Then Return dlg.AcceptedLogin
        End Using
        Return Nothing
    End Function

    Public Function AskYesNo(message As String, title As String) As Boolean Implements IDatabaseBackupView.AskYesNo
        Return XtraMessageBox.Show(Me, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                   MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    Public Function AskTypedConfirmation(message As String, title As String, expectedText As String) As Boolean _
        Implements IDatabaseBackupView.AskTypedConfirmation

        Dim args As New XtraInputBoxArgs() With {
            .Owner = Me,
            .Caption = title,
            .Prompt = message,
            .DefaultResponse = ""
        }
        Dim answer = XtraInputBox.Show(args)
        If answer Is Nothing Then Return False

        If String.Equals(answer.ToString().Trim(), expectedText, StringComparison.OrdinalIgnoreCase) Then Return True

        XtraMessageBox.Show(Me, "The name did not match. Nothing was restored.", title, MessageBoxButtons.OK, MessageBoxIcon.Information)
        Return False
    End Function

    Public Function AskCopyDestination(defaultFileName As String) As String Implements IDatabaseBackupView.AskCopyDestination
        Using dlg As New SaveFileDialog With {
            .Title = "Copy backup to...",
            .FileName = defaultFileName,
            .Filter = "SQL Server backup (*.bak)|*.bak|All files (*.*)|*.*",
            .OverwritePrompt = True
        }
            If dlg.ShowDialog(Me) = DialogResult.OK Then Return dlg.FileName
        End Using
        Return Nothing
    End Function

    Public Sub ShowInfo(message As String) Implements IDatabaseBackupView.ShowInfo
        XtraMessageBox.Show(Me, message, DialogTitle, MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Public Sub ShowFailure(message As String) Implements IDatabaseBackupView.ShowFailure
        XtraMessageBox.Show(Me, message, DialogTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    Public Sub SetBusy(busy As Boolean, Optional statusText As String = Nothing) Implements IDatabaseBackupView.SetBusy
        _isBusy = busy
        For Each c As Control In New Control() {btnSave, btnApplyJob, btnBackupNow, btnRefresh, btnCopyOut, btnRestore, btnOpenShare}
            c.Enabled = Not busy
        Next
        If busy Then
            lblStatus.Text = If(statusText, "Working...")
            ShowLoading()
        Else
            HideLoading()
            lblStatus.Text = _idleStatusText
            btnOpenShare.Enabled = Not String.IsNullOrWhiteSpace(txtShare.Text)
        End If
    End Sub

    ''' <summary>
    ''' Single-instance ang app (IsSingleInstance), kaya hindi puwedeng simulan agad ang bagong instance habang
    ''' bukas pa ito. Isang nakatagong cmd ang naghihintay ng ~3 segundo bago buksan ulit ang app.
    ''' </summary>
    Public Sub RestartApplication() Implements IDatabaseBackupView.RestartApplication
        Try
            Dim exe = System.Environment.ProcessPath
            If Not String.IsNullOrWhiteSpace(exe) Then
                Dim psi As New System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c ping 127.0.0.1 -n 4 >nul & start """" ""{exe}""") With {
                    .CreateNoWindow = True,
                    .UseShellExecute = False,
                    .WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                }
                System.Diagnostics.Process.Start(psi)
            End If
        Catch ex As Exception
            Global.Payroll.GlobalShared.Logging.AppLog.Warn("Restart after restore failed: " & ex.Message, "Database Backup")
        End Try
        System.Environment.Exit(0)
    End Sub

    ' ---------------------------------------------------------------- events

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        Try
            Await _presenter.SaveAsync()
        Catch ex As Exception
            SetBusy(False)
            ShowFailure(ex.Message)
        End Try
    End Sub

    Private Async Sub btnApplyJob_Click(sender As Object, e As EventArgs) Handles btnApplyJob.Click
        Try
            Await _presenter.ApplyJobAsync()
        Catch ex As Exception
            SetBusy(False)
            ShowFailure(ex.Message)
        End Try
    End Sub

    Private Async Sub btnBackupNow_Click(sender As Object, e As EventArgs) Handles btnBackupNow.Click
        Try
            Await _presenter.BackupNowAsync()
        Catch ex As Exception
            SetBusy(False)
            ShowFailure(ex.Message)
        End Try
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            ShowFailure(ex.Message)
        End Try
    End Sub

    Private Async Sub btnCopyOut_Click(sender As Object, e As EventArgs) Handles btnCopyOut.Click
        Try
            Await _presenter.CopyOutAsync()
        Catch ex As Exception
            SetBusy(False)
            ShowFailure(ex.Message)
        End Try
    End Sub

    Private Async Sub btnRestore_Click(sender As Object, e As EventArgs) Handles btnRestore.Click
        Try
            Await _presenter.RestoreAsync()
        Catch ex As Exception
            SetBusy(False)
            ShowFailure(ex.Message)
        End Try
    End Sub

    Private Sub btnOpenShare_Click(sender As Object, e As EventArgs) Handles btnOpenShare.Click
        Dim share = txtShare.Text.Trim()
        If share = "" Then Return
        Try
            System.Diagnostics.Process.Start(New System.Diagnostics.ProcessStartInfo("explorer.exe", $"""{share}""") With {.UseShellExecute = True})
        Catch ex As Exception
            ShowFailure("Cannot open the share:" & Environment.NewLine & ex.Message)
        End Try
    End Sub

    Private Sub txtShare_EditValueChanged(sender As Object, e As EventArgs) Handles txtShare.EditValueChanged
        If Not _isBusy Then btnOpenShare.Enabled = Not String.IsNullOrWhiteSpace(txtShare.Text)
    End Sub

    ' Pagpili ng backup sa listahan = ilagay ang path sa Restore.
    Private Sub gvLog_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) _
        Handles gvLog.FocusedRowChanged

        Dim entry = GetSelectedLogEntry()
        If entry IsNot Nothing AndAlso entry.IsRestorable Then txtRestorePath.Text = entry.FilePath
    End Sub

    ' Kulay: pula = pumalya, abo = nabura na ang file (retention).
    Private Sub gvLog_RowStyle(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowStyleEventArgs) Handles gvLog.RowStyle
        If e.RowHandle < 0 Then Return
        Dim entry = TryCast(gvLog.GetRow(e.RowHandle), BackupLogEntry)
        If entry Is Nothing Then Return

        If entry.FileDeleted Then
            e.Appearance.ForeColor = Color.Gray
        ElseIf Not String.Equals(entry.Status, "Success", StringComparison.OrdinalIgnoreCase) Then
            e.Appearance.ForeColor = Color.Firebrick
        End If
    End Sub

End Class
