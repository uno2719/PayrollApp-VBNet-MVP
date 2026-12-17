Imports Payroll.PayrollProcessing.Models
Imports Payroll.PayrollProcessing.Services
Imports Payroll.PayrollProcessing.Views
Imports Payroll.GlobalShared.Models

Namespace PayrollProcessing.Presenters

    Public Class PayrollInputEntryPresenter

        Private ReadOnly _view As IPayrollInputEntryView
        Private ReadOnly _service As IPayrollInputService
        Private ReadOnly _processService As IPayrollProcessService
        Private ReadOnly _userName As String

        ' Mga column mula sa catalogs (Overtime/Holiday/Compensation/Bonus/Deduction) - pareho sa lahat ng cutoff
        Private _catalogColumns As List(Of PayrollInputColumnModel)

        ' Ang aktwal na columns ng grid ngayon = catalogs + (BASIC bilang Days Worked kung Daily Rate ang cycle ng cutoff)
        Private _columns As List(Of PayrollInputColumnModel)
        Private _showingDaysWorked As Boolean = False
        Private _basicColumnMissing As Boolean = False

        Public Sub New(view As IPayrollInputEntryView, service As IPayrollInputService,
                       processService As IPayrollProcessService, userName As String)
            _view = view
            _service = service
            _processService = processService
            _userName = userName
        End Sub

        Public Async Function LoadAsync() As Task
            Dim cutoffs = Await _service.GetCutoffsAsync()
            _view.DisplayCutoffs(cutoffs)

            _catalogColumns = Await _service.GetColumnsAsync()
            _columns = _catalogColumns
            _showingDaysWorked = False
            _basicColumnMissing = False
            _view.DisplayColumns(_columns)
        End Function

        Public Async Function LoadCutoffDataAsync(cutoffId As Integer) As Task
            ' Daily Rate cycle (hal. Daily) = ang BASIC (Basic Salary Code +) ang Days Worked column.
            ' D22: laging binubuo ang listahan ng columns na DAPAT makita, pero binubuo lang ulit ang grid kapag
            ' IBA na ito sa nakikita (ColumnSignature) - kaya hindi nawawala ang pinili ng user sa Column Chooser
            ' kapag nagpapalit-palit ng cutoff, pero lumalabas agad ang bagong/binagong code ng Payroll Settings.
            Dim needsDaysWorked = Await _service.RequiresDaysWorkedAsync(cutoffId)

            Dim basicColumn As PayrollInputColumnModel = Nothing
            Dim retroColumn As PayrollInputColumnModel = Nothing
            If needsDaysWorked Then
                basicColumn = Await _service.GetBasicDaysColumnAsync()
                ' D13: Retro days (RETRO) - kasunod ng Days Worked, Daily Rate cutoff lang.
                retroColumn = Await _service.GetRetroDaysColumnAsync()
            End If

            Dim lead As New List(Of PayrollInputColumnModel)()
            If basicColumn IsNot Nothing Then lead.Add(basicColumn)
            If retroColumn IsNot Nothing Then lead.Add(retroColumn)
            Dim wanted = If(lead.Count > 0,
                            New List(Of PayrollInputColumnModel)(lead.Concat(_catalogColumns)),
                            _catalogColumns)

            If _columns Is Nothing OrElse ColumnSignature(wanted) <> ColumnSignature(_columns) Then
                _basicColumnMissing = needsDaysWorked AndAlso basicColumn Is Nothing
                If _basicColumnMissing Then
                    _view.ShowError("This is a Daily Rate pay cycle, but 'Basic Salary Code (+)' is not set in General Settings > Code Mapping, so there is no Days Worked column yet.")
                End If
                _columns = wanted
                _showingDaysWorked = needsDaysWorked
                _view.DisplayColumns(_columns)
            End If

            Dim sheet = Await _service.GetInputDataAsync(cutoffId, _columns)
            _view.DisplayFixHints(sheet.FixHints)
            _view.DisplayData(sheet.Table)
            _view.DisplayEligibilityWarnings(sheet.Warnings)
        End Function

        ''' <summary>Save button: sine-save ang grid (walang computation). True kapag na-save.</summary>
        Public Async Function SaveAsync() As Task(Of Boolean)
            Dim cutoffId = _view.GetSelectedCutoffId()
            If Not cutoffId.HasValue Then
                _view.ShowError("Please select a Cutoff first.")
                Return False
            End If

            Try
                Dim table = _view.GetEditedData()
                If table Is Nothing Then Return False
                Await _service.SaveInputDataAsync(cutoffId.Value, table, _columns, _userName)
                _view.MarkSaved()
                _view.ShowMessage("Saved successfully.")
                Return True
            Catch ex As PayrollInputValidationException
                _view.ShowError(ex.Message)
                Return False
            End Try
        End Function


        ''' <summary>
        ''' Process button: (1) i-save ang Input Entry, (2) i-compute lahat sa memory, (3) ipakita ang buod at humingi ng Confirm,
        ''' (4) i-save ang results at gawing Processed ang cutoff. Pwedeng ulitin hanggang hindi pa Posted.
        ''' </summary>
        Public Async Function ProcessAsync() As Task
            Dim cutoffId = _view.GetSelectedCutoffId()
            If Not cutoffId.HasValue Then
                _view.ShowError("Please select a Cutoff first.")
                Return
            End If

            Try
                Dim table = _view.GetEditedData()
                Await _service.SaveInputDataAsync(cutoffId.Value, table, _columns, _userName)
                _view.MarkSaved()

                Dim preview = Await _processService.BuildAsync(cutoffId.Value)

                If Not _view.ConfirmProcess(preview.SummaryText()) Then
                    _view.ShowMessage("Inputs were saved. The computation was NOT saved.")
                    Return
                End If

                Await _processService.SaveAsync(preview, _userName)
                _view.ShowMessage($"Processed {preview.EmployeeCount} employee(s). See the Output tab for the results.")
            Catch ex As PayrollInputValidationException
                _view.ShowError(ex.Message)
            Catch ex As InvalidOperationException
                _view.ShowError(ex.Message)
            End Try
        End Function

        ''' <summary>
        ''' Para sa pagbalik sa Input tab (hal. galing sa Output pagkatapos mag-Post): ina-update lang ang listahan ng cutoff.
        ''' Hindi ginagalaw ang grid kung nandoon pa ang napiling cutoff, kaya hindi nawawala ang mga hindi pa na-save na input.
        ''' </summary>
        Public Async Function RefreshCutoffsAsync() As Task
            Dim cutoffs = Await _service.GetCutoffsAsync()
            _view.DisplayCutoffs(cutoffs)
        End Function

        ''' <summary>
        ''' D22: tinatawag kapag binuksan ULIT ang Payroll (naka-cache ang screen hanggang mag-logout).
        ''' Kinukuha ulit ang cutoffs at ang mga code ng Payroll Settings (bago/binago/deactivated) at ang mga empleyado.
        ''' Kapag may hindi pa naka-save sa grid, HINDI ginagalaw ang grid - paalala lang (isang beses bawat pagbabago).
        ''' True = na-refresh; False = naiwan dahil may hindi pa naka-save.
        ''' </summary>
        Public Async Function RefreshOnShowAsync() As Task(Of Boolean)
            Await RefreshCutoffsAsync()

            Dim fresh = Await _service.GetColumnsAsync()
            Dim catalogChanged = (ColumnSignature(fresh) <> ColumnSignature(_catalogColumns))

            If _view.HasUnsavedChanges Then
                Dim sig = ColumnSignature(fresh)
                If catalogChanged AndAlso sig <> _notifiedSignature Then
                    _notifiedSignature = sig
                    _view.ShowMessage("Payroll Settings changed (new, edited or deactivated codes)." & Environment.NewLine &
                                      "Save your inputs first - the columns will update the next time you open Payroll.")
                End If
                Return False
            End If

            _catalogColumns = fresh
            _notifiedSignature = Nothing

            Dim cutoffId = _view.GetSelectedCutoffId()
            If cutoffId.HasValue Then
                ' Bubuo ulit ng grid kung nagbago ang columns, at kukunin ulit ang mga empleyado/input.
                Await LoadCutoffDataAsync(cutoffId.Value)
            ElseIf catalogChanged Then
                _columns = _catalogColumns
                _showingDaysWorked = False
                _view.DisplayColumns(_columns)
            End If
            Return True
        End Function

        Private _notifiedSignature As String

        ''' <summary>Pagkakakilanlan ng hanay ng columns (code, caption, unit, default na nakikita). Pareho = hindi na bubuo ulit ng grid.</summary>
        Private Shared Function ColumnSignature(cols As List(Of PayrollInputColumnModel)) As String
            If cols Is Nothing Then Return ""
            Return String.Join("|", cols.Select(Function(c) $"{CInt(c.Category)}:{c.ColumnName}:{c.Caption}:{CInt(c.InputUnit)}:{CInt(c.ValueMode)}:{c.IsEssential}:{c.IsBasicDays}"))
        End Function

        ''' <summary>"Close this cutoff": para sa Draft na cutoff na walang empleyadong lalabas.</summary>
        Public Async Function CloseEmptyCutoffAsync() As Task
            Dim cutoffId = _view.GetSelectedCutoffId()
            If Not cutoffId.HasValue Then Return

            Try
                If Not _view.AskConfirm("This cutoff has no employees. Close it?" & Environment.NewLine & Environment.NewLine &
                                        "It will no longer appear in Input Entry. You can set it back to Draft anytime in Payroll Settings > Cut-Off.",
                                        "Close Cutoff") Then Return

                Await _service.CloseEmptyCutoffAsync(cutoffId.Value, _columns, _userName)
                _view.ShowMessage("The cutoff was closed.")
                Await RefreshCutoffsAsync()
            Catch ex As PayrollInputValidationException
                _view.ShowError(ex.Message)
            End Try
        End Function

        ' =============================================
        ' EXCEL: Export template / Import
        ' =============================================

        Private _importService As PayrollInputImportService

        Private ReadOnly Property ImportService As PayrollInputImportService
            Get
                If _importService Is Nothing Then _importService = New PayrollInputImportService(_service)
                Return _importService
            End Get
        End Property

        ''' <summary>Ang napiling cutoff (bukas pa para sa input). Nothing kapag wala.</summary>
        Private Async Function GetSelectedCutoffAsync() As Task(Of CutoffModel)
            Dim cutoffId = _view.GetSelectedCutoffId()
            If Not cutoffId.HasValue Then
                _view.ShowError("Please select a Cutoff first.")
                Return Nothing
            End If
            Dim cutoffs = Await _service.GetCutoffsAsync()
            Dim cutoff = cutoffs.FirstOrDefault(Function(c) c.CutoffID = cutoffId.Value)
            If cutoff Is Nothing Then _view.ShowError("The selected cutoff is no longer open for input.")
            Return cutoff
        End Function

        ''' <summary>Kapag may hindi pa naka-save sa grid: itanong kung ise-save muna. False = huwag ituloy.</summary>
        Private Async Function EnsureSavedAsync() As Task(Of Boolean)
            If Not _view.HasUnsavedChanges Then Return True
            If Not _view.AskConfirm("You have unsaved changes in the grid." & Environment.NewLine & Environment.NewLine &
                                    "Save them first? (Cancel = stop, nothing is changed.)", "Unsaved changes") Then Return False
            Return Await SaveAsync()
        End Function

        ''' <summary>Excel > Export template: ang cutoff na ito, naka-list na ang employees, naka-prefill ang naka-save na inputs.</summary>
        Public Async Function ExportTemplateAsync() As Task
            Dim cutoff = Await GetSelectedCutoffAsync()
            If cutoff Is Nothing Then Return
            If Not Await EnsureSavedAsync() Then Return

            ' Delivery 10: "PayrollInput_D2_Nov2026.xlsx" (galing sa cutoff label)
            Dim fileName = PayrollFileNames.PayrollInputTemplate(cutoff)
            Dim path = _view.PromptSaveExcelFile(fileName)
            If String.IsNullOrWhiteSpace(path) Then Return

            Try
                Dim count = Await ImportService.ExportTemplateAsync(path, cutoff, _columns, _view.GetVisibleColumnCodes(), _userName)
                _view.ShowMessage($"Template saved ({count} employee(s)):" & Environment.NewLine & path & Environment.NewLine & Environment.NewLine &
                                  "Fill it in, then use Excel > Import. The columns are the ones shown in the grid " &
                                  "(use Columns... to show more before exporting).")
            Catch ex As IO.IOException
                _view.ShowError("Can't save the file. If it is open in Excel, close it first." & Environment.NewLine & ex.Message)
            End Try
        End Function

        ''' <summary>Excel > Import: preview/validation sa form; kapag na-import (na-save na), reload + tanong kung ipo-Process.</summary>
        Public Async Function ImportAsync() As Task
            Dim cutoff = Await GetSelectedCutoffAsync()
            If cutoff Is Nothing Then Return
            If Not Await EnsureSavedAsync() Then Return

            Dim basicColumn = Await _service.GetBasicDaysColumnAsync()
            Dim known As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In _catalogColumns
                known.Add(c.ColumnName)
            Next
            For Each c In _columns
                known.Add(c.ColumnName)
            Next
            If basicColumn IsNot Nothing Then known.Add(basicColumn.ColumnName)

            Dim context As New PayrollInputImportContext With {
                .Cutoff = cutoff,
                .Columns = _columns,
                .BasicCode = basicColumn?.ColumnName,
                .KnownCodes = known,
                .Service = ImportService,
                .UserName = _userName
            }

            If Not _view.ShowImportDialog(context) Then Return

            ' Na-save na: i-reload ang grid, saka itanong kung ipo-Process na.
            Await LoadCutoffDataAsync(cutoff.CutoffID)
            If _view.AskConfirm("The inputs were imported and saved." & Environment.NewLine & Environment.NewLine &
                                "Process this cutoff now?", "Process") Then
                Await ProcessAsync()
            End If
        End Function

    End Class

End Namespace