<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucDatabaseBackup
    Inherits GlobalShared.Base.ucBase

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        grpSettings = New DevExpress.XtraEditors.GroupControl()
        lblTarget = New DevExpress.XtraEditors.LabelControl()
        lblFolder = New DevExpress.XtraEditors.LabelControl()
        txtFolder = New DevExpress.XtraEditors.TextEdit()
        lblShare = New DevExpress.XtraEditors.LabelControl()
        txtShare = New DevExpress.XtraEditors.TextEdit()
        btnOpenShare = New DevExpress.XtraEditors.SimpleButton()
        chkAutoBeforePost = New DevExpress.XtraEditors.CheckEdit()
        chkNightly = New DevExpress.XtraEditors.CheckEdit()
        cboNightlyTime = New DevExpress.XtraEditors.ComboBoxEdit()
        lblRetention = New DevExpress.XtraEditors.LabelControl()
        spnRetention = New DevExpress.XtraEditors.SpinEdit()
        lblRetentionNote = New DevExpress.XtraEditors.LabelControl()
        lblJobStatus = New DevExpress.XtraEditors.LabelControl()
        btnSave = New DevExpress.XtraEditors.SimpleButton()
        btnApplyJob = New DevExpress.XtraEditors.SimpleButton()
        grpBackups = New DevExpress.XtraEditors.GroupControl()
        gridLog = New DevExpress.XtraGrid.GridControl()
        gvLog = New DevExpress.XtraGrid.Views.Grid.GridView()
        pnlBackupTop = New DevExpress.XtraEditors.PanelControl()
        btnBackupNow = New DevExpress.XtraEditors.SimpleButton()
        btnRefresh = New DevExpress.XtraEditors.SimpleButton()
        btnCopyOut = New DevExpress.XtraEditors.SimpleButton()
        lblStatus = New DevExpress.XtraEditors.LabelControl()
        grpRestore = New DevExpress.XtraEditors.GroupControl()
        lblRestorePath = New DevExpress.XtraEditors.LabelControl()
        txtRestorePath = New DevExpress.XtraEditors.TextEdit()
        btnRestore = New DevExpress.XtraEditors.SimpleButton()
        lblRestoreNote = New DevExpress.XtraEditors.LabelControl()
        CType(grpSettings, System.ComponentModel.ISupportInitialize).BeginInit()
        grpSettings.SuspendLayout()
        CType(txtFolder.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(txtShare.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(chkAutoBeforePost.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(chkNightly.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(cboNightlyTime.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(spnRetention.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(grpBackups, System.ComponentModel.ISupportInitialize).BeginInit()
        grpBackups.SuspendLayout()
        CType(gridLog, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gvLog, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(pnlBackupTop, System.ComponentModel.ISupportInitialize).BeginInit()
        pnlBackupTop.SuspendLayout()
        CType(grpRestore, System.ComponentModel.ISupportInitialize).BeginInit()
        grpRestore.SuspendLayout()
        CType(txtRestorePath.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' grpSettings
        '
        grpSettings.Controls.Add(lblTarget)
        grpSettings.Controls.Add(lblFolder)
        grpSettings.Controls.Add(txtFolder)
        grpSettings.Controls.Add(lblShare)
        grpSettings.Controls.Add(txtShare)
        grpSettings.Controls.Add(btnOpenShare)
        grpSettings.Controls.Add(chkAutoBeforePost)
        grpSettings.Controls.Add(chkNightly)
        grpSettings.Controls.Add(cboNightlyTime)
        grpSettings.Controls.Add(lblRetention)
        grpSettings.Controls.Add(spnRetention)
        grpSettings.Controls.Add(lblRetentionNote)
        grpSettings.Controls.Add(lblJobStatus)
        grpSettings.Controls.Add(btnSave)
        grpSettings.Controls.Add(btnApplyJob)
        grpSettings.Dock = System.Windows.Forms.DockStyle.Top
        grpSettings.Location = New System.Drawing.Point(0, 0)
        grpSettings.Name = "grpSettings"
        grpSettings.Size = New System.Drawing.Size(1000, 232)
        grpSettings.TabIndex = 0
        grpSettings.Text = "Backup settings (Admin only)"
        '
        ' lblTarget
        '
        lblTarget.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F, System.Drawing.FontStyle.Bold)
        lblTarget.Appearance.Options.UseFont = True
        lblTarget.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblTarget.Location = New System.Drawing.Point(14, 32)
        lblTarget.Name = "lblTarget"
        lblTarget.Size = New System.Drawing.Size(900, 16)
        lblTarget.TabIndex = 0
        lblTarget.Text = "Server:    Database:"
        '
        ' lblFolder
        '
        lblFolder.Location = New System.Drawing.Point(14, 61)
        lblFolder.Name = "lblFolder"
        lblFolder.Size = New System.Drawing.Size(175, 13)
        lblFolder.TabIndex = 1
        lblFolder.Text = "Backup folder (on the SQL Server):"
        '
        ' txtFolder
        '
        txtFolder.Location = New System.Drawing.Point(230, 58)
        txtFolder.Name = "txtFolder"
        txtFolder.Properties.NullValuePrompt = "e.g. D:\SQLBackup\PayrollApp\  (a folder on the SERVER, not on this PC)"
        txtFolder.Size = New System.Drawing.Size(440, 20)
        txtFolder.TabIndex = 2
        '
        ' lblShare
        '
        lblShare.Location = New System.Drawing.Point(14, 89)
        lblShare.Name = "lblShare"
        lblShare.Size = New System.Drawing.Size(178, 13)
        lblShare.TabIndex = 3
        lblShare.Text = "Share path (to copy backups out):"
        '
        ' txtShare
        '
        txtShare.Location = New System.Drawing.Point(230, 86)
        txtShare.Name = "txtShare"
        txtShare.Properties.NullValuePrompt = "optional, e.g. \\SERVER\PayrollBackup\  (Windows share of the same folder)"
        txtShare.Size = New System.Drawing.Size(440, 20)
        txtShare.TabIndex = 4
        '
        ' btnOpenShare
        '
        btnOpenShare.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOpenShare.ImageOptions.SvgImage = My.Resources.Resources.btn_folder
        btnOpenShare.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOpenShare.Location = New System.Drawing.Point(680, 83)
        btnOpenShare.Name = "btnOpenShare"
        btnOpenShare.Size = New System.Drawing.Size(110, 26)
        btnOpenShare.TabIndex = 5
        btnOpenShare.Text = "Open share"
        '
        ' chkAutoBeforePost
        '
        chkAutoBeforePost.Location = New System.Drawing.Point(12, 115)
        chkAutoBeforePost.Name = "chkAutoBeforePost"
        chkAutoBeforePost.Properties.Caption = "Back up automatically before Post (Payroll > Output > Post)"
        chkAutoBeforePost.Size = New System.Drawing.Size(420, 20)
        chkAutoBeforePost.TabIndex = 6
        '
        ' chkNightly
        '
        chkNightly.Location = New System.Drawing.Point(12, 143)
        chkNightly.Name = "chkNightly"
        chkNightly.Properties.Caption = "Nightly backup (SQL Agent job) at"
        chkNightly.Size = New System.Drawing.Size(215, 20)
        chkNightly.TabIndex = 7
        '
        ' cboNightlyTime
        '
        cboNightlyTime.Location = New System.Drawing.Point(230, 143)
        cboNightlyTime.Name = "cboNightlyTime"
        cboNightlyTime.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboNightlyTime.Properties.NullValuePrompt = "HH:mm"
        cboNightlyTime.Size = New System.Drawing.Size(80, 20)
        cboNightlyTime.TabIndex = 8
        '
        ' lblRetention
        '
        lblRetention.Location = New System.Drawing.Point(340, 146)
        lblRetention.Name = "lblRetention"
        lblRetention.Size = New System.Drawing.Size(104, 13)
        lblRetention.TabIndex = 9
        lblRetention.Text = "Keep backups (days):"
        '
        ' spnRetention
        '
        spnRetention.EditValue = New Decimal(New Integer() {30, 0, 0, 0})
        spnRetention.Location = New System.Drawing.Point(455, 143)
        spnRetention.Name = "spnRetention"
        spnRetention.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton()})
        spnRetention.Properties.IsFloatValue = False
        spnRetention.Properties.MaxValue = New Decimal(New Integer() {3650, 0, 0, 0})
        spnRetention.Size = New System.Drawing.Size(70, 20)
        spnRetention.TabIndex = 10
        '
        ' lblRetentionNote
        '
        lblRetentionNote.Appearance.ForeColor = System.Drawing.Color.DimGray
        lblRetentionNote.Appearance.Options.UseForeColor = True
        lblRetentionNote.Location = New System.Drawing.Point(535, 146)
        lblRetentionNote.Name = "lblRetentionNote"
        lblRetentionNote.Size = New System.Drawing.Size(380, 13)
        lblRetentionNote.TabIndex = 11
        lblRetentionNote.Text = "0 = keep all. Older .bak files in the folder are deleted by the nightly job."
        '
        ' lblJobStatus
        '
        lblJobStatus.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblJobStatus.Location = New System.Drawing.Point(14, 172)
        lblJobStatus.Name = "lblJobStatus"
        lblJobStatus.Size = New System.Drawing.Size(960, 16)
        lblJobStatus.TabIndex = 12
        lblJobStatus.Text = "SQL Agent job:"
        '
        ' btnSave
        '
        btnSave.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnSave.ImageOptions.SvgImage = My.Resources.Resources.btn_save
        btnSave.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnSave.Location = New System.Drawing.Point(14, 196)
        btnSave.Name = "btnSave"
        btnSave.Size = New System.Drawing.Size(110, 28)
        btnSave.TabIndex = 13
        btnSave.Text = "Save"
        '
        ' btnApplyJob
        '
        btnApplyJob.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnApplyJob.ImageOptions.SvgImage = My.Resources.Resources.btn_settings
        btnApplyJob.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnApplyJob.Location = New System.Drawing.Point(132, 196)
        btnApplyJob.Name = "btnApplyJob"
        btnApplyJob.Size = New System.Drawing.Size(230, 28)
        btnApplyJob.TabIndex = 14
        btnApplyJob.Text = "Apply schedule to SQL Agent..."
        '
        ' grpBackups
        '
        grpBackups.Controls.Add(gridLog)
        grpBackups.Controls.Add(pnlBackupTop)
        grpBackups.Dock = System.Windows.Forms.DockStyle.Fill
        grpBackups.Location = New System.Drawing.Point(0, 232)
        grpBackups.Name = "grpBackups"
        grpBackups.Size = New System.Drawing.Size(1000, 316)
        grpBackups.TabIndex = 1
        grpBackups.Text = "Backups"
        '
        ' gridLog
        '
        gridLog.Dock = System.Windows.Forms.DockStyle.Fill
        gridLog.Location = New System.Drawing.Point(2, 63)
        gridLog.MainView = gvLog
        gridLog.Name = "gridLog"
        gridLog.Size = New System.Drawing.Size(996, 251)
        gridLog.TabIndex = 1
        gridLog.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gvLog})
        '
        ' gvLog
        '
        gvLog.GridControl = gridLog
        gvLog.Name = "gvLog"
        '
        ' pnlBackupTop
        '
        pnlBackupTop.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        pnlBackupTop.Controls.Add(btnBackupNow)
        pnlBackupTop.Controls.Add(btnRefresh)
        pnlBackupTop.Controls.Add(btnCopyOut)
        pnlBackupTop.Controls.Add(lblStatus)
        pnlBackupTop.Dock = System.Windows.Forms.DockStyle.Top
        pnlBackupTop.Location = New System.Drawing.Point(2, 23)
        pnlBackupTop.Name = "pnlBackupTop"
        pnlBackupTop.Size = New System.Drawing.Size(996, 40)
        pnlBackupTop.TabIndex = 0
        '
        ' btnBackupNow
        '
        btnBackupNow.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnBackupNow.ImageOptions.SvgImage = My.Resources.Resources.btn_database
        btnBackupNow.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnBackupNow.Location = New System.Drawing.Point(10, 6)
        btnBackupNow.Name = "btnBackupNow"
        btnBackupNow.Size = New System.Drawing.Size(130, 28)
        btnBackupNow.TabIndex = 0
        btnBackupNow.Text = "Backup now"
        '
        ' btnRefresh
        '
        btnRefresh.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnRefresh.ImageOptions.SvgImage = My.Resources.Resources.btn_refresh
        btnRefresh.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnRefresh.Location = New System.Drawing.Point(148, 6)
        btnRefresh.Name = "btnRefresh"
        btnRefresh.Size = New System.Drawing.Size(100, 28)
        btnRefresh.TabIndex = 1
        btnRefresh.Text = "Refresh"
        '
        ' btnCopyOut
        '
        btnCopyOut.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCopyOut.ImageOptions.SvgImage = My.Resources.Resources.btn_copy
        btnCopyOut.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCopyOut.Location = New System.Drawing.Point(256, 6)
        btnCopyOut.Name = "btnCopyOut"
        btnCopyOut.Size = New System.Drawing.Size(150, 28)
        btnCopyOut.TabIndex = 2
        btnCopyOut.Text = "Copy out..."
        '
        ' lblStatus
        '
        lblStatus.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblStatus.Location = New System.Drawing.Point(420, 13)
        lblStatus.Name = "lblStatus"
        lblStatus.Size = New System.Drawing.Size(560, 16)
        lblStatus.TabIndex = 3
        '
        ' grpRestore
        '
        grpRestore.Controls.Add(lblRestorePath)
        grpRestore.Controls.Add(txtRestorePath)
        grpRestore.Controls.Add(btnRestore)
        grpRestore.Controls.Add(lblRestoreNote)
        grpRestore.Dock = System.Windows.Forms.DockStyle.Bottom
        grpRestore.Location = New System.Drawing.Point(0, 548)
        grpRestore.Name = "grpRestore"
        grpRestore.Size = New System.Drawing.Size(1000, 92)
        grpRestore.TabIndex = 2
        grpRestore.Text = "Restore (super admin - needs a SQL sysadmin login)"
        '
        ' lblRestorePath
        '
        lblRestorePath.Location = New System.Drawing.Point(14, 35)
        lblRestorePath.Name = "lblRestorePath"
        lblRestorePath.Size = New System.Drawing.Size(165, 13)
        lblRestorePath.TabIndex = 0
        lblRestorePath.Text = "Backup file (on the SQL Server):"
        '
        ' txtRestorePath
        '
        txtRestorePath.Location = New System.Drawing.Point(230, 32)
        txtRestorePath.Name = "txtRestorePath"
        txtRestorePath.Properties.NullValuePrompt = "select a backup above, or type the full path of a .bak file on the SQL Server"
        txtRestorePath.Size = New System.Drawing.Size(560, 20)
        txtRestorePath.TabIndex = 1
        '
        ' btnRestore
        '
        btnRestore.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnRestore.ImageOptions.SvgImage = My.Resources.Resources.btn_undo
        btnRestore.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnRestore.Location = New System.Drawing.Point(800, 28)
        btnRestore.Name = "btnRestore"
        btnRestore.Size = New System.Drawing.Size(130, 28)
        btnRestore.TabIndex = 2
        btnRestore.Text = "Restore..."
        '
        ' lblRestoreNote
        '
        lblRestoreNote.Appearance.ForeColor = System.Drawing.Color.Firebrick
        lblRestoreNote.Appearance.Options.UseForeColor = True
        lblRestoreNote.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblRestoreNote.Location = New System.Drawing.Point(14, 64)
        lblRestoreNote.Name = "lblRestoreNote"
        lblRestoreNote.Size = New System.Drawing.Size(960, 16)
        lblRestoreNote.TabIndex = 3
        lblRestoreNote.Text = "Replaces the WHOLE database. A safety backup is taken first. Other PCs are disconnected and this app restarts."
        '
        ' ucDatabaseBackup
        '
        AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Controls.Add(grpBackups)
        Controls.Add(grpRestore)
        Controls.Add(grpSettings)
        Name = "ucDatabaseBackup"
        Size = New System.Drawing.Size(1000, 640)
        CType(grpSettings, System.ComponentModel.ISupportInitialize).EndInit()
        grpSettings.ResumeLayout(False)
        grpSettings.PerformLayout()
        CType(txtFolder.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(txtShare.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(chkAutoBeforePost.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(chkNightly.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(cboNightlyTime.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(spnRetention.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(grpBackups, System.ComponentModel.ISupportInitialize).EndInit()
        grpBackups.ResumeLayout(False)
        CType(gridLog, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gvLog, System.ComponentModel.ISupportInitialize).EndInit()
        CType(pnlBackupTop, System.ComponentModel.ISupportInitialize).EndInit()
        pnlBackupTop.ResumeLayout(False)
        CType(grpRestore, System.ComponentModel.ISupportInitialize).EndInit()
        grpRestore.ResumeLayout(False)
        grpRestore.PerformLayout()
        CType(txtRestorePath.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)

    End Sub

    Friend WithEvents grpSettings As DevExpress.XtraEditors.GroupControl
    Friend WithEvents lblTarget As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblFolder As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtFolder As DevExpress.XtraEditors.TextEdit
    Friend WithEvents lblShare As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtShare As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnOpenShare As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents chkAutoBeforePost As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkNightly As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents cboNightlyTime As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents lblRetention As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnRetention As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblRetentionNote As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblJobStatus As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnSave As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnApplyJob As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents grpBackups As DevExpress.XtraEditors.GroupControl
    Friend WithEvents gridLog As DevExpress.XtraGrid.GridControl
    Friend WithEvents gvLog As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents pnlBackupTop As DevExpress.XtraEditors.PanelControl
    Friend WithEvents btnBackupNow As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnRefresh As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCopyOut As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblStatus As DevExpress.XtraEditors.LabelControl
    Friend WithEvents grpRestore As DevExpress.XtraEditors.GroupControl
    Friend WithEvents lblRestorePath As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtRestorePath As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnRestore As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblRestoreNote As DevExpress.XtraEditors.LabelControl

End Class
