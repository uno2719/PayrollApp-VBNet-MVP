Namespace PayrollProcessing.Views

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class frmPostVarianceReview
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
            memoSummary = New DevExpress.XtraEditors.MemoEdit()
            gridItems = New DevExpress.XtraGrid.GridControl()
            gvItems = New DevExpress.XtraGrid.Views.Grid.GridView()
            chkReviewed = New DevExpress.XtraEditors.CheckEdit()
            btnCopy = New DevExpress.XtraEditors.SimpleButton()
            btnContinue = New DevExpress.XtraEditors.SimpleButton()
            btnCancel = New DevExpress.XtraEditors.SimpleButton()
            CType(memoSummary.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(gridItems, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(gvItems, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(chkReviewed.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
            SuspendLayout()
            '
            ' lblTitle
            '
            lblTitle.Appearance.Font = New System.Drawing.Font("Segoe UI", 13.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
            lblTitle.Appearance.Options.UseFont = True
            lblTitle.Location = New System.Drawing.Point(16, 14)
            lblTitle.Name = "lblTitle"
            lblTitle.Size = New System.Drawing.Size(330, 25)
            lblTitle.TabIndex = 0
            lblTitle.Text = "Review before posting: big changes"
            '
            ' memoSummary
            '
            memoSummary.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
            memoSummary.Location = New System.Drawing.Point(16, 48)
            memoSummary.Name = "memoSummary"
            memoSummary.Properties.ReadOnly = True
            memoSummary.Properties.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            memoSummary.Size = New System.Drawing.Size(868, 96)
            memoSummary.TabIndex = 1
            '
            ' gridItems
            '
            gridItems.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
            gridItems.Location = New System.Drawing.Point(16, 152)
            gridItems.MainView = gvItems
            gridItems.Name = "gridItems"
            gridItems.Size = New System.Drawing.Size(868, 330)
            gridItems.TabIndex = 2
            gridItems.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gvItems})
            '
            ' gvItems
            '
            gvItems.GridControl = gridItems
            gvItems.Name = "gvItems"
            gvItems.OptionsBehavior.Editable = False
            gvItems.OptionsSelection.MultiSelect = True
            gvItems.OptionsView.ShowGroupPanel = False
            '
            ' chkReviewed
            '
            chkReviewed.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left
            chkReviewed.Location = New System.Drawing.Point(16, 494)
            chkReviewed.Name = "chkReviewed"
            chkReviewed.Properties.Caption = "I reviewed these employees and want to continue to Post"
            chkReviewed.Size = New System.Drawing.Size(420, 20)
            chkReviewed.TabIndex = 3
            '
            ' btnCopy
            '
            btnCopy.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
            btnCopy.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
            btnCopy.ImageOptions.SvgImage = My.Resources.Resources.btn_copy
            btnCopy.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
            btnCopy.Location = New System.Drawing.Point(522, 524)
            btnCopy.Name = "btnCopy"
            btnCopy.Size = New System.Drawing.Size(110, 28)
            btnCopy.TabIndex = 4
            btnCopy.Text = "Copy list"
            '
            ' btnContinue
            '
            btnContinue.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
            btnContinue.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CByte(0))
            btnContinue.Appearance.Options.UseFont = True
            btnContinue.Enabled = False
            btnContinue.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
            btnContinue.ImageOptions.SvgImage = My.Resources.Resources.btn_post
            btnContinue.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
            btnContinue.Location = New System.Drawing.Point(640, 524)
            btnContinue.Name = "btnContinue"
            btnContinue.Size = New System.Drawing.Size(136, 28)
            btnContinue.TabIndex = 5
            btnContinue.Text = "Continue to Post"
            '
            ' btnCancel
            '
            btnCancel.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right
            btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel
            btnCancel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
            btnCancel.ImageOptions.SvgImage = My.Resources.Resources.btn_cancel
            btnCancel.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
            btnCancel.Location = New System.Drawing.Point(784, 524)
            btnCancel.Name = "btnCancel"
            btnCancel.Size = New System.Drawing.Size(100, 28)
            btnCancel.TabIndex = 6
            btnCancel.Text = "Cancel"
            '
            ' frmPostVarianceReview
            '
            AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            CancelButton = btnCancel
            ClientSize = New System.Drawing.Size(900, 566)
            Controls.Add(btnCancel)
            Controls.Add(btnContinue)
            Controls.Add(btnCopy)
            Controls.Add(chkReviewed)
            Controls.Add(gridItems)
            Controls.Add(memoSummary)
            Controls.Add(lblTitle)
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.Sizable
            MaximizeBox = True
            MinimizeBox = False
            MinimumSize = New System.Drawing.Size(760, 480)
            Name = "frmPostVarianceReview"
            ShowInTaskbar = False
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Text = "PACSPORTS Payroll - Review before Post"
            CType(memoSummary.Properties, System.ComponentModel.ISupportInitialize).EndInit()
            CType(gridItems, System.ComponentModel.ISupportInitialize).EndInit()
            CType(gvItems, System.ComponentModel.ISupportInitialize).EndInit()
            CType(chkReviewed.Properties, System.ComponentModel.ISupportInitialize).EndInit()
            ResumeLayout(False)
            PerformLayout()
        End Sub

        Friend WithEvents lblTitle As DevExpress.XtraEditors.LabelControl
        Friend WithEvents memoSummary As DevExpress.XtraEditors.MemoEdit
        Friend WithEvents gridItems As DevExpress.XtraGrid.GridControl
        Friend WithEvents gvItems As DevExpress.XtraGrid.Views.Grid.GridView
        Friend WithEvents chkReviewed As DevExpress.XtraEditors.CheckEdit
        Friend WithEvents btnCopy As DevExpress.XtraEditors.SimpleButton
        Friend WithEvents btnContinue As DevExpress.XtraEditors.SimpleButton
        Friend WithEvents btnCancel As DevExpress.XtraEditors.SimpleButton

    End Class

End Namespace
