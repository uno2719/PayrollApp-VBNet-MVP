Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Services
Imports Payroll.PayrollReports.Views

Namespace PayrollReports.Presenters

    ''' <summary>Reports > Payroll Register: isang cutoff, o lahat ng cutoff ng isang pay date (Group by pay date).</summary>
    Public Class PayrollRegisterPresenter

        Private ReadOnly _view As IPayrollRegisterView
        Private ReadOnly _service As IPayrollReportsService
        Private _current As RegisterTable
        Private _version As Integer = 0

        Public Sub New(view As IPayrollRegisterView, service As IPayrollReportsService)
            _view = view
            _service = service
        End Sub

        Public ReadOnly Property Current As RegisterTable
            Get
                Return _current
            End Get
        End Property

        ''' <summary>Processed/Posted na cutoffs (may results). selectCutoffIds: piliin ang cutoff / pay date na may unang ID.</summary>
        Public Async Function LoadAsync(Optional selectCutoffIds As List(Of Integer) = Nothing) As Task
            Dim cutoffs = Await _service.GetRegisterCutoffsAsync()
            If _view.IsGroupByPayDate() Then
                Dim groups = cutoffs.
                    GroupBy(Function(c) EffectivePayDate(c)).
                    OrderByDescending(Function(g) g.Key).
                    Select(Function(g) New PayDateGroupModel With {
                        .PayDate = g.Key,
                        .Cutoffs = g.OrderBy(Function(c) c.CutoffStart).ThenBy(Function(c) c.CycleType).ToList()}).
                    ToList()
                _view.DisplayPayDates(groups, selectCutoffIds)
            Else
                _view.DisplayCutoffs(cutoffs, selectCutoffIds)
            End If
        End Function

        Public Shared Function EffectivePayDate(c As CutoffModel) As Date
            Return If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).Date
        End Function

        ''' <summary>
        ''' Binubuo ulit ang register (tuwing magpapalit ng cutoff o option). Kapag may naunang tawag na hindi pa tapos,
        ''' ang pinakahuli lang ang ipinapakita (_version).
        ''' </summary>
        Public Async Function BuildAsync() As Task
            Dim myVersion = Threading.Interlocked.Increment(_version)
            Dim cutoffs = _view.GetSelectedCutoffs()
            If cutoffs.Count = 0 Then
                _current = Nothing
                _view.DisplayRegister(Nothing)
                Return
            End If

            Dim options = _view.GetOptions()
            options.GeneratedBy = AppSession.CurrentUser
            _view.SetBusy(True)
            Try
                Dim table = Await _service.BuildRegisterAsync(cutoffs.Select(Function(c) c.CutoffID).ToList(), options)
                If myVersion <> _version Then Return
                _current = table
                _view.DisplayRegister(table)
            Finally
                _view.SetBusy(False)
            End Try
        End Function

        ''' <summary>
        ''' ORDER (mahalaga): Save dialog MUNA, bago ang loading overlay. Kapag sinundan agad ng dialog ang
        ''' pagsara ng overlay (ibang thread ang overlay ng DevExpress), puwedeng maging "owner" ng dialog ang
        ''' nagsasarang overlay - nawawala ang form at nagsasara ang app (iyon ang crash noong 2026-12-02).
        ''' </summary>
        Public Async Function ExportAsync() As Task
            AppLog.Info("Export clicked", "D12 Register")
            Dim cutoffs = _view.GetSelectedCutoffs()
            If cutoffs.Count = 0 Then
                _view.ShowMessage("Select a cutoff first.")
                Return
            End If
            Dim shown = _current
            If shown Is Nothing OrElse shown.Rows.Count = 0 Then
                _view.ShowMessage("No employees in the selected cutoff(s).")
                Return
            End If

            ' 1) Save dialog - walang overlay na nakabukas
            Dim path = _view.AskSaveFile(_service.RegisterFileName(shown))
            If String.IsNullOrWhiteSpace(path) Then Return
            AppLog.Info("Save dialog OK: " & path, "D12 Register")

            ' 2) Bagong kuha ng data (baka may nag-Process/Post habang nakabukas) + sulat ng Excel, iisang loading
            Dim options = _view.GetOptions()
            options.GeneratedBy = AppSession.CurrentUser
            Dim table As RegisterTable = Nothing
            Dim failure As Exception = Nothing
            _view.SetBusy(True)
            Try
                table = Await _service.BuildRegisterAsync(cutoffs.Select(Function(c) c.CutoffID).ToList(), options)
                Await _service.ExportRegisterAsync(table, path)
            Catch ex As Exception
                failure = ex
            Finally
                _view.SetBusy(False)
            End Try

            If failure IsNot Nothing Then
                AppLog.Warn("Export failed: " & failure.ToString(), "D12 Register")
                Dim hint = If(TypeOf failure Is IO.IOException, "Is the file open in Excel? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the Payroll Register." & Environment.NewLine & hint & failure.Message)
                Return
            End If

            Threading.Interlocked.Increment(_version)
            _current = table
            _view.DisplayRegister(table)

            Dim nl = Environment.NewLine
            Dim msg = $"Saved the Payroll Register ({table.Rows.Count} employee row(s)) to:{nl}{path}"
            If table.IsDraft Then msg &= nl & nl & "Note: not all cutoffs are Posted yet, so the file is marked DRAFT."
            If table.MismatchCount > 0 Then
                msg &= nl & nl & $"WARNING: {table.MismatchCount} row(s) do not match their detail lines (see the Check column). Re-process the cutoff."
            End If
            msg &= nl & nl & "Open the file now?"
            If _view.AskConfirm(msg, "Payroll Register") Then _view.OpenFile(path)
        End Function

        ''' <summary>
        ''' D15: PDF ng nakikitang register (parehong grouping at options ng screen). Walang loading overlay:
        ''' Save dialog muna, tapos sulat sa UI thread.
        ''' </summary>
        Public Sub ExportPdf()
            AppLog.Info("Export PDF clicked", "D15 Register")
            Dim shown = _current
            If shown Is Nothing OrElse shown.Rows.Count = 0 Then
                _view.ShowMessage("No employees in the selected cutoff(s).")
                Return
            End If

            Dim path = _view.AskSavePdf(_service.PdfFileName(_service.RegisterFileName(shown)))
            If String.IsNullOrWhiteSpace(path) Then Return

            Dim title = "PAYROLL REGISTER" & shown.AllowanceNote.ToUpperInvariant() & If(shown.IsDraft, "  -  DRAFT (not yet posted)", "")
            Dim subtitle = "Period: " & shown.PeriodText & "     Pay date: " & shown.PayDateText
            Try
                _view.ExportGridPdf(path, shown.Company.CompanyName, title, subtitle)
            Catch ex As Exception
                AppLog.Warn("PDF export failed: " & ex.ToString(), "D15 Register")
                Dim hint = If(TypeOf ex Is IO.IOException, "Is the file open in a PDF viewer? Close it and try again." & Environment.NewLine, "")
                _view.ShowError("Could not save the PDF." & Environment.NewLine & hint & ex.Message)
                Return
            End Try

            If _view.AskConfirm($"Saved the Payroll Register PDF to:{Environment.NewLine}{path}{Environment.NewLine}{Environment.NewLine}Open the file now?",
                                "Payroll Register") Then _view.OpenFile(path)
        End Sub

    End Class

End Namespace
