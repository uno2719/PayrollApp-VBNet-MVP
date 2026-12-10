<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmVersionDate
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
        lblMessage = New DevExpress.XtraEditors.LabelControl()
        lblEffectiveFrom = New DevExpress.XtraEditors.LabelControl()
        dtEffectiveFrom = New DevExpress.XtraEditors.DateEdit()
        lblError = New DevExpress.XtraEditors.LabelControl()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(dtEffectiveFrom.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtEffectiveFrom.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblMessage
        '
        lblMessage.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblMessage.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblMessage.Location = New Point(24, 20)
        lblMessage.Name = "lblMessage"
        lblMessage.Size = New Size(392, 56)
        lblMessage.TabIndex = 0
        lblMessage.Text = "Enter the Effective From date."
        '
        ' lblEffectiveFrom
        '
        lblEffectiveFrom.Location = New Point(24, 88)
        lblEffectiveFrom.Name = "lblEffectiveFrom"
        lblEffectiveFrom.Size = New Size(70, 13)
        lblEffectiveFrom.TabIndex = 1
        lblEffectiveFrom.Text = "Effective From"
        '
        ' dtEffectiveFrom
        '
        dtEffectiveFrom.EditValue = Nothing
        dtEffectiveFrom.Location = New Point(24, 106)
        dtEffectiveFrom.Name = "dtEffectiveFrom"
        dtEffectiveFrom.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtEffectiveFrom.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtEffectiveFrom.Size = New Size(160, 20)
        dtEffectiveFrom.TabIndex = 2
        '
        ' lblError
        '
        lblError.Appearance.ForeColor = Color.Firebrick
        lblError.Appearance.Options.UseForeColor = True
        lblError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblError.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblError.Location = New Point(24, 134)
        lblError.Name = "lblError"
        lblError.Size = New Size(392, 32)
        lblError.TabIndex = 5
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_ok
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(246, 176)
        btnOk.Name = "btnOk"
        btnOk.Size = New Size(80, 30)
        btnOk.TabIndex = 3
        btnOk.Text = "OK"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(336, 176)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(80, 30)
        btnCancel.TabIndex = 4
        btnCancel.Text = "Cancel"
        '
        ' frmVersionDate
        '
        AcceptButton = btnOk
        AutoScaleMode = AutoScaleMode.None
        CancelButton = btnCancel
        ClientSize = New Size(440, 222)
        Controls.Add(lblError)
        Controls.Add(btnCancel)
        Controls.Add(btnOk)
        Controls.Add(dtEffectiveFrom)
        Controls.Add(lblEffectiveFrom)
        Controls.Add(lblMessage)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmVersionDate"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Effective From"
        CType(dtEffectiveFrom.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtEffectiveFrom.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblMessage As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblEffectiveFrom As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtEffectiveFrom As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblError As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
