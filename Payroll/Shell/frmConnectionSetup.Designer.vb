<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmConnectionSetup
    Inherits DevExpress.XtraEditors.XtraForm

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
        lblTitle = New DevExpress.XtraEditors.LabelControl()
        lblReason = New DevExpress.XtraEditors.LabelControl()
        lblDetails = New DevExpress.XtraEditors.LabelControl()
        memoDetails = New DevExpress.XtraEditors.MemoEdit()
        btnDbSettings = New DevExpress.XtraEditors.SimpleButton()
        btnCopy = New DevExpress.XtraEditors.SimpleButton()
        btnRetry = New DevExpress.XtraEditors.SimpleButton()
        btnExit = New DevExpress.XtraEditors.SimpleButton()
        CType(memoDetails.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblTitle
        '
        lblTitle.Appearance.Font = New System.Drawing.Font("Segoe UI", 13.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        lblTitle.Appearance.Options.UseFont = True
        lblTitle.Location = New System.Drawing.Point(16, 14)
        lblTitle.Name = "lblTitle"
        lblTitle.Size = New System.Drawing.Size(300, 25)
        lblTitle.TabIndex = 0
        lblTitle.Text = "Can't connect to the Payroll database"
        '
        ' lblReason
        '
        lblReason.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        lblReason.Appearance.Options.UseTextOptions = True
        lblReason.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblReason.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblReason.Location = New System.Drawing.Point(16, 50)
        lblReason.Name = "lblReason"
        lblReason.Size = New System.Drawing.Size(568, 66)
        lblReason.TabIndex = 1
        lblReason.Text = "Reason"
        '
        ' lblDetails
        '
        lblDetails.Location = New System.Drawing.Point(16, 124)
        lblDetails.Name = "lblDetails"
        lblDetails.Size = New System.Drawing.Size(36, 13)
        lblDetails.TabIndex = 2
        lblDetails.Text = "Details:"
        '
        ' memoDetails
        '
        memoDetails.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        memoDetails.Location = New System.Drawing.Point(16, 142)
        memoDetails.Name = "memoDetails"
        memoDetails.Properties.Appearance.Font = New System.Drawing.Font("Consolas", 9.0F)
        memoDetails.Properties.Appearance.Options.UseFont = True
        memoDetails.Properties.ReadOnly = True
        memoDetails.Properties.ScrollBars = System.Windows.Forms.ScrollBars.Both
        memoDetails.Properties.WordWrap = False
        memoDetails.Size = New System.Drawing.Size(568, 150)
        memoDetails.TabIndex = 3
        '
        ' btnDbSettings
        '
        btnDbSettings.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left
        btnDbSettings.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnDbSettings.ImageOptions.SvgImage = My.Resources.Resources.btn_database
        btnDbSettings.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnDbSettings.Location = New System.Drawing.Point(16, 306)
        btnDbSettings.Name = "btnDbSettings"
        btnDbSettings.Size = New System.Drawing.Size(196, 28)
        btnDbSettings.TabIndex = 4
        btnDbSettings.Text = "Database Settings (Admin)..."
        '
        ' btnCopy
        '
        btnCopy.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
        btnCopy.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCopy.ImageOptions.SvgImage = My.Resources.Resources.btn_copy
        btnCopy.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCopy.Location = New System.Drawing.Point(254, 306)
        btnCopy.Name = "btnCopy"
        btnCopy.Size = New System.Drawing.Size(100, 28)
        btnCopy.TabIndex = 5
        btnCopy.Text = "Copy details"
        '
        ' btnRetry
        '
        btnRetry.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
        btnRetry.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        btnRetry.Appearance.Options.UseFont = True
        btnRetry.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnRetry.ImageOptions.SvgImage = My.Resources.Resources.btn_refresh
        btnRetry.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnRetry.Location = New System.Drawing.Point(362, 306)
        btnRetry.Name = "btnRetry"
        btnRetry.Size = New System.Drawing.Size(100, 28)
        btnRetry.TabIndex = 6
        btnRetry.Text = "Retry"
        '
        ' btnExit
        '
        btnExit.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
        btnExit.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExit.ImageOptions.SvgImage = My.Resources.Resources.btn_exit
        btnExit.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExit.Location = New System.Drawing.Point(470, 306)
        btnExit.Name = "btnExit"
        btnExit.Size = New System.Drawing.Size(114, 28)
        btnExit.TabIndex = 7
        btnExit.Text = "Exit"
        '
        ' frmConnectionSetup
        '
        AcceptButton = btnRetry
        AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        ClientSize = New System.Drawing.Size(600, 348)
        Controls.Add(btnExit)
        Controls.Add(btnRetry)
        Controls.Add(btnCopy)
        Controls.Add(btnDbSettings)
        Controls.Add(memoDetails)
        Controls.Add(lblDetails)
        Controls.Add(lblReason)
        Controls.Add(lblTitle)
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.Sizable
        MaximizeBox = False
        MinimizeBox = False
        MinimumSize = New System.Drawing.Size(560, 360)
        Name = "frmConnectionSetup"
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Text = "PACSPORTS Payroll - Database connection"
        CType(memoDetails.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblReason As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblDetails As DevExpress.XtraEditors.LabelControl
    Friend WithEvents memoDetails As DevExpress.XtraEditors.MemoEdit
    Friend WithEvents btnDbSettings As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCopy As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnRetry As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnExit As DevExpress.XtraEditors.SimpleButton

End Class
