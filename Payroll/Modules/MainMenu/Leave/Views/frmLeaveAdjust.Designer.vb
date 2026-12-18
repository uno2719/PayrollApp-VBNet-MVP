<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLeaveAdjust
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
        lblYearValue = New DevExpress.XtraEditors.LabelControl()
        lblEmployee = New DevExpress.XtraEditors.LabelControl()
        lueEmployee = New DevExpress.XtraEditors.LookUpEdit()
        lblLeaveType = New DevExpress.XtraEditors.LabelControl()
        lueLeaveType = New DevExpress.XtraEditors.LookUpEdit()
        lblTxnDate = New DevExpress.XtraEditors.LabelControl()
        dtTxnDate = New DevExpress.XtraEditors.DateEdit()
        lblDays = New DevExpress.XtraEditors.LabelControl()
        spnDays = New DevExpress.XtraEditors.SpinEdit()
        lblDaysHint = New DevExpress.XtraEditors.LabelControl()
        lblRemarks = New DevExpress.XtraEditors.LabelControl()
        memoRemarks = New DevExpress.XtraEditors.MemoEdit()
        btnOk = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(lueEmployee.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(lueLeaveType.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtTxnDate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtTxnDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnDays.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(memoRemarks.Properties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblYear
        '
        lblYear.Location = New Point(16, 18)
        lblYear.Name = "lblYear"
        lblYear.Size = New Size(55, 13)
        lblYear.TabIndex = 0
        lblYear.Text = "Leave year:"
        '
        ' lblYearValue
        '
        lblYearValue.Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblYearValue.Appearance.Options.UseFont = True
        lblYearValue.Location = New Point(110, 18)
        lblYearValue.Name = "lblYearValue"
        lblYearValue.Size = New Size(28, 13)
        lblYearValue.TabIndex = 1
        lblYearValue.Text = "-"
        '
        ' lblEmployee
        '
        lblEmployee.Location = New Point(16, 48)
        lblEmployee.Name = "lblEmployee"
        lblEmployee.Size = New Size(50, 13)
        lblEmployee.TabIndex = 2
        lblEmployee.Text = "Employee:"
        '
        ' lueEmployee
        '
        lueEmployee.Location = New Point(110, 45)
        lueEmployee.Name = "lueEmployee"
        lueEmployee.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        lueEmployee.Size = New Size(320, 20)
        lueEmployee.TabIndex = 3
        '
        ' lblLeaveType
        '
        lblLeaveType.Location = New Point(16, 78)
        lblLeaveType.Name = "lblLeaveType"
        lblLeaveType.Size = New Size(58, 13)
        lblLeaveType.TabIndex = 4
        lblLeaveType.Text = "Leave type:"
        '
        ' lueLeaveType
        '
        lueLeaveType.Location = New Point(110, 75)
        lueLeaveType.Name = "lueLeaveType"
        lueLeaveType.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        lueLeaveType.Size = New Size(200, 20)
        lueLeaveType.TabIndex = 5
        '
        ' lblTxnDate
        '
        lblTxnDate.Location = New Point(16, 108)
        lblTxnDate.Name = "lblTxnDate"
        lblTxnDate.Size = New Size(27, 13)
        lblTxnDate.TabIndex = 6
        lblTxnDate.Text = "Date:"
        '
        ' dtTxnDate
        '
        dtTxnDate.EditValue = Nothing
        dtTxnDate.Location = New Point(110, 105)
        dtTxnDate.Name = "dtTxnDate"
        dtTxnDate.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtTxnDate.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtTxnDate.Size = New Size(120, 20)
        dtTxnDate.TabIndex = 7
        '
        ' lblDays
        '
        lblDays.Location = New Point(16, 138)
        lblDays.Name = "lblDays"
        lblDays.Size = New Size(28, 13)
        lblDays.TabIndex = 8
        lblDays.Text = "Days:"
        '
        ' spnDays
        '
        spnDays.EditValue = New Decimal(New Integer() {0, 0, 0, 0})
        spnDays.Location = New Point(110, 135)
        spnDays.Name = "spnDays"
        spnDays.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnDays.Properties.DisplayFormat.FormatString = "0.##"
        spnDays.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnDays.Properties.EditFormat.FormatString = "0.##"
        spnDays.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnDays.Properties.Increment = New Decimal(New Integer() {5, 0, 0, 65536})
        spnDays.Properties.MaxValue = New Decimal(New Integer() {366, 0, 0, 0})
        spnDays.Properties.MinValue = New Decimal(New Integer() {366, 0, 0, Integer.MinValue})
        spnDays.Size = New Size(90, 20)
        spnDays.TabIndex = 9
        '
        ' lblDaysHint
        '
        lblDaysHint.Appearance.ForeColor = Color.DimGray
        lblDaysHint.Appearance.Options.UseForeColor = True
        lblDaysHint.Location = New Point(210, 138)
        lblDaysHint.Name = "lblDaysHint"
        lblDaysHint.Size = New Size(220, 13)
        lblDaysHint.TabIndex = 10
        lblDaysHint.Text = "+ adds to the balance, - deducts (e.g. -1.5)"
        '
        ' lblRemarks
        '
        lblRemarks.Location = New Point(16, 168)
        lblRemarks.Name = "lblRemarks"
        lblRemarks.Size = New Size(45, 13)
        lblRemarks.TabIndex = 11
        lblRemarks.Text = "Remarks:"
        '
        ' memoRemarks
        '
        memoRemarks.Location = New Point(110, 165)
        memoRemarks.Name = "memoRemarks"
        memoRemarks.Properties.MaxLength = 300
        memoRemarks.Size = New Size(320, 60)
        memoRemarks.TabIndex = 12
        '
        ' btnOk
        '
        btnOk.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnOk.ImageOptions.SvgImage = My.Resources.Resources.btn_save
        btnOk.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnOk.Location = New Point(236, 242)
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
        btnCancel.Location = New Point(336, 242)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(94, 28)
        btnCancel.TabIndex = 14
        btnCancel.Text = "Cancel"
        '
        ' frmLeaveAdjust
        '
        AcceptButton = btnOk
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancel
        ClientSize = New Size(448, 286)
        Controls.Add(btnCancel)
        Controls.Add(btnOk)
        Controls.Add(memoRemarks)
        Controls.Add(lblRemarks)
        Controls.Add(lblDaysHint)
        Controls.Add(spnDays)
        Controls.Add(lblDays)
        Controls.Add(dtTxnDate)
        Controls.Add(lblTxnDate)
        Controls.Add(lueLeaveType)
        Controls.Add(lblLeaveType)
        Controls.Add(lueEmployee)
        Controls.Add(lblEmployee)
        Controls.Add(lblYearValue)
        Controls.Add(lblYear)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmLeaveAdjust"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Leave Adjustment"
        CType(lueEmployee.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(lueLeaveType.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtTxnDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtTxnDate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnDays.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(memoRemarks.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblYear As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblYearValue As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblEmployee As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lueEmployee As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents lblLeaveType As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lueLeaveType As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents lblTxnDate As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtTxnDate As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblDays As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnDays As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblDaysHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblRemarks As DevExpress.XtraEditors.LabelControl
    Friend WithEvents memoRemarks As DevExpress.XtraEditors.MemoEdit
    Friend WithEvents btnOk As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
