Imports DevExpress.Data
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Presenters
Imports Payroll.PayrollReports.Services
Imports Payroll.PayrollReports.Views

''' <summary>
''' Reports > Withholding Tax (D15). Kada empleyado: compensation, mga non-taxable (ayon sa linya ng BIR 1601-C),
''' taxable at tax withheld - para sa isang pay month o Year to date. Excel: "1601-C" + "Employees" + "By Cutoff" (+ "Monthly" kapag YTD). PDF: ang grid.
''' (Ginamit ang dating "Alphalist" na puwesto sa menu.) D18: button na "Alphalist (1604-C)" - Excel ng buong taon ng napiling buwan.
''' </summary>
Public Class ucWithholdingTax
    Implements IWithholdingTaxView
    Implements IAsyncLoadable

    Private _presenter As WithholdingTaxPresenter
    Private _months As New List(Of RemittanceMonthModel)()
    Private _loadingMonths As Boolean = False
    Private _initializing As Boolean = True
    Private _busy As Boolean = False
    Private _report As WithholdingTaxReport
    Private _columnsBuilt As Boolean = False

    Public Sub New()
        InitializeComponent()
        _initializing = False
    End Sub

    Public Sub SetPresenter(presenter As WithholdingTaxPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Reports > Withholding Tax"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Withholding Tax"
        End Get
    End Property

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return ModuleCodes.Reports_Alphalist
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        Await _presenter.LoadAsync()
    End Function

#Region "IWithholdingTaxView"

    Public Sub DisplayMonths(months As List(Of RemittanceMonthModel), selectMonthKey As Integer) Implements IWithholdingTaxView.DisplayMonths
        _months = If(months, New List(Of RemittanceMonthModel)())
        Dim pick As Object = Nothing
        If selectMonthKey <> 0 AndAlso _months.Any(Function(m) m.MonthKey = selectMonthKey) Then
            pick = selectMonthKey
        ElseIf _months.Count > 0 Then
            pick = _months(0).MonthKey
        End If

        _loadingMonths = True
        Try
            cboMonth.EditValue = Nothing
            cboMonth.Properties.DataSource = _months
            cboMonth.Properties.DisplayMember = NameOf(RemittanceMonthModel.DisplayLabel)
            cboMonth.Properties.ValueMember = NameOf(RemittanceMonthModel.MonthKey)
            cboMonth.Properties.Columns.Clear()
            cboMonth.Properties.Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo(NameOf(RemittanceMonthModel.DisplayLabel), "Pay month"))
            cboMonth.EditValue = pick
        Finally
            _loadingMonths = False
        End Try

        Dim ignore = RebuildAsync()
    End Sub

    Public Function GetAllMonths() As List(Of RemittanceMonthModel) Implements IWithholdingTaxView.GetAllMonths
        Return _months
    End Function

    Public Function GetSelectedMonth() As RemittanceMonthModel Implements IWithholdingTaxView.GetSelectedMonth
        Dim value = cboMonth.EditValue
        If value Is Nothing OrElse value Is DBNull.Value Then Return Nothing
        Dim key = CInt(value)
        Return _months.FirstOrDefault(Function(m) m.MonthKey = key)
    End Function

    Public Function GetOptions() As WithholdingTaxOptions Implements IWithholdingTaxView.GetOptions
        Return New WithholdingTaxOptions With {
            .IncludeUnposted = chkIncludeUnposted.Checked,
            .YearToDate = chkYearToDate.Checked}
    End Function

    Public Sub DisplayReport(report As WithholdingTaxReport) Implements IWithholdingTaxView.DisplayReport
        _report = report
        gridView.BeginUpdate()
        Try
            If Not _columnsBuilt Then
                BuildColumns()
                _columnsBuilt = True
            End If
            gridControl.DataSource = If(report Is Nothing, Nothing, report.Rows)
            Dim diffCol = gridView.Columns.ColumnByFieldName(NameOf(WithholdingTaxRow.Difference))
            If diffCol IsNot Nothing Then
                diffCol.Visible = report IsNot Nothing AndAlso report.Rows.Any(Function(x) Math.Abs(x.Difference) >= 0.01D)
            End If
        Finally
            gridView.EndUpdate()
        End Try
        UpdateState()
    End Sub

    Public Sub SetBusy(isBusy As Boolean) Implements IWithholdingTaxView.SetBusy
        If isBusy = _busy Then Return
        _busy = isBusy
        If isBusy Then
            ShowLoading()
        Else
            HideLoading()
        End If
        UpdateState()
    End Sub

    Public Function AskSaveFile(defaultFileName As String) As String Implements IWithholdingTaxView.AskSaveFile
        Using dlg As New SaveFileDialog With {
            .Title = "Save Withholding Tax (Excel)",
            .Filter = "Excel workbook (*.xlsx)|*.xlsx",
            .FileName = defaultFileName,
            .DefaultExt = "xlsx",
            .AddExtension = True,
            .OverwritePrompt = True
        }
            ' Explicit owner = ang main form (hindi ang loading overlay na nasa ibang thread)
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    Public Function AskSavePdf(defaultFileName As String) As String Implements IWithholdingTaxView.AskSavePdf
        Using dlg As New SaveFileDialog With {
            .Title = "Save as PDF",
            .Filter = "PDF file (*.pdf)|*.pdf",
            .FileName = defaultFileName,
            .DefaultExt = "pdf",
            .AddExtension = True,
            .OverwritePrompt = True
        }
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    ''' <summary>D18: Save dialog ng Alphalist (owner = main form).</summary>
    Public Function AskSaveAlphalist(defaultFileName As String) As String Implements IWithholdingTaxView.AskSaveAlphalist
        Using dlg As New SaveFileDialog With {
            .Title = "Save Alphalist 1604-C (Excel)",
            .Filter = "Excel workbook (*.xlsx)|*.xlsx",
            .FileName = defaultFileName,
            .DefaultExt = "xlsx",
            .AddExtension = True,
            .OverwritePrompt = True
        }
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    Public Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String) _
        Implements IWithholdingTaxView.ExportGridPdf
        Dim previous = Cursor.Current
        Cursor.Current = Cursors.WaitCursor
        Try
            GlobalShared.Helpers.GridPdfExport.Export(gridControl, path, companyName, title, subtitle)
        Finally
            Cursor.Current = previous
        End Try
    End Sub

    Public Function AskConfirm(message As String, title As String) As Boolean Implements IWithholdingTaxView.AskConfirm
        Return DevExpress.XtraEditors.XtraMessageBox.Show(FindForm(), message, title, MessageBoxButtons.YesNo,
                                                          MessageBoxIcon.Question, MessageBoxDefaultButton.Button1) = DialogResult.Yes
    End Function

    Public Sub OpenFile(path As String) Implements IWithholdingTaxView.OpenFile
        Try
            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
        Catch ex As Exception
            ShowError("Could not open the file:" & Environment.NewLine & ex.Message)
        End Try
    End Sub

    ' Pinalitan ang pangalan para hindi sumalungat sa ShowMessage/ShowError ng ucBase (parehong pattern ng ibang view)
    Public Sub DisplayInfo(message As String) Implements IWithholdingTaxView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements IWithholdingTaxView.ShowError
        ShowError(message)
    End Sub

#End Region

#Region "Grid"

    ' Parehong columns ng "Employees" sheet (PayrollReportsExcel.WithholdingTaxColumns) + Difference (check).
    Private Sub BuildColumns()
        gridView.Columns.Clear()
        Dim index = 0
        For Each f In PayrollReportsExcel.WithholdingTaxColumns()
            Dim col = gridView.Columns.AddField(f.Item1)
            col.Caption = f.Item2
            col.Visible = True
            col.VisibleIndex = index
            index += 1
            col.OptionsColumn.AllowEdit = False
            col.AppearanceHeader.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
            If f.Item3 Then
                col.Width = 105
                col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                col.DisplayFormat.FormatString = "#,##0.00;-#,##0.00;-"
                col.Summary.Add(SummaryItemType.Sum, f.Item1, "{0:#,##0.00}")
            ElseIf f.Item1 = NameOf(WithholdingTaxRow.FullName) Then
                col.Width = 200
            ElseIf f.Item1 = NameOf(WithholdingTaxRow.No) OrElse f.Item1 = NameOf(WithholdingTaxRow.IsMinimumWage) Then
                col.Width = 45
            Else
                col.Width = 100
            End If
            If f.Item1 = NameOf(WithholdingTaxRow.TaxWithheld) OrElse f.Item1 = NameOf(WithholdingTaxRow.TaxableCompensation) Then
                col.AppearanceCell.Font = New Font(col.AppearanceCell.Font, FontStyle.Bold)
                col.AppearanceCell.Options.UseFont = True
            End If
        Next

        Dim diff = gridView.Columns.AddField(NameOf(WithholdingTaxRow.Difference))
        diff.Caption = "Difference (check)"
        diff.VisibleIndex = index
        diff.Width = 100
        diff.OptionsColumn.AllowEdit = False
        diff.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        diff.DisplayFormat.FormatString = "#,##0.00;-#,##0.00;-"
        diff.Visible = False

        Dim nameCol = gridView.Columns.ColumnByFieldName(NameOf(WithholdingTaxRow.FullName))
        If nameCol IsNot Nothing Then
            nameCol.Summary.Add(SummaryItemType.Count, NameOf(WithholdingTaxRow.FullName), "TOTAL: {0}")
            nameCol.Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
        End If
    End Sub

    ' MWE = "Yes"; walang TIN = "(missing)"
    Private Sub gridView_CustomColumnDisplayText(sender As Object, e As DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs) Handles gridView.CustomColumnDisplayText
        If e.Column Is Nothing OrElse e.ListSourceRowIndex < 0 Then Return
        Select Case e.Column.FieldName
            Case NameOf(WithholdingTaxRow.IsMinimumWage)
                e.DisplayText = If(TypeOf e.Value Is Boolean AndAlso CBool(e.Value), "Yes", "")
            Case NameOf(WithholdingTaxRow.Tin)
                If String.IsNullOrWhiteSpace(TryCast(e.Value, String)) Then e.DisplayText = "(missing)"
        End Select
    End Sub

    Private Sub gridView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridView.RowCellStyle
        If e.Column Is Nothing OrElse e.RowHandle < 0 Then Return
        Dim row = TryCast(gridView.GetRow(e.RowHandle), WithholdingTaxRow)
        If row Is Nothing Then Return
        If e.Column.FieldName = NameOf(WithholdingTaxRow.Tin) AndAlso row.MissingTin Then
            e.Appearance.BackColor = Color.FromArgb(255, 235, 156)
            e.Appearance.ForeColor = Color.Firebrick
        ElseIf e.Column.FieldName = NameOf(WithholdingTaxRow.Difference) AndAlso Math.Abs(row.Difference) >= 0.01D Then
            e.Appearance.ForeColor = Color.Firebrick
        End If
    End Sub

#End Region

#Region "Events"

    Private Async Sub cboMonth_EditValueChanged(sender As Object, e As EventArgs) Handles cboMonth.EditValueChanged
        If _loadingMonths Then Return
        Await RebuildAsync()
    End Sub

    Private Async Sub Options_CheckedChanged(sender As Object, e As EventArgs) _
        Handles chkIncludeUnposted.CheckedChanged, chkYearToDate.CheckedChanged
        If _initializing Then Return
        Await RebuildAsync()
    End Sub

    Private Async Function RebuildAsync() As Task
        If _presenter Is Nothing Then Return
        Await RunAsync(Function() _presenter.BuildAsync())
    End Function

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RunAsync(Function() _presenter.LoadAsync())
    End Sub

    Private Async Sub btnExportExcel_Click(sender As Object, e As EventArgs) Handles btnExportExcel.Click
        Await RunAsync(Function() _presenter.ExportAsync())
    End Sub

    Private Async Sub btnAlphalist_Click(sender As Object, e As EventArgs) Handles btnAlphalist.Click
        Await RunAsync(Function() _presenter.ExportAlphalistAsync())
    End Sub

    Private Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        Try
            _presenter.ExportPdf()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
        UpdateState()
    End Sub

    ' Huling sandigan: walang exception na makakalusot sa Async Sub.
    Private Async Function RunAsync(action As Func(Of Task)) As Task
        Try
            Await action()
        Catch ex As Exception
            SetBusy(False)
            ShowError(ex.Message)
        End Try
        UpdateState()
    End Function

#End Region

    Private Sub UpdateState()
        Dim month = GetSelectedMonth()
        Dim r = _report
        Dim hasRows = r IsNot Nothing AndAlso r.Rows.Count > 0
        btnExportExcel.Enabled = month IsNot Nothing AndAlso r IsNot Nothing AndAlso Not _busy
        btnExportPdf.Enabled = hasRows AndAlso Not _busy
        btnAlphalist.Enabled = month IsNot Nothing AndAlso Not _busy
        btnAlphalist.Text = If(month Is Nothing, "Alphalist (1604-C)", $"Alphalist {month.MonthKey \ 100} (1604-C)")
        btnRefresh.Enabled = Not _busy

        If month Is Nothing OrElse r Is Nothing Then
            lblStatus.Text = String.Empty
            lblSummary.Text = String.Empty
            Return
        End If

        If r.IncludedCutoffs.Count = 0 Then
            lblStatus.Text = "No Posted cutoff yet - check ""Include not-yet-posted"" to see the DRAFT figures"
            lblStatus.Appearance.ForeColor = Color.DarkOrange
        ElseIf r.IsDraft Then
            lblStatus.Text = "DRAFT - includes cutoffs that are not Posted yet"
            lblStatus.Appearance.ForeColor = Color.DarkOrange
        Else
            lblStatus.Text = "POSTED"
            lblStatus.Appearance.ForeColor = Color.SeaGreen
        End If
        If r.Options.YearToDate Then lblStatus.Text &= "   |   " & r.PeriodText

        Dim missing = r.Rows.Where(Function(x) x.MissingTin).Count()
        Dim unbalanced = r.Rows.Where(Function(x) Math.Abs(x.Difference) >= 0.01D).Count()
        lblSummary.Text = $"{r.Rows.Count} employee(s)   Compensation {r.Total(Function(x) x.Compensation):N2}   " &
                          $"Non-taxable {r.Total(Function(x) x.TotalNonTaxable):N2}   Taxable {r.Total(Function(x) x.TaxableCompensation):N2}   " &
                          $"Tax withheld {r.Total(Function(x) x.TaxWithheld):N2}" &
                          If(missing > 0, $"   |   {missing} missing TIN", "") &
                          If(unbalanced > 0, $"   |   {unbalanced} row(s) do not balance", "")
        lblSummary.Appearance.ForeColor = If(missing > 0 OrElse unbalanced > 0, Color.Firebrick, Color.Empty)
    End Sub

End Class
