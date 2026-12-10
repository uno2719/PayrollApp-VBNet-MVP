Namespace GlobalShared.Dialogs

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class frmErrorReport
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
            lblSummary = New DevExpress.XtraEditors.LabelControl()
            lblRef = New DevExpress.XtraEditors.LabelControl()
            memoDetails = New DevExpress.XtraEditors.MemoEdit()
            btnOpenLogs = New DevExpress.XtraEditors.SimpleButton()
            btnCopy = New DevExpress.XtraEditors.SimpleButton()
            btnClose = New DevExpress.XtraEditors.SimpleButton()
            CType(memoDetails.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
            SuspendLayout()
            '
            ' lblTitle
            '
            lblTitle.Appearance.Font = New System.Drawing.Font("Segoe UI", 13.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
            lblTitle.Appearance.Options.UseFont = True
            lblTitle.Location = New System.Drawing.Point(16, 14)
            lblTitle.Name = "lblTitle"
            lblTitle.Size = New System.Drawing.Size(220, 25)
            lblTitle.TabIndex = 0
            lblTitle.Text = "Something went wrong"
            '
            ' lblSummary
            '
            lblSummary.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
            lblSummary.Appearance.Options.UseTextOptions = True
            lblSummary.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
            lblSummary.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
            lblSummary.Location = New System.Drawing.Point(16, 50)
            lblSummary.Name = "lblSummary"
            lblSummary.Size = New System.Drawing.Size(568, 60)
            lblSummary.TabIndex = 1
            lblSummary.Text = "Summary"
            '
            ' lblRef
            '
            lblRef.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
            lblRef.Appearance.Options.UseFont = True
            lblRef.Location = New System.Drawing.Point(16, 118)
            lblRef.Name = "lblRef"
            lblRef.Size = New System.Drawing.Size(70, 15)
            lblRef.TabIndex = 2
            lblRef.Text = "Reference:"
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
            memoDetails.Size = New System.Drawing.Size(568, 170)
            memoDetails.TabIndex = 3
            '
            ' btnOpenLogs
            '
            btnOpenLogs.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left
            btnOpenLogs.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
            btnOpenLogs.ImageOptions.SvgImage = My.Resources.Resources.btn_folder
            btnOpenLogs.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
            btnOpenLogs.Location = New System.Drawing.Point(16, 326)
            btnOpenLogs.Name = "btnOpenLogs"
            btnOpenLogs.Size = New System.Drawing.Size(130, 28)
            btnOpenLogs.TabIndex = 4
            btnOpenLogs.Text = "Open log folder"
            '
            ' btnCopy
            '
            btnCopy.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
            btnCopy.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
            btnCopy.ImageOptions.SvgImage = My.Resources.Resources.btn_copy
            btnCopy.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
            btnCopy.Location = New System.Drawing.Point(376, 326)
            btnCopy.Name = "btnCopy"
            btnCopy.Size = New System.Drawing.Size(100, 28)
            btnCopy.TabIndex = 5
            btnCopy.Text = "Copy details"
            '
            ' btnClose
            '
            btnClose.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
            btnClose.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
            btnClose.Appearance.Options.UseFont = True
            btnClose.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
            btnClose.ImageOptions.SvgImage = My.Resources.Resources.btn_close
            btnClose.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
            btnClose.Location = New System.Drawing.Point(484, 326)
            btnClose.Name = "btnClose"
            btnClose.Size = New System.Drawing.Size(100, 28)
            btnClose.TabIndex = 6
            btnClose.Text = "Close"
            '
            ' frmErrorReport
            '
            AcceptButton = btnClose
            CancelButton = btnClose
            AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            ClientSize = New System.Drawing.Size(600, 368)
            Controls.Add(btnClose)
            Controls.Add(btnCopy)
            Controls.Add(btnOpenLogs)
            Controls.Add(memoDetails)
            Controls.Add(lblRef)
            Controls.Add(lblSummary)
            Controls.Add(lblTitle)
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.Sizable
            MaximizeBox = False
            MinimizeBox = False
            MinimumSize = New System.Drawing.Size(560, 380)
            Name = "frmErrorReport"
            ShowInTaskbar = False
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Text = "PACSPORTS Payroll - Error"
            TopMost = True
            CType(memoDetails.Properties, System.ComponentModel.ISupportInitialize).EndInit()
            ResumeLayout(False)
            PerformLayout()
        End Sub

        Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
        Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
        Friend WithEvents lblRef As DevExpress.XtraEditors.LabelControl
        Friend WithEvents memoDetails As DevExpress.XtraEditors.MemoEdit
        Friend WithEvents btnOpenLogs As DevExpress.XtraEditors.SimpleButton
        Friend WithEvents btnCopy As DevExpress.XtraEditors.SimpleButton
        Friend WithEvents btnClose As DevExpress.XtraEditors.SimpleButton

    End Class

End Namespace
