<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmEmployeeImport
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
        lblTitle = New DevExpress.XtraEditors.LabelControl()
        lblFile = New DevExpress.XtraEditors.LabelControl()
        txtFile = New DevExpress.XtraEditors.TextEdit()
        btnBrowse = New DevExpress.XtraEditors.SimpleButton()
        btnTemplate = New DevExpress.XtraEditors.SimpleButton()
        rgMode = New DevExpress.XtraEditors.RadioGroup()
        lblRegMonths = New DevExpress.XtraEditors.LabelControl()
        spnRegMonths = New DevExpress.XtraEditors.SpinEdit()
        lblMonths = New DevExpress.XtraEditors.LabelControl()
        btnValidate = New DevExpress.XtraEditors.SimpleButton()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        gridPreview = New DevExpress.XtraGrid.GridControl()
        gridviewPreview = New DevExpress.XtraGrid.Views.Grid.GridView()
        btnImport = New DevExpress.XtraEditors.SimpleButton()
        btnClose = New DevExpress.XtraEditors.SimpleButton()
        CType(txtFile.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(rgMode.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(spnRegMonths.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridPreview, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewPreview, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblTitle
        '
        lblTitle.Appearance.Font = New Font("Segoe UI", 13F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblTitle.Appearance.Options.UseFont = True
        lblTitle.Location = New Point(16, 14)
        lblTitle.Name = "lblTitle"
        lblTitle.Size = New Size(276, 25)
        lblTitle.TabIndex = 0
        lblTitle.Text = "Import Employees from Excel"
        '
        ' lblFile
        '
        lblFile.Location = New Point(16, 56)
        lblFile.Name = "lblFile"
        lblFile.Size = New Size(20, 13)
        lblFile.TabIndex = 1
        lblFile.Text = "File:"
        '
        ' txtFile
        '
        txtFile.Location = New Point(56, 52)
        txtFile.Name = "txtFile"
        txtFile.Properties.NullValuePrompt = "Choose the filled-in Employee Import template (.xlsx)"
        txtFile.Properties.ReadOnly = True
        txtFile.Size = New Size(660, 20)
        txtFile.TabIndex = 2
        '
        ' btnBrowse
        '
        btnBrowse.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnBrowse.ImageOptions.SvgImage = My.Resources.Resources.btn_folder
        btnBrowse.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnBrowse.Location = New Point(724, 50)
        btnBrowse.Name = "btnBrowse"
        btnBrowse.Size = New Size(100, 24)
        btnBrowse.TabIndex = 3
        btnBrowse.Text = "Browse..."
        '
        ' btnTemplate
        '
        btnTemplate.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnTemplate.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_template
        btnTemplate.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnTemplate.Location = New Point(832, 50)
        btnTemplate.Name = "btnTemplate"
        btnTemplate.Size = New Size(150, 24)
        btnTemplate.TabIndex = 4
        btnTemplate.Text = "Download template"
        '
        ' rgMode
        '
        rgMode.Location = New Point(16, 84)
        rgMode.Name = "rgMode"
        rgMode.Properties.Columns = 2
        rgMode.Properties.Items.AddRange(New DevExpress.XtraEditors.Controls.RadioGroupItem() {New DevExpress.XtraEditors.Controls.RadioGroupItem(0, "Skip existing Employee No (default)"), New DevExpress.XtraEditors.Controls.RadioGroupItem(1, "Update existing Employee No")})
        rgMode.Size = New Size(420, 28)
        rgMode.TabIndex = 5
        '
        ' lblRegMonths
        '
        lblRegMonths.Location = New Point(452, 92)
        lblRegMonths.Name = "lblRegMonths"
        lblRegMonths.Size = New Size(270, 13)
        lblRegMonths.TabIndex = 6
        lblRegMonths.Text = "Regular without Date Regularization = Date Joined +"
        '
        ' spnRegMonths
        '
        spnRegMonths.EditValue = New Decimal(New Integer() {6, 0, 0, 0})
        spnRegMonths.Location = New Point(728, 88)
        spnRegMonths.Name = "spnRegMonths"
        spnRegMonths.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnRegMonths.Properties.IsFloatValue = False
        spnRegMonths.Properties.DisplayFormat.FormatString = "0"
        spnRegMonths.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnRegMonths.Properties.EditFormat.FormatString = "0"
        spnRegMonths.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnRegMonths.Properties.MaxValue = New Decimal(New Integer() {24, 0, 0, 0})
        spnRegMonths.Size = New Size(60, 20)
        spnRegMonths.TabIndex = 7
        '
        ' lblMonths
        '
        lblMonths.Location = New Point(794, 92)
        lblMonths.Name = "lblMonths"
        lblMonths.Size = New Size(36, 13)
        lblMonths.TabIndex = 8
        lblMonths.Text = "months"
        '
        ' btnValidate
        '
        btnValidate.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnValidate.ImageOptions.SvgImage = My.Resources.Resources.btn_validate
        btnValidate.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnValidate.Location = New Point(882, 86)
        btnValidate.Name = "btnValidate"
        btnValidate.Size = New Size(112, 24)
        btnValidate.TabIndex = 9
        btnValidate.Text = "Validate again"
        '
        ' lblSummary
        '
        lblSummary.Appearance.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblSummary.Appearance.Options.UseFont = True
        lblSummary.Location = New Point(16, 124)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(240, 17)
        lblSummary.TabIndex = 10
        lblSummary.Text = "Choose a file to see the preview."
        '
        ' gridPreview
        '
        gridPreview.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        gridPreview.Location = New Point(16, 150)
        gridPreview.MainView = gridviewPreview
        gridPreview.Name = "gridPreview"
        gridPreview.Size = New Size(1068, 420)
        gridPreview.TabIndex = 11
        gridPreview.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridviewPreview})
        '
        ' gridviewPreview
        '
        gridviewPreview.GridControl = gridPreview
        gridviewPreview.Name = "gridviewPreview"
        '
        ' btnImport
        '
        btnImport.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnImport.Appearance.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnImport.Appearance.Options.UseFont = True
        btnImport.Enabled = False
        btnImport.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnImport.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_import
        btnImport.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnImport.Location = New Point(876, 582)
        btnImport.Name = "btnImport"
        btnImport.Size = New Size(100, 28)
        btnImport.TabIndex = 12
        btnImport.Text = "Import"
        '
        ' btnClose
        '
        btnClose.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnClose.DialogResult = DialogResult.Cancel
        btnClose.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnClose.ImageOptions.SvgImage = My.Resources.Resources.btn_close
        btnClose.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnClose.Location = New Point(984, 582)
        btnClose.Name = "btnClose"
        btnClose.Size = New Size(100, 28)
        btnClose.TabIndex = 13
        btnClose.Text = "Close"
        '
        ' frmEmployeeImport
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnClose
        ClientSize = New Size(1100, 624)
        Controls.Add(btnClose)
        Controls.Add(btnImport)
        Controls.Add(gridPreview)
        Controls.Add(lblSummary)
        Controls.Add(btnValidate)
        Controls.Add(lblMonths)
        Controls.Add(spnRegMonths)
        Controls.Add(lblRegMonths)
        Controls.Add(rgMode)
        Controls.Add(btnTemplate)
        Controls.Add(btnBrowse)
        Controls.Add(txtFile)
        Controls.Add(lblFile)
        Controls.Add(lblTitle)
        MinimizeBox = False
        MinimumSize = New Size(1000, 500)
        Name = "frmEmployeeImport"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Import Employees"
        CType(txtFile.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(rgMode.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(spnRegMonths.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridPreview, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewPreview, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblFile As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtFile As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnBrowse As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnTemplate As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents rgMode As DevExpress.XtraEditors.RadioGroup
    Friend WithEvents lblRegMonths As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnRegMonths As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblMonths As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnValidate As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridPreview As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewPreview As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btnImport As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnClose As DevExpress.XtraEditors.SimpleButton

End Class
