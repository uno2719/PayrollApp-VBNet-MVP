Imports System.Threading
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.Payslips.Services

''' <summary>
''' Reports > Payslip > "13th Month (Excel)". Binabasa ang Excel ni Accounting
''' (Employee No. | Full Name | 13th Month Pay | Withholding Tax | LWOP | Net Amount), itinutugma sa empleyado,
''' at ine-email ang payslip gamit ang PAREHONG design (rptPayslip) na may title na "13TH MONTH PAY".
''' Net = 13th Month - LWOP - Withholding tax; kapag hindi tugma sa Net Amount ng Excel, hindi mapapadala ang row.
''' Walang sine-save sa payroll tables - email log lang (tbl13thMonthEmailLog).
''' </summary>
Public Class frmThirteenthMonthPayslip

    Private ReadOnly _service As ThirteenthMonthPayslipService
    Private _rows As New List(Of ThirteenthMonthRow)()
    Private _filePath As String
    Private _cts As CancellationTokenSource
    Private _busy As Boolean
    Private _columnsBuilt As Boolean

    Public Sub New(service As ThirteenthMonthPayslipService)
        InitializeComponent()
        _service = service
        spnYear.EditValue = CDec(Date.Today.Year)
        dtPayDate.EditValue = Date.Today
    End Sub

    Private ReadOnly Property IsSending As Boolean
        Get
            Return _cts IsNot Nothing
        End Get
    End Property

    Private Function GetOptions() As ThirteenthMonthOptions
        Dim payDate = If(dtPayDate.EditValue Is Nothing OrElse dtPayDate.EditValue Is DBNull.Value, Date.Today, CDate(dtPayDate.EditValue))
        Return New ThirteenthMonthOptions With {
            .PayYear = CInt(spnYear.Value),
            .PayDate = payDate.Date,
            .ProtectPdf = chkProtectPdf.Checked,
            .SourceFile = If(_filePath Is Nothing, Nothing, IO.Path.GetFileName(_filePath)),
            .PrintedBy = AppSession.CurrentUser,
            .ShowPrintedBy = chkShowPrintedBy.Checked,
            .Prorated = chkProrated.Checked
        }
    End Function

    ' D14: mga row mula sa Posted na release (Reports > 13th Month Pay). Nothing = Excel ang gagamitin.
    Private _releaseRows As List(Of ThirteenthMonthRow)
    Private _releaseTitle As String

    ''' <summary>D14: tawagin BAGO ang ShowDialog. Galing sa app ang mga halaga; pwede pa rin ang Load Excel.</summary>
    Public Sub UseRelease(payYear As Integer, payDate As Date, title As String, rows As List(Of ThirteenthMonthRow))
        spnYear.EditValue = CDec(payYear)
        dtPayDate.EditValue = payDate
        chkProrated.Checked = False
        _releaseTitle = title
        _releaseRows = rows
    End Sub

    Protected Overrides Async Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        BuildGridColumns()
        UpdateState()
        If _releaseRows IsNot Nothing Then Await RunAsync(Function() LoadReleaseAsync())
    End Sub

    Private Async Function LoadReleaseAsync() As Task
        SetBusy(True)
        Try
            Await _service.MatchAsync(_releaseRows, CInt(spnYear.Value))
            _filePath = _releaseTitle
            _rows = _releaseRows
            txtFile.Text = _releaseTitle
            gridControl.DataSource = _rows
            gridView.BestFitColumns()
            Dim problems = _rows.Where(Function(r) Not r.IsOk).Count()
            lblSummary.Text = $"{_releaseTitle} (posted): {_rows.Count} employees" & If(problems > 0, $"  |  {problems} with problems (red)", "")
            lblSummary.Appearance.ForeColor = If(problems > 0, Color.Firebrick, Color.SeaGreen)
        Finally
            SetBusy(False)
        End Try
    End Function

#Region "Grid"

    Private Sub BuildGridColumns()
        If _columnsBuilt Then Return
        _columnsBuilt = True
        gridView.Columns.Clear()

        Dim chk As New RepositoryItemCheckEdit()
        AddHandler chk.EditValueChanged, Sub(s, e) gridView.PostEditor()
        gridControl.RepositoryItems.Add(chk)

        Dim colSel = gridView.Columns.AddField(NameOf(ThirteenthMonthRow.Selected))
        colSel.Caption = " "
        colSel.ColumnEdit = chk
        colSel.Visible = True
        colSel.VisibleIndex = 0
        colSel.Width = 30
        colSel.OptionsColumn.AllowEdit = True
        colSel.OptionsColumn.FixedWidth = True
        colSel.OptionsColumn.ShowCaption = False

        AddColumn(NameOf(ThirteenthMonthRow.StatusText), "Status", False)
        AddColumn(NameOf(ThirteenthMonthRow.EmployeeNo), "Employee No.", False)
        AddColumn(NameOf(ThirteenthMonthRow.EmployeeName), "Name (system)", False)
        AddColumn(NameOf(ThirteenthMonthRow.ExcelName), "Full Name (Excel)", False)
        AddColumn(NameOf(ThirteenthMonthRow.ThirteenthMonth), "13th Month", True)
        AddColumn(NameOf(ThirteenthMonthRow.Lwop), "LWOP", True)
        AddColumn(NameOf(ThirteenthMonthRow.WithholdingTax), "W/Tax", True)
        AddColumn(NameOf(ThirteenthMonthRow.ComputedNet), "Net Pay", True)
        AddColumn(NameOf(ThirteenthMonthRow.ExcelNet), "Net (Excel)", True)
        AddColumn(NameOf(ThirteenthMonthRow.EmailAddress), "Email", False)
        AddColumn(NameOf(ThirteenthMonthRow.ExcelRowNo), "Excel row", False)

        gridView.OptionsBehavior.Editable = True
        gridView.OptionsView.ColumnAutoWidth = False
        gridView.OptionsView.ShowGroupPanel = False
        gridView.OptionsView.ShowFooter = True
        gridView.OptionsFind.AlwaysVisible = True

        For Each field In {NameOf(ThirteenthMonthRow.ThirteenthMonth), NameOf(ThirteenthMonthRow.Lwop),
                           NameOf(ThirteenthMonthRow.WithholdingTax), NameOf(ThirteenthMonthRow.ComputedNet)}
            gridView.Columns.ColumnByFieldName(field).Summary.Add(DevExpress.Data.SummaryItemType.Sum, field, "{0:N2}")
        Next
        gridView.Columns.ColumnByFieldName(NameOf(ThirteenthMonthRow.EmployeeNo)).
            Summary.Add(DevExpress.Data.SummaryItemType.Count, NameOf(ThirteenthMonthRow.EmployeeNo), "{0} rows")
    End Sub

    Private Sub AddColumn(fieldName As String, caption As String, numeric As Boolean)
        Dim col = gridView.Columns.AddField(fieldName)
        col.Caption = caption
        col.Visible = True
        col.VisibleIndex = gridView.VisibleColumns.Count
        col.OptionsColumn.AllowEdit = False
        If numeric Then
            col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
            col.DisplayFormat.FormatString = "N2"
        End If
    End Sub

    ' Hindi pwedeng i-check ang row na may problema o walang email.
    Private Sub gridView_ShowingEditor(sender As Object, e As System.ComponentModel.CancelEventArgs) Handles gridView.ShowingEditor
        If gridView.FocusedColumn Is Nothing OrElse gridView.FocusedColumn.FieldName <> NameOf(ThirteenthMonthRow.Selected) Then Return
        Dim row = TryCast(gridView.GetFocusedRow(), ThirteenthMonthRow)
        If row Is Nothing OrElse Not CanSend(row) OrElse IsSending Then e.Cancel = True
    End Sub

    Private Sub gridView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridView.RowCellStyle
        Dim row = TryCast(gridView.GetRow(e.RowHandle), ThirteenthMonthRow)
        If row Is Nothing Then Return
        If Not row.IsOk Then
            e.Appearance.ForeColor = Color.Firebrick
            Return
        End If
        If e.Column.FieldName <> NameOf(ThirteenthMonthRow.StatusText) Then Return
        If Not row.HasEmail OrElse (row.LastEmailDate.HasValue AndAlso Not row.LastEmailSuccess.GetValueOrDefault()) Then
            e.Appearance.ForeColor = Color.Firebrick
        ElseIf row.LastEmailSuccess.GetValueOrDefault() Then
            e.Appearance.ForeColor = Color.SeaGreen
        End If
    End Sub

    Private Sub gridView_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles gridView.CellValueChanged
        If e.Column IsNot Nothing AndAlso e.Column.FieldName = NameOf(ThirteenthMonthRow.Selected) Then UpdateState()
    End Sub

    Private Async Sub gridView_DoubleClick(sender As Object, e As EventArgs) Handles gridView.DoubleClick
        Dim pt = gridControl.PointToClient(Control.MousePosition)
        Dim hit = gridView.CalcHitInfo(pt)
        If Not hit.InRow OrElse (hit.Column IsNot Nothing AndAlso hit.Column.FieldName = NameOf(ThirteenthMonthRow.Selected)) Then Return
        Dim row = TryCast(gridView.GetFocusedRow(), ThirteenthMonthRow)
        If row Is Nothing OrElse Not row.IsMatched Then Return
        Await RunAsync(Function() PreviewAsync({row}.ToList()))
    End Sub

    Private Shared Function CanSend(row As ThirteenthMonthRow) As Boolean
        Return row.IsMatched AndAlso row.IsOk AndAlso row.HasEmail
    End Function

#End Region

#Region "Actions"

    Private Async Sub btnLoadExcel_Click(sender As Object, e As EventArgs) Handles btnLoadExcel.Click
        Dim path = ExcelHelper.PromptOpenExcelFile("Select the 13th month Excel file")
        If String.IsNullOrEmpty(path) Then Return
        Await RunAsync(Function() LoadFileAsync(path))
    End Sub

    Private Async Function LoadFileAsync(path As String) As Task
        SetBusy(True)
        Try
            Dim res = Await _service.LoadAsync(path, CInt(spnYear.Value))
            _filePath = path
            _rows = res.Rows
            txtFile.Text = path
            gridControl.DataSource = _rows
            gridView.BestFitColumns()
            ClearPreview()

            Dim problems = _rows.Where(Function(r) Not r.IsOk).Count()
            Dim noEmail = _rows.Where(Function(r) r.IsOk AndAlso Not r.HasEmail).Count()
            lblSummary.Text = $"Sheet '{res.SheetName}' (headers on row {res.HeaderRow}): {_rows.Count} employees" &
                              If(problems > 0, $"  |  {problems} with problems (red)", "") &
                              If(noEmail > 0, $"  |  {noEmail} without email", "") &
                              If(res.SkippedBlank > 0, $"  |  {res.SkippedBlank} blank rows skipped", "")
            lblSummary.Appearance.ForeColor = If(problems > 0, Color.Firebrick, Color.SeaGreen)
        Finally
            SetBusy(False)
        End Try

        If _rows.Count = 0 Then
            XtraMessageBox.Show(Me, "No employee rows were found under the header row.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        ElseIf _rows.Any(Function(r) Not r.IsOk) Then
            XtraMessageBox.Show(Me, "Some rows have problems (shown in red, see the Status column) and can't be emailed:" & Environment.NewLine &
                                Environment.NewLine & String.Join(Environment.NewLine,
                                    _rows.Where(Function(r) Not r.IsOk).Take(15).Select(Function(r) $"Row {r.ExcelRowNo} ({r.EmployeeNo}): {r.Problem}")) &
                                If(_rows.Where(Function(r) Not r.IsOk).Count() > 15, Environment.NewLine & "...", "") &
                                Environment.NewLine & Environment.NewLine & "Fix the Excel file and click Load Excel again.",
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Function

    Private Async Sub btnTemplate_Click(sender As Object, e As EventArgs) Handles btnTemplate.Click
        Await RunAsync(Async Function()
                           Dim year = CInt(spnYear.Value)
                           Dim path = ExcelHelper.PromptSaveExcelFile($"13thMonth_Template_{year}.xlsx", "Save 13th month Excel template")
                           If String.IsNullOrEmpty(path) Then Return
                           SetBusy(True)
                           Dim count As Integer
                           Try
                               count = Await _service.CreateTemplateAsync(path, year)
                           Finally
                               SetBusy(False)
                           End Try
                           XtraMessageBox.Show(Me, $"Template saved with {count} active employee(s):{Environment.NewLine}{path}" &
                                               Environment.NewLine & Environment.NewLine &
                                               "Fill in 13th Month Pay, Withholding Tax and LWOP. Net Amount is a formula." & Environment.NewLine &
                                               "Delete rows with no 13th month. To add a resigned employee, type the Employee No. only.",
                                               Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
                       End Function)
    End Sub

    ' Ang "by [user]" sa ibaba ng payslip: i-refresh lang ang preview kung may naka-display.
    Private Async Sub chkShowPrintedBy_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowPrintedBy.CheckedChanged, chkProrated.CheckedChanged
        If _busy OrElse documentViewer.DocumentSource Is Nothing OrElse _rows.Count = 0 Then Return
        Await RunAsync(Function() PreviewAsync(GetViewTargets()))
    End Sub

    ' Pinalitan ang taon: i-refresh ang Sent status (iba ang log kada taon).
    Private Async Sub spnYear_EditValueChanged(sender As Object, e As EventArgs) Handles spnYear.EditValueChanged
        If _rows.Count = 0 OrElse _busy Then Return
        Await RunAsync(Async Function()
                           Await _service.ApplyEmailStatusAsync(_rows, CInt(spnYear.Value))
                           gridView.RefreshData()
                       End Function)
    End Sub

    Private Sub btnCheckAll_Click(sender As Object, e As EventArgs) Handles btnCheckAll.Click
        gridView.CloseEditor()
        For i = 0 To gridView.DataRowCount - 1
            Dim row = TryCast(gridView.GetRow(gridView.GetVisibleRowHandle(i)), ThirteenthMonthRow)
            If row IsNot Nothing AndAlso CanSend(row) Then row.Selected = True
        Next
        gridView.RefreshData()
        UpdateState()
    End Sub

    Private Sub btnUncheckAll_Click(sender As Object, e As EventArgs) Handles btnUncheckAll.Click
        gridView.CloseEditor()
        For Each r In _rows
            r.Selected = False
        Next
        gridView.RefreshData()
        UpdateState()
    End Sub

    ' Preview/Export: naka-check; kapag walang naka-check, lahat ng tugmang row na walang problema.
    Private Function GetViewTargets() As List(Of ThirteenthMonthRow)
        gridView.CloseEditor()
        gridView.UpdateCurrentRow()
        Dim checkedRows = _rows.Where(Function(r) r.Selected).ToList()
        Return If(checkedRows.Count > 0, checkedRows, _rows.Where(Function(r) r.IsMatched AndAlso r.IsOk).ToList())
    End Function

    Private Async Sub btnPreview_Click(sender As Object, e As EventArgs) Handles btnPreview.Click
        Await RunAsync(Function() PreviewAsync(GetViewTargets()))
    End Sub

    Private Async Function PreviewAsync(targets As List(Of ThirteenthMonthRow)) As Task
        If targets.Count = 0 Then Return
        SetBusy(True)
        Try
            Dim batch = Await _service.BuildBatchAsync(targets, GetOptions())
            Dim rpt = rptPayslip.Create(batch)
            Dim old = TryCast(documentViewer.DocumentSource, rptPayslip)
            documentViewer.DocumentSource = rpt
            rpt.CreateDocument(True)
            If old IsNot Nothing AndAlso old IsNot rpt Then old.Dispose()
        Finally
            SetBusy(False)
        End Try
    End Function

    Private Sub ClearPreview()
        Dim old = TryCast(documentViewer.DocumentSource, rptPayslip)
        documentViewer.DocumentSource = Nothing
        old?.Dispose()
    End Sub

    Private Async Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        Await RunAsync(Async Function()
                           Dim targets = GetViewTargets()
                           If targets.Count = 0 Then Return
                           Dim opts = GetOptions()
                           Dim path As String
                           Using dlg As New SaveFileDialog With {
                               .Title = "Save 13th month payslips (PDF)", .Filter = "PDF file (*.pdf)|*.pdf",
                               .FileName = $"13thMonth_Payslips_{opts.PayYear}.pdf", .DefaultExt = "pdf",
                               .AddExtension = True, .OverwritePrompt = True}
                               If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                               path = dlg.FileName
                           End Using

                           SetBusy(True)
                           Try
                               Dim batch = Await _service.BuildBatchAsync(targets, opts)
                               Await Task.Run(Sub() PayslipPdf.ExportCombined(batch, path))
                           Finally
                               SetBusy(False)
                           End Try
                           XtraMessageBox.Show(Me, $"Saved {targets.Count} payslip(s):{Environment.NewLine}{path}", Text,
                                               MessageBoxButtons.OK, MessageBoxIcon.Information)
                       End Function)
    End Sub

    Private Async Sub btnEmail_Click(sender As Object, e As EventArgs) Handles btnEmail.Click
        gridView.CloseEditor()
        gridView.UpdateCurrentRow()
        Await RunAsync(Function() EmailAsync(_rows.Where(Function(r) r.Selected AndAlso CanSend(r)).ToList()))
    End Sub

    Private Async Sub btnEmailOne_Click(sender As Object, e As EventArgs) Handles btnEmailOne.Click
        Dim row = TryCast(gridView.GetFocusedRow(), ThirteenthMonthRow)
        If row Is Nothing Then Return
        If Not CanSend(row) Then
            XtraMessageBox.Show(Me, "This row can't be emailed: " & row.StatusText, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Await RunAsync(Function() EmailAsync({row}.ToList()))
    End Sub

    Private Async Function EmailAsync(targets As List(Of ThirteenthMonthRow)) As Task
        If targets.Count = 0 Then
            XtraMessageBox.Show(Me, "Check the employees to email first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim notReady = Await _service.CheckEmailReadyAsync()
        If notReady IsNot Nothing Then
            XtraMessageBox.Show(Me, notReady, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim opts = GetOptions()
        Dim already = targets.Where(Function(r) r.LastEmailSuccess.GetValueOrDefault()).Count()
        Dim msg = $"Email the {opts.PeriodText} 13th month payslip to {targets.Count} employee(s)?" & Environment.NewLine & Environment.NewLine &
                  $"Pay date: {opts.PayDate:MMM d, yyyy}" & Environment.NewLine &
                  $"Total net pay: {targets.Sum(Function(r) r.ComputedNet):N2}" & Environment.NewLine &
                  If(opts.ProtectPdf, "PDF password: birthdate (MMDDYYYY), or Employee No. if no birthdate.", "PDF is NOT password-protected.") &
                  If(already > 0, Environment.NewLine & Environment.NewLine &
                     $"NOTE: {already} of them were already emailed successfully - they will receive it again.", "")
        If XtraMessageBox.Show(Me, msg, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.OK Then Return

        _cts = New CancellationTokenSource()
        Dim results As List(Of PayslipEmailResult) = Nothing
        SetBusy(True)
        SetProgress(True, 0, targets.Count, "Preparing...")
        Try
            Dim batch = Await _service.BuildBatchAsync(targets, opts)
            Dim byId = targets.Where(Function(r) r.IsMatched).GroupBy(Function(r) r.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Dim progress As New Progress(Of PayslipEmailProgress)(
                Sub(p) SetProgress(True, p.Done, p.Total, $"Sending {Math.Min(p.Done + 1, p.Total)} of {p.Total}: {p.CurrentName}"))
            results = Await _service.SendEmailsAsync(batch, byId, opts, AppSession.CurrentUser, progress, _cts.Token)
        Finally
            _cts.Dispose()
            _cts = Nothing
            SetProgress(False, 0, 0, "")
            SetBusy(False)
        End Try

        ' I-refresh ang status at alisin ang check ng mga naipadala na.
        Await _service.ApplyEmailStatusAsync(_rows, opts.PayYear)
        Dim okIds = results.Where(Function(r) r.Success).Select(Function(r) r.RecordId).ToHashSet()
        For Each r In _rows
            If okIds.Contains(r.RecordId) Then r.Selected = False
        Next
        gridView.RefreshData()
        UpdateState()

        Dim sent = results.Where(Function(r) r.Success).Count()
        Dim failed = results.Where(Function(r) Not r.Success).ToList()
        Dim summary = $"Sent: {sent}   Failed: {failed.Count}" &
                      If(results.Count < targets.Count, $"   Not sent (stopped): {targets.Count - results.Count}", "")
        If failed.Count > 0 Then
            summary &= Environment.NewLine & Environment.NewLine &
                       String.Join(Environment.NewLine, failed.Take(20).Select(Function(f) $"{f.EmployeeName}: {f.Message}")) &
                       If(failed.Count > 20, Environment.NewLine & "...", "") &
                       Environment.NewLine & Environment.NewLine & "Failed rows stay checked - fix and click Email Checked again."
        End If
        XtraMessageBox.Show(Me, summary, Text, MessageBoxButtons.OK,
                            If(failed.Count > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information))
    End Function

    Private Sub btnStopEmail_Click(sender As Object, e As EventArgs) Handles btnStopEmail.Click
        btnStopEmail.Enabled = False
        lblProgress.Text = "Stopping after the current email..."
        _cts?.Cancel()
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If IsSending Then
            XtraMessageBox.Show(Me, "Emails are still being sent. Click Stop and wait for it to finish first.", Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
            e.Cancel = True
            Return
        End If
        ClearPreview()
        MyBase.OnFormClosing(e)
    End Sub

    ' Walang exception na makakalusot sa Async Sub.
    Private Async Function RunAsync(action As Func(Of Task)) As Task
        Try
            Await action()
        Catch ex As Exception
            SetBusy(False)
            XtraMessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        UpdateState()
    End Function

#End Region

#Region "State"

    Private Sub SetBusy(isBusy As Boolean)
        _busy = isBusy
        UseWaitCursor = isBusy AndAlso Not IsSending
        UpdateState()
    End Sub

    Private Sub SetProgress(visible As Boolean, done As Integer, total As Integer, text As String)
        pnlProgress.Visible = visible
        If visible Then
            progressEmail.Properties.Minimum = 0
            progressEmail.Properties.Maximum = Math.Max(1, total)
            progressEmail.Position = Math.Min(done, Math.Max(1, total))
            lblProgress.Text = text
            btnStopEmail.Enabled = Not (_cts?.IsCancellationRequested).GetValueOrDefault()
        End If
    End Sub

    Private Sub UpdateState()
        Dim sending = IsSending
        Dim idle = Not sending AndAlso Not _busy
        Dim hasRows = _rows.Count > 0
        Dim checkedCount = _rows.Where(Function(r) r.Selected).Count()

        btnLoadExcel.Enabled = idle
        btnTemplate.Enabled = idle
        chkShowPrintedBy.Enabled = idle
        chkProrated.Enabled = idle
        spnYear.Enabled = idle
        dtPayDate.Enabled = idle
        chkProtectPdf.Enabled = idle
        btnCheckAll.Enabled = idle AndAlso hasRows
        btnUncheckAll.Enabled = idle AndAlso hasRows
        btnPreview.Enabled = idle AndAlso hasRows
        btnExportPdf.Enabled = idle AndAlso hasRows
        btnEmail.Enabled = idle AndAlso checkedCount > 0
        btnEmailOne.Enabled = idle AndAlso hasRows
        btnClose.Enabled = Not sending

        If Not hasRows Then
            lblSelection.Text = String.Empty
        Else
            Dim net = _rows.Where(Function(r) r.Selected).Sum(Function(r) r.ComputedNet)
            lblSelection.Text = $"{checkedCount} checked  |  Net {net:N2}"
        End If
    End Sub

#End Region

End Class
