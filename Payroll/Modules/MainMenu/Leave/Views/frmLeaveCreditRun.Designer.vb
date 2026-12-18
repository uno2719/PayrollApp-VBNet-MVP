<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmLeaveCreditRun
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
        lblYear = New DevExpress.XtraEditors.LabelControl()
        spnYear = New DevExpress.XtraEditors.SpinEdit()
        lblAsOf = New DevExpress.XtraEditors.LabelControl()
        dtAsOf = New DevExpress.XtraEditors.DateEdit()
        btnPreview = New DevExpress.XtraEditors.SimpleButton()
        chkShowAll = New DevExpress.XtraEditors.CheckEdit()
        lblSummary = New DevExpress.XtraEditors.LabelControl()
        gridconPreview = New DevExpress.XtraGrid.GridControl()
        gridviewPreview = New DevExpress.XtraGrid.Views.Grid.GridView()
        lblNote = New DevExpress.XtraEditors.LabelControl()
        btnPost = New DevExpress.XtraEditors.SimpleButton()
        btnCancel = New DevExpress.XtraEditors.SimpleButton()
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtAsOf.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(dtAsOf.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).BeginInit()
        CType(chkShowAll.Properties, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridconPreview, ComponentModel.ISupportInitialize).BeginInit()
        CType(gridviewPreview, ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblYear
        '
        lblYear.Location = New Point(14, 17)
        lblYear.Name = "lblYear"
        lblYear.Size = New Size(26, 13)
        lblYear.TabIndex = 0
        lblYear.Text = "Year:"
        '
        ' spnYear
        '
        spnYear.EditValue = New Decimal(New Integer() {2027, 0, 0, 0})
        spnYear.Location = New Point(50, 14)
        spnYear.Name = "spnYear"
        spnYear.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        spnYear.Properties.IsFloatValue = False
        spnYear.Properties.DisplayFormat.FormatString = "0"
        spnYear.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnYear.Properties.EditFormat.FormatString = "0"
        spnYear.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        spnYear.Properties.MaxValue = New Decimal(New Integer() {2100, 0, 0, 0})
        spnYear.Properties.MinValue = New Decimal(New Integer() {2020, 0, 0, 0})
        spnYear.Size = New Size(75, 20)
        spnYear.TabIndex = 1
        '
        ' lblAsOf
        '
        lblAsOf.Location = New Point(145, 17)
        lblAsOf.Name = "lblAsOf"
        lblAsOf.Size = New Size(132, 13)
        lblAsOf.TabIndex = 2
        lblAsOf.Text = "Include regularized up to:"
        '
        ' dtAsOf
        '
        dtAsOf.EditValue = Nothing
        dtAsOf.Location = New Point(285, 14)
        dtAsOf.Name = "dtAsOf"
        dtAsOf.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtAsOf.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dtAsOf.Size = New Size(105, 20)
        dtAsOf.TabIndex = 3
        '
        ' btnPreview
        '
        btnPreview.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnPreview.ImageOptions.SvgImage = My.Resources.Resources.btn_refresh
        btnPreview.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnPreview.Location = New Point(404, 10)
        btnPreview.Name = "btnPreview"
        btnPreview.Size = New Size(96, 28)
        btnPreview.TabIndex = 4
        btnPreview.Text = "Preview"
        '
        ' chkShowAll
        '
        chkShowAll.Location = New Point(516, 15)
        chkShowAll.Name = "chkShowAll"
        chkShowAll.Properties.Caption = "Show already credited / skipped"
        chkShowAll.Size = New Size(220, 20)
        chkShowAll.TabIndex = 5
        '
        ' lblSummary
        '
        lblSummary.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        lblSummary.Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblSummary.Appearance.Options.UseFont = True
        lblSummary.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblSummary.Location = New Point(14, 48)
        lblSummary.Name = "lblSummary"
        lblSummary.Size = New Size(972, 18)
        lblSummary.TabIndex = 6
        lblSummary.Text = "-"
        '
        ' gridconPreview
        '
        gridconPreview.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        gridconPreview.Location = New Point(14, 72)
        gridconPreview.MainView = gridviewPreview
        gridconPreview.Name = "gridconPreview"
        gridconPreview.Size = New Size(972, 410)
        gridconPreview.TabIndex = 7
        gridconPreview.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gridviewPreview})
        '
        ' gridviewPreview
        '
        gridviewPreview.GridControl = gridconPreview
        gridviewPreview.Name = "gridviewPreview"
        gridviewPreview.OptionsView.ShowGroupPanel = False
        '
        ' lblNote
        '
        lblNote.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        lblNote.Appearance.ForeColor = Color.DimGray
        lblNote.Appearance.Options.UseForeColor = True
        lblNote.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lblNote.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        lblNote.Location = New Point(14, 490)
        lblNote.Name = "lblNote"
        lblNote.Size = New Size(700, 40)
        lblNote.TabIndex = 8
        lblNote.Text = "Regular on or before Jan 1 = full credit (dated Jan 1). Regularized later in the year = prorated for the remaining months. Safe to run again any time: employees who already have this year's credit are not posted twice, so run it again after someone is regularized."
        '
        ' btnPost
        '
        btnPost.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnPost.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnPost.ImageOptions.SvgImage = My.Resources.Resources.btn_post
        btnPost.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnPost.Location = New Point(776, 494)
        btnPost.Name = "btnPost"
        btnPost.Size = New Size(110, 30)
        btnPost.TabIndex = 9
        btnPost.Text = "Post"
        '
        ' btnCancel
        '
        btnCancel.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        btnCancel.DialogResult = DialogResult.Cancel
        btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
        btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnCancel.Location = New Point(892, 494)
        btnCancel.Name = "btnCancel"
        btnCancel.Size = New Size(94, 30)
        btnCancel.TabIndex = 10
        btnCancel.Text = "Close"
        '
        ' frmLeaveCreditRun
        '
        AutoScaleDimensions = New SizeF(6.0F, 13.0F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancel
        ClientSize = New Size(1000, 536)
        Controls.Add(btnCancel)
        Controls.Add(btnPost)
        Controls.Add(lblNote)
        Controls.Add(gridconPreview)
        Controls.Add(lblSummary)
        Controls.Add(chkShowAll)
        Controls.Add(btnPreview)
        Controls.Add(dtAsOf)
        Controls.Add(lblAsOf)
        Controls.Add(spnYear)
        Controls.Add(lblYear)
        MinimizeBox = False
        MinimumSize = New Size(800, 420)
        Name = "frmLeaveCreditRun"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Year Credit (Leave)"
        CType(spnYear.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtAsOf.Properties.CalendarTimeProperties, ComponentModel.ISupportInitialize).EndInit()
        CType(dtAsOf.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(chkShowAll.Properties, ComponentModel.ISupportInitialize).EndInit()
        CType(gridconPreview, ComponentModel.ISupportInitialize).EndInit()
        CType(gridviewPreview, ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()

    End Sub

    Friend WithEvents lblYear As DevExpress.XtraEditors.LabelControl
    Friend WithEvents spnYear As DevExpress.XtraEditors.SpinEdit
    Friend WithEvents lblAsOf As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dtAsOf As DevExpress.XtraEditors.DateEdit
    Friend WithEvents btnPreview As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents chkShowAll As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblSummary As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridconPreview As DevExpress.XtraGrid.GridControl
    Friend WithEvents gridviewPreview As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents lblNote As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btnPost As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

End Class
