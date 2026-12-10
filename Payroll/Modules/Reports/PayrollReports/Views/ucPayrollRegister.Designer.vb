<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucPayrollRegister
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
        lblCutoff = New DevExpress.XtraEditors.LabelControl()
        cboCutoff = New DevExpress.XtraEditors.LookUpEdit()
        btnRefresh = New DevExpress.XtraEditors.SimpleButton()
        lblStatus = New DevExpress.XtraEditors.LabelControl()
        chkGroupByPayDate = New DevExpress.XtraEditors.CheckEdit()
        lblGroupBy = New DevExpress.XtraEditors.LabelControl()
        cboGroupBy = New DevExpress.XtraEditors.ComboBoxEdit()
        chkShowQty = New DevExpress.XtraEditors.CheckEdit()
        chkShowEmployer = New DevExpress.XtraEditors.CheckEdit()
        chkIncludeAllowance = New DevExpress.XtraEditors.CheckEdit()
        btnExportExcel = New DevExpress.XtraEditors.SimpleButton()
        btnExportPdf = New DevExpress.XtraEditors.SimpleButton()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        gridControl = New DevExpress.XtraGrid.GridControl()
        gridView = New DevExpress.XtraGrid.Views.Grid.GridView()
        CType(PanelControl1, ComponentModel.ISupportInitialize).BeginInit()
        PanelControl1.SuspendLayout()
        CType(cboCutoff.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkGroupByPayDate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(cboGroupBy.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkShowQty.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkShowEmployer.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkIncludeAllowance.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridControl, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridView, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' PanelControl1
        '
        PanelControl1.Controls.Add(lblTabPageTitle)
        PanelControl1.Controls.Add(lblCutoff)
        PanelControl1.Controls.Add(cboCutoff)
        PanelControl1.Controls.Add(btnRefresh)
        PanelControl1.Controls.Add(lblStatus)
        PanelControl1.Controls.Add(chkGroupByPayDate)
        PanelControl1.Controls.Add(lblGroupBy)
        PanelControl1.Controls.Add(cboGroupBy)
        PanelControl1.Controls.Add(chkShowQty)
        PanelControl1.Controls.Add(chkShowEmployer)
        PanelControl1.Controls.Add(chkIncludeAllowance)
        PanelControl1.Controls.Add(btnExportExcel)
        PanelControl1.Controls.Add(btnExportPdf)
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
        lblTabPageTitle.Size = New Size(196, 28)
        lblTabPageTitle.TabIndex = 0
        lblTabPageTitle.Text = "PAYROLL REGISTER"
        '
        ' lblCutoff
        '
        lblCutoff.Location = New Point(240, 17)
        lblCutoff.Name = "lblCutoff"
        lblCutoff.Size = New Size(35, 13)
        lblCutoff.TabIndex = 1
        lblCutoff.Text = "Cutoff:"
        '
        ' cboCutoff
        '
        cboCutoff.Location = New Point(300, 14)
        cboCutoff.Name = "cboCutoff"
        cboCutoff.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboCutoff.Properties.NullText = "(no processed or posted cutoff)"
        cboCutoff.Properties.ShowHeader = False
        cboCutoff.Size = New Size(420, 20)
        cboCutoff.TabIndex = 2
        '
        ' btnRefresh
        '
        btnRefresh.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnRefresh.ImageOptions.SvgImage = My.Resources.Resources.btn_refresh
        btnRefresh.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnRefresh.Location = New Point(726, 12)
        btnRefresh.Name = "btnRefresh"
        btnRefresh.Size = New Size(80, 25)
        btnRefresh.TabIndex = 3
        btnRefresh.Text = "Refresh"
        btnRefresh.ToolTip = "Reload the cutoff list (newly processed or posted cutoffs)."
        '
        ' lblStatus
        '
        lblStatus.Appearance.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblStatus.Appearance.Options.UseFont = True
        lblStatus.Location = New Point(816, 16)
        lblStatus.Name = "lblStatus"
        lblStatus.Size = New Size(0, 15)
        lblStatus.TabIndex = 4
        '
        ' chkGroupByPayDate
        '
        chkGroupByPayDate.Location = New Point(298, 44)
        chkGroupByPayDate.Name = "chkGroupByPayDate"
        chkGroupByPayDate.Properties.Caption = "Group by Pay Date"
        chkGroupByPayDate.Size = New Size(140, 20)
        chkGroupByPayDate.TabIndex = 5
        chkGroupByPayDate.ToolTip = "One register for all cutoffs with the same pay date (e.g. Semi-Monthly and Daily paid on the same day)."
        '
        ' lblGroupBy
        '
        lblGroupBy.Location = New Point(452, 47)
        lblGroupBy.Name = "lblGroupBy"
        lblGroupBy.Size = New Size(73, 13)
        lblGroupBy.TabIndex = 6
        lblGroupBy.Text = "Group rows by:"
        '
        ' cboGroupBy
        '
        cboGroupBy.Location = New Point(532, 44)
        cboGroupBy.Name = "cboGroupBy"
        cboGroupBy.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboGroupBy.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboGroupBy.Size = New Size(130, 20)
        cboGroupBy.TabIndex = 7
        cboGroupBy.ToolTip = "Subtotals per group (on screen and in Excel)."
        '
        ' chkShowQty
        '
        chkShowQty.Location = New Point(676, 44)
        chkShowQty.Name = "chkShowQty"
        chkShowQty.Properties.Caption = "Show Hours / Days"
        chkShowQty.Size = New Size(130, 20)
        chkShowQty.TabIndex = 8
        chkShowQty.ToolTip = "Add a quantity column (hours, days, minutes) before each earning and deduction that has a unit."
        '
        ' chkShowEmployer
        '
        chkShowEmployer.Location = New Point(816, 44)
        chkShowEmployer.Name = "chkShowEmployer"
        chkShowEmployer.Properties.Caption = "Show Employer Share"
        chkShowEmployer.Size = New Size(150, 20)
        chkShowEmployer.TabIndex = 9
        chkShowEmployer.ToolTip = "Add SSS ER, MPF ER, ECC, PhilHealth ER and Pag-IBIG ER columns."
        '
        ' chkIncludeAllowance
        '
        chkIncludeAllowance.EditValue = True
        chkIncludeAllowance.Location = New Point(976, 44)
        chkIncludeAllowance.Name = "chkIncludeAllowance"
        chkIncludeAllowance.Properties.Caption = "Include Allowance"
        chkIncludeAllowance.Size = New Size(130, 20)
        chkIncludeAllowance.TabIndex = 12
        chkIncludeAllowance.ToolTip = "Uncheck to leave out the allowance codes (Payroll Settings > Compensation > Allowance (Payslip)). Gross and Net are recomputed, same as the Payslip."
        '
        ' btnExportExcel
        '
        btnExportExcel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExportExcel.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_export
        btnExportExcel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExportExcel.Location = New Point(300, 74)
        btnExportExcel.Name = "btnExportExcel"
        btnExportExcel.Size = New Size(130, 25)
        btnExportExcel.TabIndex = 10
        btnExportExcel.Text = "Export to Excel"
        btnExportExcel.ToolTip = "Save the register as .xlsx (sheets: Register, Summary, Detail)."
        '
        ' btnExportPdf
        '
        btnExportPdf.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExportPdf.ImageOptions.SvgImage = My.Resources.Resources.btn_pdf
        btnExportPdf.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExportPdf.Location = New Point(436, 74)
        btnExportPdf.Name = "btnExportPdf"
        btnExportPdf.Size = New Size(110, 25)
        btnExportPdf.TabIndex = 12
        btnExportPdf.Text = "Export to PDF"
        btnExportPdf.ToolTip = "Save what you see in the grid as a PDF (landscape, all columns fit the page width)."
        '
        ' lblSummary
        '
        lblSummary.Location = New Point(556, 80)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(0, 13)
        lblSummary.TabIndex = 11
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
        '
        ' ucPayrollRegister
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        Controls.Add(gridControl)
        Controls.Add(PanelControl1)
        Name = "ucPayrollRegister"
        Padding = New Padding(4)
        Size = New Size(1200, 604)
        CType(PanelControl1, ComponentModel.ISupportInitialize).EndInit()
        PanelControl1.ResumeLayout(False)
        PanelControl1.PerformLayout()
        CType(cboCutoff.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkGroupByPayDate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(cboGroupBy.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkShowQty.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkShowEmployer.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkIncludeAllowance.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridControl, ComponentModel.ISupportInitialize).EndInit()
        CType(gridView, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)

    End Sub

    Friend WithEvents PanelControl1 As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblTabPageTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblCutoff As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboCutoff As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents btnRefresh As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblStatus As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkGroupByPayDate As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblGroupBy As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboGroupBy As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents chkShowQty As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkShowEmployer As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkIncludeAllowance As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents btnExportExcel As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnExportPdf As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridControl As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridView As DevExpress.XtraGrid.Views.Grid.GridView

End Class
