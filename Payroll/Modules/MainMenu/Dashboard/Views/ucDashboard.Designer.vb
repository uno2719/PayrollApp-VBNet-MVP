<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ucDashboard
    Inherits GlobalShared.Base.ucBase

    'UserControl overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        pnlHeader = New DevExpress.XtraEditors.PanelControl()
        lblUpdated = New DevExpress.XtraEditors.LabelControl()
        btnRefresh = New DevExpress.XtraEditors.SimpleButton()
        lblSubtitle = New DevExpress.XtraEditors.LabelControl()
        lblGreeting = New DevExpress.XtraEditors.LabelControl()
        scrollMain = New DevExpress.XtraEditors.XtraScrollableControl()
        tlpRoot = New TableLayoutPanel()
        CType(pnlHeader, ComponentModel.ISupportInitialize).BeginInit()
        pnlHeader.SuspendLayout()
        scrollMain.SuspendLayout()
        SuspendLayout()
        ' 
        ' pnlHeader
        ' 
        pnlHeader.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        pnlHeader.Controls.Add(lblUpdated)
        pnlHeader.Controls.Add(btnRefresh)
        pnlHeader.Controls.Add(lblSubtitle)
        pnlHeader.Controls.Add(lblGreeting)
        pnlHeader.Dock = DockStyle.Top
        pnlHeader.Location = New Point(0, 0)
        pnlHeader.Margin = New Padding(3, 2, 3, 2)
        pnlHeader.Name = "pnlHeader"
        pnlHeader.Size = New Size(900, 64)
        pnlHeader.TabIndex = 0
        ' 
        ' lblUpdated
        ' 
        lblUpdated.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        lblUpdated.Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        lblUpdated.Appearance.ForeColor = Color.Gray
        lblUpdated.Appearance.Options.UseFont = True
        lblUpdated.Appearance.Options.UseForeColor = True
        lblUpdated.Appearance.Options.UseTextOptions = True
        lblUpdated.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far
        lblUpdated.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblUpdated.Location = New Point(566, 21)
        lblUpdated.Margin = New Padding(3, 2, 3, 2)
        lblUpdated.Name = "lblUpdated"
        lblUpdated.Size = New Size(231, 14)
        lblUpdated.TabIndex = 3
        lblUpdated.UseMnemonic = False
        ' 
        ' btnRefresh
        ' 
        btnRefresh.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnRefresh.ImageOptions.Image = My.Resources.Resources.icon_refresh_24
        btnRefresh.Location = New Point(806, 15)
        btnRefresh.Margin = New Padding(3, 2, 3, 2)
        btnRefresh.Name = "btnRefresh"
        btnRefresh.Size = New Size(82, 26)
        btnRefresh.TabIndex = 2
        btnRefresh.Text = "Refresh"
        btnRefresh.ToolTip = "Load the latest numbers"
        ' 
        ' lblSubtitle
        ' 
        lblSubtitle.Appearance.Font = New Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        lblSubtitle.Appearance.ForeColor = Color.Gray
        lblSubtitle.Appearance.Options.UseFont = True
        lblSubtitle.Appearance.Options.UseForeColor = True
        lblSubtitle.Location = New Point(14, 45)
        lblSubtitle.Margin = New Padding(3, 2, 3, 2)
        lblSubtitle.Name = "lblSubtitle"
        lblSubtitle.Size = New Size(38, 15)
        lblSubtitle.TabIndex = 1
        lblSubtitle.Text = "(today)"
        lblSubtitle.UseMnemonic = False
        ' 
        ' lblGreeting
        ' 
        lblGreeting.Appearance.Font = New Font("Segoe UI", 15.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblGreeting.Appearance.Options.UseFont = True
        lblGreeting.Location = New Point(14, 8)
        lblGreeting.Margin = New Padding(3, 2, 3, 2)
        lblGreeting.Name = "lblGreeting"
        lblGreeting.Size = New Size(131, 30)
        lblGreeting.TabIndex = 0
        lblGreeting.Text = "DASHBOARD"
        lblGreeting.UseMnemonic = False
        ' 
        ' scrollMain
        ' 
        scrollMain.Controls.Add(tlpRoot)
        scrollMain.Dock = DockStyle.Fill
        scrollMain.Location = New Point(0, 64)
        scrollMain.Margin = New Padding(3, 2, 3, 2)
        scrollMain.Name = "scrollMain"
        scrollMain.Size = New Size(900, 402)
        scrollMain.TabIndex = 1
        ' 
        ' tlpRoot
        ' 
        tlpRoot.ColumnCount = 1
        tlpRoot.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100F))
        tlpRoot.Dock = DockStyle.Top
        tlpRoot.Location = New Point(0, 0)
        tlpRoot.Margin = New Padding(3, 2, 3, 2)
        tlpRoot.Name = "tlpRoot"
        tlpRoot.Padding = New Padding(7, 0, 7, 6)
        tlpRoot.RowCount = 1
        tlpRoot.RowStyles.Add(New RowStyle(SizeType.Absolute, 16F))
        tlpRoot.Size = New Size(900, 16)
        tlpRoot.TabIndex = 0
        ' 
        ' ucDashboard
        ' 
        Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        Appearance.Options.UseFont = True
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        Controls.Add(scrollMain)
        Controls.Add(pnlHeader)
        Name = "ucDashboard"
        Size = New Size(900, 466)
        CType(pnlHeader, ComponentModel.ISupportInitialize).EndInit()
        pnlHeader.ResumeLayout(False)
        pnlHeader.PerformLayout()
        scrollMain.ResumeLayout(False)
        ResumeLayout(False)
    End Sub

    Friend WithEvents pnlHeader As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblGreeting As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblSubtitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnRefresh As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblUpdated As DevExpress.XtraEditors.LabelControl
    Friend WithEvents scrollMain As DevExpress.XtraEditors.XtraScrollableControl
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel

End Class
