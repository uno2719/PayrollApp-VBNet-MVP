Imports DevExpress.Data
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Presenters
Imports Payroll.PayrollReports.Services
Imports Payroll.PayrollReports.Views

''' <summary>
''' Reports > Remittance Summary (D12). Isang PAY MONTH: SSS, PhilHealth, Pag-IBIG at Withholding Tax kada empleyado
''' (pinagsama ang lahat ng cutoff ng buwan). Export = isang Excel na may Summary (transmittal) + 4 na sheet ng agency
''' + D18: By Cutoff, By Department at Variance (kumpara sa naunang pay month).
''' </summary>
Public Class ucRemittanceSummary
    Implements IRemittanceSummaryView
    Implements IAsyncLoadable

    Private _presenter As RemittanceSummaryPresenter
    Private _months As New List(Of RemittanceMonthModel)()
    Private _loadingMonths As Boolean = False
    Private _initializing As Boolean = True
    Private _busy As Boolean = False
    Private _report As RemittanceReport
    Private _shownAgency As RemittanceAgency? = Nothing

    Public Sub New()
        InitializeComponent()
        rdoAgency.SelectedIndex = 0
        _initializing = False
    End Sub

    Public Sub SetPresenter(presenter As RemittanceSummaryPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Reports > Remittance Summary"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Remittance Summary"
        End Get
    End Property

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return ModuleCodes.Reports_Statutory
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        Await _presenter.LoadAsync()
    End Function

#Region "IRemittanceSummaryView"

    Public Sub DisplayMonths(months As List(Of RemittanceMonthModel), selectMonthKey As Integer) Implements IRemittanceSummaryView.DisplayMonths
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

    Public Function GetAllMonths() As List(Of RemittanceMonthModel) Implements IRemittanceSummaryView.GetAllMonths
        Return _months
    End Function

    Public Function GetSelectedMonth() As RemittanceMonthModel Implements IRemittanceSummaryView.GetSelectedMonth
        Dim value = cboMonth.EditValue
        If value Is Nothing OrElse value Is DBNull.Value Then Return Nothing
        Dim key = CInt(value)
        Return _months.FirstOrDefault(Function(m) m.MonthKey = key)
    End Function

    Public Function GetSelectedAgency() As RemittanceAgency Implements IRemittanceSummaryView.GetSelectedAgency
        Return CType(Math.Max(0, rdoAgency.SelectedIndex), RemittanceAgency)
    End Function

    Public Function GetOptions() As RemittanceOptions Implements IRemittanceSummaryView.GetOptions
        Return New RemittanceOptions With {.IncludeUnposted = chkIncludeUnposted.Checked}
    End Function

    Public Sub DisplayReport(report As RemittanceReport) Implements IRemittanceSummaryView.DisplayReport
        _report = report
        Dim agency = GetSelectedAgency()
        gridView.BeginUpdate()
        Try
            If Not _shownAgency.HasValue OrElse _shownAgency.Value <> agency Then
                BuildColumns(agency)
                _shownAgency = agency
            End If
            gridControl.DataSource = If(report Is Nothing, Nothing, report.RowsFor(agency))
        Finally
            gridView.EndUpdate()
        End Try
        UpdateState()
    End Sub

    Public Sub SetBusy(isBusy As Boolean) Implements IRemittanceSummaryView.SetBusy
        If isBusy = _busy Then Return
        _busy = isBusy
        If isBusy Then
            ShowLoading()
        Else
            HideLoading()
        End If
        UpdateState()
    End Sub

    Public Function AskSaveFile(defaultFileName As String) As String Implements IRemittanceSummaryView.AskSaveFile
        Using dlg As New SaveFileDialog With {
            .Title = "Save Remittance Summary (Excel)",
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

    ''' <summary>D15: Save dialog ng PDF (owner = main form).</summary>
    Public Function AskSavePdf(defaultFileName As String) As String Implements IRemittanceSummaryView.AskSavePdf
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

    ''' <summary>D15: PDF ng grid (UI thread, walang loading overlay).</summary>
    Public Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String) _
        Implements IRemittanceSummaryView.ExportGridPdf
        Dim previous = Cursor.Current
        Cursor.Current = Cursors.WaitCursor
        Try
            GlobalShared.Helpers.GridPdfExport.Export(gridControl, path, companyName, title, subtitle)
        Finally
            Cursor.Current = previous
        End Try
    End Sub

    Public Function AskConfirm(message As String, title As String) As Boolean Implements IRemittanceSummaryView.AskConfirm
        Return DevExpress.XtraEditors.XtraMessageBox.Show(FindForm(), message, title, MessageBoxButtons.YesNo,
                                                          MessageBoxIcon.Question, MessageBoxDefaultButton.Button1) = DialogResult.Yes
    End Function

    Public Sub OpenFile(path As String) Implements IRemittanceSummaryView.OpenFile
        Try
            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
        Catch ex As Exception
            ShowError("Could not open the file:" & Environment.NewLine & ex.Message)
        End Try
    End Sub

    Public Sub DisplayInfo(message As String) Implements IRemittanceSummaryView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements IRemittanceSummaryView.ShowError
        ShowError(message)
    End Sub

#End Region

#Region "Grid"

    ' Parehong columns ng Excel sheet ng agency (PayrollReportsExcel.RemittanceColumnFields).
    Private Sub BuildColumns(agency As RemittanceAgency)
        gridView.Columns.Clear()
        Dim index = 0
        For Each f In PayrollReportsExcel.RemittanceColumnFields(agency)
            Dim col = gridView.Columns.AddField(f.Item1)
            col.Caption = f.Item2
            col.Visible = True
            col.VisibleIndex = index
            index += 1
            col.OptionsColumn.AllowEdit = False
            If f.Item3 Then
                col.Width = 100
                col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                col.DisplayFormat.FormatString = "#,##0.00;-#,##0.00;-"
                col.Summary.Add(SummaryItemType.Sum, f.Item1, "{0:#,##0.00}")
            ElseIf f.Item1 = NameOf(RemittanceRow.IdNumber) Then
                col.Width = 120
            ElseIf f.Item1 = NameOf(RemittanceRow.No) OrElse f.Item1 = NameOf(RemittanceRow.CutoffCount) OrElse
                   f.Item1 = NameOf(RemittanceRow.IsMinimumWage) OrElse f.Item1 = NameOf(RemittanceRow.Suffix) Then
                col.Width = 50
            ElseIf f.Item1 = NameOf(RemittanceRow.PeriodCovered) Then
                col.Width = 70
            Else
                col.Width = 110
            End If
        Next
        Dim lastName = gridView.Columns.ColumnByFieldName(NameOf(RemittanceRow.LastName))
        If lastName IsNot Nothing Then lastName.Summary.Add(SummaryItemType.Count, NameOf(RemittanceRow.LastName), "TOTAL: {0}")
    End Sub

    ' Dilaw at "(missing)" ang walang SSS / PhilHealth / Pag-IBIG / TIN.
    Private Sub gridView_CustomColumnDisplayText(sender As Object, e As DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs) Handles gridView.CustomColumnDisplayText
        If e.Column Is Nothing OrElse e.Column.FieldName <> NameOf(RemittanceRow.IdNumber) OrElse e.ListSourceRowIndex < 0 Then Return
        If String.IsNullOrWhiteSpace(TryCast(e.Value, String)) Then e.DisplayText = "(missing)"
    End Sub

    Private Sub gridView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridView.RowCellStyle
        If e.Column Is Nothing OrElse e.Column.FieldName <> NameOf(RemittanceRow.IdNumber) Then Return
        Dim row = TryCast(gridView.GetRow(e.RowHandle), RemittanceRow)
        If row IsNot Nothing AndAlso row.MissingId Then
            e.Appearance.BackColor = Color.FromArgb(255, 235, 156)
            e.Appearance.ForeColor = Color.Firebrick
        End If
    End Sub

#End Region

#Region "Events"

    Private Async Sub cboMonth_EditValueChanged(sender As Object, e As EventArgs) Handles cboMonth.EditValueChanged
        If _loadingMonths Then Return
        Await RebuildAsync()
    End Sub

    Private Async Sub chkIncludeUnposted_CheckedChanged(sender As Object, e As EventArgs) Handles chkIncludeUnposted.CheckedChanged
        If _initializing Then Return
        Await RebuildAsync()
    End Sub

    Private Sub rdoAgency_SelectedIndexChanged(sender As Object, e As EventArgs) Handles rdoAgency.SelectedIndexChanged
        If _initializing OrElse _presenter Is Nothing Then Return
        _presenter.ShowAgency()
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

    Private Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        Try
            _presenter.ExportPdf()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
        UpdateState()
    End Sub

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
        btnExportExcel.Enabled = month IsNot Nothing AndAlso Not _busy
        btnExportPdf.Enabled = month IsNot Nothing AndAlso _report IsNot Nothing AndAlso Not _busy
        btnRefresh.Enabled = Not _busy

        Dim r = _report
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
        If month.DraftCutoffs.Count > 0 Then
            lblStatus.Text &= "   |   Not processed: " & String.Join(", ", month.DraftCutoffs.Select(Function(c) If(c.CutoffLabel, c.CycleType)))
            lblStatus.Appearance.ForeColor = Color.DarkOrange
        End If

        Dim agency = GetSelectedAgency()
        Dim rows = r.RowsFor(agency)
        Dim missing = rows.Where(Function(x) x.MissingId).Count()
        If agency = RemittanceAgency.Tax Then
            lblSummary.Text = $"{rows.Count} employee(s)   Taxable {rows.Sum(Function(x) x.TaxableIncome):N2}   Tax withheld {rows.Sum(Function(x) x.WithholdingTax):N2}"
        Else
            lblSummary.Text = $"{rows.Count} employee(s)   EE {rows.Sum(Function(x) x.TotalEE):N2}   ER {rows.Sum(Function(x) x.TotalER):N2}   Total {rows.Sum(Function(x) x.Total):N2}"
        End If
        If missing > 0 Then lblSummary.Text &= $"   |   {missing} missing {RemittanceReport.IdCaption(agency)}"
        lblSummary.Appearance.ForeColor = If(missing > 0, Color.Firebrick, Color.Empty)
    End Sub

End Class
