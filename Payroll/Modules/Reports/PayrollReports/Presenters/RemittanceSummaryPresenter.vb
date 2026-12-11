Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Services
Imports Payroll.PayrollReports.Views

Namespace PayrollReports.Presenters

    ''' <summary>Reports > Remittance Summary: SSS / PhilHealth / Pag-IBIG / Withholding Tax ng isang PAY MONTH.</summary>
    Public Class RemittanceSummaryPresenter

        Private ReadOnly _view As IRemittanceSummaryView
        Private ReadOnly _service As IPayrollReportsService
        Private _current As RemittanceReport
        Private _version As Integer = 0

        Public Sub New(view As IRemittanceSummaryView, service As IPayrollReportsService)
            _view = view
            _service = service
        End Sub

        Public ReadOnly Property Current As RemittanceReport
            Get
                Return _current
            End Get
        End Property

        Public Async Function LoadAsync() As Task
            Dim keep = If(_view.GetSelectedMonth()?.MonthKey, 0)
            Dim months = Await _service.GetRemittanceMonthsAsync()
            _view.DisplayMonths(months, keep)
        End Function

        Public Async Function BuildAsync() As Task
            Dim myVersion = Threading.Interlocked.Increment(_version)
            Dim month = _view.GetSelectedMonth()
            If month Is Nothing Then
                _current = Nothing
                _view.DisplayReport(Nothing)
                Return
            End If

            Dim options = _view.GetOptions()
            options.GeneratedBy = AppSession.CurrentUser
            _view.SetBusy(True)
            Try
                Dim report = Await _service.BuildRemittanceAsync(month, RemittanceBuilder.PreviousMonth(_view.GetAllMonths(), month), options)
                If myVersion <> _version Then Return
                _current = report
                _view.DisplayReport(report)
            Finally
                _view.SetBusy(False)
            End Try
        End Function

        ''' <summary>Palit ng agency lang: walang bagong query, ibang listahan lang ang ipapakita.</summary>
        Public Sub ShowAgency()
            _view.DisplayReport(_current)
        End Sub

        ''' <summary>Save dialog MUNA bago ang loading overlay (tingnan ang paliwanag sa PayrollRegisterPresenter.ExportAsync).</summary>
        Public Async Function ExportAsync() As Task
            AppLog.Info("Export clicked", "D12 Remittance")
            Dim month = _view.GetSelectedMonth()
            If month Is Nothing Then
                _view.ShowMessage("Select a pay month first.")
                Return
            End If
            Dim shown = _current
            If shown Is Nothing Then Return
            If shown.IncludedCutoffs.Count = 0 Then
                _view.ShowMessage("No Posted cutoff in this pay month yet. Check ""Include not-yet-posted cutoffs"" to export the DRAFT figures.")
                Return
            End If

            ' 1) Save dialog - walang overlay na nakabukas
            Dim path = _view.AskSaveFile(_service.RemittanceFileName(shown))
            If String.IsNullOrWhiteSpace(path) Then Return
            AppLog.Info("Save dialog OK: " & path, "D12 Remittance")

            ' 2) Bagong kuha + sulat, iisang loading
            Dim options = _view.GetOptions()
            options.GeneratedBy = AppSession.CurrentUser
            Dim report As RemittanceReport = Nothing
            Dim failure As Exception = Nothing
            _view.SetBusy(True)
            Try
                report = Await _service.BuildRemittanceAsync(month, RemittanceBuilder.PreviousMonth(_view.GetAllMonths(), month), options)
                Await _service.ExportRemittanceAsync(report, path)
            Catch ex As Exception
                failure = ex
            Finally
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                AppLog.Warn("Export failed: " & failure.ToString(), "D12 Remittance")
                Dim hint = If(TypeOf failure Is IO.IOException, "Is the file open in Excel? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the Remittance Summary." & Environment.NewLine & hint & failure.Message)
                Return
            End If

            Threading.Interlocked.Increment(_version)
            _current = report
            _view.DisplayReport(report)

            Dim nl = Environment.NewLine
            Dim msg = $"Saved the Remittance Summary for {report.Month.MonthStart:MMMM yyyy} to:{nl}{path}" & nl & nl &
                      "Sheets: Summary (transmittal), SSS, PhilHealth, Pag-IBIG, Withholding Tax, By Cutoff, By Department, Variance."
            If report.PreviousMonth IsNot Nothing AndAlso report.Variance.Count > 0 Then
                msg &= nl & $"{report.Variance.Count} change(s) vs {report.PreviousMonth.MonthStart:MMMM yyyy} (see the Variance sheet)."
            End If
            Dim missing = report.Sss.Concat(report.PhilHealth).Concat(report.PagIbig).Where(Function(x) x.MissingId).
                Select(Function(x) x.RecordId).Distinct().Count()
            If missing > 0 Then msg &= nl & nl & $"{missing} employee(s) have a missing SSS / PhilHealth / Pag-IBIG number (marked yellow). Fill them in Employees > Statutory."
            If report.IsDraft Then msg &= nl & nl & "Note: includes cutoffs that are not Posted yet, so the file is marked DRAFT."
            If report.Month.DraftCutoffs.Count > 0 Then
                msg &= nl & nl & "Not processed yet (not included): " & String.Join(", ", report.Month.DraftCutoffs.Select(Function(c) If(c.CutoffLabel, c.CycleType)))
            End If
            msg &= nl & nl & "Open the file now?"
            If _view.AskConfirm(msg, "Remittance Summary") Then _view.OpenFile(path)
        End Function

        ''' <summary>D15: PDF ng listahang nakikita (ang napiling agency). Save dialog muna; walang loading overlay.</summary>
        Public Sub ExportPdf()
            AppLog.Info("Export PDF clicked", "D15 Remittance")
            Dim shown = _current
            If shown Is Nothing Then
                _view.ShowMessage("Select a pay month first.")
                Return
            End If
            Dim agency = _view.GetSelectedAgency()
            If shown.RowsFor(agency).Count = 0 Then
                _view.ShowMessage("There are no employees in this list.")
                Return
            End If

            Dim name = RemittanceReport.AgencyName(agency)
            Dim fileName = IO.Path.GetFileNameWithoutExtension(_service.RemittanceFileName(shown)) & "_" & name.Replace(" ", "").Replace("-", "") & ".pdf"
            Dim path = _view.AskSavePdf(fileName)
            If String.IsNullOrWhiteSpace(path) Then Return

            Dim title = If(agency = RemittanceAgency.Tax, "WITHHOLDING TAX ON COMPENSATION", name.ToUpperInvariant() & " CONTRIBUTIONS") &
                        " - " & PayrollReportsExcel.MonthTitle(shown) & If(shown.IsDraft, "  -  DRAFT (not yet posted)", "")
            Dim employerNo = shown.Company.AgencyNo(RemittanceReport.AgencyType(agency))
            Dim subtitle = If(agency = RemittanceAgency.Tax, "Employer TIN: ", "Employer No.: ") &
                           If(String.IsNullOrWhiteSpace(employerNo), "(not set in Company Profile)", employerNo)
            Try
                _view.ExportGridPdf(path, shown.Company.CompanyName, title, subtitle)
            Catch ex As Exception
                AppLog.Warn("PDF export failed: " & ex.ToString(), "D15 Remittance")
                Dim hint = If(TypeOf ex Is IO.IOException, "Is the file open in a PDF viewer? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the PDF." & Environment.NewLine & hint & ex.Message)
                Return
            End Try

            If _view.AskConfirm($"Saved the {name} list PDF to:{Environment.NewLine}{path}{Environment.NewLine}{Environment.NewLine}Open the file now?",
                                "Remittance Summary") Then _view.OpenFile(path)
        End Sub

    End Class

End Namespace
