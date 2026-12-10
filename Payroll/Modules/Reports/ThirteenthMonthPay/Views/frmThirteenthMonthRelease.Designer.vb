<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmThirteenthMonthRelease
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
        lblYear = New DevExpress.XtraEditors.LabelControl()
        spnYear = New DevExpress.XtraEditors.SpinEdit()
        lblTitle = New DevExpress.XtraEditors.LabelControl()
        txtTitle = New DevExpress.XtraEditors.TextEdit()
        lblPayDate = New DevExpress.XtraEditors.LabelControl()
        dtPayDate = New DevExpress.XtraEditors.DateEdit()
        lblCoverTo = New DevExpress.XtraEditors.LabelControl()
        dtCoverTo = New DevExpress.XtraEditors.DateEdit()
        lblPercent = New DevExpress.XtraEditors.LabelControl()
        spnPercent = New DevExpress.XtraEditors.SpinEdit()
        lblPercentHint = New DevExpress.XtraEditors.LabelControl()
        chkPayWithPayroll = New DevExpress.XtraEditors.CheckEdit()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(txtTitle.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtPayDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtPayDate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtCoverTo.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtCoverTo.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnPercent.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkPayWithPayroll.Properties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblYear
        '
        lblYear.Location = New Point(16, 20)
        lblYear.Name = "lblYear"
        lblYear.Size = New Size(26, 13)
        lblYear.Text = "Year:"
        '
        ' spnYear
        '
        spnYear.EditValue = New Decimal(New Integer() {2020, 0, 0, 0})
        spnYear.Location = New Point(140, 17)
        spnYear.Name = "spnYear"
        spnYear.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnYear.Properties.MaxValue = New Decimal(New Integer() {2100, 0, 0, 0})
        spnYear.Properties.MinValue = New Decimal(New Integer() {2020, 0, 0, 0})
        spnYear.Properties.IsFloatValue = False
        spnYear.Properties.MaskSettings.Set("mask", "d")
        spnYear.Size = New Size(80, 20)
        spnYear.TabIndex = 0
        '
        ' lblTitle
        '
        lblTitle.Location = New Point(16, 48)
        lblTitle.Name = "lblTitle"
        lblTitle.Size = New Size(24, 13)
        lblTitle.Text = "Title:"
        '
        ' txtTitle
        '
        txtTitle.Location = New Point(140, 45)
        txtTitle.Name = "txtTitle"
        txtTitle.Properties.MaxLength = 100
        txtTitle.Size = New Size(280, 20)
        txtTitle.TabIndex = 1
        '
        ' lblPayDate
        '
        lblPayDate.Location = New Point(16, 76)
        lblPayDate.Name = "lblPayDate"
        lblPayDate.Size = New Size(46, 13)
        lblPayDate.Text = "Pay date:"
        '
        ' dtPayDate
        '
        dtPayDate.EditValue = Nothing
        dtPayDate.Location = New Point(140, 73)
        dtPayDate.Name = "dtPayDate"
        dtPayDate.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtPayDate.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtPayDate.Properties.DisplayFormat.FormatString = "MM/dd/yyyy"
        dtPayDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtPayDate.Properties.EditFormat.FormatString = "MM/dd/yyyy"
        dtPayDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtPayDate.Size = New Size(120, 20)
        dtPayDate.TabIndex = 2
        '
        ' lblCoverTo
        '
        lblCoverTo.Location = New Point(16, 104)
        lblCoverTo.Name = "lblCoverTo"
        lblCoverTo.Size = New Size(98, 13)
        lblCoverTo.Text = "Count months up to:"
        '
        ' dtCoverTo
        '
        dtCoverTo.EditValue = Nothing
        dtCoverTo.Location = New Point(140, 101)
        dtCoverTo.Name = "dtCoverTo"
        dtCoverTo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtCoverTo.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtCoverTo.Properties.DisplayFormat.FormatString = "MM/dd/yyyy"
        dtCoverTo.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtCoverTo.Properties.EditFormat.FormatString = "MM/dd/yyyy"
        dtCoverTo.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtCoverTo.Size = New Size(120, 20)
        dtCoverTo.TabIndex = 3
        dtCoverTo.ToolTip = "Dec 31 = the whole year, even if released early."
        '
        ' lblPercent
        '
        lblPercent.Location = New Point(16, 132)
        lblPercent.Name = "lblPercent"
        lblPercent.Size = New Size(80, 13)
        lblPercent.Text = "Percent to date:"
        '
        ' spnPercent
        '
        spnPercent.EditValue = New Decimal(New Integer() {1, 0, 0, 0})
        spnPercent.Location = New Point(140, 129)
        spnPercent.Name = "spnPercent"
        spnPercent.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnPercent.Properties.MaxValue = New Decimal(New Integer() {100, 0, 0, 0})
        spnPercent.Properties.MinValue = New Decimal(New Integer() {1, 0, 0, 0})
        spnPercent.Size = New Size(80, 20)
        spnPercent.TabIndex = 4
        '
        ' lblPercentHint
        '
        lblPercentHint.Location = New Point(228, 132)
        lblPercentHint.Name = "lblPercentHint"
        lblPercentHint.Size = New Size(192, 13)
        lblPercentHint.TabIndex = 8
        lblPercentHint.Text = "100 = all. Two releases: 50, then 100."
        '
        ' chkPayWithPayroll
        '
        chkPayWithPayroll.Location = New Point(138, 157)
        chkPayWithPayroll.Name = "chkPayWithPayroll"
        chkPayWithPayroll.Size = New Size(282, 20)
        chkPayWithPayroll.TabIndex = 5
        chkPayWithPayroll.Properties.Caption = "Pay together with payroll (same pay date)"
        chkPayWithPayroll.ToolTip = "Checked: added to the payroll bank file of the same pay date. Unchecked: its own bank file and batch."
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_ok
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(254, 194)
        btnOk.Name = "btnOk"
        btnOk.Size = New Size(80, 25)
        btnOk.TabIndex = 6
        btnOk.Text = "OK"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(340, 194)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(80, 25)
        btnCancel.TabIndex = 7
        btnCancel.Text = "Cancel"
        '
        ' frmThirteenthMonthRelease
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        AcceptButton = btnOk
        CancelButton = btnCancel
        ClientSize = New Size(436, 232)
        Controls.Add(lblYear)
        Controls.Add(spnYear)
        Controls.Add(lblTitle)
        Controls.Add(txtTitle)
        Controls.Add(lblPayDate)
        Controls.Add(dtPayDate)
        Controls.Add(lblCoverTo)
        Controls.Add(dtCoverTo)
        Controls.Add(lblPercent)
        Controls.Add(spnPercent)
        Controls.Add(lblPercentHint)
        Controls.Add(chkPayWithPayroll)
        Controls.Add(btnOk)
        Controls.Add(btnCancel)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmThirteenthMonthRelease"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "13th Month Release"
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(txtTitle.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtPayDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtPayDate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtCoverTo.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtCoverTo.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnPercent.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkPayWithPayroll.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblYear As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnYear As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtTitle As DevExpress.XtraEditors.TextEdit
    Friend WithEvents lblPayDate As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtPayDate As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblCoverTo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtCoverTo As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblPercent As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnPercent As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblPercentHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkPayWithPayroll As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
