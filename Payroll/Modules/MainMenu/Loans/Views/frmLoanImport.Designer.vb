<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLoanImport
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
        btnValidate = New DevExpress.XtraEditors.SimpleButton()
        lblStart = New DevExpress.XtraEditors.LabelControl()
        dtStart = New DevExpress.XtraEditors.DateEdit()
        chkSkipExisting = New DevExpress.XtraEditors.CheckEdit()
        gridMapping = New DevExpress.XtraGrid.GridControl()
        gridviewMapping = New DevExpress.XtraGrid.Views.Grid.GridView()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        gridPreview = New DevExpress.XtraGrid.GridControl()
        gridviewPreview = New DevExpress.XtraGrid.Views.Grid.GridView()
        btnImport = New DevExpress.XtraEditors.SimpleButton()
        btnClose = New DevExpress.XtraEditors.SimpleButton()
        CType(txtFile.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtStart.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtStart.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkSkipExisting.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridMapping, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewMapping, ComponentModel.ISupportInitialize).BeginInit()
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
        lblTitle.Size = New Size(270, 25)
        lblTitle.TabIndex = 0
        lblTitle.Text = "Import Loan Balances from Excel"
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
        txtFile.Properties.NullValuePrompt = "Choose the loan balances file (.xlsx)"
        txtFile.Properties.ReadOnly = True
        txtFile.Location = New Point(130, 52)
        txtFile.Name = "txtFile"
        txtFile.Size = New Size(760, 20)
        txtFile.TabIndex = 2
        '
        ' btnBrowse
        '
        btnBrowse.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnBrowse.ImageOptions.SvgImage = My.Resources.Resources.btn_folder
        btnBrowse.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnBrowse.Location = New Point(898, 50)
        btnBrowse.Name = "btnBrowse"
        btnBrowse.Size = New Size(100, 24)
        btnBrowse.TabIndex = 3
        btnBrowse.Text = "Browse..."
        '
        ' btnValidate
        '
        btnValidate.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnValidate.ImageOptions.SvgImage = My.Resources.Resources.btn_validate
        btnValidate.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnValidate.Location = New Point(1006, 50)
        btnValidate.Name = "btnValidate"
        btnValidate.Size = New Size(110, 24)
        btnValidate.TabIndex = 4
        btnValidate.Text = "Validate again"
        '
        ' lblStart
        '
        lblStart.Location = New Point(16, 90)
        lblStart.Name = "lblStart"
        lblStart.Size = New Size(105, 13)
        lblStart.TabIndex = 5
        lblStart.Text = "First deduction date:"
        '
        ' dtStart
        '
        dtStart.EditValue = Nothing
        dtStart.Location = New Point(130, 86)
        dtStart.Name = "dtStart"
        dtStart.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtStart.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtStart.Properties.DisplayFormat.FormatString = "MM/dd/yyyy"
        dtStart.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtStart.Properties.EditFormat.FormatString = "MM/dd/yyyy"
        dtStart.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        dtStart.Size = New Size(120, 20)
        dtStart.TabIndex = 6
        '
        ' chkSkipExisting
        '
        chkSkipExisting.Properties.Caption = "Skip employees who already have an Active loan with the same Loan Code (otherwise it is an error)"
        chkSkipExisting.Location = New Point(268, 86)
        chkSkipExisting.Name = "chkSkipExisting"
        chkSkipExisting.Size = New Size(620, 20)
        chkSkipExisting.TabIndex = 7
        '
        ' gridMapping
        '
        gridMapping.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        gridMapping.MainView = gridviewMapping
        gridMapping.Location = New Point(16, 118)
        gridMapping.Name = "gridMapping"
        gridMapping.Size = New Size(1148, 190)
        gridMapping.TabIndex = 8
        gridMapping.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridviewMapping})
        '
        ' gridviewMapping
        '
        gridviewMapping.GridControl = gridMapping
        gridviewMapping.Name = "gridviewMapping"
        '
        ' lblSummary
        '
        lblSummary.Appearance.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblSummary.Appearance.Options.UseFont = True
        lblSummary.Location = New Point(16, 316)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(240, 34)
        lblSummary.TabIndex = 9
        lblSummary.Text = "Choose a file to see the preview."
        '
        ' gridPreview
        '
        gridPreview.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        gridPreview.MainView = gridviewPreview
        gridPreview.Location = New Point(16, 360)
        gridPreview.Name = "gridPreview"
        gridPreview.Size = New Size(1148, 300)
        gridPreview.TabIndex = 10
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
        btnImport.Location = New Point(956, 672)
        btnImport.Name = "btnImport"
        btnImport.Size = New Size(100, 28)
        btnImport.TabIndex = 11
        btnImport.Text = "Import"
        '
        ' btnClose
        '
        btnClose.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnClose.DialogResult = DialogResult.Cancel
        btnClose.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnClose.ImageOptions.SvgImage = My.Resources.Resources.btn_close
        btnClose.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnClose.Location = New Point(1064, 672)
        btnClose.Name = "btnClose"
        btnClose.Size = New Size(100, 28)
        btnClose.TabIndex = 12
        btnClose.Text = "Close"
        '
        ' frmLoanImport
        '
        AutoScaleDimensions = New SizeF(6F, 13F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnClose
        ClientSize = New Size(1180, 714)
        Controls.Add(btnClose)
        Controls.Add(btnImport)
        Controls.Add(gridPreview)
        Controls.Add(lblSummary)
        Controls.Add(gridMapping)
        Controls.Add(chkSkipExisting)
        Controls.Add(dtStart)
        Controls.Add(lblStart)
        Controls.Add(btnValidate)
        Controls.Add(btnBrowse)
        Controls.Add(txtFile)
        Controls.Add(lblFile)
        Controls.Add(lblTitle)
        MinimizeBox = False
        MinimumSize = New Size(1000, 600)
        Name = "frmLoanImport"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Import Loans"
        CType(txtFile.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtStart.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtStart.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkSkipExisting.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridMapping, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewMapping, ComponentModel.ISupportInitialize).EndInit()
        CType(gridPreview, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewPreview, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblFile As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtFile As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnBrowse As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnValidate As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblStart As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtStart As DevExpress.XtraEditors.DateEdit
    Friend WithEvents chkSkipExisting As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents gridMapping As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewMapping As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridPreview As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewPreview As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btnImport As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnClose As DevExpress.XtraEditors.SimpleButton

End Class
