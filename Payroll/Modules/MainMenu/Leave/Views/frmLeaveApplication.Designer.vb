<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLeaveApplication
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
        lblAppNo = New DevExpress.XtraEditors.LabelControl()
        lblAppNoValue = New DevExpress.XtraEditors.LabelControl()
        lblEmployee = New DevExpress.XtraEditors.LabelControl()
        lueEmployee = New DevExpress.XtraEditors.LookUpEdit()
        lblLeaveType = New DevExpress.XtraEditors.LabelControl()
        lueLeaveType = New DevExpress.XtraEditors.LookUpEdit()
        chkEmergency = New DevExpress.XtraEditors.CheckEdit()
        lblFrom = New DevExpress.XtraEditors.LabelControl()
        dtFrom = New DevExpress.XtraEditors.DateEdit()
        lblTo = New DevExpress.XtraEditors.LabelControl()
        dtTo = New DevExpress.XtraEditors.DateEdit()
        lblPortion = New DevExpress.XtraEditors.LabelControl()
        cboPortion = New DevExpress.XtraEditors.ComboBoxEdit()
        lblPay = New DevExpress.XtraEditors.LabelControl()
        rgPay = New DevExpress.XtraEditors.RadioGroup()
        lblFiled = New DevExpress.XtraEditors.LabelControl()
        dtFiled = New DevExpress.XtraEditors.DateEdit()
        chkFormPending = New DevExpress.XtraEditors.CheckEdit()
        lblReason = New DevExpress.XtraEditors.LabelControl()
        memoReason = New DevExpress.XtraEditors.MemoEdit()
        lblApprovedBy = New DevExpress.XtraEditors.LabelControl()
        txtApprovedBy = New DevExpress.XtraEditors.TextEdit()
        grpSummary = New DevExpress.XtraEditors.GroupControl()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        lblWarning = New DevExpress.XtraEditors.LabelControl()
        lblDates = New DevExpress.XtraEditors.LabelControl()
        gridDays = New DevExpress.XtraGrid.GridControl()
        viewDays = New DevExpress.XtraGrid.Views.Grid.GridView()
        cboWeekday = New DevExpress.XtraEditors.ComboBoxEdit()
        btnUncheckWeekday = New DevExpress.XtraEditors.SimpleButton()
        btnCheckAll = New DevExpress.XtraEditors.SimpleButton()
        btnSaveApprove = New DevExpress.XtraEditors.SimpleButton()
        btnSave = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(lueEmployee.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(lueLeaveType.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkEmergency.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtFrom.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtFrom.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtTo.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtTo.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(cboPortion.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(rgPay.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtFiled.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtFiled.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkFormPending.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(memoReason.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(txtApprovedBy.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(grpSummary, ComponentModel.ISupportInitialize).BeginInit()
        grpSummary.SuspendLayout()
        CType(gridDays, ComponentModel.ISupportInitialize).BeginInit()
        CType(viewDays, ComponentModel.ISupportInitialize).BeginInit()
        CType(cboWeekday.Properties, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' ===== KALIWA: header ng Leave Form =====
        '
        ' lblAppNo
        '
        lblAppNo.Location = New Point(16, 18)
        lblAppNo.Name = "lblAppNo"
        lblAppNo.Size = New Size(40, 13)
        lblAppNo.TabIndex = 0
        lblAppNo.Text = "App No:"
        '
        ' lblAppNoValue
        '
        lblAppNoValue.Appearance.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblAppNoValue.Appearance.Options.UseFont = True
        lblAppNoValue.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblAppNoValue.Location = New Point(120, 16)
        lblAppNoValue.Name = "lblAppNoValue"
        lblAppNoValue.Size = New Size(310, 17)
        lblAppNoValue.TabIndex = 1
        lblAppNoValue.Text = "(new)"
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
        lueEmployee.Location = New Point(120, 45)
        lueEmployee.Name = "lueEmployee"
        lueEmployee.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        lueEmployee.Size = New Size(310, 20)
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
        lueLeaveType.Location = New Point(120, 75)
        lueLeaveType.Name = "lueLeaveType"
        lueLeaveType.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        lueLeaveType.Size = New Size(200, 20)
        lueLeaveType.TabIndex = 5
        '
        ' chkEmergency
        '
        chkEmergency.Location = New Point(330, 75)
        chkEmergency.Name = "chkEmergency"
        chkEmergency.Properties.Caption = "Emergency"
        chkEmergency.Size = New Size(100, 20)
        chkEmergency.TabIndex = 6
        chkEmergency.ToolTip = "Emergency Leave on the form (classified as VL or SL depending on the absence)"
        '
        ' lblFrom
        '
        lblFrom.Location = New Point(16, 108)
        lblFrom.Name = "lblFrom"
        lblFrom.Size = New Size(28, 13)
        lblFrom.TabIndex = 7
        lblFrom.Text = "From:"
        '
        ' dtFrom
        '
        dtFrom.EditValue = Nothing
        dtFrom.Location = New Point(120, 105)
        dtFrom.Name = "dtFrom"
        dtFrom.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtFrom.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtFrom.Size = New Size(110, 20)
        dtFrom.TabIndex = 8
        '
        ' lblTo
        '
        lblTo.Location = New Point(250, 108)
        lblTo.Name = "lblTo"
        lblTo.Size = New Size(16, 13)
        lblTo.TabIndex = 9
        lblTo.Text = "To:"
        '
        ' dtTo
        '
        dtTo.EditValue = Nothing
        dtTo.Location = New Point(280, 105)
        dtTo.Name = "dtTo"
        dtTo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtTo.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtTo.Size = New Size(110, 20)
        dtTo.TabIndex = 10
        '
        ' lblPortion
        '
        lblPortion.Location = New Point(16, 138)
        lblPortion.Name = "lblPortion"
        lblPortion.Size = New Size(64, 13)
        lblPortion.TabIndex = 11
        lblPortion.Text = "Whole / half:"
        '
        ' cboPortion
        '
        cboPortion.Location = New Point(120, 135)
        cboPortion.Name = "cboPortion"
        cboPortion.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboPortion.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboPortion.Size = New Size(110, 20)
        cboPortion.TabIndex = 12
        cboPortion.ToolTip = "Sets all dates at once. Change a single date in the grid (e.g. last day AM only)."
        '
        ' lblPay
        '
        lblPay.Location = New Point(16, 168)
        lblPay.Name = "lblPay"
        lblPay.Size = New Size(56, 13)
        lblPay.TabIndex = 13
        lblPay.Text = "Form says:"
        '
        ' rgPay
        '
        rgPay.Location = New Point(120, 163)
        rgPay.Name = "rgPay"
        rgPay.Properties.Columns = 2
        rgPay.Size = New Size(230, 24)
        rgPay.TabIndex = 14
        '
        ' lblFiled
        '
        lblFiled.Location = New Point(16, 200)
        lblFiled.Name = "lblFiled"
        lblFiled.Size = New Size(55, 13)
        lblFiled.TabIndex = 15
        lblFiled.Text = "Date filed:"
        '
        ' dtFiled
        '
        dtFiled.EditValue = Nothing
        dtFiled.Location = New Point(120, 197)
        dtFiled.Name = "dtFiled"
        dtFiled.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtFiled.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtFiled.Size = New Size(110, 20)
        dtFiled.TabIndex = 16
        dtFiled.ToolTip = "The DATE on the Leave Form"
        '
        ' chkFormPending
        '
        chkFormPending.Location = New Point(118, 226)
        chkFormPending.Name = "chkFormPending"
        chkFormPending.Properties.Caption = "Form pending (no Leave Form yet - reason later)"
        chkFormPending.Size = New Size(312, 20)
        chkFormPending.TabIndex = 17
        chkFormPending.ToolTip = "The leave is encoded/deducted now; it stays in the reminder list until you click 'Form Received'."
        '
        ' lblReason
        '
        lblReason.Location = New Point(16, 258)
        lblReason.Name = "lblReason"
        lblReason.Size = New Size(40, 13)
        lblReason.TabIndex = 18
        lblReason.Text = "Reason:"
        '
        ' memoReason
        '
        memoReason.Location = New Point(120, 255)
        memoReason.Name = "memoReason"
        memoReason.Properties.MaxLength = 300
        memoReason.Size = New Size(310, 52)
        memoReason.TabIndex = 19
        '
        ' lblApprovedBy
        '
        lblApprovedBy.Location = New Point(16, 320)
        lblApprovedBy.Name = "lblApprovedBy"
        lblApprovedBy.Size = New Size(97, 13)
        lblApprovedBy.TabIndex = 20
        lblApprovedBy.Text = "Approved by (form):"
        '
        ' txtApprovedBy
        '
        txtApprovedBy.Location = New Point(120, 317)
        txtApprovedBy.Name = "txtApprovedBy"
        txtApprovedBy.Properties.MaxLength = 100
        txtApprovedBy.Properties.NullValuePrompt = "optional, e.g. initials of the signatories"
        txtApprovedBy.Size = New Size(310, 20)
        txtApprovedBy.TabIndex = 21
        '
        ' grpSummary
        '
        grpSummary.AppearanceCaption.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        grpSummary.AppearanceCaption.Options.UseFont = True
        grpSummary.Controls.Add(lblWarning)
        grpSummary.Controls.Add(lblSummary)
        grpSummary.Location = New Point(16, 350)
        grpSummary.Name = "grpSummary"
        grpSummary.Size = New Size(414, 190)
        grpSummary.TabIndex = 22
        grpSummary.Text = " BALANCE / PAID vs LWOP"
        '
        ' lblSummary
        '
        lblSummary.Appearance.Font = New Font("Consolas", 9.0F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        lblSummary.Appearance.Options.UseFont = True
        lblSummary.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top
        lblSummary.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblSummary.Appearance.Options.UseTextOptions = True
        lblSummary.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblSummary.Location = New Point(10, 30)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(394, 94)
        lblSummary.TabIndex = 0
        lblSummary.Text = "-"
        '
        ' lblWarning
        '
        lblWarning.Appearance.ForeColor = Color.Firebrick
        lblWarning.Appearance.Options.UseForeColor = True
        lblWarning.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top
        lblWarning.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblWarning.Appearance.Options.UseTextOptions = True
        lblWarning.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblWarning.Location = New Point(10, 128)
        lblWarning.Name = "lblWarning"
        lblWarning.Size = New Size(394, 56)
        lblWarning.TabIndex = 1
        lblWarning.Text = ""
        '
        ' ===== KANAN: per-date grid =====
        '
        ' lblDates
        '
        lblDates.Appearance.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblDates.Appearance.Options.UseFont = True
        lblDates.Location = New Point(450, 16)
        lblDates.Name = "lblDates"
        lblDates.Size = New Size(330, 15)
        lblDates.TabIndex = 23
        lblDates.Text = "Dates - uncheck the rest days (holidays are unchecked already)"
        '
        ' gridDays
        '
        gridDays.Location = New Point(450, 40)
        gridDays.MainView = viewDays
        gridDays.Name = "gridDays"
        gridDays.Size = New Size(474, 466)
        gridDays.TabIndex = 24
        gridDays.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {viewDays})
        '
        ' viewDays
        '
        viewDays.GridControl = gridDays
        viewDays.Name = "viewDays"
        viewDays.OptionsView.ShowGroupPanel = False
        '
        ' cboWeekday
        '
        cboWeekday.Location = New Point(450, 515)
        cboWeekday.Name = "cboWeekday"
        cboWeekday.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboWeekday.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboWeekday.Size = New Size(100, 20)
        cboWeekday.TabIndex = 25
        cboWeekday.ToolTip = "Rest day of the employee for these dates"
        '
        ' btnUncheckWeekday
        '
        btnUncheckWeekday.Location = New Point(556, 513)
        btnUncheckWeekday.Name = "btnUncheckWeekday"
        btnUncheckWeekday.Size = New Size(140, 24)
        btnUncheckWeekday.TabIndex = 26
        btnUncheckWeekday.Text = "Uncheck as rest day"
        '
        ' btnCheckAll
        '
        btnCheckAll.Location = New Point(702, 513)
        btnCheckAll.Name = "btnCheckAll"
        btnCheckAll.Size = New Size(140, 24)
        btnCheckAll.TabIndex = 27
        btnCheckAll.Text = "Check all (except holidays)"
        '
        ' ===== IBABA: buttons =====
        '
        ' btnSaveApprove
        '
        btnSaveApprove.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnSaveApprove.ImageOptions.SvgImage = My.Resources.Resources.btn_post
        btnSaveApprove.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnSaveApprove.Location = New Point(540, 556)
        btnSaveApprove.Name = "btnSaveApprove"
        btnSaveApprove.Size = New Size(130, 30)
        btnSaveApprove.TabIndex = 28
        btnSaveApprove.Text = "Save && Approve"
        btnSaveApprove.ToolTip = "Save as APPROVED now (the Leave Form is already signed) - deducts the balance"
        '
        ' btnSave
        '
        btnSave.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnSave.ImageOptions.SvgImage = My.Resources.Resources.btn_save
        btnSave.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnSave.Location = New Point(676, 556)
        btnSave.Name = "btnSave"
        btnSave.Size = New Size(130, 30)
        btnSave.TabIndex = 29
        btnSave.Text = "Save (Pending)"
        btnSave.ToolTip = "Save as PENDING - approve it later"
        '
        ' btnCancel
        '
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(812, 556)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(112, 30)
        btnCancel.TabIndex = 30
        btnCancel.Text = "Cancel"
        '
        ' frmLeaveApplication
        '
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancel
        ClientSize = New Size(940, 600)
        Controls.Add(btnCancel)
        Controls.Add(btnSave)
        Controls.Add(btnSaveApprove)
        Controls.Add(btnCheckAll)
        Controls.Add(btnUncheckWeekday)
        Controls.Add(cboWeekday)
        Controls.Add(gridDays)
        Controls.Add(lblDates)
        Controls.Add(grpSummary)
        Controls.Add(txtApprovedBy)
        Controls.Add(lblApprovedBy)
        Controls.Add(memoReason)
        Controls.Add(lblReason)
        Controls.Add(chkFormPending)
        Controls.Add(dtFiled)
        Controls.Add(lblFiled)
        Controls.Add(rgPay)
        Controls.Add(lblPay)
        Controls.Add(cboPortion)
        Controls.Add(lblPortion)
        Controls.Add(dtTo)
        Controls.Add(lblTo)
        Controls.Add(dtFrom)
        Controls.Add(lblFrom)
        Controls.Add(chkEmergency)
        Controls.Add(lueLeaveType)
        Controls.Add(lblLeaveType)
        Controls.Add(lueEmployee)
        Controls.Add(lblEmployee)
        Controls.Add(lblAppNoValue)
        Controls.Add(lblAppNo)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "frmLeaveApplication"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Leave Application"
        CType(lueEmployee.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(lueLeaveType.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkEmergency.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtFrom.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtFrom.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtTo.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtTo.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(cboPortion.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(rgPay.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtFiled.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtFiled.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkFormPending.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(memoReason.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(txtApprovedBy.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(grpSummary, ComponentModel.ISupportInitialize).EndInit()
        grpSummary.ResumeLayout(False)
        CType(gridDays, ComponentModel.ISupportInitialize).EndInit()
        CType(viewDays, ComponentModel.ISupportInitialize).EndInit()
        CType(cboWeekday.Properties, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblAppNo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblAppNoValue As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblEmployee As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lueEmployee As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents lblLeaveType As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lueLeaveType As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents chkEmergency As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblFrom As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtFrom As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblTo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtTo As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblPortion As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboPortion As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents lblPay As DevExpress.XtraEditors.LabelControl
    Friend WithEvents rgPay As DevExpress.XtraEditors.RadioGroup
    Friend WithEvents lblFiled As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtFiled As DevExpress.XtraEditors.DateEdit
    Friend WithEvents chkFormPending As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblReason As DevExpress.XtraEditors.LabelControl
    Friend WithEvents memoReason As DevExpress.XtraEditors.MemoEdit
    Friend WithEvents lblApprovedBy As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtApprovedBy As DevExpress.XtraEditors.TextEdit
    Friend WithEvents grpSummary As DevExpress.XtraEditors.GroupControl
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblWarning As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblDates As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridDays As DevExpress.XtraGrid.GridControl
    Friend WithEvents viewDays As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents cboWeekday As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents btnUncheckWeekday As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCheckAll As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnSaveApprove As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnSave As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
