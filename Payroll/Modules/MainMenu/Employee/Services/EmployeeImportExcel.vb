' File: Modules/MainMenu/Employee/Services/EmployeeImportExcel.vb
' Pagbasa ng Excel file (ClosedXML) papuntang EmployeeImportRow.Raw, at pagsulat ng template
' (Download template) na may dropdowns at ang totoong laman ng Settings lookups.
Imports ClosedXML.Excel

Namespace Employee.Services

    Public Class EmployeeImportReadResult
        Public Property Rows As New List(Of Models.EmployeeImportRow)
        ''' <summary>Mga header sa file na hindi kilala (hindi ini-import).</summary>
        Public Property UnknownHeaders As New List(Of String)
        ''' <summary>Mga kilalang column na sinadyang hindi ini-import (hal. FULL NAME, COST CENTER).</summary>
        Public Property IgnoredHeaders As New List(Of String)
        Public Property SheetName As String
    End Class

    Public NotInheritable Class EmployeeImportExcel

        Private Sub New()
        End Sub

        Private Const MaxHeaderScanRows As Integer = 10

        ' =============================================
        ' READ
        ' =============================================
        Public Shared Function Read(filePath As String) As EmployeeImportReadResult

            Dim result As New EmployeeImportReadResult()

            ' FileShare.ReadWrite: para mabasa kahit bukas pa ang file sa Excel.
            Using fs As New IO.FileStream(filePath, IO.FileMode.Open, IO.FileAccess.Read, IO.FileShare.ReadWrite)
                Using wb As New XLWorkbook(fs)

                    Dim ws As IXLWorksheet = Nothing
                    If Not wb.Worksheets.TryGetWorksheet("Employees", ws) Then ws = wb.Worksheet(1)
                    result.SheetName = ws.Name

                    Dim lastRowUsed = ws.LastRowUsed()
                    Dim lastColUsed = ws.LastColumnUsed()
                    If lastRowUsed Is Nothing OrElse lastColUsed Is Nothing Then Return result
                    Dim lastRow = lastRowUsed.RowNumber()
                    Dim lastCol = lastColUsed.ColumnNumber()

                    ' Header row = unang row (sa unang 10) na may "Employee No".
                    Dim headerRow As Integer = 0
                    For r = 1 To Math.Min(MaxHeaderScanRows, lastRow)
                        For c = 1 To lastCol
                            Dim def = EmployeeImportColumns.FindByHeader(ws.Cell(r, c).GetString())
                            If def IsNot Nothing AndAlso def.Header = EmployeeImportColumns.EmployeeNo Then
                                headerRow = r : Exit For
                            End If
                        Next
                        If headerRow > 0 Then Exit For
                    Next
                    If headerRow = 0 Then
                        Throw New InvalidOperationException(
                            "Walang 'Employee No' header sa unang 10 rows ng sheet '" & ws.Name & "'. " &
                            "Gamitin ang template (Download template).")
                    End If

                    ' Column number -> canonical header
                    Dim map As New Dictionary(Of Integer, String)
                    For c = 1 To lastCol
                        Dim text = ws.Cell(headerRow, c).GetString().Trim()
                        If text.Length = 0 Then Continue For
                        Dim def = EmployeeImportColumns.FindByHeader(text)
                        If def IsNot Nothing Then
                            If Not map.ContainsValue(def.Header) Then map(c) = def.Header
                        ElseIf EmployeeImportColumns.IsIgnoredHeader(text) Then
                            result.IgnoredHeaders.Add(text)
                        Else
                            result.UnknownHeaders.Add(text)
                        End If
                    Next

                    For r = headerRow + 1 To lastRow
                        Dim row As New Models.EmployeeImportRow With {.RowNo = r}
                        Dim hasValue As Boolean = False

                        For Each kv In map
                            Dim v = CellValue(ws.Cell(r, kv.Key))
                            If v Is Nothing Then Continue For
                            If TypeOf v Is String AndAlso String.IsNullOrWhiteSpace(CStr(v)) Then Continue For
                            row.Raw(kv.Value) = v
                            row.FilledColumns.Add(kv.Value)
                            hasValue = True
                        Next

                        If hasValue Then result.Rows.Add(row)
                    Next
                End Using
            End Using

            Return result
        End Function

        ''' <summary>Date / Double / String ng cell; Nothing kapag blangko o error.</summary>
        Private Shared Function CellValue(cell As IXLCell) As Object
            Dim v As XLCellValue
            Try
                v = cell.Value
            Catch
                Return cell.GetString()
            End Try

            If v.IsBlank Then Return Nothing
            If v.IsDateTime Then Return v.GetDateTime()
            If v.IsNumber Then Return v.GetNumber()
            If v.IsBoolean Then Return If(v.GetBoolean(), "Y", "N")
            If v.IsText Then Return v.GetText()
            If v.IsError Then Return Nothing
            Return cell.GetString()
        End Function

        ' =============================================
        ' WRITE TEMPLATE
        ' =============================================
        Public Shared Sub WriteTemplate(filePath As String, reference As Models.EmployeeImportReferenceData)

            Const MaxRows As Integer = 1000
            Dim cols = EmployeeImportColumns.TemplateColumns()

            Using wb As New XLWorkbook()
                Dim ws = wb.Worksheets.Add("Employees")
                Dim guide = wb.Worksheets.Add("Guide")
                Dim lists = wb.Worksheets.Add("Lists")

                ' ---- Lists sheet: fixed lists + totoong laman ng Settings lookups ----
                Dim listRange As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                Dim listCol As Integer = 1

                ' Mas tama ang active pay cycles ng DB kaysa sa fixed na listahan
                Dim activeCycles = If(reference?.ActivePayCycles?.Keys.ToArray(), Array.Empty(Of String)())

                For Each kv In EmployeeImportColumns.Lists
                    Dim values = kv.Value
                    If kv.Key = "PayCycle" AndAlso activeCycles.Length > 0 Then values = activeCycles
                    WriteList(lists, listCol, kv.Key, values, listRange)
                    listCol += 1
                Next

                For Each c In cols.Where(Function(x) x.Kind = ImportColumnKind.Lookup)
                    Dim items As List(Of Models.ImportLookupItem) = Nothing
                    If reference IsNot Nothing AndAlso reference.Lookups.TryGetValue(c.LookupTable, items) AndAlso items.Count > 0 Then
                        WriteList(lists, listCol, c.LookupTable,
                                  items.Select(Function(i) If(String.IsNullOrWhiteSpace(i.Name), i.Code, i.Name)).ToArray(), listRange)
                        listCol += 1
                    End If
                Next

                ' ---- Employees sheet ----
                For i = 0 To cols.Count - 1
                    Dim c = cols(i)
                    Dim colNo = i + 1
                    Dim cell = ws.Cell(1, colNo)
                    cell.Value = c.Header
                    cell.Style.Font.Bold = True
                    cell.Style.Alignment.WrapText = True
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin
                    If c.Required Then
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#C00000")
                        cell.Style.Font.FontColor = XLColor.White
                    Else
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(SectionColor(c.Section))
                    End If

                    Dim note = $"[{c.Section}] " & If(c.Required, "REQUIRED. ", "") & c.Note
                    cell.CreateComment().AddText(note.Trim())

                    Dim body = ws.Range(2, colNo, MaxRows, colNo)
                    Select Case c.Kind
                        Case ImportColumnKind.Date
                            body.Style.NumberFormat.Format = "mm/dd/yyyy"
                        Case ImportColumnKind.Number
                            body.Style.NumberFormat.Format = "#,##0.00"
                        Case ImportColumnKind.WholeNumber
                            body.Style.NumberFormat.Format = "0"
                        Case Else
                            body.Style.NumberFormat.Format = "@"
                    End Select

                    Dim key As String = Nothing
                    If c.Kind = ImportColumnKind.List Then key = c.ListName
                    If c.Kind = ImportColumnKind.Lookup Then key = c.LookupTable
                    Dim rangeAddress As String = Nothing
                    If key IsNot Nothing AndAlso listRange.TryGetValue(key, rangeAddress) Then
                        Dim dv = body.CreateDataValidation()
                        dv.List(lists.Range(rangeAddress), True)
                        ' Lookups: babala lang (pwedeng Code ang ilagay); fixed lists: bawal ang iba
                        dv.ErrorStyle = If(c.Kind = ImportColumnKind.Lookup, XLErrorStyle.Warning, XLErrorStyle.Stop)
                        dv.ShowErrorMessage = True
                        dv.ErrorTitle = "Invalid value"
                        dv.ErrorMessage = "Pumili sa dropdown list."
                    End If

                    ws.Column(colNo).Width = Math.Max(14, c.Header.Length + 4)
                Next
                ws.Row(1).Height = 36
                ws.SheetView.FreezeRows(1)
                ws.SheetView.FreezeColumns(2)
                ws.Range(1, 1, 1, cols.Count).SetAutoFilter()

                ' ---- Guide sheet ----
                WriteGuide(guide, cols)

                wb.SaveAs(filePath)
            End Using
        End Sub

        Private Shared Sub WriteList(lists As IXLWorksheet, colNo As Integer, name As String, values As String(),
                                     listRange As Dictionary(Of String, String))
            lists.Cell(1, colNo).Value = name
            lists.Cell(1, colNo).Style.Font.Bold = True
            For i = 0 To values.Length - 1
                lists.Cell(i + 2, colNo).SetValue(values(i))
            Next
            Dim letter = XLHelper.GetColumnLetterFromNumber(colNo)
            listRange(name) = $"{letter}2:{letter}{Math.Max(2, values.Length + 1)}"
            lists.Column(colNo).Width = 24
        End Sub

        Private Shared Function SectionColor(section As String) As String
            Select Case section
                Case EmployeeImportColumns.SecPersonal : Return "#DCE6F1"
                Case EmployeeImportColumns.SecEmployment : Return "#E2EFDA"
                Case EmployeeImportColumns.SecEarnings : Return "#FFF2CC"
                Case Else : Return "#FCE4D6"
            End Select
        End Function

        Private Shared Sub WriteGuide(g As IXLWorksheet, cols As List(Of ImportColumnDef))
            g.Cell(1, 1).Value = "Employee Bulk Import - Guide"
            g.Cell(1, 1).Style.Font.Bold = True
            g.Cell(1, 1).Style.Font.FontSize = 14

            Dim steps = {
                "1. Row 1 ng 'Employees' sheet = headers. Huwag palitan ang pangalan ng headers (dito nagma-match ang import). Pwedeng tanggalin ang column na hindi gagamitin.",
                "2. Pag-paste mula sa ibang Excel: Paste Special > Values (Ctrl+Alt+V, V) para hindi masira ang dropdowns at format.",
                "3. Pula ang header = REQUIRED. Ang ibang kulay = optional, naka-group ayon sa tab ng Employee screen.",
                "4. Tinatanggap din ang codes ng C1Pay: Gender M/F, Employment Type C/P (P = Regular), Pay Cycle D/M/S/W, Pay By B/C/Q, flags 1/0, Status A/X.",
                "5. ID numbers (Employee No, TIN, SSS, PhilHealth, Pag-IBIG, Bank Account, Contact No) ay Text para hindi mawala ang leading zeros.",
                "6. Branch/Department/Position/Category/Leave Group/Schedule Group/Bank: Code o Name na existing sa Settings. Kung wala pa, i-add muna sa Settings.",
                "7. Regular na walang Date Regularization: Date Joined + N months (setting sa Import screen, default 6).",
                "8. Existing na Employee No: Skip (default) o Update (option sa Import screen). Sa Update, ang blangkong cell ay hindi binabago.",
                "9. Hindi kasama: Photo, 201 Files, Fix Transactions, Loans, Resigned/Terminated. Gawin sa Employee screen pagkatapos."
            }
            For i = 0 To steps.Length - 1
                Dim r = i + 3
                g.Range(r, 1, r, 5).Merge()
                g.Cell(r, 1).Value = steps(i)
                g.Cell(r, 1).Style.Alignment.WrapText = True
                g.Row(r).Height = 32
            Next

            Dim r0 = steps.Length + 4
            Dim hdr = {"Column", "Tab sa system", "Required?", "Format / Values", "Notes"}
            For c = 0 To hdr.Length - 1
                Dim cell = g.Cell(r0, c + 1)
                cell.Value = hdr(c)
                cell.Style.Font.Bold = True
                cell.Style.Font.FontColor = XLColor.White
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#404040")
            Next

            For i = 0 To cols.Count - 1
                Dim c = cols(i)
                Dim r = r0 + 1 + i
                Dim fmt As String
                Select Case c.Kind
                    Case ImportColumnKind.Date : fmt = "Date MM/DD/YYYY"
                    Case ImportColumnKind.Number : fmt = "Number (2 decimals)"
                    Case ImportColumnKind.WholeNumber : fmt = "Whole number"
                    Case ImportColumnKind.Lookup : fmt = "Code o Name sa Settings"
                    Case ImportColumnKind.List : fmt = String.Join(", ", EmployeeImportColumns.Lists(c.ListName))
                    Case Else : fmt = "Text"
                End Select
                g.Cell(r, 1).Value = c.Header
                g.Cell(r, 2).Value = c.Section
                g.Cell(r, 3).Value = If(c.Required, "Yes", "")
                g.Cell(r, 4).Value = fmt
                g.Cell(r, 5).Value = c.Note
                g.Range(r, 1, r, 5).Style.Fill.BackgroundColor = XLColor.FromHtml(SectionColor(c.Section))
                g.Range(r, 1, r, 5).Style.Alignment.WrapText = True
                g.Range(r, 1, r, 5).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top
                If c.Required Then
                    g.Cell(r, 3).Style.Font.Bold = True
                    g.Cell(r, 3).Style.Font.FontColor = XLColor.FromHtml("#C00000")
                End If
            Next

            g.Column(1).Width = 24
            g.Column(2).Width = 16
            g.Column(3).Width = 12
            g.Column(4).Width = 36
            g.Column(5).Width = 55
        End Sub

    End Class

End Namespace
