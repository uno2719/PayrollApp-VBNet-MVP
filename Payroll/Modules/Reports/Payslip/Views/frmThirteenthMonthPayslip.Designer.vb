<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmThirteenthMonthPayslip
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
        pnlTop = New DevExpress.XtraEditors.PanelControl()
        lblHeader = New DevExpress.XtraEditors.LabelControl()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        btnLoadExcel = New DevExpress.XtraEditors.SimpleButton()
        btnTemplate = New DevExpress.XtraEditors.SimpleButton()
        txtFile = New DevExpress.XtraEditors.TextEdit()
        chkShowPrintedBy = New DevExpress.XtraEditors.CheckEdit()
        chkProrated = New DevExpress.XtraEditors.CheckEdit()
        lblYear = New DevExpress.XtraEditors.LabelControl()
        spnYear = New DevExpress.XtraEditors.SpinEdit()
        lblPayDate = New DevExpress.XtraEditors.LabelControl()
        dtPayDate = New DevExpress.XtraEditors.DateEdit()
        chkProtectPdf = New DevExpress.XtraEditors.CheckEdit()
        btnCheckAll = New DevExpress.XtraEditors.SimpleButton()
        btnUncheckAll = New DevExpress.XtraEditors.SimpleButton()
        lblSelection = New DevExpress.XtraEditors.LabelControl()
        btnPreview = New DevExpress.XtraEditors.SimpleButton()
        btnExportPdf = New DevExpress.XtraEditors.SimpleButton()
        btnEmail = New DevExpress.XtraEditors.SimpleButton()
        btnEmailOne = New DevExpress.XtraEditors.SimpleButton()
        btnClose = New DevExpress.XtraEditors.SimpleButton()
        pnlProgress = New DevExpress.XtraEditors.PanelControl()
        progressEmail = New DevExpress.XtraEditors.ProgressBarControl()
        lblProgress = New DevExpress.XtraEditors.LabelControl()
        btnStopEmail = New DevExpress.XtraEditors.SimpleButton()
        splitMain = New DevExpress.XtraEditors.SplitContainerControl()
        gridControl = New DevExpress.XtraGrid.GridControl()
        gridView = New DevExpress.XtraGrid.Views.Grid.GridView()
        documentViewer = New DevExpress.XtraPrinting.Preview.DocumentViewer()
        CType(pnlTop, ComponentModel.ISupportInitialize).BeginInit()
        pnlTop.SuspendLayout()
        CType(txtFile.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtPayDate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtPayDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkProtectPdf.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkShowPrintedBy.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkProrated.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(pnlProgress, ComponentModel.ISupportInitialize).BeginInit()
        pnlProgress.SuspendLayout()
        CType(progressEmail.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(splitMain, ComponentModel.ISupportInitialize).BeginInit()
        CType(splitMain.Panel1, ComponentModel.ISupportInitialize).BeginInit()
        splitMain.Panel1.SuspendLayout()
        CType(splitMain.Panel2, ComponentModel.ISupportInitialize).BeginInit()
        splitMain.Panel2.SuspendLayout()
        splitMain.SuspendLayout()
        CType(gridControl, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridView, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' pnlTop
        '
        pnlTop.Controls.Add(lblHeader)
        pnlTop.Controls.Add(lblSummary)
        pnlTop.Controls.Add(btnLoadExcel)
        pnlTop.Controls.Add(btnTemplate)
        pnlTop.Controls.Add(txtFile)
        pnlTop.Controls.Add(chkShowPrintedBy)
        pnlTop.Controls.Add(chkProrated)
        pnlTop.Controls.Add(lblYear)
        pnlTop.Controls.Add(spnYear)
        pnlTop.Controls.Add(lblPayDate)
        pnlTop.Controls.Add(dtPayDate)
        pnlTop.Controls.Add(chkProtectPdf)
        pnlTop.Controls.Add(btnCheckAll)
        pnlTop.Controls.Add(btnUncheckAll)
        pnlTop.Controls.Add(lblSelection)
        pnlTop.Controls.Add(btnPreview)
        pnlTop.Controls.Add(btnExportPdf)
        pnlTop.Controls.Add(btnEmail)
        pnlTop.Controls.Add(btnEmailOne)
        pnlTop.Controls.Add(btnClose)
        pnlTop.Dock = DockStyle.Top
        pnlTop.Location = New Point(0, 0)
        pnlTop.Name = "pnlTop"
        pnlTop.Size = New Size(1280, 112)
        pnlTop.TabIndex = 0
        '
        ' lblHeader
        '
        lblHeader.Appearance.Font = New Font("Segoe UI", 14F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblHeader.Appearance.Options.UseFont = True
        lblHeader.Location = New Point(10, 10)
        lblHeader.Name = "lblHeader"
        lblHeader.Size = New Size(279, 25)
        lblHeader.TabIndex = 0
        lblHeader.Text = "13TH MONTH PAYSLIP (EXCEL)"
        '
        ' lblSummary
        '
        lblSummary.Location = New Point(320, 17)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(0, 13)
        lblSummary.TabIndex = 1
        '
        ' btnLoadExcel
        '
        btnLoadExcel.Appearance.Font = New Font("Tahoma", 8.25F, FontStyle.Bold)
        btnLoadExcel.Appearance.Options.UseFont = True
        btnLoadExcel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnLoadExcel.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_import
        btnLoadExcel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnLoadExcel.Location = New Point(10, 44)
        btnLoadExcel.Name = "btnLoadExcel"
        btnLoadExcel.Size = New Size(110, 25)
        btnLoadExcel.TabIndex = 2
        btnLoadExcel.Text = "Load Excel..."
        btnLoadExcel.ToolTip = "Columns: Employee No. | Full Name | 13th Month Pay | Withholding Tax | LWOP | Net Amount"
        '
        ' btnTemplate
        '
        btnTemplate.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnTemplate.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_template
        btnTemplate.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnTemplate.Location = New Point(126, 44)
        btnTemplate.Name = "btnTemplate"
        btnTemplate.Size = New Size(128, 25)
        btnTemplate.TabIndex = 17
        btnTemplate.Text = "Excel Template..."
        btnTemplate.ToolTip = "Download a blank Excel template with the Employee No. and Full Name of all active employees."
        '
        ' txtFile
        '
        txtFile.Location = New Point(260, 47)
        txtFile.Name = "txtFile"
        txtFile.Properties.ReadOnly = True
        txtFile.Properties.NullText = "(no Excel file loaded)"
        txtFile.Size = New Size(256, 20)
        txtFile.TabIndex = 3
        txtFile.TabStop = False
        '
        ' lblYear
        '
        lblYear.Location = New Point(530, 50)
        lblYear.Name = "lblYear"
        lblYear.Size = New Size(26, 13)
        lblYear.TabIndex = 4
        lblYear.Text = "Year:"
        '
        ' spnYear
        '
        spnYear.EditValue = New Decimal(New Integer() {2026, 0, 0, 0})
        spnYear.Location = New Point(562, 47)
        spnYear.Name = "spnYear"
        spnYear.Properties.IsFloatValue = False
        spnYear.Properties.MaskSettings.Set("mask", "d")
        spnYear.Properties.MaxValue = New Decimal(New Integer() {2100, 0, 0, 0})
        spnYear.Properties.MinValue = New Decimal(New Integer() {2000, 0, 0, 0})
        spnYear.Size = New Size(70, 20)
        spnYear.TabIndex = 5
        '
        ' lblPayDate
        '
        lblPayDate.Location = New Point(646, 50)
        lblPayDate.Name = "lblPayDate"
        lblPayDate.Size = New Size(46, 13)
        lblPayDate.TabIndex = 6
        lblPayDate.Text = "Pay date:"
        '
        ' dtPayDate
        '
        dtPayDate.EditValue = Nothing
        dtPayDate.Location = New Point(698, 47)
        dtPayDate.Name = "dtPayDate"
        dtPayDate.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtPayDate.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtPayDate.Properties.DisplayFormat.FormatString = "MM/dd/yyyy"
        dtPayDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtPayDate.Properties.EditFormat.FormatString = "MM/dd/yyyy"
        dtPayDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtPayDate.Size = New Size(110, 20)
        dtPayDate.TabIndex = 7
        '
        ' chkProtectPdf
        '
        chkProtectPdf.EditValue = True
        chkProtectPdf.Location = New Point(822, 47)
        chkProtectPdf.Name = "chkProtectPdf"
        chkProtectPdf.Properties.Caption = "Password-protect emailed PDF (birthdate)"
        chkProtectPdf.Size = New Size(240, 20)
        chkProtectPdf.TabIndex = 8
        '
        ' chkShowPrintedBy
        '
        chkShowPrintedBy.EditValue = False
        chkShowPrintedBy.Location = New Point(1068, 47)
        chkShowPrintedBy.Name = "chkShowPrintedBy"
        chkShowPrintedBy.Properties.Caption = "Show ""Printed by"" name"
        chkShowPrintedBy.Size = New Size(160, 20)
        chkShowPrintedBy.TabIndex = 18
        chkShowPrintedBy.ToolTip = "Unchecked: the payslip footer says only ""Printed [date]."" without the user's name."
        '
        ' chkProrated
        '
        chkProrated.EditValue = True
        chkProrated.Location = New Point(998, 80)
        chkProrated.Name = "chkProrated"
        chkProrated.Properties.Caption = "Prorated"
        chkProrated.Size = New Size(90, 20)
        chkProrated.TabIndex = 19
        chkProrated.ToolTip = "Checked: title ""PRORATED 13TH MONTH PAY"" and earning ""13th Month Pay (Prorated)"". Unchecked: ""13TH MONTH PAY"" / ""13th Month Pay""."
        '
        ' btnCheckAll
        '
        btnCheckAll.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCheckAll.ImageOptions.SvgImage = My.Resources.Resources.btn_check_all
        btnCheckAll.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCheckAll.Location = New Point(10, 78)
        btnCheckAll.Name = "btnCheckAll"
        btnCheckAll.Size = New Size(88, 25)
        btnCheckAll.TabIndex = 9
        btnCheckAll.Text = "Check all"
        btnCheckAll.ToolTip = "Check every row that can be emailed (no problem, has email). Follows the grid search."
        '
        ' btnUncheckAll
        '
        btnUncheckAll.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnUncheckAll.ImageOptions.SvgImage = My.Resources.Resources.btn_uncheck_all
        btnUncheckAll.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnUncheckAll.Location = New Point(102, 78)
        btnUncheckAll.Name = "btnUncheckAll"
        btnUncheckAll.Size = New Size(100, 25)
        btnUncheckAll.TabIndex = 10
        btnUncheckAll.Text = "Uncheck all"
        '
        ' lblSelection
        '
        lblSelection.Location = New Point(210, 84)
        lblSelection.Name = "lblSelection"
        lblSelection.Size = New Size(0, 13)
        lblSelection.TabIndex = 11
        '
        ' btnPreview
        '
        btnPreview.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnPreview.ImageOptions.SvgImage = My.Resources.Resources.btn_preview
        btnPreview.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnPreview.Location = New Point(470, 78)
        btnPreview.Name = "btnPreview"
        btnPreview.Size = New Size(90, 25)
        btnPreview.TabIndex = 12
        btnPreview.Text = "Preview"
        btnPreview.ToolTip = "Preview the checked employees (or all valid rows if none is checked). Double-click a row to preview one."
        '
        ' btnExportPdf
        '
        btnExportPdf.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExportPdf.ImageOptions.SvgImage = My.Resources.Resources.btn_pdf
        btnExportPdf.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExportPdf.Location = New Point(566, 78)
        btnExportPdf.Name = "btnExportPdf"
        btnExportPdf.Size = New Size(102, 25)
        btnExportPdf.TabIndex = 13
        btnExportPdf.Text = "Export PDF"
        btnExportPdf.ToolTip = "All payslips in one PDF file (not password-protected) - for Accounting to review before sending."
        '
        ' btnEmail
        '
        btnEmail.Appearance.Font = New Font("Tahoma", 8.25F, FontStyle.Bold)
        btnEmail.Appearance.Options.UseFont = True
        btnEmail.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnEmail.ImageOptions.SvgImage = My.Resources.Resources.btn_email
        btnEmail.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnEmail.Location = New Point(690, 78)
        btnEmail.Name = "btnEmail"
        btnEmail.Size = New Size(150, 25)
        btnEmail.TabIndex = 14
        btnEmail.Text = "Email Checked"
        btnEmail.ToolTip = "Email each CHECKED employee their own 13th month payslip PDF."
        '
        ' btnEmailOne
        '
        btnEmailOne.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnEmailOne.ImageOptions.SvgImage = My.Resources.Resources.btn_email_one
        btnEmailOne.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnEmailOne.Location = New Point(846, 78)
        btnEmailOne.Name = "btnEmailOne"
        btnEmailOne.Size = New Size(144, 25)
        btnEmailOne.TabIndex = 15
        btnEmailOne.Text = "Email this Employee"
        btnEmailOne.ToolTip = "Email only the highlighted (focused) employee."
        '
        ' btnClose
        '
        btnClose.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnClose.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnClose.ImageOptions.SvgImage = My.Resources.Resources.btn_close
        btnClose.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnClose.Location = New Point(1190, 78)
        btnClose.Name = "btnClose"
        btnClose.Size = New Size(80, 25)
        btnClose.TabIndex = 16
        btnClose.Text = "Close"
        '
        ' pnlProgress
        '
        pnlProgress.Controls.Add(progressEmail)
        pnlProgress.Controls.Add(lblProgress)
        pnlProgress.Controls.Add(btnStopEmail)
        pnlProgress.Dock = DockStyle.Bottom
        pnlProgress.Location = New Point(0, 686)
        pnlProgress.Name = "pnlProgress"
        pnlProgress.Size = New Size(1280, 34)
        pnlProgress.TabIndex = 2
        pnlProgress.Visible = False
        '
        ' progressEmail
        '
        progressEmail.Location = New Point(8, 8)
        progressEmail.Name = "progressEmail"
        progressEmail.Properties.ShowTitle = True
        progressEmail.Size = New Size(300, 18)
        progressEmail.TabIndex = 0
        '
        ' lblProgress
        '
        lblProgress.Location = New Point(318, 10)
        lblProgress.Name = "lblProgress"
        lblProgress.Size = New Size(0, 13)
        lblProgress.TabIndex = 1
        '
        ' btnStopEmail
        '
        btnStopEmail.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnStopEmail.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnStopEmail.ImageOptions.SvgImage = My.Resources.Resources.btn_stop
        btnStopEmail.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnStopEmail.Location = New Point(1182, 5)
        btnStopEmail.Name = "btnStopEmail"
        btnStopEmail.Size = New Size(88, 24)
        btnStopEmail.TabIndex = 2
        btnStopEmail.Text = "Stop"
        '
        ' splitMain
        '
        splitMain.Dock = DockStyle.Fill
        splitMain.Location = New Point(0, 112)
        splitMain.Name = "splitMain"
        splitMain.Panel1.Controls.Add(gridControl)
        splitMain.Panel1.Text = "Panel1"
        splitMain.Panel2.Controls.Add(documentViewer)
        splitMain.Panel2.Text = "Panel2"
        splitMain.Size = New Size(1280, 574)
        splitMain.SplitterPosition = 700
        splitMain.TabIndex = 1
        '
        ' gridControl
        '
        gridControl.Dock = DockStyle.Fill
        gridControl.Location = New Point(0, 0)
        gridControl.MainView = gridView
        gridControl.Name = "gridControl"
        gridControl.Size = New Size(700, 574)
        gridControl.TabIndex = 0
        gridControl.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridView})
        '
        ' gridView
        '
        gridView.GridControl = gridControl
        gridView.Name = "gridView"
        '
        ' documentViewer
        '
        documentViewer.Dock = DockStyle.Fill
        documentViewer.IsMetric = False
        documentViewer.Location = New Point(0, 0)
        documentViewer.Name = "documentViewer"
        documentViewer.Size = New Size(570, 574)
        documentViewer.TabIndex = 0
        '
        ' frmThirteenthMonthPayslip
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(1280, 720)
        Controls.Add(splitMain)
        Controls.Add(pnlProgress)
        Controls.Add(pnlTop)
        MinimizeBox = False
        Name = "frmThirteenthMonthPayslip"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "13th Month Payslip (from Excel)"
        WindowState = FormWindowState.Maximized
        CType(pnlTop, ComponentModel.ISupportInitialize).EndInit()
        pnlTop.ResumeLayout(False)
        pnlTop.PerformLayout()
        CType(txtFile.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtPayDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtPayDate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkProtectPdf.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkShowPrintedBy.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkProrated.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(pnlProgress, ComponentModel.ISupportInitialize).EndInit()
        pnlProgress.ResumeLayout(False)
        pnlProgress.PerformLayout()
        CType(progressEmail.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(splitMain.Panel1, ComponentModel.ISupportInitialize).EndInit()
        splitMain.Panel1.ResumeLayout(False)
        CType(splitMain.Panel2, ComponentModel.ISupportInitialize).EndInit()
        splitMain.Panel2.ResumeLayout(False)
        CType(splitMain, ComponentModel.ISupportInitialize).EndInit()
        splitMain.ResumeLayout(False)
        CType(gridControl, ComponentModel.ISupportInitialize).EndInit()
        CType(gridView, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
    End Sub

    Friend WithEvents pnlTop As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblHeader As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnLoadExcel As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnTemplate As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents txtFile As DevExpress.XtraEditors.TextEdit
    Friend WithEvents chkShowPrintedBy As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkProrated As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblYear As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnYear As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblPayDate As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtPayDate As DevExpress.XtraEditors.DateEdit
    Friend WithEvents chkProtectPdf As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents btnCheckAll As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnUncheckAll As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblSelection As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnPreview As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnExportPdf As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnEmail As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnEmailOne As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnClose As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents pnlProgress As DevExpress.XtraEditors.PanelControl
    Friend WithEvents progressEmail As DevExpress.XtraEditors.ProgressBarControl
    Friend WithEvents lblProgress As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnStopEmail As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents splitMain As DevExpress.XtraEditors.SplitContainerControl
    Friend WithEvents gridControl As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridView As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents documentViewer As DevExpress.XtraPrinting.Preview.DocumentViewer
End Class
