<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmThirteenthMonthSettings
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
        lblMin = New DevExpress.XtraEditors.LabelControl()
        spnMin = New DevExpress.XtraEditors.SpinEdit()
        lblMinHint = New DevExpress.XtraEditors.LabelControl()
        lblEst = New DevExpress.XtraEditors.LabelControl()
        spnEst = New DevExpress.XtraEditors.SpinEdit()
        lblEstHint = New DevExpress.XtraEditors.LabelControl()
        chkLwop = New DevExpress.XtraEditors.CheckEdit()
        chkLate = New DevExpress.XtraEditors.CheckEdit()
        lblBonus = New DevExpress.XtraEditors.LabelControl()
        lstBonus = New DevExpress.XtraEditors.CheckedListBoxControl()
        lblBonusHint = New DevExpress.XtraEditors.LabelControl()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(spnMin.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnEst.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkLwop.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkLate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(lstBonus, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblMin
        '
        lblMin.Location = New Point(16, 20)
        lblMin.Name = "lblMin"
        lblMin.Size = New Size(130, 13)
        lblMin.Text = "Minimum months of service:"
        '
        ' spnMin
        '
        spnMin.EditValue = New Decimal(New Integer() {0, 0, 0, 0})
        spnMin.Location = New Point(230, 17)
        spnMin.Name = "spnMin"
        spnMin.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnMin.Properties.MaxValue = New Decimal(New Integer() {12, 0, 0, 0})
        spnMin.Properties.MinValue = New Decimal(New Integer() {0, 0, 0, 0})
        spnMin.Size = New Size(80, 20)
        spnMin.TabIndex = 0
        '
        ' lblMinHint
        '
        lblMinHint.Location = New Point(318, 20)
        lblMinHint.Name = "lblMinHint"
        lblMinHint.Size = New Size(150, 13)
        lblMinHint.TabIndex = 9
        lblMinHint.Text = "DOLE: at least 1 month"
        '
        ' lblEst
        '
        lblEst.Location = New Point(16, 48)
        lblEst.Name = "lblEst"
        lblEst.Size = New Size(160, 13)
        lblEst.Text = "Daily estimate: average of the last"
        '
        ' spnEst
        '
        spnEst.EditValue = New Decimal(New Integer() {1, 0, 0, 0})
        spnEst.Location = New Point(230, 45)
        spnEst.Name = "spnEst"
        spnEst.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnEst.Properties.MaxValue = New Decimal(New Integer() {24, 0, 0, 0})
        spnEst.Properties.MinValue = New Decimal(New Integer() {1, 0, 0, 0})
        spnEst.Properties.IsFloatValue = False
        spnEst.Properties.MaskSettings.Set("mask", "d")
        spnEst.Size = New Size(80, 20)
        spnEst.TabIndex = 1
        '
        ' lblEstHint
        '
        lblEstHint.Location = New Point(318, 48)
        lblEstHint.Name = "lblEstHint"
        lblEstHint.Size = New Size(40, 13)
        lblEstHint.TabIndex = 10
        lblEstHint.Text = "cutoffs"
        '
        ' chkLwop
        '
        chkLwop.Location = New Point(14, 74)
        chkLwop.Name = "chkLwop"
        chkLwop.Size = New Size(300, 20)
        chkLwop.TabIndex = 2
        chkLwop.Properties.Caption = "Deduct LWOP (total / 12), Monthly-rated only"
        '
        ' chkLate
        '
        chkLate.Location = New Point(14, 98)
        chkLate.Name = "chkLate"
        chkLate.Size = New Size(300, 20)
        chkLate.TabIndex = 3
        chkLate.Properties.Caption = "Deduct late / early out (total / 12), Monthly-rated only"
        '
        ' lblBonus
        '
        lblBonus.Location = New Point(16, 128)
        lblBonus.Name = "lblBonus"
        lblBonus.Size = New Size(310, 13)
        lblBonus.Text = "Bonus codes that count toward the 13th month / benefits ceiling:"
        '
        ' lstBonus
        '
        lstBonus.Location = New Point(16, 146)
        lstBonus.Name = "lstBonus"
        lstBonus.Size = New Size(450, 150)
        lstBonus.TabIndex = 4
        '
        ' lblBonusHint
        '
        lblBonusHint.Location = New Point(16, 300)
        lblBonusHint.Name = "lblBonusHint"
        lblBonusHint.Size = New Size(400, 13)
        lblBonusHint.TabIndex = 11
        lblBonusHint.Text = "Only bonuses with the Tax flag OFF are counted (a taxable bonus is already taxed in payroll)."
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_ok
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(300, 322)
        btnOk.Name = "btnOk"
        btnOk.Size = New Size(80, 25)
        btnOk.TabIndex = 5
        btnOk.Text = "OK"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(386, 322)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(80, 25)
        btnCancel.TabIndex = 6
        btnCancel.Text = "Cancel"
        '
        ' frmThirteenthMonthSettings
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        AcceptButton = btnOk
        CancelButton = btnCancel
        ClientSize = New Size(482, 360)
        Controls.Add(lblMin)
        Controls.Add(spnMin)
        Controls.Add(lblMinHint)
        Controls.Add(lblEst)
        Controls.Add(spnEst)
        Controls.Add(lblEstHint)
        Controls.Add(chkLwop)
        Controls.Add(chkLate)
        Controls.Add(lblBonus)
        Controls.Add(lstBonus)
        Controls.Add(lblBonusHint)
        Controls.Add(btnOk)
        Controls.Add(btnCancel)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmThirteenthMonthSettings"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "13th Month Settings"
        CType(spnMin.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnEst.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkLwop.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkLate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(lstBonus, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblMin As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnMin As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblMinHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblEst As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnEst As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblEstHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkLwop As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkLate As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblBonus As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lstBonus As DevExpress.XtraEditors.CheckedListBoxControl
    Friend WithEvents lblBonusHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
