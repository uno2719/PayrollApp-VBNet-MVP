Imports System.Globalization
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.ThirteenthMonthPay.Services
Imports Payroll.ThirteenthMonthPay.Views

Namespace ThirteenthMonthPay.Presenters

    ''' <summary>
    ''' D14: 13th Month Pay. Daloy: New -> Compute -> i-edit ang grid -> Save -> Post (FINAL) -> bank file / payslips / register.
    ''' Patakaran: file dialog MUNA bago ang loading overlay; mga mensahe PAGKATAPOS isara ang overlay.
    ''' </summary>
    Public Class ThirteenthMonthPayPresenter

        Private ReadOnly _view As IThirteenthMonthPayView
        Private ReadOnly _service As ThirteenthMonthPayService
        Private _release As ThirteenthMonthRelease
        Private _rows As New List(Of ThirteenthMonthPayRow)()
        Private _brackets As New Dictionary(Of String, List(Of IncomeTaxBracketModel))()
        Private _version As Integer = 0

        Public Sub New(view As IThirteenthMonthPayView, service As ThirteenthMonthPayService)
            _view = view
            _service = service
        End Sub

        ''' <summary>May binago sa grid na hindi pa nase-save.</summary>
        Public Property IsDirty As Boolean

        Private Shared ReadOnly Property User As String
            Get
                Return AppSession.CurrentUser
            End Get
        End Property

        ' =============================================
        ' LOAD
        ' =============================================

        Public Async Function LoadAsync(Optional selectId As Integer = 0) As Task
            If Not Await ConfirmLeaveAsync() Then Return
            Dim keep = If(selectId <> 0, selectId, If(_view.GetSelectedRelease()?.ReleaseId, 0))
            _view.DisplayReleases(Await _service.GetReleasesAsync(), keep)
            Await ShowSelectedAsync()
        End Function

        Public Async Function ShowSelectedAsync() As Task
            Dim myVersion = Threading.Interlocked.Increment(_version)
            Dim rel = _view.GetSelectedRelease()
            IsDirty = False
            If rel Is Nothing Then
                _release = Nothing
                _rows = New List(Of ThirteenthMonthPayRow)()
                _view.DisplayRows(Nothing, _rows)
                Return
            End If

            _view.SetBusy(True)
            Try
                Dim brackets = Await _service.LoadTaxBracketsAsync(rel.PayDate)
                Dim rows = Await _service.GetRowsAsync(rel, brackets)
                If myVersion <> _version Then Return
                _release = rel
                _brackets = brackets
                _rows = rows
                _view.DisplayRows(rel, rows)
            Finally
                _view.SetBusy(False)
            End Try
        End Function

        ''' <summary>Kung may hindi pa nase-save: itanong. False = huwag tumuloy.</summary>
        Public Async Function ConfirmLeaveAsync() As Task(Of Boolean)
            _view.CommitEdits()
            If Not IsDirty OrElse _release Is Nothing OrElse _release.IsPosted Then Return True
            If _view.AskConfirm("Save the changes you made in the list first?" & Environment.NewLine & "(No = discard them)", "13th Month Pay") Then
                Await SaveAsync(False)
            End If
            IsDirty = False
            Return True
        End Function

        ''' <summary>Nag-edit ang user ng isang row (Include / estimate / tax / remarks).</summary>
        Public Sub RowEdited(row As ThirteenthMonthPayRow)
            If _release Is Nothing OrElse _release.IsPosted OrElse row Is Nothing Then Return
            If row.Remarks IsNot Nothing AndAlso row.Remarks.Length > 200 Then row.Remarks = row.Remarks.Substring(0, 200)
            ThirteenthMonthRules.Compute(row, _release, _brackets)
            IsDirty = True
        End Sub

        ''' <summary>Ibinabalik sa awtomatiko ang row.</summary>
        Public Sub ResetRow(row As ThirteenthMonthPayRow)
            If _release Is Nothing OrElse _release.IsPosted OrElse row Is Nothing Then Return
            row.IncludeOverride = Nothing
            row.DailyEstimateOverride = Nothing
            row.TaxOverride = Nothing
            RowEdited(row)
            _view.RefreshRows()
        End Sub

        ' =============================================
        ' RELEASE
        ' =============================================

        Public Async Function NewReleaseAsync() As Task
            If Not Await ConfirmLeaveAsync() Then Return
            Dim y = Date.Today.Year
            Dim rel As New ThirteenthMonthRelease With {
                .PayYear = y, .Title = $"13th Month Pay {y}", .PayDate = New Date(y, 12, 15), .CoverTo = New Date(y, 12, 31), .PercentToDate = 100D}
            If Not _view.EditRelease(rel) Then Return
            rel.ReleaseId = Await _service.SaveReleaseAsync(rel, User)
            Await LoadAsync(rel.ReleaseId)
            Await ComputeAsync()
        End Function

        Public Async Function EditReleaseAsync() As Task
            If Not RequireDraft() Then Return
            If Not Await ConfirmLeaveAsync() Then Return
            Dim rel = _release
            Dim copy As New ThirteenthMonthRelease With {
                .ReleaseId = rel.ReleaseId, .PayYear = rel.PayYear, .Title = rel.Title, .PayDate = rel.PayDate, .CoverTo = rel.CoverTo,
                .PercentToDate = rel.PercentToDate, .PayWithPayroll = rel.PayWithPayroll}
            If Not _view.EditRelease(copy) Then Return
            Await _service.SaveReleaseAsync(copy, User)
            Await LoadAsync(copy.ReleaseId)
            Await ComputeAsync()
        End Function

        Public Async Function DeleteReleaseAsync() As Task
            If Not RequireDraft() Then Return
            If Not _view.AskConfirm($"Delete ""{_release.Title}"" and its computation?", "Delete", True) Then Return
            Await _service.DeleteReleaseAsync(_release, User)
            IsDirty = False
            _release = Nothing
            Await LoadAsync()
        End Function

        Public Async Function SettingsAsync() As Task
            Dim s = Await _service.GetSettingsAsync()
            Dim b = Await _service.GetBonusFlagsAsync()
            If Not _view.EditSettings(s, b) Then Return
            Await _service.SaveSettingsAsync(s, b, User)
            _view.ShowMessage("Settings saved. Click Compute to apply them to a Draft release.")
        End Function

        ' =============================================
        ' COMPUTE / SAVE / POST
        ' =============================================

        Public Async Function ComputeAsync() As Task
            If Not RequireDraft() Then Return
            If Not Await ConfirmLeaveAsync() Then Return
            Dim rel = _release
            Dim rows As List(Of ThirteenthMonthPayRow) = Nothing
            _view.SetBusy(True)
            Try
                _brackets = Await _service.LoadTaxBracketsAsync(rel.PayDate)
                rows = Await _service.ComputeAsync(rel, User)
            Finally
                _view.SetBusy(False)
            End Try
            _rows = rows
            IsDirty = False
            _view.DisplayRows(rel, rows)
        End Function

        Public Async Function SaveAsync(Optional showDone As Boolean = True) As Task
            If Not RequireDraft() Then Return
            _view.CommitEdits()
            _view.SetBusy(True)
            Try
                Await _service.SaveRowsAsync(_release, _rows, User)
            Finally
                _view.SetBusy(False)
            End Try
            IsDirty = False
            If showDone Then _view.ShowMessage("Saved.")
        End Function

        Public Async Function PostAsync() As Task
            If Not RequireDraft() Then Return
            If Not AppSession.IsAdmin Then
                _view.ShowError("Only an Admin can post.")
                Return
            End If
            _view.CommitEdits()
            Dim blockers = ThirteenthMonthPayService.PostBlockers(_release, _rows)
            If blockers.Count > 0 Then
                _view.ShowError("Nothing was posted. These need to be fixed first:" & Environment.NewLine & Environment.NewLine &
                                String.Join(Environment.NewLine, blockers.Select(Function(b) "- " & b)))
                Return
            End If

            Dim nl = Environment.NewLine
            Dim included = _rows.Where(Function(x) x.IsIncluded).ToList()
            Dim warned = included.Where(Function(x) x.HasWarning).Count()
            Dim msg = $"Post ""{_release.Title}""?{nl}{nl}" &
                      $"Employees: {included.Count}{nl}Gross: {included.Sum(Function(x) x.Gross):N2}{nl}" &
                      $"LWOP / late: {included.Sum(Function(x) x.Lwop + x.Late):N2}{nl}Tax: {included.Sum(Function(x) x.Tax):N2}{nl}" &
                      $"Net: {included.Sum(Function(x) x.NetPay):N2}{nl}Pay date: {_release.PayDate:MMM d, yyyy}{nl}"
            If warned > 0 Then msg &= $"{nl}NOTE: {warned} included employee(s) have warnings (see the Status column).{nl}"
            If _release.PayWithPayroll Then
                msg &= $"{nl}Paid together with payroll: export the payroll bank file AFTER posting this (export again if you already did).{nl}"
            End If
            msg &= $"{nl}POSTING IS FINAL. The amounts will be locked and included in the Withholding Tax report."
            If Not _view.AskConfirm(msg, "Post 13th Month", True) Then Return

            Dim id = _release.ReleaseId
            _view.SetBusy(True)
            Try
                Await _service.SaveRowsAsync(_release, _rows, User)
                IsDirty = False
                Await _service.PostAsync(_release, _rows, User)
            Finally
                _view.SetBusy(False)
            End Try
            Await LoadAsync(id)
        End Function

        ' =============================================
        ' OUTPUTS
        ' =============================================

        Public Async Function ExportBankAsync(kind As String) As Task
            If Not RequirePosted("The bank file is available after posting, so the amounts can no longer change.") Then Return
            If _release.PayWithPayroll Then
                _view.ShowMessage("This release is paid together with payroll: it is added automatically to the bank file in Payroll > Output for the same pay date." &
                                  Environment.NewLine & "No separate file is made, so nobody is paid twice.")
                Return
            End If

            Dim plan = Await _service.BuildExportPlanAsync(_release, kind)
            If plan.Rows.Count = 0 Then
                If plan.Skipped.Count > 0 Then
                    _view.ShowError("Nothing can be exported for this list." & Environment.NewLine & Environment.NewLine & plan.SkippedText(asPrompt:=False))
                Else
                    _view.ShowMessage("Nobody is paid through this list.")
                End If
                Return
            End If
            If plan.Skipped.Count > 0 AndAlso Not _view.AskConfirm(plan.SkippedText() & Environment.NewLine & "(Yes = skip them and continue)", "Employees that will be skipped") Then Return

            If kind = ExportFormat.BdoDirect Then
                Dim naming = Await _service.GetBdoDirectNamingAsync()
                Dim batch = AskBatch(naming)
                If Not batch.HasValue Then Return
                plan.SuggestedFileName = naming.FileNameFor(batch.Value)
            End If

            Dim path = _view.AskSaveFile("Save 13th month bank file", plan.SuggestedFileName, plan.FileFilter, plan.DefaultExt)
            If String.IsNullOrWhiteSpace(path) Then Return
            Await _service.WriteExportAsync(_release, plan, path, User)
            _view.ShowMessage($"Saved: {path}{Environment.NewLine}Employees: {plan.Rows.Count}    Total: {plan.TotalAmount:N2}")
        End Function

        ' Kapareho ng Payroll > Output: 1 hanggang 10, hindi pwedeng ulitin sa isang araw.
        Private Function AskBatch(naming As BdoDirectNaming) As Integer?
            Dim used = If(naming.UsedBatches.Count > 0, "Already used today (in this app): " & String.Join(", ", naming.UsedBatches), "No batch used yet today in this app.")
            Dim defaultText = If(naming.NextFreeBatch > 0, naming.NextFreeBatch.ToString(), "")
            Do
                Dim answer = _view.AskInput($"BDO batch number (whole number, 1 to {BdoDirectNaming.MaxBatch}, unique per day)." & Environment.NewLine & used & Environment.NewLine &
                                            $"File name will start with {naming.FilePrefix()}", "BDO Batch", defaultText)
                If String.IsNullOrWhiteSpace(answer) Then Return Nothing
                Dim n As Integer
                If Not Integer.TryParse(answer.Trim(), n) OrElse n < 1 OrElse n > BdoDirectNaming.MaxBatch Then
                    _view.ShowError($"The batch must be a whole number from 1 to {BdoDirectNaming.MaxBatch}.")
                    Continue Do
                End If
                If naming.UsedBatches.Contains(n) AndAlso
                   Not _view.AskConfirm($"Batch {n} was already used today. BDO needs a unique batch number per day. Use it anyway?", "BDO Batch", True) Then Continue Do
                Return n
            Loop
        End Function

        Public Sub ShowPayslips()
            If Not RequirePosted("Payslips can be emailed after posting.") Then Return
            Dim list = _rows.Where(Function(x) x.IsIncluded).Select(Function(x) New ThirteenthMonthRow With {
                .EmployeeNo = x.EmployeeNo, .ExcelName = x.EmployeeName, .ThirteenthMonth = x.Gross,
                .Lwop = x.Lwop + x.Late, .WithholdingTax = x.Tax, .ExcelNet = x.NetPay}).ToList()
            _view.ShowPayslips(_release, list)
        End Sub

        Private Function FileStem() As String
            Return SharedFileStorage.SanitizeFileName("13thMonthRegister_" & _release.PayYear & "_" &
                _release.PayDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) & If(_release.IsPosted, "", "_DRAFT"))
        End Function

        Public Async Function ExportRegisterAsync() As Task
            If Not RequireRows() Then Return
            _view.CommitEdits()
            Dim path = _view.AskSaveFile("Save 13th Month Register", FileStem() & ".xlsx", "Excel workbook (*.xlsx)|*.xlsx", "xlsx")
            If String.IsNullOrWhiteSpace(path) Then Return
            _view.SetBusy(True)
            Try
                Await _service.ExportRegisterAsync(_release, _rows, path, User)
            Finally
                _view.SetBusy(False)
            End Try
            If _view.AskConfirm($"Saved to:{Environment.NewLine}{path}{Environment.NewLine}{Environment.NewLine}Open the file now?", "13th Month Register") Then _view.OpenFile(path)
        End Function

        Public Async Function ExportPdfAsync() As Task
            If Not RequireRows() Then Return
            _view.CommitEdits()
            Dim company = Await _service.GetCompanyNameAsync()
            Dim path = _view.AskSaveFile("Save as PDF", FileStem() & ".pdf", "PDF file (*.pdf)|*.pdf", "pdf")
            If String.IsNullOrWhiteSpace(path) Then Return
            _view.ExportGridPdf(path, company, "13TH MONTH REGISTER - " & _release.Title.ToUpperInvariant() & If(_release.IsPosted, "", "  -  DRAFT (not yet posted)"),
                                "Pay date: " & _release.PayDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture))
            If _view.AskConfirm($"Saved to:{Environment.NewLine}{path}{Environment.NewLine}{Environment.NewLine}Open the file now?", "13th Month Register") Then _view.OpenFile(path)
        End Function

        ' =============================================
        ' OPENING / COMPARE
        ' =============================================

        Public Async Function OpeningTemplateAsync() As Task
            If _release Is Nothing Then
                _view.ShowMessage("Create or select a release first (the Opening is per year).")
                Return
            End If
            Dim path = _view.AskSaveFile("Save Opening template", $"13thMonth_Opening_{_release.PayYear}.xlsx", "Excel workbook (*.xlsx)|*.xlsx", "xlsx")
            If String.IsNullOrWhiteSpace(path) Then Return
            Await _service.WriteOpeningTemplateAsync(_release.PayYear, path)
            _view.ShowMessage($"Saved to:{Environment.NewLine}{path}{Environment.NewLine}{Environment.NewLine}" &
                              "Fill in only the employees with earnings outside this app this year. Total LWOP is the whole-year total (the app divides it by 12).")
        End Function

        Public Async Function OpeningImportAsync() As Task
            If Not RequireDraft() Then Return
            Dim path = _view.AskOpenExcel("Select the filled-in Opening template")
            If String.IsNullOrWhiteSpace(path) Then Return
            Dim errors = Await _service.ImportOpeningAsync(_release.PayYear, path, User)
            If errors.Count > 0 Then
                _view.ShowError("Nothing was imported:" & Environment.NewLine & String.Join(Environment.NewLine, errors.Take(15)) &
                                If(errors.Count > 15, Environment.NewLine & "...", ""))
                Return
            End If
            Await ComputeAsync()
        End Function

        Public Async Function CompareAsync() As Task
            If Not RequireDraft() OrElse Not RequireRows() Then Return
            _view.CommitEdits()
            Dim path = _view.AskOpenExcel("Select the 13th month Excel from Accounting")
            If String.IsNullOrWhiteSpace(path) Then Return
            Dim res = Await _service.CompareAsync(_rows, path)
            Await SaveAsync(False)
            _view.DisplayRows(_release, _rows)

            Dim nl = Environment.NewLine
            Dim same = _rows.Where(Function(x) x.RefGross.HasValue AndAlso x.CompareText = "Match").Count()
            Dim msg = $"Compared {res.Matched} employee(s): {same} match, {res.Matched - same} different.{nl}See the last columns (Excel Gross / Difference / Compare)."
            If res.NotInApp.Count > 0 Then msg &= $"{nl}{nl}In the Excel but not in this release:{nl}" & String.Join(nl, res.NotInApp.Take(10)) & If(res.NotInApp.Count > 10, nl & "...", "")
            If res.NotInExcel.Count > 0 Then msg &= $"{nl}{nl}Included here but not in the Excel:{nl}" & String.Join(nl, res.NotInExcel.Take(10)) & If(res.NotInExcel.Count > 10, nl & "...", "")
            _view.ShowMessage(msg)
        End Function

        ' =============================================
        ' HELPERS
        ' =============================================

        Private Function RequireDraft() As Boolean
            If _release Is Nothing Then
                _view.ShowMessage("Create a release first (New).")
                Return False
            End If
            If _release.IsPosted Then
                _view.ShowMessage("This release is already Posted.")
                Return False
            End If
            Return True
        End Function

        Private Function RequirePosted(reason As String) As Boolean
            If _release IsNot Nothing AndAlso _release.IsPosted Then Return True
            _view.ShowMessage("Post the release first. " & reason)
            Return False
        End Function

        Private Function RequireRows() As Boolean
            If _release IsNot Nothing AndAlso _rows.Count > 0 Then Return True
            _view.ShowMessage("Nothing to show yet. Click Compute first.")
            Return False
        End Function

    End Class

End Namespace
