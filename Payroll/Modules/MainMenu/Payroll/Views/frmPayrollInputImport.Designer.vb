<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmPayrollInputImport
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
        lblCutoff = New DevExpress.XtraEditors.LabelControl()
        lblFile = New DevExpress.XtraEditors.LabelControl()
        txtFile = New DevExpress.XtraEditors.TextEdit()
        btnBrowse = New DevExpress.XtraEditors.SimpleButton()
        btnValidate = New DevExpress.XtraEditors.SimpleButton()
        chkOnlyNonBlank = New DevExpress.XtraEditors.CheckEdit()
        chkZeroSkipsFix = New DevExpress.XtraEditors.CheckEdit()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        memoNotes = New DevExpress.XtraEditors.MemoEdit()
        gridPreview = New DevExpress.XtraGrid.GridControl()
        gridviewPreview = New DevExpress.XtraGrid.Views.Grid.GridView()
        btnImport = New DevExpress.XtraEditors.SimpleButton()
        btnClose = New DevExpress.XtraEditors.SimpleButton()
        CType(txtFile.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(chkOnlyNonBlank.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(chkZeroSkipsFix.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(memoNotes.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gridPreview, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewPreview, System.ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblTitle
        '
        lblTitle.Appearance.Font = New System.Drawing.Font("Segoe UI", 13.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        lblTitle.Appearance.Options.UseFont = True
        lblTitle.Location = New System.Drawing.Point(16, 14)
        lblTitle.Name = "lblTitle"
        lblTitle.Size = New System.Drawing.Size(290, 25)
        lblTitle.TabIndex = 0
        lblTitle.Text = "Import Payroll Inputs from Excel"
        '
        ' lblCutoff
        '
        lblCutoff.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        lblCutoff.Appearance.ForeColor = System.Drawing.Color.SeaGreen
        lblCutoff.Appearance.Options.UseFont = True
        lblCutoff.Appearance.Options.UseForeColor = True
        lblCutoff.Location = New System.Drawing.Point(330, 19)
        lblCutoff.Name = "lblCutoff"
        lblCutoff.Size = New System.Drawing.Size(45, 17)
        lblCutoff.TabIndex = 1
        lblCutoff.Text = "Cutoff:"
        '
        ' lblFile
        '
        lblFile.Location = New System.Drawing.Point(16, 56)
        lblFile.Name = "lblFile"
        lblFile.Size = New System.Drawing.Size(20, 13)
        lblFile.TabIndex = 2
        lblFile.Text = "File:"
        '
        ' txtFile
        '
        txtFile.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        txtFile.Location = New System.Drawing.Point(56, 52)
        txtFile.Name = "txtFile"
        txtFile.Properties.NullValuePrompt = "Choose the filled-in template (.xlsx) or the old uploader (.xlsm)"
        txtFile.Properties.ReadOnly = True
        txtFile.Size = New System.Drawing.Size(800, 20)
        txtFile.TabIndex = 3
        '
        ' btnBrowse
        '
        btnBrowse.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        btnBrowse.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnBrowse.ImageOptions.SvgImage = My.Resources.Resources.btn_folder
        btnBrowse.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnBrowse.Location = New System.Drawing.Point(864, 50)
        btnBrowse.Name = "btnBrowse"
        btnBrowse.Size = New System.Drawing.Size(100, 24)
        btnBrowse.TabIndex = 4
        btnBrowse.Text = "Browse..."
        '
        ' btnValidate
        '
        btnValidate.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right
        btnValidate.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnValidate.ImageOptions.SvgImage = My.Resources.Resources.btn_validate
        btnValidate.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnValidate.Location = New System.Drawing.Point(972, 50)
        btnValidate.Name = "btnValidate"
        btnValidate.Size = New System.Drawing.Size(112, 24)
        btnValidate.TabIndex = 5
        btnValidate.Text = "Validate again"
        '
        ' chkOnlyNonBlank
        '
        chkOnlyNonBlank.Location = New System.Drawing.Point(14, 84)
        chkOnlyNonBlank.Name = "chkOnlyNonBlank"
        chkOnlyNonBlank.Properties.Caption = "Only update cells that have a value (blank / 0 = keep the current input)"
        chkOnlyNonBlank.Size = New System.Drawing.Size(420, 20)
        chkOnlyNonBlank.TabIndex = 6
        '
        ' chkZeroSkipsFix
        '
        chkZeroSkipsFix.Location = New System.Drawing.Point(450, 84)
        chkZeroSkipsFix.Name = "chkZeroSkipsFix"
        chkZeroSkipsFix.Properties.Caption = "0 in a cell with a Fix Transaction = do NOT give the Fix this cutoff"
        chkZeroSkipsFix.Size = New System.Drawing.Size(420, 20)
        chkZeroSkipsFix.TabIndex = 7
        '
        ' lblSummary
        '
        lblSummary.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        lblSummary.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        lblSummary.Appearance.Options.UseFont = True
        lblSummary.Appearance.Options.UseTextOptions = True
        lblSummary.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblSummary.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblSummary.Location = New System.Drawing.Point(16, 112)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New System.Drawing.Size(1068, 36)
        lblSummary.TabIndex = 8
        lblSummary.Text = "Choose a file to see the preview."
        '
        ' memoNotes
        '
        memoNotes.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        memoNotes.Location = New System.Drawing.Point(16, 152)
        memoNotes.Name = "memoNotes"
        memoNotes.Properties.ReadOnly = True
        memoNotes.Properties.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
        memoNotes.Size = New System.Drawing.Size(1068, 62)
        memoNotes.TabIndex = 9
        '
        ' gridPreview
        '
        gridPreview.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        gridPreview.Location = New System.Drawing.Point(16, 222)
        gridPreview.MainView = gridviewPreview
        gridPreview.Name = "gridPreview"
        gridPreview.Size = New System.Drawing.Size(1068, 348)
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
        btnImport.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
        btnImport.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
        btnImport.Appearance.Options.UseFont = True
        btnImport.Enabled = False
        btnImport.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnImport.ImageOptions.SvgImage = My.Resources.Resources.btn_excel_import
        btnImport.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnImport.Location = New System.Drawing.Point(876, 582)
        btnImport.Name = "btnImport"
        btnImport.Size = New System.Drawing.Size(100, 28)
        btnImport.TabIndex = 11
        btnImport.Text = "Import"
        '
        ' btnClose
        '
        btnClose.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
        btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
        btnClose.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnClose.ImageOptions.SvgImage = My.Resources.Resources.btn_close
        btnClose.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnClose.Location = New System.Drawing.Point(984, 582)
        btnClose.Name = "btnClose"
        btnClose.Size = New System.Drawing.Size(100, 28)
        btnClose.TabIndex = 12
        btnClose.Text = "Close"
        '
        ' frmPayrollInputImport
        '
        AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        CancelButton = btnClose
        ClientSize = New System.Drawing.Size(1100, 624)
        Controls.Add(btnClose)
        Controls.Add(btnImport)
        Controls.Add(gridPreview)
        Controls.Add(memoNotes)
        Controls.Add(lblSummary)
        Controls.Add(chkZeroSkipsFix)
        Controls.Add(chkOnlyNonBlank)
        Controls.Add(btnValidate)
        Controls.Add(btnBrowse)
        Controls.Add(txtFile)
        Controls.Add(lblFile)
        Controls.Add(lblCutoff)
        Controls.Add(lblTitle)
        MinimizeBox = False
        MinimumSize = New System.Drawing.Size(1000, 500)
        Name = "frmPayrollInputImport"
        ShowInTaskbar = False
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Text = "Import Payroll Inputs"
        CType(txtFile.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(chkOnlyNonBlank.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(chkZeroSkipsFix.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(memoNotes.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gridPreview, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewPreview, System.ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblCutoff As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblFile As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtFile As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnBrowse As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnValidate As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents chkOnlyNonBlank As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents chkZeroSkipsFix As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents memoNotes As DevExpress.XtraEditors.MemoEdit
    Friend WithEvents gridPreview As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewPreview As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btnImport As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnClose As DevExpress.XtraEditors.SimpleButton

End Class
