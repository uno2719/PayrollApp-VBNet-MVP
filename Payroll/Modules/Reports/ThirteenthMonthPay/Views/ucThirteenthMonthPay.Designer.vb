<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucThirteenthMonthPay
    Inherits GlobalShared.Base.ucBase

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
        lblRelease = New DevExpress.XtraEditors.LabelControl()
        cboRelease = New DevExpress.XtraEditors.LookUpEdit()
        btnNew = New DevExpress.XtraEditors.SimpleButton()
        btnEdit = New DevExpress.XtraEditors.SimpleButton()
        btnDelete = New DevExpress.XtraEditors.SimpleButton()
        btnSettings = New DevExpress.XtraEditors.SimpleButton()
        lblStatus = New DevExpress.XtraEditors.LabelControl()
        btnCompute = New DevExpress.XtraEditors.SimpleButton()
        btnSave = New DevExpress.XtraEditors.SimpleButton()
        btnResetRow = New DevExpress.XtraEditors.SimpleButton()
        btnPost = New DevExpress.XtraEditors.SimpleButton()
        btnBdoExcel = New DevExpress.XtraEditors.SimpleButton()
        btnBdoText = New DevExpress.XtraEditors.SimpleButton()
        btnOtherLists = New DevExpress.XtraEditors.SimpleButton()
        btnPayslips = New DevExpress.XtraEditors.SimpleButton()
        btnRegister = New DevExpress.XtraEditors.SimpleButton()
        btnPdf = New DevExpress.XtraEditors.SimpleButton()
        btnOpeningTemplate = New DevExpress.XtraEditors.SimpleButton()
        btnOpeningImport = New DevExpress.XtraEditors.SimpleButton()
        btnCompare = New DevExpress.XtraEditors.SimpleButton()
        chkMonths = New DevExpress.XtraEditors.CheckEdit()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        gridControl = New DevExpress.XtraGrid.GridControl()
        gridView = New DevExpress.XtraGrid.Views.Grid.GridView()
        CType(PanelControl1, ComponentModel.ISupportInitialize).BeginInit()
        PanelControl1.SuspendLayout()
        CType(cboRelease.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkMonths.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridControl, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridView, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' PanelControl1
        '
        PanelControl1.Controls.Add(lblTabPageTitle)
        PanelControl1.Controls.Add(lblRelease)
        PanelControl1.Controls.Add(cboRelease)
        PanelControl1.Controls.Add(btnNew)
        PanelControl1.Controls.Add(btnEdit)
        PanelControl1.Controls.Add(btnDelete)
        PanelControl1.Controls.Add(btnSettings)
        PanelControl1.Controls.Add(lblStatus)
        PanelControl1.Controls.Add(btnCompute)
        PanelControl1.Controls.Add(btnSave)
        PanelControl1.Controls.Add(btnResetRow)
        PanelControl1.Controls.Add(btnPost)
        PanelControl1.Controls.Add(btnBdoExcel)
        PanelControl1.Controls.Add(btnBdoText)
        PanelControl1.Controls.Add(btnOtherLists)
        PanelControl1.Controls.Add(btnPayslips)
        PanelControl1.Controls.Add(btnRegister)
        PanelControl1.Controls.Add(btnPdf)
        PanelControl1.Controls.Add(btnOpeningTemplate)
        PanelControl1.Controls.Add(btnOpeningImport)
        PanelControl1.Controls.Add(btnCompare)
        PanelControl1.Controls.Add(chkMonths)
        PanelControl1.Controls.Add(lblSummary)
        PanelControl1.Dock = DockStyle.Top
        PanelControl1.Location = New Point(4, 4)
        PanelControl1.Name = "PanelControl1"
        PanelControl1.Size = New Size(1192, 114)
        PanelControl1.TabIndex = 0
        '
        ' lblTabPageTitle
        '
        lblTabPageTitle.Appearance.Font = New Font("Segoe UI", 15F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblTabPageTitle.Appearance.Options.UseFont = True
        lblTabPageTitle.Location = New Point(8, 14)
        lblTabPageTitle.Name = "lblTabPageTitle"
        lblTabPageTitle.Size = New Size(180, 28)
        lblTabPageTitle.TabIndex = 0
        lblTabPageTitle.Text = "13TH MONTH PAY"
        '
        ' lblRelease
        '
        lblRelease.Location = New Point(220, 17)
        lblRelease.Name = "lblRelease"
        lblRelease.Size = New Size(42, 13)
        lblRelease.TabIndex = 1
        lblRelease.Text = "Release:"
        '
        ' cboRelease
        '
        cboRelease.Location = New Point(270, 14)
        cboRelease.Name = "cboRelease"
        cboRelease.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboRelease.Properties.NullText = "(no release yet)"
        cboRelease.Properties.ShowHeader = False
        cboRelease.Size = New Size(380, 20)
        cboRelease.TabIndex = 2
        '
        ' btnNew
        '
        btnNew.Location = New Point(658, 12)
        btnNew.Name = "btnNew"
        btnNew.Size = New Size(60, 25)
        btnNew.TabIndex = 3
        btnNew.Text = "New"
        btnNew.ToolTip = "Create a 13th month release and compute it."
        '
        ' btnEdit
        '
        btnEdit.Location = New Point(722, 12)
        btnEdit.Name = "btnEdit"
        btnEdit.Size = New Size(60, 25)
        btnEdit.TabIndex = 4
        btnEdit.Text = "Edit"
        btnEdit.ToolTip = "Change the pay date, percent, or title of a Draft release."
        '
        ' btnDelete
        '
        btnDelete.Location = New Point(786, 12)
        btnDelete.Name = "btnDelete"
        btnDelete.Size = New Size(60, 25)
        btnDelete.TabIndex = 5
        btnDelete.Text = "Delete"
        btnDelete.ToolTip = "Delete a Draft release."
        '
        ' btnSettings
        '
        btnSettings.Location = New Point(850, 12)
        btnSettings.Name = "btnSettings"
        btnSettings.Size = New Size(80, 25)
        btnSettings.TabIndex = 6
        btnSettings.Text = "Settings"
        btnSettings.ToolTip = "Minimum service, LWOP / late, and which Bonus codes count toward the ceiling."
        '
        ' lblStatus
        '
        lblStatus.Appearance.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblStatus.Appearance.Options.UseFont = True
        lblStatus.Location = New Point(944, 17)
        lblStatus.Name = "lblStatus"
        lblStatus.Size = New Size(0, 15)
        lblStatus.TabIndex = 7
        '
        ' btnCompute
        '
        btnCompute.Location = New Point(8, 48)
        btnCompute.Name = "btnCompute"
        btnCompute.Size = New Size(90, 25)
        btnCompute.TabIndex = 8
        btnCompute.Text = "Compute"
        btnCompute.ToolTip = "Recompute everyone. What you edited in the list is kept."
        '
        ' btnSave
        '
        btnSave.Location = New Point(102, 48)
        btnSave.Name = "btnSave"
        btnSave.Size = New Size(70, 25)
        btnSave.TabIndex = 9
        btnSave.Text = "Save"
        btnSave.ToolTip = "Save what you edited in the list."
        '
        ' btnResetRow
        '
        btnResetRow.Location = New Point(176, 48)
        btnResetRow.Name = "btnResetRow"
        btnResetRow.Size = New Size(85, 25)
        btnResetRow.TabIndex = 10
        btnResetRow.Text = "Reset Row"
        btnResetRow.ToolTip = "Clear your edits on the selected employee."
        '
        ' btnPost
        '
        btnPost.Location = New Point(265, 48)
        btnPost.Name = "btnPost"
        btnPost.Size = New Size(70, 25)
        btnPost.TabIndex = 11
        btnPost.Text = "Post"
        btnPost.ToolTip = "Admin only. FINAL: locks the amounts."
        '
        ' btnBdoExcel
        '
        btnBdoExcel.Location = New Point(355, 48)
        btnBdoExcel.Name = "btnBdoExcel"
        btnBdoExcel.Size = New Size(120, 25)
        btnBdoExcel.TabIndex = 12
        btnBdoExcel.Text = "BDO (Excel)"
        btnBdoExcel.ToolTip = "After posting: file for the BDO ATM Payroll Converter."
        '
        ' btnBdoText
        '
        btnBdoText.Location = New Point(479, 48)
        btnBdoText.Name = "btnBdoText"
        btnBdoText.Size = New Size(90, 25)
        btnBdoText.TabIndex = 13
        btnBdoText.Text = "BDO (.txt)"
        btnBdoText.ToolTip = "After posting: ready-to-upload BDO file, own batch."
        '
        ' btnOtherLists
        '
        btnOtherLists.Location = New Point(573, 48)
        btnOtherLists.Name = "btnOtherLists"
        btnOtherLists.Size = New Size(110, 25)
        btnOtherLists.TabIndex = 14
        btnOtherLists.Text = "Other Lists (Excel)"
        btnOtherLists.ToolTip = "After posting: Other Bank / Cash / Cheque."
        '
        ' btnPayslips
        '
        btnPayslips.Location = New Point(687, 48)
        btnPayslips.Name = "btnPayslips"
        btnPayslips.Size = New Size(110, 25)
        btnPayslips.TabIndex = 15
        btnPayslips.Text = "Payslips / Email"
        btnPayslips.ToolTip = "After posting: preview, print, or email the 13th month payslips."
        '
        ' btnRegister
        '
        btnRegister.Location = New Point(817, 48)
        btnRegister.Name = "btnRegister"
        btnRegister.Size = New Size(110, 25)
        btnRegister.TabIndex = 16
        btnRegister.Text = "Register (Excel)"
        btnRegister.ToolTip = "13th Month Register."
        '
        ' btnPdf
        '
        btnPdf.Location = New Point(931, 48)
        btnPdf.Name = "btnPdf"
        btnPdf.Size = New Size(100, 25)
        btnPdf.TabIndex = 17
        btnPdf.Text = "Register (PDF)"
        btnPdf.ToolTip = "PDF of the list as shown."
        '
        ' btnOpeningTemplate
        '
        btnOpeningTemplate.Location = New Point(8, 80)
        btnOpeningTemplate.Name = "btnOpeningTemplate"
        btnOpeningTemplate.Size = New Size(130, 25)
        btnOpeningTemplate.TabIndex = 18
        btnOpeningTemplate.Text = "Opening: Template"
        btnOpeningTemplate.ToolTip = "Excel template for earnings of the year that are not in this app."
        '
        ' btnOpeningImport
        '
        btnOpeningImport.Location = New Point(142, 80)
        btnOpeningImport.Name = "btnOpeningImport"
        btnOpeningImport.Size = New Size(119, 25)
        btnOpeningImport.TabIndex = 19
        btnOpeningImport.Text = "Opening: Import"
        btnOpeningImport.ToolTip = "Import the filled-in Opening template, then recompute."
        '
        ' btnCompare
        '
        btnCompare.Location = New Point(265, 80)
        btnCompare.Name = "btnCompare"
        btnCompare.Size = New Size(150, 25)
        btnCompare.TabIndex = 20
        btnCompare.Text = "Compare with Excel"
        btnCompare.ToolTip = "Load the 13th month Excel from Accounting beside the app computation. Does not change any amount."
        '
        ' chkMonths
        '
        chkMonths.Location = New Point(425, 82)
        chkMonths.Name = "chkMonths"
        chkMonths.Size = New Size(105, 20)
        chkMonths.TabIndex = 21
        chkMonths.Properties.Caption = "Show Jan-Dec"
        chkMonths.ToolTip = "Show the BASIC paid per month (by pay date)."
        '
        ' lblSummary
        '
        lblSummary.Location = New Point(540, 86)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(0, 13)
        lblSummary.TabIndex = 22
        '
        ' gridControl
        '
        gridControl.Dock = DockStyle.Fill
        gridControl.MainView = gridView
        gridControl.Location = New Point(4, 118)
        gridControl.Name = "gridControl"
        gridControl.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridView})
        gridControl.Size = New Size(1192, 482)
        gridControl.TabIndex = 1
        '
        ' gridView
        '
        gridView.ColumnPanelRowHeight = 44
        gridView.GridControl = gridControl
        gridView.Name = "gridView"
        gridView.OptionsFind.AlwaysVisible = True
        gridView.OptionsView.ColumnAutoWidth = False
        gridView.OptionsView.ShowFooter = True
        gridView.OptionsView.ShowGroupPanel = False
        '
        ' ucThirteenthMonthPay
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        Controls.Add(gridControl)
        Controls.Add(PanelControl1)
        Name = "ucThirteenthMonthPay"
        Padding = New Padding(4)
        Size = New Size(1200, 604)
        CType(PanelControl1, ComponentModel.ISupportInitialize).EndInit()
        PanelControl1.ResumeLayout(False)
        PanelControl1.PerformLayout()
        CType(cboRelease.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkMonths.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridControl, ComponentModel.ISupportInitialize).EndInit()
        CType(gridView, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents PanelControl1 As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblTabPageTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblRelease As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboRelease As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents btnNew As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnEdit As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnDelete As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnSettings As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblStatus As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnCompute As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnSave As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnResetRow As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnPost As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnBdoExcel As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnBdoText As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnOtherLists As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnPayslips As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnRegister As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnPdf As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnOpeningTemplate As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnOpeningImport As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCompare As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents chkMonths As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridControl As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridView As DevExpress.XtraGrid.Views.Grid.GridView

End Class
