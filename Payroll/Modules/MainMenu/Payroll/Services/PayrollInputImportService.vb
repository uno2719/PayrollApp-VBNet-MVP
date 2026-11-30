' ============================================================
' Modules/MainMenu/Payroll/Services/PayrollInputImportService.vb
' ============================================================
' Export template / Import (Excel) ng Payroll Input Entry.
'
' Mga patakaran ng Import (para sa mga code column na NASA file lang; ang wala sa file ay hindi ginagalaw):
'   - May halaga (> 0)  = iyon ang Input.
'   - Blangko o 0       = walang Input (buburahin ang dating Input ng code na iyon) - default.
'                         Kapag naka-check ang "Only update cells that have a value": hindi ginagalaw.
'   - 0 sa cell na may Fix Transaction + naka-check ang "0 skips Fix" = hindi ibibigay ang Fix ngayong cutoff.
'     (Hindi ito default: puro 0 ang lumang uploader, kaya mabubura ang lahat ng Fix kung default ito.)
'   - Ang empleyadong wala sa file ay hindi ginagalaw.
' Sine-save gamit ang parehong SaveInputDataAsync ng grid (parehong validation, iisang transaction).
' ============================================================
Imports System.Data
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollProcessing.Models

Namespace PayrollProcessing.Services

    Public Class PayrollInputImportService

        Private ReadOnly _input As IPayrollInputService

        Public Sub New(inputService As IPayrollInputService)
            _input = inputService
        End Sub

        ' =============================================
        ' EXPORT
        ' =============================================

        ''' <summary>
        ''' Template ng cutoff. Kasama ang mga column na nakikita sa grid (<paramref name="visibleCodes"/>), ang may naka-save
        ''' na laman o may Fix Transaction, at ang Days Worked (Daily Rate). Naka-save na inputs (hindi ang hindi pa na-save).
        ''' </summary>
        Public Async Function ExportTemplateAsync(filePath As String, cutoff As CutoffModel,
                                                  columns As List(Of PayrollInputColumnModel),
                                                  visibleCodes As ICollection(Of String),
                                                  exportedBy As String) As Task(Of Integer)

            Dim sheet = Await _input.GetInputDataAsync(cutoff.CutoffID, columns)
            Dim visible As New HashSet(Of String)(If(visibleCodes, Array.Empty(Of String)()), StringComparer.OrdinalIgnoreCase)

            Dim hintCodes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each key In sheet.FixHints.Keys
                Dim sep = key.IndexOf("|"c)
                If sep >= 0 Then hintCodes.Add(key.Substring(sep + 1))
            Next

            Dim exportColumns = columns.Where(
                Function(c) c.IsBasicDays OrElse c.IsEssential OrElse visible.Contains(c.ColumnName) OrElse
                            hintCodes.Contains(c.ColumnName) OrElse HasAnyValue(sheet.Table, c.ColumnName)).ToList()

            Await Task.Run(Sub() PayrollInputExcel.WriteTemplate(filePath, cutoff, exportColumns, columns, sheet.Table, sheet.FixHints, exportedBy))
            Return sheet.Table.Rows.Count
        End Function

        Private Shared Function HasAnyValue(table As DataTable, columnName As String) As Boolean
            For Each row As DataRow In table.Rows
                If row(columnName) IsNot DBNull.Value Then Return True
            Next
            Return False
        End Function

        ' =============================================
        ' READ + PREVIEW
        ' =============================================

        Public Function ReadFile(filePath As String, knownCodes As ISet(Of String)) As PayrollInputImportFile
            Return PayrollInputExcel.Read(filePath, knownCodes)
        End Function

        ''' <param name="columns">Ang columns ng grid para sa cutoff na ito (kasama ang Days Worked kung Daily Rate).</param>
        ''' <param name="basicCode">Code ng Basic Salary Code (+) (para sa babala kapag nasa file pero automatic sa cutoff na ito).</param>
        Public Async Function BuildPreviewAsync(cutoff As CutoffModel,
                                                columns As List(Of PayrollInputColumnModel),
                                                basicCode As String,
                                                file As PayrollInputImportFile,
                                                options As PayrollInputImportOptions) As Task(Of PayrollInputImportPreview)

            Dim preview As New PayrollInputImportPreview With {.AllColumns = columns}
            Dim sheet = Await _input.GetInputDataAsync(cutoff.CutoffID, columns)
            preview.NewTable = sheet.Table.Copy()

            ' ---- Buong file ----
            If file.CutoffId.HasValue AndAlso file.CutoffId.Value <> cutoff.CutoffID Then
                preview.BlockingError = $"This file is for a different cutoff (Cutoff ID {file.CutoffId.Value}). " &
                                        $"The selected cutoff is {cutoff.DisplayLabel} (ID {cutoff.CutoffID}). Export a new template for this cutoff."
            End If
            If Not file.CutoffId.HasValue Then
                preview.Notes.Add($"The file has no Cutoff ID (old uploader format). It will be imported into: {cutoff.DisplayLabel}.")
            End If
            If file.FileErrors.Count > 0 Then
                preview.BlockingError = String.Join(" ", file.FileErrors)
            End If

            Dim byCode = columns.ToDictionary(Function(c) c.ColumnName, StringComparer.OrdinalIgnoreCase)
            Dim unknown As New List(Of String)
            For Each code In file.Codes
                Dim col As PayrollInputColumnModel = Nothing
                If byCode.TryGetValue(code, col) Then
                    preview.MatchedColumns.Add(col)
                ElseIf Not String.IsNullOrEmpty(basicCode) AndAlso String.Equals(code, basicCode, StringComparison.OrdinalIgnoreCase) Then
                    preview.Notes.Add($"Column {code} is ignored: Basic pay is automatic for this cutoff (it is only entered as Days Worked in a Daily Rate cutoff).")
                Else
                    unknown.Add(code)
                End If
            Next
            If unknown.Count > 0 Then
                preview.Notes.Add($"Ignored (not an active code in Payroll Settings): {String.Join(", ", unknown)}.")
            End If
            If preview.MatchedColumns.Count = 0 AndAlso String.IsNullOrEmpty(preview.BlockingError) Then
                preview.BlockingError = "None of the columns in this file can be imported into this cutoff."
            End If

            Dim basicDaysCol = preview.MatchedColumns.FirstOrDefault(Function(c) c.IsBasicDays)
            If basicDaysCol IsNot Nothing AndAlso basicDaysCol.InputUnit <> PayrollInputUnit.Days Then
                preview.Notes.Add($"Warning: {basicDaysCol.ColumnName} (Days Worked) has Input Unit '{PayrollInputUnits.Text(basicDaysCol.InputUnit)}' in Payroll Settings. " &
                                  "Set it to Days, or Process will stop for this Daily Rate cutoff.")
            End If

            ' ---- Mga empleyado ----
            Dim rowByEmpNo As New Dictionary(Of String, DataRow)(StringComparer.OrdinalIgnoreCase)
            For Each dr As DataRow In preview.NewTable.Rows
                Dim empNo = Convert.ToString(dr("EmployeeNo")).Trim()
                If empNo <> "" AndAlso Not rowByEmpNo.ContainsKey(empNo) Then rowByEmpNo(empNo) = dr
            Next
            Dim warningByEmpNo As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each w In sheet.Warnings
                Dim key = If(w.EmployeeNo, "").Trim()
                If key <> "" AndAlso Not warningByEmpNo.ContainsKey(key) Then warningByEmpNo(key) = w.Reason
            Next

            Dim daysInCutoff = (cutoff.CutoffEnd.Date - cutoff.CutoffStart.Date).Days + 1
            Dim firstRowOf As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            Dim matchedEmployees As New HashSet(Of Integer)

            For Each fr In file.Rows
                preview.Rows.Add(fr)
                fr.Messages.Clear()
                fr.ChangeCount = 0
                fr.RecordId = Nothing

                Dim errors As New List(Of String)(fr.ParseErrors)

                Dim firstRow As Integer
                If firstRowOf.TryGetValue(fr.EmployeeNo, firstRow) Then
                    errors.Add($"Duplicate Employee No (also on row {firstRow}).")
                Else
                    firstRowOf(fr.EmployeeNo) = fr.RowNo
                End If

                Dim dr As DataRow = Nothing
                If Not rowByEmpNo.TryGetValue(fr.EmployeeNo, dr) Then
                    Dim reason As String = Nothing
                    If warningByEmpNo.TryGetValue(fr.EmployeeNo, reason) Then
                        errors.Add($"Not included in this cutoff: {reason}")
                    Else
                        errors.Add("Employee No not found, or the employee is not part of this cutoff (pay cycle / dates / not included in payroll).")
                    End If
                Else
                    fr.RecordId = CInt(dr("RecordId"))
                    If String.IsNullOrWhiteSpace(fr.EmployeeName) Then fr.EmployeeName = Convert.ToString(dr("EmployeeName"))
                End If

                If dr IsNot Nothing AndAlso errors.Count = 0 Then
                    Dim recordId = fr.RecordId.Value
                    Dim pending As New List(Of (Col As PayrollInputColumnModel, Target As Object))

                    For Each col In preview.MatchedColumns
                        Dim fileValue As Decimal? = Nothing
                        fr.Values.TryGetValue(col.ColumnName, fileValue)
                        Dim hintKey = PayrollInputSheet.HintKey(recordId, col.ColumnName)
                        Dim hasFix = sheet.FixHints.ContainsKey(hintKey)

                        If fileValue.HasValue AndAlso fileValue.Value < 0D Then
                            errors.Add($"{col.ColumnName}: negative values are not allowed.")
                            Continue For
                        End If
                        If col.IsBasicDays AndAlso fileValue.HasValue AndAlso fileValue.Value > daysInCutoff Then
                            errors.Add($"{col.ColumnName}: Days Worked ({fileValue.Value:0.##}) is more than the {daysInCutoff} days in this cutoff.")
                            Continue For
                        End If

                        Dim target As Object
                        If fileValue.HasValue AndAlso fileValue.Value > 0D Then
                            target = fileValue.Value
                        ElseIf fileValue.HasValue AndAlso options.ZeroSkipsFix AndAlso hasFix Then
                            target = 0D
                            fr.Messages.Add($"{col.ColumnName}: 0 = skip the Fix Transaction ({sheet.FixHints(hintKey):N2}) this cutoff.")
                        ElseIf options.OnlyNonBlank Then
                            Continue For   ' blangko/0 = huwag galawin
                        Else
                            target = DBNull.Value
                        End If

                        pending.Add((col, target))
                    Next

                    If errors.Count = 0 Then
                        For Each p In pending
                            Dim current = dr(p.Col.ColumnName)
                            If Not SameValue(current, p.Target) Then
                                dr(p.Col.ColumnName) = p.Target
                                fr.ChangeCount += 1
                                preview.ChangedCells.Add(PayrollInputSheet.HintKey(recordId, p.Col.ColumnName))
                            End If
                        Next
                        matchedEmployees.Add(recordId)
                    End If
                End If

                If errors.Count > 0 Then
                    fr.Status = PayrollInputImportRowStatus.Error
                    fr.Messages.InsertRange(0, errors)
                ElseIf fr.ChangeCount > 0 Then
                    fr.Status = PayrollInputImportRowStatus.Update
                    fr.Messages.Insert(0, $"{fr.ChangeCount} change(s).")
                Else
                    fr.Status = PayrollInputImportRowStatus.NoChange
                End If
            Next

            preview.NotInFileCount = preview.NewTable.Rows.Count - matchedEmployees.Count
            Return preview
        End Function

        Private Shared Function SameValue(current As Object, target As Object) As Boolean
            Dim curNull = current Is Nothing OrElse current Is DBNull.Value
            Dim tgtNull = target Is Nothing OrElse target Is DBNull.Value
            If curNull OrElse tgtNull Then Return curNull = tgtNull
            Return Convert.ToDecimal(current) = Convert.ToDecimal(target)
        End Function

        ' =============================================
        ' APPLY
        ' =============================================

        ''' <summary>Sine-save ang buong cutoff table (DB + mga pagbabago) sa iisang transaction.</summary>
        Public Function ApplyAsync(cutoffId As Integer, preview As PayrollInputImportPreview, modifiedBy As String) As Task
            If Not preview.CanImport Then Throw New PayrollInputValidationException("Nothing to import, or the file still has errors.")
            Return _input.SaveInputDataAsync(cutoffId, preview.NewTable, preview.AllColumns, modifiedBy)
        End Function

    End Class

End Namespace

Namespace PayrollProcessing.Services

    ''' <summary>Lahat ng kailangan ng Import form (galing sa Presenter).</summary>
    Public Class PayrollInputImportContext
        Public Property Cutoff As CutoffModel
        Public Property Columns As List(Of PayrollInputColumnModel)
        Public Property BasicCode As String
        Public Property KnownCodes As HashSet(Of String)
        Public Property Service As PayrollInputImportService
        Public Property UserName As String
    End Class

End Namespace
