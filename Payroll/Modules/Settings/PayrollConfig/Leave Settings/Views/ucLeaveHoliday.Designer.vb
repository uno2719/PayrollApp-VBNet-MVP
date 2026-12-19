<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucLeaveHoliday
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
        Dim imgNew As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim imgEdit As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim imgDelete As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        Dim imgRefresh As DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions = New DevExpress.XtraBars.Docking2010.WindowsUIButtonImageOptions()
        PanelControl1 = New DevExpress.XtraEditors.PanelControl()
        lblTabPageTitle = New DevExpress.XtraEditors.LabelControl()
        wbpMainCommands = New DevExpress.XtraBars.Docking2010.WindowsUIButtonPanel()
        grpDetails = New DevExpress.XtraEditors.GroupControl()
        lblHint = New DevExpress.XtraEditors.LabelControl()
        chkActive = New DevExpress.XtraEditors.CheckEdit()
        dtDate = New DevExpress.XtraEditors.DateEdit()
        lblDate = New DevExpress.XtraEditors.LabelControl()
        chkRecurring = New DevExpress.XtraEditors.CheckEdit()
        cboType = New DevExpress.XtraEditors.ComboBoxEdit()
        lblType = New DevExpress.XtraEditors.LabelControl()
        txtName = New DevExpress.XtraEditors.TextEdit()
        lblName = New DevExpress.XtraEditors.LabelControl()
        gridconHolidays = New DevExpress.XtraGrid.GridControl()
        gridviewHolidays = New DevExpress.XtraGrid.Views.Grid.GridView()
        colName = New DevExpress.XtraGrid.Columns.GridColumn()
        colType = New DevExpress.XtraGrid.Columns.GridColumn()
        colRecurring = New DevExpress.XtraGrid.Columns.GridColumn()
        colWhen = New DevExpress.XtraGrid.Columns.GridColumn()
        colActive = New DevExpress.XtraGrid.Columns.GridColumn()
        CType(PanelControl1, ComponentModel.ISupportInitialize).BeginInit()
        PanelControl1.SuspendLayout()
        CType(grpDetails, ComponentModel.ISupportInitialize).BeginInit()
        grpDetails.SuspendLayout()
        CType(chkActive.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtDate.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkRecurring.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(cboType.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(txtName.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridconHolidays, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewHolidays, ComponentModel.ISupportInitialize).BeginInit()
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
        PanelControl1.Size = New Size(948, 70)
        PanelControl1.TabIndex = 0
        '
        ' lblTabPageTitle
        '
        lblTabPageTitle.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left
        lblTabPageTitle.Appearance.Font = New Font("Segoe UI", 15.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblTabPageTitle.Appearance.Options.UseFont = True
        lblTabPageTitle.Location = New Point(8, 17)
        lblTabPageTitle.Name = "lblTabPageTitle"
        lblTabPageTitle.Size = New Size(100, 28)
        lblTabPageTitle.TabIndex = 1
        lblTabPageTitle.Text = "HOLIDAYS"
        '
        ' wbpMainCommands
        '
        ' Index: 0=sep 1=New 2=Edit 3=Delete 4=sep 5=Refresh 6=sep
        '
        wbpMainCommands.ButtonInterval = 15
        imgNew.Image = My.Resources.Resources.icon_add_property_24_png
        imgEdit.Image = My.Resources.Resources.icon_edit_property_24
        imgDelete.Image = My.Resources.Resources.icon_delete_24
        imgRefresh.Image = My.Resources.Resources.icon_refresh_24
        wbpMainCommands.Buttons.AddRange(New DevExpress.XtraEditors.ButtonPanel.IBaseButton() {
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator(),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" New", True, imgNew, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Add a holiday", -1, True, Nothing, True, False, True, "New", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Edit", True, imgEdit, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Edit selected", -1, True, Nothing, True, False, True, "Edit", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Delete", True, imgDelete, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Delete selected (Admin) - or untick Active", -1, True, Nothing, True, False, True, "Delete", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator(),
            New DevExpress.XtraBars.Docking2010.WindowsUIButton(" Refresh", True, imgRefresh, DevExpress.XtraBars.Docking2010.ButtonStyle.PushButton, "Reload from Database", -1, True, Nothing, True, False, True, "Refresh", -1, False),
            New DevExpress.XtraBars.Docking2010.WindowsUISeparator()})
        wbpMainCommands.ContentAlignment = ContentAlignment.MiddleRight
        wbpMainCommands.Dock = DockStyle.Right
        wbpMainCommands.Font = New Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        wbpMainCommands.Location = New Point(470, 4)
        wbpMainCommands.Margin = New Padding(1)
        wbpMainCommands.Name = "wbpMainCommands"
        wbpMainCommands.Size = New Size(473, 62)
        wbpMainCommands.TabIndex = 0
        wbpMainCommands.Text = "Commands"
        '
        ' grpDetails
        '
        grpDetails.AppearanceCaption.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        grpDetails.AppearanceCaption.Options.UseFont = True
        grpDetails.Controls.Add(lblHint)
        grpDetails.Controls.Add(chkActive)
        grpDetails.Controls.Add(dtDate)
        grpDetails.Controls.Add(lblDate)
        grpDetails.Controls.Add(chkRecurring)
        grpDetails.Controls.Add(cboType)
        grpDetails.Controls.Add(lblType)
        grpDetails.Controls.Add(txtName)
        grpDetails.Controls.Add(lblName)
        grpDetails.Dock = DockStyle.Top
        grpDetails.Location = New Point(4, 74)
        grpDetails.Name = "grpDetails"
        grpDetails.Size = New Size(948, 116)
        grpDetails.TabIndex = 1
        grpDetails.Text = " DETAILS"
        '
        ' lblName
        '
        lblName.Location = New Point(24, 32)
        lblName.Name = "lblName"
        lblName.Size = New Size(27, 13)
        lblName.TabIndex = 0
        lblName.Text = "Name"
        '
        ' txtName
        '
        txtName.Location = New Point(24, 50)
        txtName.Name = "txtName"
        txtName.Properties.MaxLength = 100
        txtName.Properties.NullValuePrompt = "e.g. Christmas Day"
        txtName.Size = New Size(260, 20)
        txtName.TabIndex = 1
        '
        ' lblType
        '
        lblType.Location = New Point(300, 32)
        lblType.Name = "lblType"
        lblType.Size = New Size(24, 13)
        lblType.TabIndex = 2
        lblType.Text = "Type"
        '
        ' cboType
        '
        cboType.Location = New Point(300, 50)
        cboType.Name = "cboType"
        cboType.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboType.Size = New Size(110, 20)
        cboType.TabIndex = 3
        '
        ' chkRecurring
        '
        chkRecurring.Location = New Point(424, 50)
        chkRecurring.Name = "chkRecurring"
        chkRecurring.Properties.Caption = "Every year (recurring)"
        chkRecurring.Size = New Size(150, 20)
        chkRecurring.TabIndex = 4
        '
        ' lblDate
        '
        lblDate.Location = New Point(584, 32)
        lblDate.Name = "lblDate"
        lblDate.Size = New Size(140, 13)
        lblDate.TabIndex = 5
        lblDate.Text = "Date"
        '
        ' dtDate
        '
        dtDate.EditValue = Nothing
        dtDate.Location = New Point(584, 50)
        dtDate.Name = "dtDate"
        dtDate.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtDate.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtDate.Size = New Size(140, 20)
        dtDate.TabIndex = 6
        '
        ' chkActive
        '
        chkActive.Location = New Point(740, 50)
        chkActive.Name = "chkActive"
        chkActive.Properties.Caption = "Active"
        chkActive.Size = New Size(80, 20)
        chkActive.TabIndex = 7
        '
        ' lblHint
        '
        lblHint.Appearance.ForeColor = Color.DimGray
        lblHint.Appearance.Options.UseForeColor = True
        lblHint.Location = New Point(24, 84)
        lblHint.Name = "lblHint"
        lblHint.Size = New Size(700, 13)
        lblHint.TabIndex = 8
        lblHint.Text = "Holidays here are NOT counted as leave days (auto-unchecked in a Leave Application). Moving dates (Holy Week, National Heroes Day, Eid, Nov 2, Dec 24...) = one-time, add every year."
        '
        ' gridconHolidays
        '
        gridconHolidays.Dock = DockStyle.Fill
        gridconHolidays.Location = New Point(4, 190)
        gridconHolidays.MainView = gridviewHolidays
        gridconHolidays.Name = "gridconHolidays"
        gridconHolidays.Size = New Size(948, 340)
        gridconHolidays.TabIndex = 2
        gridconHolidays.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridviewHolidays})
        '
        ' gridviewHolidays
        '
        gridviewHolidays.Columns.AddRange(New DevExpress.XtraGrid.Columns.GridColumn() {colName, colType, colRecurring, colWhen, colActive})
        gridviewHolidays.GridControl = gridconHolidays
        gridviewHolidays.Name = "gridviewHolidays"
        gridviewHolidays.OptionsView.ShowGroupPanel = False
        '
        ' colName
        '
        colName.Caption = "Name"
        colName.FieldName = "HolidayName"
        colName.Name = "colName"
        colName.Visible = True
        colName.VisibleIndex = 0
        colName.Width = 280
        '
        ' colType
        '
        colType.Caption = "Type"
        colType.FieldName = "HolidayType"
        colType.Name = "colType"
        colType.Visible = True
        colType.VisibleIndex = 1
        colType.Width = 90
        '
        ' colRecurring
        '
        colRecurring.Caption = "Every year"
        colRecurring.FieldName = "IsRecurring"
        colRecurring.Name = "colRecurring"
        colRecurring.Visible = True
        colRecurring.VisibleIndex = 2
        colRecurring.Width = 80
        '
        ' colWhen
        '
        colWhen.Caption = "When"
        colWhen.FieldName = "WhenDisplay"
        colWhen.Name = "colWhen"
        colWhen.Visible = True
        colWhen.VisibleIndex = 3
        colWhen.Width = 130
        '
        ' colActive
        '
        colActive.Caption = "Active"
        colActive.FieldName = "IsActive"
        colActive.Name = "colActive"
        colActive.Visible = True
        colActive.VisibleIndex = 4
        colActive.Width = 70
        '
        ' ucLeaveHoliday
        '
        Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        Appearance.Options.UseFont = True
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        Controls.Add(gridconHolidays)
        Controls.Add(grpDetails)
        Controls.Add(PanelControl1)
        Name = "ucLeaveHoliday"
        Padding = New Padding(4)
        Size = New Size(956, 534)
        CType(PanelControl1, ComponentModel.ISupportInitialize).EndInit()
        PanelControl1.ResumeLayout(False)
        PanelControl1.PerformLayout()
        CType(grpDetails, ComponentModel.ISupportInitialize).EndInit()
        grpDetails.ResumeLayout(False)
        grpDetails.PerformLayout()
        CType(chkActive.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtDate.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtDate.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkRecurring.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(cboType.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(txtName.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridconHolidays, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewHolidays, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
    End Sub

    Friend WithEvents PanelControl1 As DevExpress.XtraEditors.PanelControl
    Friend WithEvents lblTabPageTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents wbpMainCommands As DevExpress.XtraBars.Docking2010.WindowsUIButtonPanel
    Friend WithEvents grpDetails As DevExpress.XtraEditors.GroupControl
    Friend WithEvents lblHint As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkActive As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents dtDate As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblDate As DevExpress.XtraEditors.LabelControl
    Friend WithEvents chkRecurring As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents cboType As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents lblType As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtName As DevExpress.XtraEditors.TextEdit
    Friend WithEvents lblName As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridconHolidays As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewHolidays As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents colName As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents colType As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents colRecurring As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents colWhen As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents colActive As DevExpress.XtraGrid.Columns.GridColumn

End Class
