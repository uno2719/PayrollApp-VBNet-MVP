Imports Payroll.GlobalShared.Models

Namespace StatutorySettings.Presenters

    ''' <summary>
    ''' Isang tab ng Settings > Statutory (SSS / PhilHealth / Pag-IBIG).
    ''' #6 Delivery 9: may "version" na ang table (Effective From). Ang grid ay nagpapakita ng IISANG version lang
    ''' (piliin sa dropdown); ang bagong bracket ay pumapasok sa napiling version. "New version" = kopya ng napiling
    ''' version sa bagong Effective From (o, kung wala pang laman ang table, isang walang lamang unang version).
    ''' </summary>
    Public Class StatutorySettingsPresenter

        Private ReadOnly _view As Views.IStatutorySettingsMaintenanceView
        Private ReadOnly _service As Services.IStatutorySettingsService
        Private ReadOnly _tableName As String
        Private ReadOnly _userName As String

        Private _selectedId As Integer = 0
        Private _isNewMode As Boolean = False
        Private ReadOnly _state As New EffectiveVersionState(Of StatutoryBracketModel)()

        Public Sub New(
            view As Views.IStatutorySettingsMaintenanceView,
            service As Services.IStatutorySettingsService,
            tableName As String,
            userName As String)

            _view = view
            _service = service
            _tableName = tableName
            _userName = userName
        End Sub

        Public Async Function LoadAsync() As Task
            Await LoadListAsync()

            _selectedId = 0
            _isNewMode = False

            _view.ClearFields()
            _view.SetFormMode(False, False)
        End Function

        Private Async Function LoadListAsync() As Task
            _state.Load(Await _service.GetAllAsync(_tableName), Date.Today)
            BindState()
        End Function

        ' Dropdown + grid ayon sa kasalukuyang estado (walang database call).
        Private Sub BindState()
            _view.BindVersions(_state.Items, _state.SelectedItem)
            _view.BindList(_state.RowsOfSelected)
        End Sub

        ' =============================================
        ' #6 VERSIONS
        ' =============================================

        ''' <summary>Ang napiling version (Effective From). Nothing kung wala pang laman ang table.</summary>
        Public ReadOnly Property SelectedVersion As Date?
            Get
                Return _state.Selected
            End Get
        End Property

        Public ReadOnly Property HasAnyVersion As Boolean
            Get
                Return _state.HasAnyVersion
            End Get
        End Property

        ''' <summary>Mungkahing petsa para sa prompt ng "New version".</summary>
        Public Function SuggestNewVersionDate() As Date
            Return _state.SuggestNewVersionDate()
        End Function

        ''' <summary>Tinatawag ng View kapag pumili sa dropdown.</summary>
        Public Sub SelectVersion(version As Date)
            If _state.Selected.HasValue AndAlso _state.Selected.Value = version.Date Then Return
            If Not _state.Select(version) Then Return

            _selectedId = 0
            _isNewMode = False
            _view.BindList(_state.RowsOfSelected)
            _view.ClearFields()
            _view.SetFormMode(False, False)
        End Sub

        ''' <summary>
        ''' "New version": kinokopya ang napiling version sa bagong Effective From (tapos i-edit ang rates doon).
        ''' Kung wala pang laman ang table: gagawa ng walang lamang unang version (mase-save kasama ng unang bracket).
        ''' </summary>
        Public Async Function CreateVersionAsync(newDate As Date) As Task
            If _state.AllRows.Count = 0 Then
                Dim err = _state.StartPending(newDate)
                If err IsNot Nothing Then
                    _view.ShowError(err)
                    Return
                End If
                BindState()
                _view.ClearFields()
                _view.SetFormMode(False, False)
                _view.ShowMessage($"Version effective {newDate:yyyy-MM-dd} created. Click New to add its brackets " &
                                  "(it is saved together with the first bracket).")
                Return
            End If

            If Not _state.Selected.HasValue OrElse _state.IsSelectedPending Then
                _view.ShowError("Select the version to copy first.")
                Return
            End If

            Dim source = _state.Selected.Value
            Dim result = Await _service.CopyVersionAsync(_tableName, source, newDate, _userName)
            If Not result.Success Then
                _view.ShowError(result.ErrorMessage)
                Return
            End If

            _state.Load(Await _service.GetAllAsync(_tableName), Date.Today)
            _state.Select(newDate)
            BindState()

            _selectedId = 0
            _isNewMode = False
            _view.ClearFields()
            _view.SetFormMode(False, False)
            _view.ShowMessage($"New version effective {newDate:yyyy-MM-dd} created as a copy of {source:yyyy-MM-dd}. " &
                              "Edit its brackets to the new rates.")
        End Function

        ''' <summary>"Change date": para sa maling Effective From lang (hindi pwede kapag nagamit na sa processed payroll).</summary>
        Public Async Function ChangeVersionDateAsync(newDate As Date) As Task
            If Not _state.Selected.HasValue Then
                _view.ShowError("Select a version first.")
                Return
            End If

            If _state.IsSelectedPending Then
                Dim err = _state.ChangePending(newDate)
                If err IsNot Nothing Then
                    _view.ShowError(err)
                    Return
                End If
                BindState()
                Return
            End If

            Dim oldDate = _state.Selected.Value
            Dim result = Await _service.ChangeVersionDateAsync(_tableName, oldDate, newDate, _userName)
            If Not result.Success Then
                _view.ShowError(result.ErrorMessage)
                Return
            End If

            _state.Load(Await _service.GetAllAsync(_tableName), Date.Today)
            _state.Select(newDate)
            BindState()

            _selectedId = 0
            _isNewMode = False
            _view.ClearFields()
            _view.SetFormMode(False, False)
            _view.ShowMessage($"Effective From changed: {oldDate:yyyy-MM-dd} -> {newDate:yyyy-MM-dd}.")
        End Function

        ' =============================================
        ' BRACKETS (sa loob ng napiling version)
        ' =============================================

        Public Sub StartNew()

            If Not _state.Selected.HasValue Then
                _view.ShowError("This table has no version yet. Click 'New version' first and enter its Effective From date.")
                Return
            End If

            _selectedId = 0
            _isNewMode = True

            _view.ClearFields()
            _view.IsActive = True
            _view.SetFormMode(True, True)

        End Sub

        ' Tinatawag ng View kapag pinili ang isang row - display lang,
        ' hindi pa edit mode, kagaya ng LookupPresenter.
        Public Sub SelectItem(id As Integer)

            _selectedId = id
            _isNewMode = False

            Dim selected = _state.RowsOfSelected.FirstOrDefault(
                Function(x) x.Id = id)

            If selected IsNot Nothing Then
                _view.SalaryFrom = selected.SalaryFrom
                _view.SalaryTo = selected.SalaryTo
                _view.EEShare = selected.EEShare
                _view.EEContriType = selected.EEContriType
                _view.ERShare = selected.ERShare
                _view.ERContriType = selected.ERContriType
                _view.ECCAmount = selected.ECCAmount
                _view.EEMPF = selected.EEMPF
                _view.ERMPF = selected.ERMPF
                _view.IsActive = selected.IsActive
            End If

            _view.SetFormMode(False, False)

        End Sub

        Public Sub StartEdit()

            If _selectedId = 0 Then
                _view.ShowError("Please select a bracket first.")
                Return
            End If

            _isNewMode = False
            _view.SetFormMode(True, False)

        End Sub

        Public Async Function SaveAsync() As Task

            ' Bagong bracket -> sa napiling version. Edit -> nananatili sa version ng row.
            Dim version As Date
            If _isNewMode Then
                If Not _state.Selected.HasValue Then
                    _view.ShowError("Select a version first.")
                    Return
                End If
                version = _state.Selected.Value
            Else
                Dim existing = _state.AllRows.FirstOrDefault(Function(x) x.Id = _selectedId)
                version = If(existing IsNot Nothing, existing.EffectiveFrom, _state.Selected.GetValueOrDefault())
            End If

            Dim item As New StatutoryBracketModel With {
                .Id = _selectedId,
                .EffectiveFrom = version,
                .SalaryFrom = _view.SalaryFrom,
                .SalaryTo = _view.SalaryTo,
                .EEShare = _view.EEShare,
                .EEContriType = If(_view.EEContriType, "").Trim(),
                .ERShare = _view.ERShare,
                .ERContriType = If(_view.ERContriType, "").Trim(),
                .ECCAmount = _view.ECCAmount,
                .EEMPF = _view.EEMPF,
                .ERMPF = _view.ERMPF,
                .IsActive = _view.IsActive
            }

            Dim result = Await _service.SaveAsync(_tableName, item, _userName)

            If Not result.Success Then
                _view.ShowError(result.ErrorMessage)
                Return
            End If

            If _isNewMode Then
                _view.ShowMessage("Bracket added.")
            Else
                _view.ShowMessage("Bracket updated.")
            End If

            _selectedId = 0
            _isNewMode = False

            _view.ClearFields()
            _view.SetFormMode(False, False)

            Await LoadListAsync()

        End Function

        Public Sub CancelEdit()

            If _selectedId > 0 AndAlso Not _isNewMode Then
                SelectItem(_selectedId)
            Else
                _selectedId = 0
                _isNewMode = False

                _view.ClearFields()
                _view.SetFormMode(False, False)
            End If

        End Sub

        Public Async Function ToggleActiveSelectedAsync() As Task

            If _selectedId = 0 Then
                _view.ShowError("Please select a bracket first.")
                Return
            End If

            Dim newStatus = Not _view.IsActive

            Await _service.SetActiveStatusAsync(_tableName, _selectedId, newStatus, _userName)

            _view.IsActive = newStatus

            If newStatus Then
                _view.ShowMessage("Bracket reactivated.")
            Else
                _view.ShowMessage("Bracket deactivated.")
            End If

            Await LoadListAsync()

        End Function

        ' True na pagbura (admin lang). Ang password/double-confirm ay ginagawa na ng View
        ' bago tawagin ito. Kapag in-use, hindi buburahin at ituturo sa Deactivate.
        Public Function HasSelection() As Boolean
            Return _selectedId > 0
        End Function

        ' True kung ine-edit ang EXISTING na record (hindi bagong entry).
        Public Function IsEditingExisting() As Boolean
            Return (Not _isNewMode) AndAlso _selectedId > 0
        End Function

        Public Async Function DeleteSelectedAsync() As Task

            If _selectedId = 0 Then
                _view.ShowError("Please select an entry first.")
                Return
            End If

            Dim result = Await _service.DeleteAsync(_tableName, _selectedId)

            If Not result.Success Then
                _view.ShowError(result.Message)
                Return
            End If

            _view.ShowMessage("Bracket deleted.")

            _selectedId = 0
            _isNewMode = False

            _view.ClearFields()
            _view.SetFormMode(False, False)

            Await LoadListAsync()

        End Function


        ' =============================================
        ' EXCEL IMPORT - dumadaan pa rin bawat row sa
        ' _service.SaveAsync (kaya same overlap/range check gaya
        ' ng manual Add), kaya hindi na kailangan ng bagong
        ' validation path para lang sa import.
        ' #6: may optional na "EffectiveFrom" column. Kapag blangko/wala,
        ' sa napiling version papasok ang row.
        ' =============================================
        Public Async Function ImportFromExcelAsync(filePath As String) As Task

            Dim rows As List(Of Dictionary(Of String, String))
            Try
                rows = ExcelHelper.ReadWorksheet(filePath)
            Catch ex As Exception
                _view.ShowError($"The file cannot be opened: {ex.Message}")
                Return
            End Try

            If rows.Count = 0 Then
                _view.ShowError("An empty row was read from the Excel file.")
                Return
            End If

            Dim successCount As Integer = 0
            Dim errors As New List(Of String)

            For i = 0 To rows.Count - 1
                ' +2 dahil row 1 sa Excel ay header, at 1-based ang Excel rows
                Dim excelRowNumber = i + 2
                Dim row = rows(i)

                Try
                    Dim effText = ExcelHelper.GetValueOrEmpty(row, "EffectiveFrom")
                    Dim eff As Date
                    If String.IsNullOrWhiteSpace(effText) Then
                        If Not _state.Selected.HasValue Then
                            errors.Add($"Row {excelRowNumber}: EffectiveFrom is blank and no version is selected.")
                            Continue For
                        End If
                        eff = _state.Selected.Value
                    ElseIf Not EffectiveTableRules.TryParseEffectiveFrom(effText, eff) Then
                        errors.Add($"Row {excelRowNumber}: EffectiveFrom '{effText}' is not a valid date (use yyyy-MM-dd).")
                        Continue For
                    End If

                    Dim item As New StatutoryBracketModel With {
                        .EffectiveFrom = eff,
                        .SalaryFrom = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "SalaryFrom")),
                        .SalaryTo = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "SalaryTo")),
                        .EEShare = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "EEShare")),
                        .EEContriType = ExcelHelper.GetValueOrEmpty(row, "EEContriType").Trim(),
                        .ERShare = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "ERShare")),
                        .ERContriType = ExcelHelper.GetValueOrEmpty(row, "ERContriType").Trim(),
                        .ECCAmount = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "ECCAmount")),
                        .EEMPF = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "EEMPF")),
                        .ERMPF = ExcelHelper.ParseDecimalOrDefault(ExcelHelper.GetValueOrEmpty(row, "ERMPF")),
                        .IsActive = ExcelHelper.ParseBoolOrDefault(ExcelHelper.GetValueOrEmpty(row, "IsActive"))
                    }

                    Dim result = Await _service.SaveAsync(_tableName, item, _userName)

                    If result.Success Then
                        successCount += 1
                    Else
                        errors.Add($"Row {excelRowNumber}: {result.ErrorMessage}")
                    End If

                Catch ex As Exception
                    errors.Add($"Row {excelRowNumber}: {ex.Message}")
                End Try
            Next

            Await LoadListAsync()

            Dim summary As New System.Text.StringBuilder()
            summary.AppendLine($"{successCount} of {rows.Count} row(s) na-import.")

            If errors.Count > 0 Then
                summary.AppendLine()
                summary.AppendLine("Mga hindi na-import:")
                For Each errorLine In errors
                    summary.AppendLine($"- {errorLine}")
                Next
                _view.ShowError(summary.ToString())
            Else
                _view.ShowMessage(summary.ToString())
            End If

        End Function


        ' =============================================
        ' EXCEL EXPORT - kasabay na "template" (headers lang kapag
        ' walang laman ang list) at data backup (headers + current
        ' rows kapag may laman na). #6: ang NAPILING version lang.
        ' =============================================
        Public Async Function ExportToExcelAsync(filePath As String, sheetLabel As String) As Task

            Dim headers As New List(Of String) From {
                "EffectiveFrom", "SalaryFrom", "SalaryTo", "EEShare", "EEContriType",
                "ERShare", "ERContriType", "ECCAmount", "EEMPF", "ERMPF", "IsActive"
            }

            _state.Load(Await _service.GetAllAsync(_tableName), Date.Today)
            Dim data = _state.RowsOfSelected

            Dim rows As New List(Of List(Of String))
            For Each item In data
                rows.Add(New List(Of String) From {
                    item.EffectiveFrom.ToString("yyyy-MM-dd"),
                    item.SalaryFrom.ToString(),
                    item.SalaryTo.ToString(),
                    item.EEShare.ToString(),
                    item.EEContriType,
                    item.ERShare.ToString(),
                    item.ERContriType,
                    item.ECCAmount.ToString(),
                    item.EEMPF.ToString(),
                    item.ERMPF.ToString(),
                    item.IsActive.ToString()
                })
            Next

            Try
                ExcelHelper.WriteWorksheet(filePath, sheetLabel, headers, rows)
                _view.ShowMessage($"Exported to: {filePath}")
            Catch ex As Exception
                _view.ShowError($"Cannot be exported: {ex.Message}")
            End Try

        End Function

    End Class

End Namespace
