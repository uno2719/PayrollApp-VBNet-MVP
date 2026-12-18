<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucLeave
    Inherits GlobalShared.Base.ucBase

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim btnImg1 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim btnImg2 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim btnImg3 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim btnImg4 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim btnImg5 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim btnImg6 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim btnImg7 As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        PanelControl1 = New DevExpress.XtraEditors.PanelControl()
        lblTabPageTitle = New DevExpress.XtraEditors.LabelControl()
        wbpMainCommands = New DevExpress.XtraBars.Docking2010.WindowsUIButtonPanel()
        pnlFilter = New DevExpress.XtraEditors.PanelControl()
        lblYear = New DevExpress.XtraEditors.LabelControl()
        spnYear = New DevExpress.XtraEditors.SpinEdit()
        lblYearInfo = New DevExpress.XtraEditors.LabelControl()
        tabLeave = New DevExpress.XtraTab.XtraTabControl()
        tabBalances = New DevExpress.XtraTab.XtraTabPage()
        gridconBalances = New DevExpress.XtraGrid.GridControl()
        gridviewBalances = New DevExpress.XtraGrid.Views.Grid.GridView()
        tabLedger = New DevExpress.XtraTab.XtraTabPage()
        gridconLedger = New DevExpress.XtraGrid.GridControl()
        gridviewLedger = New DevExpress.XtraGrid.Views.Grid.GridView()
        CType(PanelControl1, ComponentModel.ISupportInitialize).BeginInit()
        PanelControl1.SuspendLayout()
        CType(pnlFilter, ComponentModel.ISupportInitialize).BeginInit()
        pnlFilter.SuspendLayout()
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(tabLeave, ComponentModel.ISupportInitialize).BeginInit()
        tabLeave.SuspendLayout()
        tabBalances.SuspendLayout()
        CType(gridconBalances, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewBalances, ComponentModel.ISupportInitialize).BeginInit()
        tabLedger.SuspendLayout()
        CType(gridconLedger, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewLedger, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' PanelControl1
        '
        PanelControl1.Controls.Add(lblTabPageTitle)
        PanelControl1.Controls.Add(wbpMainCommands)
        PanelControl1.Dock = DockStyle.Top
        PanelControl1.Location = New Point(4, 4)
        PanelControl1.Name = "PanelControl1"
        PanelControl1.Padding = New Padding(3, 2, 3, 2)
        PanelControl1.Size = New Size(1192, 70)
        PanelControl1.TabIndex = 0
        '
        ' lblTabPageTitle
        '
        lblTabPageTitle.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left
        lblTabPageTitle.Appearance.Font = New Font("Segoe UI", 15.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblTabPageTitle.Appearance.ForeColor = Color.Black
        lblTabPageTitle.Appearance.Options.UseFont = True
        lblTabPageTitle.Appearance.Options.UseForeColor = True
        lblTabPageTitle.Location = New Point(8, 17)
        lblTabPageTitle.Name = "lblTabPageTitle"
        lblTabPageTitle.Size = New Size(70, 28)
        lblTabPageTitle.TabIndex = 1
        lblTabPageTitle.Text = "LEAVE"
        '
        ' wbpMainCommands
        '
        ' Index: 0=sep 1=Year Credit 2=Adjust 3=sep 4=Delete Entry 5=Undo Run 6=sep 7=Settings 8=Export 9=Refresh 10=sep
        ' Admin lang: Delete Entry, Undo Run, Settings (naka-disable sa iba - ucLeave.ApplyAdminOnlyButtons).
        '
        wbpMainCommands.ButtonInterval = 15
        btnImg1.Image = My.Resources.Resources.icon_add_property_24_png
        btnImg2.Image = My.Resources.Resources.icon_edit_property_24
        btnImg3.Image = My.Resources.Resources.icon_delete_24
        btnImg4.Image = My.Resources.Resources.icon_cancel_24
        btnImg5.Image = My.Resources.Resources.icon_details_24
        btnImg6.Image = My.Resources.Resources.icon_saveAs_24
        btnImg7.Image = My.Resources.Resources.icon_refresh_24
        wbpMainCommands.Buttons.AddRange(New DevExpress.XtraEditors.ButtonPanel.IBaseButton() {
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator(),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Year Credit", True, btnImg1, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Preview and post the yearly leave credits (Jan 1 / prorated)", -1, True, Nothing, True, False, True, "Credit", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Adjust", True, btnImg2, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Add a manual leave adjustment (+ / - days)", -1, True, Nothing, True, False, True, "Adjust", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator(),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Delete Entry", True, btnImg3, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Delete the selected adjustment in the Ledger tab (Admin)", -1, True, Nothing, True, False, True, "Delete", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Undo Run", True, btnImg4, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Undo the latest Year Credit run of this year (Admin)", -1, True, Nothing, True, False, True, "Undo", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator(),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Settings", True, btnImg5, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Leave module settings (Admin)", -1, True, Nothing, True, False, True, "Settings", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Export", True, btnImg6, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Export the current tab to Excel", -1, True, Nothing, True, False, True, "Export", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Refresh", True, btnImg7, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Reload from Database", -1, True, Nothing, True, False, True, "Refresh", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator()})
        wbpMainCommands.ContentAlignment = ContentAlignment.MiddleRight
        wbpMainCommands.Dock = DockStyle.Right
        wbpMainCommands.Font = New Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        wbpMainCommands.Location = New Point(368, 4)
        wbpMainCommands.Margin = New Padding(1)
        wbpMainCommands.Name = "wbpMainCommands"
        wbpMainCommands.Size = New Size(820, 62)
        wbpMainCommands.TabIndex = 0
        wbpMainCommands.Text = "Commands"
        '
        ' pnlFilter
        '
        pnlFilter.Controls.Add(lblYearInfo)
        pnlFilter.Controls.Add(spnYear)
        pnlFilter.Controls.Add(lblYear)
        pnlFilter.Dock = DockStyle.Top
        pnlFilter.Location = New Point(4, 74)
        pnlFilter.Name = "pnlFilter"
        pnlFilter.Size = New Size(1192, 38)
        pnlFilter.TabIndex = 1
        '
        ' lblYear
        '
        lblYear.Appearance.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblYear.Appearance.Options.UseFont = True
        lblYear.Location = New Point(12, 10)
        lblYear.Name = "lblYear"
        lblYear.Size = New Size(30, 17)
        lblYear.TabIndex = 0
        lblYear.Text = "Year:"
        '
        ' spnYear
        '
        spnYear.EditValue = New Decimal(New Integer() {2027, 0, 0, 0})
        spnYear.Location = New Point(52, 8)
        spnYear.Name = "spnYear"
        spnYear.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnYear.Properties.IsFloatValue = False
        spnYear.Properties.DisplayFormat.FormatString = "0"
        spnYear.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnYear.Properties.EditFormat.FormatString = "0"
        spnYear.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnYear.Properties.MaxValue = New Decimal(New Integer() {2100, 0, 0, 0})
        spnYear.Properties.MinValue = New Decimal(New Integer() {2020, 0, 0, 0})
        spnYear.Size = New Size(80, 20)
        spnYear.TabIndex = 1
        '
        ' lblYearInfo
        '
        lblYearInfo.Appearance.ForeColor = Color.DimGray
        lblYearInfo.Appearance.Options.UseForeColor = True
        lblYearInfo.Location = New Point(150, 11)
        lblYearInfo.Name = "lblYearInfo"
        lblYearInfo.Size = New Size(8, 13)
        lblYearInfo.TabIndex = 2
        lblYearInfo.Text = "-"
        '
        ' tabLeave
        '
        tabLeave.AppearancePage.HeaderActive.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold)
        tabLeave.AppearancePage.HeaderActive.Options.UseFont = True
        tabLeave.Dock = DockStyle.Fill
        tabLeave.Location = New Point(4, 112)
        tabLeave.Name = "tabLeave"
        tabLeave.SelectedTabPage = tabBalances
        tabLeave.Size = New Size(1192, 584)
        tabLeave.TabIndex = 2
        tabLeave.TabPages.AddRange(New DevExpress.XtraTab.XtraTabPage() {tabBalances, tabLedger})
        '
        ' tabBalances
        '
        tabBalances.Controls.Add(gridconBalances)
        tabBalances.Name = "tabBalances"
        tabBalances.Padding = New Padding(4)
        tabBalances.Size = New Size(1190, 555)
        tabBalances.Text = "Balances"
        '
        ' gridconBalances
        '
        gridconBalances.Dock = DockStyle.Fill
        gridconBalances.Location = New Point(4, 4)
        gridconBalances.MainView = gridviewBalances
        gridconBalances.Name = "gridconBalances"
        gridconBalances.Size = New Size(1182, 547)
        gridconBalances.TabIndex = 0
        gridconBalances.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridviewBalances})
        '
        ' gridviewBalances
        '
        gridviewBalances.GridControl = gridconBalances
        gridviewBalances.Name = "gridviewBalances"
        gridviewBalances.OptionsView.ShowGroupPanel = False
        '
        ' tabLedger
        '
        tabLedger.Controls.Add(gridconLedger)
        tabLedger.Name = "tabLedger"
        tabLedger.Padding = New Padding(4)
        tabLedger.Size = New Size(1190, 555)
        tabLedger.Text = "Ledger"
        '
        ' gridconLedger
        '
        gridconLedger.Dock = DockStyle.Fill
        gridconLedger.Location = New Point(4, 4)
        gridconLedger.MainView = gridviewLedger
        gridconLedger.Name = "gridconLedger"
        gridconLedger.Size = New Size(1182, 547)
        gridconLedger.TabIndex = 0
        gridconLedger.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridviewLedger})
        '
        ' gridviewLedger
        '
        gridviewLedger.GridControl = gridconLedger
        gridviewLedger.Name = "gridviewLedger"
        gridviewLedger.OptionsView.ShowGroupPanel = False
        '
        ' ucLeave
        '
        ' Sunod-sunod ng Controls.Add: ang HULING idinagdag ang kumukuha ng pinakalabas na gilid.
        '   tabLeave (Fill) -> pnlFilter (Top) -> PanelControl1 (Top, pinakataas)
        '
        Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        Appearance.Options.UseFont = True
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        Controls.Add(tabLeave)
        Controls.Add(pnlFilter)
        Controls.Add(PanelControl1)
        Name = "ucLeave"
        Padding = New Padding(4)
        Size = New Size(1200, 700)
        CType(PanelControl1, ComponentModel.ISupportInitialize).EndInit()
        PanelControl1.ResumeLayout(False)
        PanelControl1.PerformLayout()
        CType(pnlFilter, ComponentModel.ISupportInitialize).EndInit()
        pnlFilter.ResumeLayout(False)
        pnlFilter.PerformLayout()
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(tabLeave, ComponentModel.ISupportInitialize).EndInit()
        tabLeave.ResumeLayout(False)
        tabBalances.ResumeLayout(False)
        CType(gridconBalances, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewBalances, ComponentModel.ISupportInitialize).EndInit()
        tabLedger.ResumeLayout(False)
        CType(gridconLedger, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewLedger, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)

    End Sub

    Friend WithEvents PanelControl1 As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblTabPageTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents wbpMainCommands As DevExpress.XtraBars.Docking2010.WindowsUIButtonPanel
    Friend WithEvents pnlFilter As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblYear As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnYear As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblYearInfo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents tabLeave As DevExpress.XtraTab.XtraTabControl
    Friend WithEvents tabBalances As DevExpress.XtraTab.XtraTabPage
    Friend WithEvents gridconBalances As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewBalances As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents tabLedger As DevExpress.XtraTab.XtraTabPage
    Friend WithEvents gridconLedger As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewLedger As DevExpress.XtraGrid.Views.Grid.GridView

End Class
