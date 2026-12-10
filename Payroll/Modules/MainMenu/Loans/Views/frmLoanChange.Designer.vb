<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLoanChange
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
        lblInfo = New DevExpress.XtraEditors.LabelControl()
        rgMode = New DevExpress.XtraEditors.RadioGroup()
        lblPayday = New DevExpress.XtraEditors.LabelControl()
        cboPayday = New DevExpress.XtraEditors.ComboBoxEdit()
        lblAmount = New DevExpress.XtraEditors.LabelControl()
        spnAmount = New DevExpress.XtraEditors.SpinEdit()
        lblFrequency = New DevExpress.XtraEditors.LabelControl()
        cboFrequency = New DevExpress.XtraEditors.ComboBoxEdit()
        chkOverdue = New DevExpress.XtraEditors.CheckEdit()
        lblReason = New DevExpress.XtraEditors.LabelControl()
        txtReason = New DevExpress.XtraEditors.TextEdit()
        lblPreview = New DevExpress.XtraEditors.LabelControl()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(rgMode.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(cboPayday.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnAmount.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(cboFrequency.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkOverdue.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(txtReason.Properties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblInfo
        '
        lblInfo.Appearance.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblInfo.Appearance.Options.UseFont = True
        lblInfo.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblInfo.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical
        lblInfo.Location = New Point(16, 14)
        lblInfo.Name = "lblInfo"
        lblInfo.Size = New Size(468, 34)
        lblInfo.TabIndex = 0
        lblInfo.Text = "-"
        '
        ' rgMode
        '
        rgMode.Properties.Columns = 2
        rgMode.Properties.Items.AddRange(New DevExpress.XtraEditors.Controls.RadioGroupItem() {New DevExpress.XtraEditors.Controls.RadioGroupItem(0, "Until fully paid"), New DevExpress.XtraEditors.Controls.RadioGroupItem(1, "One payday only")})
        rgMode.Location = New Point(16, 60)
        rgMode.Name = "rgMode"
        rgMode.Size = New Size(468, 30)
        rgMode.TabIndex = 1
        '
        ' lblPayday
        '
        lblPayday.Location = New Point(16, 107)
        lblPayday.Name = "lblPayday"
        lblPayday.Size = New Size(90, 13)
        lblPayday.TabIndex = 2
        lblPayday.Text = "Starting payday:"
        '
        ' cboPayday
        '
        cboPayday.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboPayday.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboPayday.Location = New Point(180, 104)
        cboPayday.Name = "cboPayday"
        cboPayday.Size = New Size(140, 20)
        cboPayday.TabIndex = 3
        '
        ' lblAmount
        '
        lblAmount.Location = New Point(16, 135)
        lblAmount.Name = "lblAmount"
        lblAmount.Size = New Size(130, 13)
        lblAmount.TabIndex = 4
        lblAmount.Text = "New deduction per payday:"
        '
        ' spnAmount
        '
        spnAmount.EditValue = New Decimal(New Integer() {0, 0, 0, 0})
        spnAmount.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnAmount.Properties.DisplayFormat.FormatString = "n2"
        spnAmount.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnAmount.Properties.EditFormat.FormatString = "n2"
        spnAmount.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnAmount.Properties.MaxValue = New Decimal(New Integer() {99999999, 0, 0, 0})
        spnAmount.Location = New Point(180, 132)
        spnAmount.Name = "spnAmount"
        spnAmount.Size = New Size(140, 20)
        spnAmount.TabIndex = 5
        '
        ' lblFrequency
        '
        lblFrequency.Location = New Point(16, 163)
        lblFrequency.Name = "lblFrequency"
        lblFrequency.Size = New Size(60, 13)
        lblFrequency.TabIndex = 6
        lblFrequency.Text = "Frequency:"
        '
        ' cboFrequency
        '
        cboFrequency.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboFrequency.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboFrequency.Location = New Point(180, 160)
        cboFrequency.Name = "cboFrequency"
        cboFrequency.Size = New Size(140, 20)
        cboFrequency.TabIndex = 7
        '
        ' chkOverdue
        '
        chkOverdue.Properties.Caption = "Also move the overdue (unpaid) deductions to the new schedule"
        chkOverdue.Location = New Point(14, 188)
        chkOverdue.Name = "chkOverdue"
        chkOverdue.Size = New Size(470, 20)
        chkOverdue.TabIndex = 8
        '
        ' lblReason
        '
        lblReason.Location = New Point(16, 219)
        lblReason.Name = "lblReason"
        lblReason.Size = New Size(50, 13)
        lblReason.TabIndex = 9
        lblReason.Text = "Reason:"
        '
        ' txtReason
        '
        txtReason.Properties.MaxLength = 150
        txtReason.Location = New Point(180, 216)
        txtReason.Name = "txtReason"
        txtReason.Size = New Size(304, 20)
        txtReason.TabIndex = 10
        '
        ' lblPreview
        '
        lblPreview.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblPreview.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical
        lblPreview.Location = New Point(16, 252)
        lblPreview.Name = "lblPreview"
        lblPreview.Size = New Size(468, 90)
        lblPreview.TabIndex = 11
        lblPreview.Text = "-"
        '
        ' btnOk
        '
        btnOk.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_save
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(274, 356)
        btnOk.Name = "btnOk"
        btnOk.Size = New Size(110, 28)
        btnOk.TabIndex = 12
        btnOk.Text = "Save change"
        '
        ' btnCancel
        '
        btnCancel.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(390, 356)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(94, 28)
        btnCancel.TabIndex = 13
        btnCancel.Text = "Cancel"
        '
        ' frmLoanChange
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancel
        ClientSize = New Size(500, 398)
        Controls.Add(btnCancel)
        Controls.Add(btnOk)
        Controls.Add(lblPreview)
        Controls.Add(txtReason)
        Controls.Add(lblReason)
        Controls.Add(chkOverdue)
        Controls.Add(cboFrequency)
        Controls.Add(lblFrequency)
        Controls.Add(spnAmount)
        Controls.Add(lblAmount)
        Controls.Add(cboPayday)
        Controls.Add(lblPayday)
        Controls.Add(rgMode)
        Controls.Add(lblInfo)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmLoanChange"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Change Deduction"
        CType(rgMode.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(cboPayday.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnAmount.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(cboFrequency.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkOverdue.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(txtReason.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lblInfo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents rgMode As DevExpress.XtraEditors.RadioGroup
    Friend WithEvents lblPayday As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboPayday As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents lblAmount As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnAmount As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblFrequency As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboFrequency As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents chkOverdue As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblReason As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtReason As DevExpress.XtraEditors.TextEdit
    Friend WithEvents lblPreview As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
