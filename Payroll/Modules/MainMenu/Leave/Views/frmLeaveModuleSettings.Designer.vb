<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLeaveModuleSettings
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
        lblDefaultGroup = New DevExpress.XtraEditors.LabelControl()
        lueDefaultGroup = New DevExpress.XtraEditors.LookUpEdit()
        lblEligible = New DevExpress.XtraEditors.LabelControl()
        chkcboEligible = New DevExpress.XtraEditors.CheckedComboBoxEdit()
        lblRoundTo = New DevExpress.XtraEditors.LabelControl()
        spnRoundTo = New DevExpress.XtraEditors.SpinEdit()
        lblRoundToHint = New DevExpress.XtraEditors.LabelControl()
        lblCountDay = New DevExpress.XtraEditors.LabelControl()
        spnCountDay = New DevExpress.XtraEditors.SpinEdit()
        lblCountDayHint = New DevExpress.XtraEditors.LabelControl()
        chkAutoSplit = New DevExpress.XtraEditors.CheckEdit()
        lblEntitlementNote = New DevExpress.XtraEditors.LabelControl()
        lblUpdated = New DevExpress.XtraEditors.LabelControl()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(lueDefaultGroup.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkcboEligible.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnRoundTo.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnCountDay.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkAutoSplit.Properties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblDefaultGroup
        '
        lblDefaultGroup.Location = New Point(16, 20)
        lblDefaultGroup.Name = "lblDefaultGroup"
        lblDefaultGroup.Size = New Size(102, 13)
        lblDefaultGroup.TabIndex = 0
        lblDefaultGroup.Text = "Default Leave Group:"
        '
        ' lueDefaultGroup
        '
        lueDefaultGroup.Location = New Point(230, 17)
        lueDefaultGroup.Name = "lueDefaultGroup"
        lueDefaultGroup.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        lueDefaultGroup.Size = New Size(230, 20)
        lueDefaultGroup.TabIndex = 1
        '
        ' lblEligible
        '
        lblEligible.Location = New Point(16, 50)
        lblEligible.Name = "lblEligible"
        lblEligible.Size = New Size(161, 13)
        lblEligible.TabIndex = 2
        lblEligible.Text = "Employee statuses with leave:"
        '
        ' chkcboEligible
        '
        chkcboEligible.Location = New Point(230, 47)
        chkcboEligible.Name = "chkcboEligible"
        chkcboEligible.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        chkcboEligible.Size = New Size(230, 20)
        chkcboEligible.TabIndex = 3
        '
        ' lblRoundTo
        '
        lblRoundTo.Location = New Point(16, 80)
        lblRoundTo.Name = "lblRoundTo"
        lblRoundTo.Size = New Size(160, 13)
        lblRoundTo.TabIndex = 4
        lblRoundTo.Text = "Round prorated credit to (days):"
        '
        ' spnRoundTo
        '
        spnRoundTo.EditValue = New Decimal(New Integer() {5, 0, 0, 65536})
        spnRoundTo.Location = New Point(230, 77)
        spnRoundTo.Name = "spnRoundTo"
        spnRoundTo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnRoundTo.Properties.DisplayFormat.FormatString = "0.00"
        spnRoundTo.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnRoundTo.Properties.EditFormat.FormatString = "0.00"
        spnRoundTo.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnRoundTo.Properties.Increment = New Decimal(New Integer() {25, 0, 0, 131072})
        spnRoundTo.Properties.MaxValue = New Decimal(New Integer() {1, 0, 0, 0})
        spnRoundTo.Size = New Size(70, 20)
        spnRoundTo.TabIndex = 5
        '
        ' lblRoundToHint
        '
        lblRoundToHint.Appearance.ForeColor = Color.DimGray
        lblRoundToHint.Appearance.Options.UseForeColor = True
        lblRoundToHint.Location = New Point(310, 80)
        lblRoundToHint.Name = "lblRoundToHint"
        lblRoundToHint.Size = New Size(150, 13)
        lblRoundToHint.TabIndex = 6
        lblRoundToHint.Text = "0.50 = half day, 0 = 2 decimals"
        '
        ' lblCountDay
        '
        lblCountDay.Location = New Point(16, 110)
        lblCountDay.Name = "lblCountDay"
        lblCountDay.Size = New Size(205, 13)
        lblCountDay.TabIndex = 7
        lblCountDay.Text = "Count the regularization month if day <="
        '
        ' spnCountDay
        '
        spnCountDay.EditValue = New Decimal(New Integer() {15, 0, 0, 0})
        spnCountDay.Location = New Point(230, 107)
        spnCountDay.Name = "spnCountDay"
        spnCountDay.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnCountDay.Properties.IsFloatValue = False
        spnCountDay.Properties.MaxValue = New Decimal(New Integer() {31, 0, 0, 0})
        spnCountDay.Size = New Size(70, 20)
        spnCountDay.TabIndex = 8
        '
        ' lblCountDayHint
        '
        lblCountDayHint.Appearance.ForeColor = Color.DimGray
        lblCountDayHint.Appearance.Options.UseForeColor = True
        lblCountDayHint.Location = New Point(310, 110)
        lblCountDayHint.Name = "lblCountDayHint"
        lblCountDayHint.Size = New Size(150, 13)
        lblCountDayHint.TabIndex = 9
        lblCountDayHint.Text = "31 = always, 0 = never"
        '
        ' chkAutoSplit
        '
        chkAutoSplit.Location = New Point(14, 138)
        chkAutoSplit.Name = "chkAutoSplit"
        chkAutoSplit.Properties.Caption = "Leave filing: when the balance is short, file the extra days as LWOP (otherwise block the filing)"
        chkAutoSplit.Size = New Size(450, 20)
        chkAutoSplit.TabIndex = 10
        '
        ' lblEntitlementNote
        '
        lblEntitlementNote.Appearance.ForeColor = Color.DimGray
        lblEntitlementNote.Appearance.Options.UseForeColor = True
        lblEntitlementNote.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblEntitlementNote.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblEntitlementNote.Location = New Point(16, 168)
        lblEntitlementNote.Name = "lblEntitlementNote"
        lblEntitlementNote.Size = New Size(444, 30)
        lblEntitlementNote.TabIndex = 11
        lblEntitlementNote.Text = "The number of days per leave type and how it grows with years of service are in Settings > Leave Settings > Leave Rule (YOS brackets)."
        '
        ' lblUpdated
        '
        lblUpdated.Appearance.ForeColor = Color.DimGray
        lblUpdated.Appearance.Options.UseForeColor = True
        lblUpdated.Location = New Point(16, 216)
        lblUpdated.Name = "lblUpdated"
        lblUpdated.Size = New Size(0, 13)
        lblUpdated.TabIndex = 12
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_save
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(266, 240)
        btnOk.Name = "btnOk"
        btnOk.Size = New Size(94, 28)
        btnOk.TabIndex = 13
        btnOk.Text = "Save"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(366, 240)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(94, 28)
        btnCancel.TabIndex = 14
        btnCancel.Text = "Cancel"
        '
        ' frmLeaveModuleSettings
        '
        AcceptButton = btnOk
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancel
        ClientSize = New Size(478, 284)
        Controls.Add(btnCancel)
        Controls.Add(btnOk)
        Controls.Add(lblUpdated)
        Controls.Add(lblEntitlementNote)
        Controls.Add(chkAutoSplit)
        Controls.Add(lblCountDayHint)
        Controls.Add(spnCountDay)
        Controls.Add(lblCountDay)
        Controls.Add(lblRoundToHint)
        Controls.Add(spnRoundTo)
        Controls.Add(lblRoundTo)
        Controls.Add(chkcboEligible)
        Controls.Add(lblEligible)
        Controls.Add(lueDefaultGroup)
        Controls.Add(lblDefaultGroup)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmLeaveModuleSettings"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Leave Module Settings"
        CType(lueDefaultGroup.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkcboEligible.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnRoundTo.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnCountDay.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkAutoSplit.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblDefaultGroup As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lueDefaultGroup As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents lblEligible As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkcboEligible As DevExpress.XtraEditors.CheckedComboBoxEdit
    Friend WithEvents lblRoundTo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnRoundTo As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblRoundToHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblCountDay As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnCountDay As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblCountDayHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkAutoSplit As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblEntitlementNote As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblUpdated As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
