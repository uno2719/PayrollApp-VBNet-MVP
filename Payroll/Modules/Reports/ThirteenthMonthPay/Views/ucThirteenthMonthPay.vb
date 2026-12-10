Imports System.ComponentModel
Imports DevExpress.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Base
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.ThirteenthMonthPay.Presenters
Imports Payroll.ThirteenthMonthPay.Services
Imports Payroll.ThirteenthMonthPay.Views

''' <summary>
''' Reports > 13th Month Pay (D14). Compute -> i-edit (Include, Daily Estimate, Tax, Remarks) -> Save -> Post ->
''' bank file / payslips / register. Ang mga Jan-Dec na column ay nakatago maliban kung naka-check ang "Show Jan-Dec".
''' </summary>
Public Class ucThirteenthMonthPay
    Implements IThirteenthMonthPayView
    Implements IAsyncLoadable

    Private _presenter As ThirteenthMonthPayPresenter
    Private _release As ThirteenthMonthRelease
    Private _rows As New List(Of ThirteenthMonthPayRow)()
    Private _releases As New List(Of ThirteenthMonthRelease)()
    Private _loadingReleases As Boolean = False
    Private _busy As Boolean = False
    Private _columnsBuilt As Boolean = False

    Private Shared ReadOnly EditableFields As New HashSet(Of String) From {
        NameOf(ThirteenthMonthPayRow.IsIncluded), NameOf(ThirteenthMonthPayRow.DailyEstimateOverride),
        NameOf(ThirteenthMonthPayRow.TaxOverride), NameOf(ThirteenthMonthPayRow.Remarks)}

    Public Sub New()
        InitializeComponent()
    End Sub

    Public Sub SetPresenter(presenter As ThirteenthMonthPayPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Reports > 13th Month Pay"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "13th Month Pay"
        End Get
    End Property

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return ModuleCodes.Reports_13thMonth
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        BuildColumns()
        Await _presenter.LoadAsync()
        UpdateState()
    End Function

#Region "IThirteenthMonthPayView"

    Public Sub DisplayReleases(releases As List(Of ThirteenthMonthRelease), selectId As Integer) Implements IThirteenthMonthPayView.DisplayReleases
        _releases = If(releases, New List(Of ThirteenthMonthRelease)())
        Dim pick As Object = Nothing
        If selectId <> 0 AndAlso _releases.Any(Function(x) x.ReleaseId = selectId) Then
            pick = selectId
        ElseIf _releases.Count > 0 Then
            pick = _releases(0).ReleaseId
        End If
        _loadingReleases = True
        Try
            cboRelease.EditValue = Nothing
            cboRelease.Properties.DataSource = _releases
            cboRelease.Properties.DisplayMember = NameOf(ThirteenthMonthRelease.DisplayLabel)
            cboRelease.Properties.ValueMember = NameOf(ThirteenthMonthRelease.ReleaseId)
            cboRelease.Properties.Columns.Clear()
            cboRelease.Properties.Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo(NameOf(ThirteenthMonthRelease.DisplayLabel), "Release"))
            cboRelease.EditValue = pick
        Finally
            _loadingReleases = False
        End Try
    End Sub

    Public Function GetSelectedRelease() As ThirteenthMonthRelease Implements IThirteenthMonthPayView.GetSelectedRelease
        Dim value = cboRelease.EditValue
        If value Is Nothing OrElse value Is DBNull.Value Then Return Nothing
        Dim id = CInt(value)
        Return _releases.FirstOrDefault(Function(x) x.ReleaseId = id)
    End Function

    Public Sub DisplayRows(release As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthPayRow)) Implements IThirteenthMonthPayView.DisplayRows
        _release = release
        _rows = If(rows, New List(Of ThirteenthMonthPayRow)())
        gridView.BeginUpdate()
        Try
            BuildColumns()
            gridControl.DataSource = Nothing
            gridControl.DataSource = _rows
            ApplyColumnVisibility()
        Finally
            gridView.EndUpdate()
        End Try
        UpdateState()
    End Sub

    Public Sub CommitEdits() Implements IThirteenthMonthPayView.CommitEdits
        gridView.CloseEditor()
        gridView.UpdateCurrentRow()
    End Sub

    Public Sub RefreshRows() Implements IThirteenthMonthPayView.RefreshRows
        gridView.RefreshData()
        UpdateState()
    End Sub

    Public Sub SetBusy(isBusy As Boolean) Implements IThirteenthMonthPayView.SetBusy
        If isBusy = _busy Then Return
        _busy = isBusy
        If isBusy Then
            ShowLoading()
        Else
            HideLoading()
        End If
        UpdateState()
    End Sub

    Public Function AskSaveFile(title As String, defaultFileName As String, filter As String, defaultExt As String) As String Implements IThirteenthMonthPayView.AskSaveFile
        Using dlg As New SaveFileDialog With {
            .Title = title, .Filter = filter, .FileName = defaultFileName, .DefaultExt = defaultExt,
            .AddExtension = True, .OverwritePrompt = True}
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    Public Function AskOpenExcel(title As String) As String Implements IThirteenthMonthPayView.AskOpenExcel
        Using dlg As New OpenFileDialog With {.Title = title, .Filter = "Excel Files (*.xlsx)|*.xlsx", .CheckFileExists = True}
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    Public Function AskInput(prompt As String, title As String, defaultValue As String) As String Implements IThirteenthMonthPayView.AskInput
        Return XtraInputBox.Show(prompt, title, defaultValue)
    End Function

    Public Function AskConfirm(message As String, title As String, Optional defaultNo As Boolean = False) As Boolean Implements IThirteenthMonthPayView.AskConfirm
        Return XtraMessageBox.Show(FindForm(), message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                   If(defaultNo, MessageBoxDefaultButton.Button2, MessageBoxDefaultButton.Button1)) = DialogResult.Yes
    End Function

    Public Sub OpenFile(path As String) Implements IThirteenthMonthPayView.OpenFile
        Try
            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
        Catch ex As Exception
            DisplayValidationError("Could not open the file:" & Environment.NewLine & ex.Message)
        End Try
    End Sub

    Public Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String) Implements IThirteenthMonthPayView.ExportGridPdf
        Dim previous = Cursor.Current
        Cursor.Current = Cursors.WaitCursor
        Try
            GridPdfExport.Export(gridControl, path, companyName, title, subtitle)
        Finally
            Cursor.Current = previous
        End Try
    End Sub

    Public Function EditRelease(release As ThirteenthMonthRelease) As Boolean Implements IThirteenthMonthPayView.EditRelease
        Using frm As New frmThirteenthMonthRelease(release)
            Return frm.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

    Public Function EditSettings(settings As ThirteenthMonthSettings, bonuses As List(Of ThirteenthMonthBonusFlag)) As Boolean Implements IThirteenthMonthPayView.EditSettings
        Using frm As New frmThirteenthMonthSettings(settings, bonuses)
            Return frm.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

    Public Sub ShowPayslips(release As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthRow)) Implements IThirteenthMonthPayView.ShowPayslips
        Using frm = AppComposition.BuildThirteenthMonthPayslipDialog()
            frm.UseRelease(release.PayYear, release.PayDate, release.Title, rows)
            frm.ShowDialog(FindForm())
        End Using
    End Sub

    Public Sub DisplayInfo(message As String) Implements IThirteenthMonthPayView.ShowMessage
        XtraMessageBox.Show(FindForm(), message, "13th Month Pay", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements IThirteenthMonthPayView.ShowError
        XtraMessageBox.Show(FindForm(), message, "13th Month Pay", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

#End Region

#Region "Grid"

    Private Sub BuildColumns()
        If _columnsBuilt Then Return
        _columnsBuilt = True
        gridView.Columns.Clear()

        Dim chk As New RepositoryItemCheckEdit()
        AddHandler chk.EditValueChanged, Sub(s, e) gridView.PostEditor()
        gridControl.RepositoryItems.Add(chk)

        Dim index = 0
        For Each c In ThirteenthMonthPayExcel.Columns()
            Dim col = gridView.Columns.AddField(c.Field)
            col.Caption = c.Caption
            col.Width = c.Width
            col.Visible = True
            col.VisibleIndex = index
            index += 1
            col.AppearanceHeader.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
            col.OptionsColumn.AllowEdit = EditableFields.Contains(c.Field)
            If EditableFields.Contains(c.Field) Then
                col.AppearanceHeader.Font = New Font(col.AppearanceHeader.Font, FontStyle.Bold)
                col.AppearanceHeader.Options.UseFont = True
            End If

            Select Case c.Kind
                Case ThirteenthMonthColumnKind.Check
                    col.ColumnEdit = chk
                Case ThirteenthMonthColumnKind.DateValue
                    col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
                    col.DisplayFormat.FormatString = AppConstants.DisplayDateFormat
                Case ThirteenthMonthColumnKind.Number
                    col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                    col.DisplayFormat.FormatString = "0.##"
                Case ThirteenthMonthColumnKind.Money, ThirteenthMonthColumnKind.Month, ThirteenthMonthColumnKind.Compare
                    If c.Field <> ThirteenthMonthPayExcel.CompareField Then
                        col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                        col.DisplayFormat.FormatString = "#,##0.00;-#,##0.00;-"
                    End If
            End Select
            If ThirteenthMonthPayExcel.IsTotalled(c) Then col.Summary.Add(SummaryItemType.Custom, c.Field, "{0:#,##0.00}")
        Next

        Dim nameCol = gridView.Columns.ColumnByFieldName(NameOf(ThirteenthMonthPayRow.EmployeeName))
        nameCol.Summary.Add(SummaryItemType.Custom, NameOf(ThirteenthMonthPayRow.EmployeeName), "INCLUDED: {0}")
        For Each f In {NameOf(ThirteenthMonthPayRow.IsIncluded), NameOf(ThirteenthMonthPayRow.EmployeeNo), NameOf(ThirteenthMonthPayRow.EmployeeName)}
            gridView.Columns.ColumnByFieldName(f).Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
        Next
        Dim net = gridView.Columns.ColumnByFieldName(NameOf(ThirteenthMonthPayRow.NetPay))
        net.AppearanceCell.Font = New Font(net.AppearanceCell.Font, FontStyle.Bold)
        net.AppearanceCell.Options.UseFont = True
    End Sub

    ' Totals: mga kasama (Include) lang.
    Private Sub gridView_CustomSummaryCalculate(sender As Object, e As CustomSummaryEventArgs) Handles gridView.CustomSummaryCalculate
        If e.SummaryProcess <> CustomSummaryProcess.Finalize Then Return
        Dim item = TryCast(e.Item, DevExpress.XtraGrid.GridSummaryItem)
        If item Is Nothing Then Return
        If item.FieldName = NameOf(ThirteenthMonthPayRow.EmployeeName) Then
            e.TotalValue = _rows.Where(Function(x) x.IsIncluded).Count()
            Return
        End If
        Dim field = item.FieldName
        Dim c = ThirteenthMonthPayExcel.Columns().FirstOrDefault(Function(x) x.Field = field)
        If c Is Nothing Then Return
        Dim total As Decimal = 0D
        For Each row In _rows.Where(Function(x) x.IsIncluded)
            Dim v = c.Value.Invoke(row)
            If v IsNot Nothing Then total += CDec(v)
        Next
        e.TotalValue = total
    End Sub

    Private Sub ApplyColumnVisibility()
        Dim hasCompare = _rows.Any(Function(x) x.RefGross.HasValue)
        Dim index = 0
        For Each c In ThirteenthMonthPayExcel.Columns()
            Dim show = True
            If c.Kind = ThirteenthMonthColumnKind.Month Then show = chkMonths.Checked
            If c.Kind = ThirteenthMonthColumnKind.Compare Then show = hasCompare
            Dim col = gridView.Columns.ColumnByFieldName(c.Field)
            If col Is Nothing Then Continue For
            If show Then
                col.VisibleIndex = index
                index += 1
            Else
                col.Visible = False
            End If
        Next
    End Sub

    Private ReadOnly Property CanEditRows As Boolean
        Get
            Return _release IsNot Nothing AndAlso Not _release.IsPosted AndAlso HasEditAccess AndAlso Not _busy
        End Get
    End Property

    Private Sub gridView_ShowingEditor(sender As Object, e As CancelEventArgs) Handles gridView.ShowingEditor
        If Not CanEditRows Then e.Cancel = True
    End Sub

    Private Sub gridView_ValidatingEditor(sender As Object, e As DevExpress.XtraEditors.Controls.BaseContainerValidateEditorEventArgs) Handles gridView.ValidatingEditor
        Dim field = gridView.FocusedColumn?.FieldName
        If field <> NameOf(ThirteenthMonthPayRow.DailyEstimateOverride) AndAlso field <> NameOf(ThirteenthMonthPayRow.TaxOverride) Then Return
        Dim text = If(e.Value Is Nothing OrElse e.Value Is DBNull.Value, "", e.Value.ToString().Trim())
        If text.Length = 0 Then
            e.Value = Nothing      ' blangko = awtomatiko
            Return
        End If
        Dim d As Decimal
        If Not Decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, d) OrElse d < 0D Then
            e.Valid = False
            e.ErrorText = "Enter an amount (0 or more), or leave it blank to use the computed one."
        Else
            e.Value = Math.Round(d, 2, MidpointRounding.AwayFromZero)
        End If
    End Sub

    Private Sub gridView_CellValueChanged(sender As Object, e As CellValueChangedEventArgs) Handles gridView.CellValueChanged
        If e.Column Is Nothing OrElse Not EditableFields.Contains(e.Column.FieldName) Then Return
        Dim row = TryCast(gridView.GetRow(e.RowHandle), ThirteenthMonthPayRow)
        If row Is Nothing Then Return
        If e.Column.FieldName = NameOf(ThirteenthMonthPayRow.IsIncluded) Then row.IncludeOverride = row.IsIncluded
        _presenter.RowEdited(row)
        gridView.RefreshRow(e.RowHandle)
        gridView.UpdateSummary()
        UpdateState()
    End Sub

    Private Sub gridView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridView.RowCellStyle
        If e.Column Is Nothing OrElse e.RowHandle < 0 Then Return
        Dim row = TryCast(gridView.GetRow(e.RowHandle), ThirteenthMonthPayRow)
        If row Is Nothing Then Return
        If Not row.IsIncluded Then
            e.Appearance.ForeColor = Color.Gray
        ElseIf e.Column.FieldName = NameOf(ThirteenthMonthPayRow.StatusText) AndAlso row.HasWarning Then
            e.Appearance.ForeColor = Color.Firebrick
        ElseIf (e.Column.FieldName = ThirteenthMonthPayExcel.CompareField OrElse e.Column.FieldName = NameOf(ThirteenthMonthPayRow.RefDifference)) AndAlso row.RefGross.HasValue Then
            e.Appearance.ForeColor = If(row.CompareText = "Match", Color.SeaGreen, Color.Firebrick)
        End If
    End Sub

#End Region

#Region "Events"

    Private Async Sub cboRelease_EditValueChanged(sender As Object, e As EventArgs) Handles cboRelease.EditValueChanged
        If _loadingReleases Then Return
        Await RunAsync(Async Function()
                           If Not Await _presenter.ConfirmLeaveAsync() Then Return
                           Await _presenter.ShowSelectedAsync()
                       End Function)
    End Sub

    Private Async Sub btnNew_Click(sender As Object, e As EventArgs) Handles btnNew.Click
        Await RunAsync(Function() _presenter.NewReleaseAsync())
    End Sub

    Private Async Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        Await RunAsync(Function() _presenter.EditReleaseAsync())
    End Sub

    Private Async Sub btnDelete_Click(sender As Object, e As EventArgs) Handles btnDelete.Click
        Await RunAsync(Function() _presenter.DeleteReleaseAsync())
    End Sub

    Private Async Sub btnSettings_Click(sender As Object, e As EventArgs) Handles btnSettings.Click
        Await RunAsync(Function() _presenter.SettingsAsync())
    End Sub

    Private Async Sub btnCompute_Click(sender As Object, e As EventArgs) Handles btnCompute.Click
        Await RunAsync(Function() _presenter.ComputeAsync())
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        Await RunAsync(Function() _presenter.SaveAsync())
    End Sub

    Private Async Sub btnPost_Click(sender As Object, e As EventArgs) Handles btnPost.Click
        Await RunAsync(Function() _presenter.PostAsync())
    End Sub

    Private Sub btnResetRow_Click(sender As Object, e As EventArgs) Handles btnResetRow.Click
        CommitEdits()
        _presenter.ResetRow(TryCast(gridView.GetFocusedRow(), ThirteenthMonthPayRow))
    End Sub

    Private Async Sub btnOpeningTemplate_Click(sender As Object, e As EventArgs) Handles btnOpeningTemplate.Click
        Await RunAsync(Function() _presenter.OpeningTemplateAsync())
    End Sub

    Private Async Sub btnOpeningImport_Click(sender As Object, e As EventArgs) Handles btnOpeningImport.Click
        Await RunAsync(Function() _presenter.OpeningImportAsync())
    End Sub

    Private Async Sub btnCompare_Click(sender As Object, e As EventArgs) Handles btnCompare.Click
        Await RunAsync(Function() _presenter.CompareAsync())
    End Sub

    Private Async Sub btnBdoExcel_Click(sender As Object, e As EventArgs) Handles btnBdoExcel.Click
        Await RunAsync(Function() _presenter.ExportBankAsync(ExportFormat.BdoConverter))
    End Sub

    Private Async Sub btnBdoText_Click(sender As Object, e As EventArgs) Handles btnBdoText.Click
        Await RunAsync(Function() _presenter.ExportBankAsync(ExportFormat.BdoDirect))
    End Sub

    Private Async Sub btnOtherLists_Click(sender As Object, e As EventArgs) Handles btnOtherLists.Click
        Await RunAsync(Function() _presenter.ExportBankAsync(ExportFormat.OtherLists))
    End Sub

    Private Sub btnPayslips_Click(sender As Object, e As EventArgs) Handles btnPayslips.Click
        Try
            _presenter.ShowPayslips()
        Catch ex As Exception
            DisplayValidationError(ex.Message)
        End Try
    End Sub

    Private Async Sub btnRegister_Click(sender As Object, e As EventArgs) Handles btnRegister.Click
        Await RunAsync(Function() _presenter.ExportRegisterAsync())
    End Sub

    Private Async Sub btnPdf_Click(sender As Object, e As EventArgs) Handles btnPdf.Click
        Await RunAsync(Function() _presenter.ExportPdfAsync())
    End Sub

    Private Sub chkMonths_CheckedChanged(sender As Object, e As EventArgs) Handles chkMonths.CheckedChanged
        If Not _columnsBuilt Then Return
        gridView.BeginUpdate()
        Try
            ApplyColumnVisibility()
        Finally
            gridView.EndUpdate()
        End Try
    End Sub

    ' Huling sandigan: walang exception na makakalusot sa Async Sub.
    Private Async Function RunAsync(action As Func(Of Task)) As Task
        Try
            Await action()
        Catch ex As System.IO.IOException
            SetBusy(False)
            DisplayValidationError("Could not use the file. Is it open in another program? Close it and try again." & Environment.NewLine & ex.Message)
        Catch ex As Exception
            SetBusy(False)
            DisplayValidationError(ex.Message)
        End Try
        UpdateState()
    End Function

#End Region

    Private Sub UpdateState()
        Dim idle = Not _busy
        Dim edit = HasEditAccess AndAlso idle
        Dim hasRelease = _release IsNot Nothing
        Dim draft = hasRelease AndAlso Not _release.IsPosted
        Dim posted = hasRelease AndAlso _release.IsPosted
        Dim hasRows = _rows.Count > 0

        cboRelease.Enabled = idle
        btnNew.Enabled = edit
        btnSettings.Enabled = edit
        btnEdit.Enabled = edit AndAlso draft
        btnDelete.Enabled = edit AndAlso draft
        btnCompute.Enabled = edit AndAlso draft
        btnSave.Enabled = edit AndAlso draft AndAlso hasRows
        btnResetRow.Enabled = edit AndAlso draft AndAlso hasRows
        btnPost.Enabled = edit AndAlso draft AndAlso hasRows AndAlso AppSession.IsAdmin
        btnOpeningTemplate.Enabled = edit AndAlso hasRelease
        btnOpeningImport.Enabled = edit AndAlso draft
        btnCompare.Enabled = edit AndAlso draft AndAlso hasRows
        btnBdoExcel.Enabled = edit AndAlso posted
        btnBdoText.Enabled = edit AndAlso posted
        btnOtherLists.Enabled = edit AndAlso posted
        btnPayslips.Enabled = edit AndAlso posted
        btnRegister.Enabled = idle AndAlso hasRows
        btnPdf.Enabled = idle AndAlso hasRows

        If Not hasRelease Then
            lblStatus.Text = "No release yet - click New"
            lblStatus.Appearance.ForeColor = Color.DarkOrange
            lblSummary.Text = String.Empty
            Return
        End If
        lblStatus.Text = If(posted, "POSTED", "DRAFT" & If(_presenter.IsDirty, " - not saved", "")) & If(_release.PayWithPayroll, "   |   Paid with payroll", "")
        lblStatus.Appearance.ForeColor = If(posted, Color.SeaGreen, Color.DarkOrange)

        Dim inc = _rows.Where(Function(x) x.IsIncluded).ToList()
        Dim warned = inc.Where(Function(x) x.HasWarning).Count()
        lblSummary.Text = $"{inc.Count} included, {_rows.Count - inc.Count} not   |   Gross {inc.Sum(Function(x) x.Gross):N2}   " &
                          $"LWOP/late {inc.Sum(Function(x) x.Lwop + x.Late):N2}   Tax {inc.Sum(Function(x) x.Tax):N2}   Net {inc.Sum(Function(x) x.NetPay):N2}" &
                          If(warned > 0, $"   |   {warned} with warnings", "")
        lblSummary.Appearance.ForeColor = If(warned > 0, Color.Firebrick, Color.Empty)
    End Sub

End Class
