Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Services
Imports Payroll.PayrollReports.Views

Namespace PayrollReports.Presenters

    ''' <summary>
    ''' D15: Reports > Withholding Tax (on Compensation). Isang pay month (BIR 1601-C) o Year to date.
    ''' D18: + Alphalist (BIR 1604-C) ng taon ng napiling buwan.
    ''' Parehong patakaran ng Remittance Summary: Save dialog MUNA bago ang loading overlay.
    ''' </summary>
    Public Class WithholdingTaxPresenter

        Private ReadOnly _view As IWithholdingTaxView
        Private ReadOnly _service As IPayrollReportsService
        Private _current As WithholdingTaxReport
        Private _version As Integer = 0

        Public Sub New(view As IWithholdingTaxView, service As IPayrollReportsService)
            _view = view
            _service = service
        End Sub

        Public ReadOnly Property Current As WithholdingTaxReport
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
                Dim report = Await _service.BuildWithholdingTaxAsync(_view.GetAllMonths(), month, options)
                If myVersion <> _version Then Return
                _current = report
                _view.DisplayReport(report)
            Finally
                _view.SetBusy(False)
            End Try
        End Function

        Public Async Function ExportAsync() As Task
            AppLog.Info("Export clicked", "D15 WithholdingTax")
            Dim month = _view.GetSelectedMonth()
            Dim shown = _current
            If month Is Nothing OrElse shown Is Nothing Then
                _view.ShowMessage("Select a pay month first.")
                Return
            End If
            If shown.IncludedCutoffs.Count = 0 Then
                _view.ShowMessage("No Posted cutoff in this period yet. Check ""Include not-yet-posted cutoffs"" to export the DRAFT figures.")
                Return
            End If

            ' 1) Save dialog - walang overlay na nakabukas
            Dim path = _view.AskSaveFile(_service.WithholdingTaxFileName(shown, ".xlsx"))
            If String.IsNullOrWhiteSpace(path) Then Return

            ' 2) Bagong kuha + sulat, iisang loading
            Dim options = _view.GetOptions()
            options.GeneratedBy = AppSession.CurrentUser
            Dim report As WithholdingTaxReport = Nothing
            Dim failure As Exception = Nothing
            _view.SetBusy(True)
            Try
                report = Await _service.BuildWithholdingTaxAsync(_view.GetAllMonths(), month, options)
                Await _service.ExportWithholdingTaxAsync(report, path)
            Catch ex As Exception
                failure = ex
            Finally
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                AppLog.Warn("Export failed: " & failure.ToString(), "D15 WithholdingTax")
                Dim hint = If(TypeOf failure Is IO.IOException, "Is the file open in Excel? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the Withholding Tax report." & Environment.NewLine & hint & failure.Message)
                Return
            End If

            Threading.Interlocked.Increment(_version)
            _current = report
            _view.DisplayReport(report)

            Dim nl = Environment.NewLine
            Dim msg = $"Saved the Withholding Tax report ({report.PeriodText}) to:{nl}{path}"
            Dim missing = report.Rows.Where(Function(x) x.MissingTin).Count()
            If missing > 0 Then msg &= nl & nl & $"{missing} employee(s) have no TIN (marked yellow). Fill them in Employees > Statutory."
            Dim unbalanced = report.Rows.Where(Function(x) Math.Abs(x.Difference) >= 0.01D).Count()
            If unbalanced > 0 Then msg &= nl & nl & $"WARNING: {unbalanced} row(s) do not balance (see the Difference column)."
            If report.IsDraft Then msg &= nl & nl & "Note: includes cutoffs that are not Posted yet, so the file is marked DRAFT."
            msg &= nl & nl & "Open the file now?"
            If _view.AskConfirm(msg, "Withholding Tax") Then _view.OpenFile(path)
        End Function

        ''' <summary>
        ''' D18: Alphalist (BIR 1604-C) ng TAON ng napiling pay month: Schedule 1, Schedule 2 (MWE), Year-end Adjustment.
        ''' Parehong patakaran: Save dialog MUNA, saka ang loading overlay. Sinusunod ang "Include not-yet-posted".
        ''' </summary>
        Public Async Function ExportAlphalistAsync() As Task
            AppLog.Info("Export Alphalist clicked", "D18 Alphalist")
            Dim month = _view.GetSelectedMonth()
            If month Is Nothing Then
                _view.ShowMessage("Select a pay month first. The alphalist covers January to December of that month's year.")
                Return
            End If
            Dim year = month.MonthKey \ 100
            Dim options = New AlphalistOptions With {
                .Year = year,
                .IncludeUnposted = _view.GetOptions().IncludeUnposted,
                .GeneratedBy = AppSession.CurrentUser}

            ' 1) Save dialog - walang overlay na nakabukas
            Dim path = _view.AskSaveAlphalist(_service.AlphalistFileName(New AlphalistReport With {.Year = year}))
            If String.IsNullOrWhiteSpace(path) Then Return

            ' 2) Kuha + sulat, iisang loading
            Dim report As AlphalistReport = Nothing
            Dim failure As Exception = Nothing
            _view.SetBusy(True)
            Try
                report = Await _service.BuildAlphalistAsync(_view.GetAllMonths(), year, options)
                Await _service.ExportAlphalistAsync(report, path)
            Catch ex As Exception
                failure = ex
            Finally
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                AppLog.Warn("Alphalist export failed: " & failure.ToString(), "D18 Alphalist")
                Dim hint = If(TypeOf failure Is IO.IOException, "Is the file open in Excel? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the Alphalist." & Environment.NewLine & hint & failure.Message)
                Return
            End If

            Dim nl = Environment.NewLine
            Dim msg = $"Saved the Alphalist (1604-C) for {year} to:{nl}{path}{nl}{nl}" &
                      $"Schedule 1 (Employees): {report.Schedule1.Count}{nl}Schedule 2 (Minimum Wage Earners): {report.Schedule2.Count}"
            If report.Warnings.Count > 0 Then
                msg &= nl & nl & "Please check:" & nl & String.Join(nl, report.Warnings.Take(6).Select(Function(w) "- " & w))
                If report.Warnings.Count > 6 Then msg &= nl & "- ... (see the Summary sheet)"
            End If
            msg &= nl & nl & "Open the file now?"
            If _view.AskConfirm(msg, "Alphalist (1604-C)") Then _view.OpenFile(path)
        End Function

        ''' <summary>PDF ng grid (UI thread, walang loading overlay).</summary>
        Public Sub ExportPdf()
            AppLog.Info("Export PDF clicked", "D15 WithholdingTax")
            Dim shown = _current
            If shown Is Nothing OrElse shown.Rows.Count = 0 Then
                _view.ShowMessage("There are no employees in this period.")
                Return
            End If

            Dim path = _view.AskSavePdf(_service.WithholdingTaxFileName(shown, ".pdf"))
            If String.IsNullOrWhiteSpace(path) Then Return

            Dim tin = shown.Company.AgencyNo(RemittanceReport.AgencyType(RemittanceAgency.Tax))
            Dim title = "WITHHOLDING TAX ON COMPENSATION - " & shown.PeriodText.ToUpperInvariant() &
                        If(shown.IsDraft, "  -  DRAFT (not yet posted)", "")
            Dim subtitle = "Employer TIN: " & If(String.IsNullOrWhiteSpace(tin), "(not set in Company Profile)", tin)
            Try
                _view.ExportGridPdf(path, shown.Company.CompanyName, title, subtitle)
            Catch ex As Exception
                AppLog.Warn("PDF export failed: " & ex.ToString(), "D15 WithholdingTax")
                Dim hint = If(TypeOf ex Is IO.IOException, "Is the file open in a PDF viewer? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the PDF." & Environment.NewLine & hint & ex.Message)
                Return
            End Try

            If _view.AskConfirm($"Saved the Withholding Tax PDF to:{Environment.NewLine}{path}{Environment.NewLine}{Environment.NewLine}Open the file now?",
                                "Withholding Tax") Then _view.OpenFile(path)
        End Sub

    End Class

End Namespace
