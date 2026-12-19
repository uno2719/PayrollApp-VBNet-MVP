<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLeaveReason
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
        lblPrompt = New DevExpress.XtraEditors.LabelControl()
        memoReason = New DevExpress.XtraEditors.MemoEdit()
        lblApprovedBy = New DevExpress.XtraEditors.LabelControl()
        txtApprovedBy = New DevExpress.XtraEditors.TextEdit()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(memoReason.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(txtApprovedBy.Properties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblPrompt
        '
        lblPrompt.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblPrompt.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblPrompt.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top
        lblPrompt.Appearance.Options.UseTextOptions = True
        lblPrompt.Location = New Point(16, 14)
        lblPrompt.Name = "lblPrompt"
        lblPrompt.Size = New Size(420, 58)
        lblPrompt.TabIndex = 0
        lblPrompt.Text = "Reason:"
        '
        ' memoReason
        '
        memoReason.Location = New Point(16, 76)
        memoReason.Name = "memoReason"
        memoReason.Properties.MaxLength = 300
        memoReason.Size = New Size(420, 64)
        memoReason.TabIndex = 1
        '
        ' lblApprovedBy
        '
        lblApprovedBy.Location = New Point(16, 153)
        lblApprovedBy.Name = "lblApprovedBy"
        lblApprovedBy.Size = New Size(150, 13)
        lblApprovedBy.TabIndex = 2
        lblApprovedBy.Text = "Approved by (on the form):"
        '
        ' txtApprovedBy
        '
        txtApprovedBy.Location = New Point(180, 150)
        txtApprovedBy.Name = "txtApprovedBy"
        txtApprovedBy.Properties.MaxLength = 100
        txtApprovedBy.Properties.NullValuePrompt = "e.g. initials of the signatories (optional)"
        txtApprovedBy.Size = New Size(256, 20)
        txtApprovedBy.TabIndex = 3
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_ok
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(242, 186)
        btnOk.Name = "btnOk"
        btnOk.Size = New Size(94, 28)
        btnOk.TabIndex = 4
        btnOk.Text = "OK"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(342, 186)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(94, 28)
        btnCancel.TabIndex = 5
        btnCancel.Text = "Cancel"
        '
        ' frmLeaveReason
        '
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancel
        ClientSize = New Size(452, 228)
        Controls.Add(btnCancel)
        Controls.Add(btnOk)
        Controls.Add(txtApprovedBy)
        Controls.Add(lblApprovedBy)
        Controls.Add(memoReason)
        Controls.Add(lblPrompt)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmLeaveReason"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Reason"
        CType(memoReason.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(txtApprovedBy.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblPrompt As DevExpress.XtraEditors.LabelControl
    Friend WithEvents memoReason As DevExpress.XtraEditors.MemoEdit
    Friend WithEvents lblApprovedBy As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtApprovedBy As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
