<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucAuditLog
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
        lblFrom = New DevExpress.XtraEditors.LabelControl()
        dteFrom = New DevExpress.XtraEditors.DateEdit()
        lblTo = New DevExpress.XtraEditors.LabelControl()
        dteTo = New DevExpress.XtraEditors.DateEdit()
        lblModule = New DevExpress.XtraEditors.LabelControl()
        cboModule = New DevExpress.XtraEditors.ComboBoxEdit()
        txtSearch = New DevExpress.XtraEditors.TextEdit()
        btnSearch = New DevExpress.XtraEditors.SimpleButton()
        lblCount = New DevExpress.XtraEditors.LabelControl()
        gridLog = New DevExpress.XtraGrid.GridControl()
        gvLog = New DevExpress.XtraGrid.Views.Grid.GridView()
        memoDetails = New DevExpress.XtraEditors.MemoEdit()
        CType(dteFrom.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(dteFrom.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(dteTo.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(dteTo.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(cboModule.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(txtSearch.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gridLog, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(gvLog, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(memoDetails.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' lblFrom
        '
        lblFrom.Location = New System.Drawing.Point(12, 17)
        lblFrom.Name = "lblFrom"
        lblFrom.Size = New System.Drawing.Size(28, 13)
        lblFrom.TabIndex = 0
        lblFrom.Text = "From:"
        '
        ' dteFrom
        '
        dteFrom.EditValue = Nothing
        dteFrom.Location = New System.Drawing.Point(48, 14)
        dteFrom.Name = "dteFrom"
        dteFrom.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dteFrom.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dteFrom.Size = New System.Drawing.Size(110, 20)
        dteFrom.TabIndex = 1
        '
        ' lblTo
        '
        lblTo.Location = New System.Drawing.Point(170, 17)
        lblTo.Name = "lblTo"
        lblTo.Size = New System.Drawing.Size(16, 13)
        lblTo.TabIndex = 2
        lblTo.Text = "To:"
        '
        ' dteTo
        '
        dteTo.EditValue = Nothing
        dteTo.Location = New System.Drawing.Point(194, 14)
        dteTo.Name = "dteTo"
        dteTo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dteTo.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        dteTo.Size = New System.Drawing.Size(110, 20)
        dteTo.TabIndex = 3
        '
        ' lblModule
        '
        lblModule.Location = New System.Drawing.Point(318, 17)
        lblModule.Name = "lblModule"
        lblModule.Size = New System.Drawing.Size(38, 13)
        lblModule.TabIndex = 4
        lblModule.Text = "Module:"
        '
        ' cboModule
        '
        cboModule.Location = New System.Drawing.Point(364, 14)
        cboModule.Name = "cboModule"
        cboModule.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        cboModule.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        cboModule.Size = New System.Drawing.Size(120, 20)
        cboModule.TabIndex = 5
        '
        ' txtSearch
        '
        txtSearch.Location = New System.Drawing.Point(496, 14)
        txtSearch.Name = "txtSearch"
        txtSearch.Properties.NullValuePrompt = "Search user, record, summary, details..."
        txtSearch.Size = New System.Drawing.Size(240, 20)
        txtSearch.TabIndex = 6
        '
        ' btnSearch
        '
        btnSearch.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        btnSearch.ImageOptions.SvgImage = My.Resources.Resources.btn_search
        btnSearch.ImageOptions.SvgImageSize = New System.Drawing.Size(16, 16)
        btnSearch.Location = New System.Drawing.Point(746, 12)
        btnSearch.Name = "btnSearch"
        btnSearch.Size = New System.Drawing.Size(90, 24)
        btnSearch.TabIndex = 7
        btnSearch.Text = "Search"
        '
        ' lblCount
        '
        lblCount.Location = New System.Drawing.Point(848, 17)
        lblCount.Name = "lblCount"
        lblCount.Size = New System.Drawing.Size(40, 13)
        lblCount.TabIndex = 8
        lblCount.Text = "0 row(s)"
        '
        ' gridLog
        '
        gridLog.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        gridLog.Location = New System.Drawing.Point(12, 46)
        gridLog.MainView = gvLog
        gridLog.Name = "gridLog"
        gridLog.Size = New System.Drawing.Size(976, 380)
        gridLog.TabIndex = 9
        gridLog.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {gvLog})
        '
        ' gvLog
        '
        gvLog.GridControl = gridLog
        gvLog.Name = "gvLog"
        gvLog.OptionsBehavior.Editable = False
        gvLog.OptionsView.ShowGroupPanel = False
        gvLog.OptionsFind.AlwaysVisible = False
        '
        ' memoDetails
        '
        memoDetails.Anchor = System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        memoDetails.Location = New System.Drawing.Point(12, 434)
        memoDetails.Name = "memoDetails"
        memoDetails.Properties.Appearance.Font = New System.Drawing.Font("Consolas", 9.0F)
        memoDetails.Properties.Appearance.Options.UseFont = True
        memoDetails.Properties.ReadOnly = True
        memoDetails.Properties.ScrollBars = System.Windows.Forms.ScrollBars.Both
        memoDetails.Properties.WordWrap = False
        memoDetails.Size = New System.Drawing.Size(976, 154)
        memoDetails.TabIndex = 10
        '
        ' ucAuditLog
        '
        AutoScaleDimensions = New System.Drawing.SizeF(6.0F, 13.0F)
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Controls.Add(memoDetails)
        Controls.Add(gridLog)
        Controls.Add(lblCount)
        Controls.Add(btnSearch)
        Controls.Add(txtSearch)
        Controls.Add(cboModule)
        Controls.Add(lblModule)
        Controls.Add(dteTo)
        Controls.Add(lblTo)
        Controls.Add(dteFrom)
        Controls.Add(lblFrom)
        Name = "ucAuditLog"
        Size = New System.Drawing.Size(1000, 600)
        CType(dteFrom.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(dteFrom.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(dteTo.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(dteTo.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(cboModule.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(txtSearch.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gridLog, System.ComponentModel.ISupportInitialize).EndInit()
        CType(gvLog, System.ComponentModel.ISupportInitialize).EndInit()
        CType(memoDetails.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lblFrom As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dteFrom As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblTo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dteTo As DevExpress.XtraEditors.DateEdit
    Friend WithEvents lblModule As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cboModule As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents txtSearch As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btnSearch As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblCount As DevExpress.XtraEditors.LabelControl
    Friend WithEvents gridLog As DevExpress.XtraGrid.GridControl
    Friend WithEvents gvLog As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents memoDetails As DevExpress.XtraEditors.MemoEdit

End Class
