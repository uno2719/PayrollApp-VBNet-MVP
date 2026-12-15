<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmSqlAdminLogin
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
        lblPurpose = New DevExpress.XtraEditors.LabelControl()
        lblServer = New DevExpress.XtraEditors.LabelControl()
        chkWindowsAuth = New DevExpress.XtraEditors.CheckEdit()
        lblUser = New DevExpress.XtraEditors.LabelControl()
        txtUser = New DevExpress.XtraEditors.TextEdit()
        lblPassword = New DevExpress.XtraEditors.LabelControl()
        txtPassword = New DevExpress.XtraEditors.TextEdit()
        lblNote = New DevExpress.XtraEditors.LabelControl()
        lblError = New DevExpress.XtraEditors.LabelControl()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(chkWindowsAuth.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(txtUser.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(txtPassword.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblPurpose
        '
        lblPurpose.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold)
        lblPurpose.Appearance.Options.UseFont = True
        lblPurpose.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblPurpose.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblPurpose.Location = New System.Drawing.Point(20, 16)
        lblPurpose.Name = "lblPurpose"
        lblPurpose.Size = New System.Drawing.Size(380, 36)
        lblPurpose.TabIndex = 0
        lblPurpose.Text = "SQL admin login"
        '
        ' lblServer
        '
        lblServer.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblServer.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblServer.Location = New System.Drawing.Point(20, 56)
        lblServer.Name = "lblServer"
        lblServer.Size = New System.Drawing.Size(380, 16)
        lblServer.TabIndex = 1
        lblServer.Text = "Server:"
        '
        ' chkWindowsAuth
        '
        chkWindowsAuth.Location = New System.Drawing.Point(18, 80)
        chkWindowsAuth.Name = "chkWindowsAuth"
        chkWindowsAuth.Properties.Caption = "Use my Windows login (Windows Authentication)"
        chkWindowsAuth.Size = New System.Drawing.Size(380, 20)
        chkWindowsAuth.TabIndex = 2
        '
        ' lblUser
        '
        lblUser.Location = New System.Drawing.Point(20, 113)
        lblUser.Name = "lblUser"
        lblUser.Size = New System.Drawing.Size(51, 13)
        lblUser.TabIndex = 3
        lblUser.Text = "SQL login:"
        '
        ' txtUser
        '
        txtUser.Location = New System.Drawing.Point(110, 110)
        txtUser.Name = "txtUser"
        txtUser.Size = New System.Drawing.Size(290, 20)
        txtUser.TabIndex = 4
        '
        ' lblPassword
        '
        lblPassword.Location = New System.Drawing.Point(20, 141)
        lblPassword.Name = "lblPassword"
        lblPassword.Size = New System.Drawing.Size(50, 13)
        lblPassword.TabIndex = 5
        lblPassword.Text = "Password:"
        '
        ' txtPassword
        '
        txtPassword.Location = New System.Drawing.Point(110, 138)
        txtPassword.Name = "txtPassword"
        txtPassword.Properties.UseSystemPasswordChar = True
        txtPassword.Size = New System.Drawing.Size(290, 20)
        txtPassword.TabIndex = 6
        '
        ' lblNote
        '
        lblNote.Appearance.ForeColor = System.Drawing.Color.DimGray
        lblNote.Appearance.Options.UseForeColor = True
        lblNote.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblNote.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblNote.Location = New System.Drawing.Point(20, 168)
        lblNote.Name = "lblNote"
        lblNote.Size = New System.Drawing.Size(380, 30)
        lblNote.TabIndex = 7
        lblNote.Text = "Must be a sysadmin login (e.g. sa). Used only for this action - it is NOT saved."
        '
        ' lblError
        '
        lblError.Appearance.ForeColor = System.Drawing.Color.Firebrick
        lblError.Appearance.Options.UseForeColor = True
        lblError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblError.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblError.Location = New System.Drawing.Point(20, 202)
        lblError.Name = "lblError"
        lblError.Size = New System.Drawing.Size(380, 44)
        lblError.TabIndex = 8
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_ok
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New System.Drawing.Point(230, 256)
        btnOk.Name = "btnOk"
        btnOk.Size = New System.Drawing.Size(80, 30)
        btnOk.TabIndex = 9
        btnOk.Text = "OK"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New System.Drawing.Point(320, 256)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New System.Drawing.Size(80, 30)
        btnCancel.TabIndex = 10
        btnCancel.Text = "Cancel"
        '
        ' frmSqlAdminLogin
        '
        AcceptButton = btnOk
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.None
        CancelButton = btnCancel
        ClientSize = New System.Drawing.Size(420, 302)
        Controls.Add(btnCancel)
        Controls.Add(btnOk)
        Controls.Add(lblError)
        Controls.Add(lblNote)
        Controls.Add(txtPassword)
        Controls.Add(lblPassword)
        Controls.Add(txtUser)
        Controls.Add(lblUser)
        Controls.Add(chkWindowsAuth)
        Controls.Add(lblServer)
        Controls.Add(lblPurpose)
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmSqlAdminLogin"
        ShowInTaskbar = False
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Text = "SQL Admin Login (super admin)"
        CType(chkWindowsAuth.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(txtUser.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(txtPassword.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblPurpose As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblServer As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkWindowsAuth As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblUser As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtUser As DevExpress.XtraEditors.TextEdit
    Friend WithEvents lblPassword As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtPassword As DevExpress.XtraEditors.TextEdit
    Friend WithEvents lblNote As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblError As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
