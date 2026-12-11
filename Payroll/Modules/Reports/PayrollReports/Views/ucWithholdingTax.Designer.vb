<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucWithholdingTax
    Inherits GlobalShared.Base.ucBase

    'UserControl overrides dispose to clean up the component list.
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
        PanelControl1 = New DevExpress.XtraEditors.PanelControl()
        lblTabPageTitle = New DevExpress.XtraEditors.LabelControl()
        lblMonth = New DevExpress.XtraEditors.LabelControl()
        cboMonth = New DevExpress.XtraEditors.LookUpEdit()
        btnRefresh = New DevExpress.XtraEditors.SimpleButton()
        lblStatus = New DevExpress.XtraEditors.LabelControl()
        chkIncludeUnposted = New DevExpress.XtraEditors.CheckEdit()
        chkYearToDate = New DevExpress.XtraEditors.CheckEdit()
        btnExportExcel = New DevExpress.XtraEditors.SimpleButton()
        btnExportPdf = New DevExpress.XtraEditors.SimpleButton()
        btnAlphalist = New DevExpress.XtraEditors.SimpleButton()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        gridControl = New DevExpress.XtraGrid.GridControl()
        gridView = New DevExpress.XtraGrid.Views.Grid.GridView()
        CType(PanelControl1, ComponentModel.ISupportInitialize).BeginInit()
        PanelControl1.SuspendLayout()
        CType(cboMonth.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkIncludeUnposted.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkYearToDate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridControl, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridView, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' PanelControl1
        '
        PanelControl1.Controls.Add(lblTabPageTitle)
        PanelControl1.Controls.Add(lblMonth)
        PanelControl1.Controls.Add(cboMonth)
        PanelControl1.Controls.Add(btnRefresh)
        PanelControl1.Controls.Add(lblStatus)
        PanelControl1.Controls.Add(chkIncludeUnposted)
        PanelControl1.Controls.Add(chkYearToDate)
        PanelControl1.Controls.Add(btnExportExcel)
        PanelControl1.Controls.Add(btnExportPdf)
        PanelControl1.Controls.Add(btnAlphalist)
        PanelControl1.Controls.Add(lblSummary)
        PanelControl1.Dock = DockStyle.Top
        PanelControl1.Location = New Point(4, 4)
        PanelControl1.Margin = New Padding(3, 2, 3, 2)
        PanelControl1.Name = "PanelControl1"
        PanelControl1.Padding = New Padding(3, 2, 3, 2)
        PanelControl1.Size = New Size(1192, 108)
        PanelControl1.TabIndex = 0
        '
        ' lblTabPageTitle
        '
        lblTabPageTitle.Appearance.Font = New Font("Segoe UI", 15F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblTabPageTitle.Appearance.Options.UseFont = True
        lblTabPageTitle.Location = New Point(8, 14)
        lblTabPageTitle.Name = "lblTabPageTitle"
        lblTabPageTitle.Size = New Size(186, 28)
        lblTabPageTitle.TabIndex = 0
        lblTabPageTitle.Text = "WITHHOLDING TAX"
        '
        ' lblMonth
        '
        lblMonth.Location = New Point(270, 17)
        lblMonth.Name = "lblMonth"
        lblMonth.Size = New Size(55, 13)
        lblMonth.TabIndex = 1
        lblMonth.Text = "Pay month:"
        '
        ' cboMonth
        '
        cboMonth.Location = New Point(336, 14)
        cboMonth.Name = "cboMonth"
        cboMonth.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboMonth.Properties.NullText = "(no processed or posted cutoff)"
        cboMonth.Properties.ShowHeader = False
        cboMonth.Size = New Size(400, 20)
        cboMonth.TabIndex = 2
        cboMonth.ToolTip = "Pay month = month of the cutoff's Pay Date. All cutoffs of the month (Semi-Monthly and Daily) are added together."
        '
        ' btnRefresh
        '
        btnRefresh.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnRefresh.ImageOptions.SvgImage = My.Resources.Resources.btn_refresh
        btnRefresh.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnRefresh.Location = New Point(742, 12)
        btnRefresh.Name = "btnRefresh"
        btnRefresh.Size = New Size(80, 25)
        btnRefresh.TabIndex = 3
        btnRefresh.Text = "Refresh"
        btnRefresh.ToolTip = "Reload the pay months (newly processed or posted cutoffs)."
        '
        ' lblStatus
        '
        lblStatus.Appearance.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblStatus.Appearance.Options.UseFont = True
        lblStatus.Location = New Point(832, 16)
        lblStatus.Name = "lblStatus"
        lblStatus.Size = New Size(0, 15)
        lblStatus.TabIndex = 4
        '
        ' chkIncludeUnposted
        '
        chkIncludeUnposted.EditValue = True
        chkIncludeUnposted.Location = New Point(334, 44)
        chkIncludeUnposted.Name = "chkIncludeUnposted"
        chkIncludeUnposted.Properties.Caption = "Include Not-Yet-Posted Cutoffs (DRAFT)"
        chkIncludeUnposted.Size = New Size(240, 20)
        chkIncludeUnposted.TabIndex = 5
        chkIncludeUnposted.ToolTip = "Checked: Processed cutoffs are included (for the parallel run). Unchecked: Posted cutoffs only (for the actual 1601-C)."
        '
        ' chkYearToDate
        '
        chkYearToDate.Location = New Point(590, 44)
        chkYearToDate.Name = "chkYearToDate"
        chkYearToDate.Properties.Caption = "Year to Date (January to the selected month)"
        chkYearToDate.Size = New Size(270, 20)
        chkYearToDate.TabIndex = 6
        chkYearToDate.ToolTip = "Checked: adds up January to the selected pay month of the same year (for annualization / alphalist checks)."
        '
        ' btnExportExcel
        '
        btnExportExcel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExportExcel.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_export
        btnExportExcel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExportExcel.Location = New Point(336, 74)
        btnExportExcel.Name = "btnExportExcel"
        btnExportExcel.Size = New Size(130, 25)
        btnExportExcel.TabIndex = 7
        btnExportExcel.Text = "Export to Excel"
        btnExportExcel.ToolTip = "Save one .xlsx with the 1601-C Summary and the Employees sheet."
        '
        ' btnExportPdf
        '
        btnExportPdf.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExportPdf.ImageOptions.SvgImage = My.Resources.Resources.btn_pdf
        btnExportPdf.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExportPdf.Location = New Point(472, 74)
        btnExportPdf.Name = "btnExportPdf"
        btnExportPdf.Size = New Size(110, 25)
        btnExportPdf.TabIndex = 8
        btnExportPdf.Text = "Export to PDF"
        btnExportPdf.ToolTip = "Save the employee list shown as a PDF."
        '
        ' btnAlphalist
        '
        btnAlphalist.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnAlphalist.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_export
        btnAlphalist.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnAlphalist.Location = New Point(870, 42)
        btnAlphalist.Name = "btnAlphalist"
        btnAlphalist.Size = New Size(170, 25)
        btnAlphalist.TabIndex = 10
        btnAlphalist.Text = "Alphalist (1604-C)"
        btnAlphalist.ToolTip = "Save the BIR 1604-C alphalist (Schedule 1, Schedule 2 MWE, Year-end Adjustment) for the whole year of the selected pay month."
        '
        ' lblSummary
        '
        lblSummary.Location = New Point(592, 80)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(0, 13)
        lblSummary.TabIndex = 9
        '
        ' gridControl
        '
        gridControl.Dock = DockStyle.Fill
        gridControl.Location = New Point(4, 112)
        gridControl.MainView = gridView
        gridControl.Name = "gridControl"
        gridControl.Size = New Size(1192, 488)
        gridControl.TabIndex = 1
        gridControl.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridView})
        '
        ' gridView
        '
        gridView.GridControl = gridControl
        gridView.Name = "gridView"
        gridView.OptionsBehavior.Editable = False
        gridView.OptionsFind.AlwaysVisible = True
        gridView.OptionsView.ColumnAutoWidth = False
        gridView.OptionsView.ShowGroupPanel = False
        gridView.OptionsView.ShowFooter = True
        gridView.ColumnPanelRowHeight = 44
        '
        ' ucWithholdingTax
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        Controls.Add(gridControl)
        Controls.Add(PanelControl1)
        Name = "ucWithholdingTax"
        Padding = New Padding(4)
        Size = New Size(1200, 604)
        CType(PanelControl1, ComponentModel.ISupportInitialize).EndInit()
        PanelControl1.ResumeLayout(False)
        PanelControl1.PerformLayout()
        CType(cboMonth.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkIncludeUnposted.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkYearToDate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridControl, ComponentModel.ISupportInitialize).EndInit()
        CType(gridView, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)

    End Sub

    Friend WithEvents PanelControl1 As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblTabPageTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblMonth As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboMonth As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents btnRefresh As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblStatus As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkIncludeUnposted As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkYearToDate As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents btnExportExcel As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnExportPdf As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnAlphalist As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridControl As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridView As DevExpress.XtraGrid.Views.Grid.GridView

End Class
