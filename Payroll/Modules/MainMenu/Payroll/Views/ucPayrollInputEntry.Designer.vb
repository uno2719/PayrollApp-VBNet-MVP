<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucPayrollInputEntry
    Inherits Payroll.GlobalShared.Base.ucBase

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
        btnColumns = New DevExpress.XtraEditors.SimpleButton()
        btnProcess = New DevExpress.XtraEditors.SimpleButton()
        btnSave = New DevExpress.XtraEditors.SimpleButton()
        btnExcel = New DevExpress.XtraEditors.DropDownButton()
        btnCloseCutoff = New DevExpress.XtraEditors.SimpleButton()
        cboCutoff = New DevExpress.XtraEditors.LookUpEdit()
        lblCutoff = New DevExpress.XtraEditors.LabelControl()
        lblTabPageTitle = New DevExpress.XtraEditors.LabelControl()
        gridControl = New DevExpress.XtraGrid.GridControl()
        gridView = New DevExpress.XtraGrid.Views.Grid.GridView()
        pnlWarnings = New DevExpress.XtraEditors.PanelControl()
        lnkWarnings = New DevExpress.XtraEditors.HyperlinkLabelControl()
        CType(PanelControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        PanelControl1.SuspendLayout()
        CType(cboCutoff.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gridControl, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gridView, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(pnlWarnings, System.ComponentModel.ISupportInitialize).BeginInit()
        pnlWarnings.SuspendLayout()
        Me.SuspendLayout()
        '
        ' PanelControl1 — same title-bar convention as ucLookupMaintenance (Settings module):
        ' title on the left, right-anchored buttons so they stay pinned to the right edge on resize.
        '
        PanelControl1.Controls.Add(btnColumns)
        PanelControl1.Controls.Add(btnProcess)
        PanelControl1.Controls.Add(btnSave)
        PanelControl1.Controls.Add(btnExcel)
        PanelControl1.Controls.Add(btnCloseCutoff)
        PanelControl1.Controls.Add(cboCutoff)
        PanelControl1.Controls.Add(lblCutoff)
        PanelControl1.Controls.Add(lblTabPageTitle)
        PanelControl1.Dock = System.Windows.Forms.DockStyle.Top
        PanelControl1.Location = New System.Drawing.Point(4, 4)
        PanelControl1.Margin = New System.Windows.Forms.Padding(3, 2, 3, 2)
        PanelControl1.Name = "PanelControl1"
        PanelControl1.Padding = New System.Windows.Forms.Padding(3, 2, 3, 2)
        PanelControl1.Size = New System.Drawing.Size(1092, 70)
        PanelControl1.TabIndex = 0
        '
        ' lblTabPageTitle
        '
        lblTabPageTitle.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left
        lblTabPageTitle.Appearance.Font = New System.Drawing.Font("Segoe UI", 15.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        lblTabPageTitle.Appearance.Options.UseFont = True
        lblTabPageTitle.Location = New System.Drawing.Point(8, 17)
        lblTabPageTitle.Name = "lblTabPageTitle"
        lblTabPageTitle.Size = New System.Drawing.Size(248, 28)
        lblTabPageTitle.TabIndex = 0
        lblTabPageTitle.Text = "PAYROLL INPUT ENTRY"
        '
        ' lblCutoff
        '
        lblCutoff.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left
        lblCutoff.Location = New System.Drawing.Point(300, 28)
        lblCutoff.Name = "lblCutoff"
        lblCutoff.Size = New System.Drawing.Size(34, 13)
        lblCutoff.TabIndex = 1
        lblCutoff.Text = "Cutoff:"
        '
        ' cboCutoff
        '
        cboCutoff.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left
        cboCutoff.Location = New System.Drawing.Point(348, 25)
        cboCutoff.Name = "cboCutoff"
        cboCutoff.Properties.NullText = "Select a Cutoff..."
        cboCutoff.Size = New System.Drawing.Size(240, 20)
        cboCutoff.TabIndex = 2
        '
        ' btnProcess
        '
        btnProcess.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        btnProcess.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnProcess.ImageOptions.SvgImage = My.Resources.Resources.btn_process
        btnProcess.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnProcess.Location = New System.Drawing.Point(896, 20)
        btnProcess.Name = "btnProcess"
        btnProcess.Size = New System.Drawing.Size(84, 25)
        btnProcess.TabIndex = 3
        btnProcess.Text = "Process"
        '
        ' btnCloseCutoff - lumalabas lang kapag Draft ang cutoff at walang empleyadong lumabas
        '
        btnCloseCutoff.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left
        btnCloseCutoff.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCloseCutoff.ImageOptions.SvgImage = My.Resources.Resources.btn_close_cutoff
        btnCloseCutoff.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCloseCutoff.Location = New System.Drawing.Point(596, 20)
        btnCloseCutoff.Name = "btnCloseCutoff"
        btnCloseCutoff.Size = New System.Drawing.Size(118, 25)
        btnCloseCutoff.TabIndex = 5
        btnCloseCutoff.Text = "Close this cutoff"
        btnCloseCutoff.Visible = False
        '
        ' btnColumns
        '
        btnColumns.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        btnColumns.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnColumns.ImageOptions.SvgImage = My.Resources.Resources.btn_columns
        btnColumns.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnColumns.Location = New System.Drawing.Point(986, 20)
        btnColumns.Name = "btnColumns"
        btnColumns.Size = New System.Drawing.Size(98, 25)
        btnColumns.TabIndex = 4
        btnColumns.Text = "Columns..."
        '
        ' btnSave - sine-save ang grid nang hindi nagko-compute (ang Process ay save + compute)
        '
        btnSave.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        btnSave.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnSave.ImageOptions.SvgImage = My.Resources.Resources.btn_save
        btnSave.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnSave.Location = New System.Drawing.Point(820, 20)
        btnSave.Name = "btnSave"
        btnSave.Size = New System.Drawing.Size(70, 25)
        btnSave.TabIndex = 6
        btnSave.Text = "Save"
        '
        ' btnExcel - Export template / Import (ang menu ay ginagawa sa ucPayrollInputEntry.vb)
        '
        btnExcel.ActAsDropDown = True
        btnExcel.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        btnExcel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnExcel.ImageOptions.SvgImage = My.Resources.Resources.btn_excel
        btnExcel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnExcel.Location = New System.Drawing.Point(726, 20)
        btnExcel.Name = "btnExcel"
        btnExcel.Size = New System.Drawing.Size(88, 25)
        btnExcel.TabIndex = 7
        btnExcel.Text = "Excel"
        '
        ' gridControl
        '
        gridControl.Dock = System.Windows.Forms.DockStyle.Fill
        gridControl.Location = New System.Drawing.Point(4, 74)
        gridControl.MainView = gridView
        gridControl.Margin = New System.Windows.Forms.Padding(3, 2, 3, 2)
        gridControl.Name = "gridControl"
        gridControl.Size = New System.Drawing.Size(1092, 456)
        gridControl.TabIndex = 1
        gridControl.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridView})
        '
        ' gridView
        '
        gridView.GridControl = gridControl
        gridView.Name = "gridView"
        gridView.OptionsBehavior.Editable = True
        gridView.OptionsCustomization.AllowQuickHideColumns = True
        gridView.OptionsView.ShowGroupPanel = False
        '
        ' pnlWarnings - banner ng mga empleyadong hindi naisama dahil kulang ang setup (nakatago kung wala)
        '
        pnlWarnings.Controls.Add(lnkWarnings)
        pnlWarnings.Dock = System.Windows.Forms.DockStyle.Top
        pnlWarnings.Location = New System.Drawing.Point(4, 74)
        pnlWarnings.Name = "pnlWarnings"
        pnlWarnings.Size = New System.Drawing.Size(1092, 30)
        pnlWarnings.TabIndex = 1
        pnlWarnings.Visible = False
        '
        ' lnkWarnings
        '
        lnkWarnings.Appearance.ForeColor = System.Drawing.Color.Firebrick
        lnkWarnings.Appearance.Options.UseForeColor = True
        lnkWarnings.Appearance.Options.UseTextOptions = True
        lnkWarnings.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center
        lnkWarnings.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lnkWarnings.Cursor = System.Windows.Forms.Cursors.Hand
        lnkWarnings.Dock = System.Windows.Forms.DockStyle.Fill
        lnkWarnings.Location = New System.Drawing.Point(2, 2)
        lnkWarnings.Name = "lnkWarnings"
        lnkWarnings.Padding = New System.Windows.Forms.Padding(8, 0, 0, 0)
        lnkWarnings.Size = New System.Drawing.Size(1088, 26)
        lnkWarnings.TabIndex = 0
        '
        ' ucPayrollInputEntry
        '
        AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(gridControl)
        Me.Controls.Add(pnlWarnings)
        Me.Controls.Add(PanelControl1)
        Me.Name = "ucPayrollInputEntry"
        Me.Padding = New System.Windows.Forms.Padding(4)
        Me.Size = New System.Drawing.Size(1100, 534)
        CType(PanelControl1, System.ComponentModel.ISupportInitialize).EndInit()
        PanelControl1.ResumeLayout(False)
        PanelControl1.PerformLayout()
        CType(cboCutoff.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gridControl, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gridView, System.ComponentModel.ISupportInitialize).EndInit()
        CType(pnlWarnings, System.ComponentModel.ISupportInitialize).EndInit()
        pnlWarnings.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents PanelControl1 As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblTabPageTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblCutoff As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboCutoff As DevExpress.XtraEditors.LookUpEdit
    Friend WithEvents btnProcess As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnSave As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnExcel As DevExpress.XtraEditors.DropDownButton
    Friend WithEvents btnCloseCutoff As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnColumns As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents gridControl As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridView As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents pnlWarnings As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lnkWarnings As DevExpress.XtraEditors.HyperlinkLabelControl

End Class