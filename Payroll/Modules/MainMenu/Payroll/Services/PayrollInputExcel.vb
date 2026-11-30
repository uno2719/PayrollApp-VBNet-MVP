' ============================================================
' Modules/MainMenu/Payroll/Services/PayrollInputExcel.vb
' ============================================================
' Excel (ClosedXML) ng Payroll Input Entry:
'  WRITE: template ng napiling cutoff - naka-list na ang eligible employees, may "Code" row (dito nagma-match
'         ang import, hindi sa caption), naka-prefill ang naka-save na inputs, at gray + comment ang cell na
'         may Fix Transaction.
'  READ : tinatanggap ang template NA ITO at ang LUMANG uploader (Latest_Transaction_Uploader: header
'         "*Employee No" sa row 6, codes sa row 8, data simula row 10). Hinahanap ang header row
'         ("Employee No") at ang row na may pinakamaraming kilalang code.
' ============================================================
Imports System.Data
Imports System.Globalization
Imports ClosedXML.Excel
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollProcessing.Models

Namespace PayrollProcessing.Services

    Public NotInheritable Class PayrollInputExcel

        Private Sub New()
        End Sub

        Public Const SheetName As String = "Inputs"
        Private Const HeaderRow As Integer = 6
        Private Const CodeRow As Integer = 7
        Private Const FirstDataRow As Integer = 8
        Private Const MaxScanRows As Integer = 20

        ' =============================================
        ' WRITE
        ' =============================================
        Public Shared Sub WriteTemplate(filePath As String,
                                        cutoff As CutoffModel,
                                        exportColumns As List(Of PayrollInputColumnModel),
                                        allColumns As List(Of PayrollInputColumnModel),
                                        table As DataTable,
                                        fixHints As Dictionary(Of String, Decimal),
                                        exportedBy As String)

            Dim daysInCutoff = (cutoff.CutoffEnd.Date - cutoff.CutoffStart.Date).Days + 1
            Dim lastCol = 2 + exportColumns.Count
            Dim lastDataRow = FirstDataRow + Math.Max(table.Rows.Count, 1) - 1

            Using wb As New XLWorkbook()
                Dim ws = wb.Worksheets.Add(SheetName)

                ' ---- Info rows ----
                ws.Cell(1, 1).Value = "PAYROLL INPUT UPLOAD"
                ws.Cell(1, 1).Style.Font.Bold = True
                ws.Cell(1, 1).Style.Font.FontSize = 14

                ws.Cell(2, 1).Value = "Cutoff"
                ws.Cell(2, 2).SetValue(cutoff.DisplayLabel)
                ws.Cell(3, 1).Value = "Cutoff ID"
                ws.Cell(3, 2).SetValue(cutoff.CutoffID)
                ws.Cell(3, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left
                ws.Cell(4, 1).Value = "Exported"
                ws.Cell(4, 2).SetValue($"{DateTime.Now:yyyy-MM-dd HH:mm} by {exportedBy}")
                ws.Range(2, 1, 4, 1).Style.Font.Bold = True

                ws.Cell(5, 1).Value = "Type hours / minutes / days, or the peso amount (see each header). Blank = none. " &
                                      "Gray cell = has a Fix Transaction (it applies when the cell is blank). " &
                                      "Do NOT change rows 1-7 or the Employee No column."
                ws.Cell(5, 1).Style.Font.Italic = True
                ws.Cell(5, 1).Style.Font.FontColor = XLColor.FromHtml("#7F7F7F")

                ' ---- Header + Code rows ----
                ws.Cell(HeaderRow, 1).Value = "Employee No"
                ws.Cell(HeaderRow, 2).Value = "Employee Name"
                ws.Cell(CodeRow, 1).Value = "Code"
                For i = 0 To exportColumns.Count - 1
                    Dim c = exportColumns(i)
                    Dim colNo = 3 + i
                    ws.Cell(HeaderRow, colNo).SetValue(c.Caption)
                    ws.Cell(HeaderRow, colNo).Style.Fill.BackgroundColor = XLColor.FromHtml(CategoryColor(c))
                    ws.Cell(HeaderRow, colNo).CreateComment().AddText(
                        $"[{CategoryText(c)}] {PayrollInputUnits.Text(c.InputUnit)}" &
                        If(c.IsBasicDays, $" - Days Worked, max {daysInCutoff}", ""))
                    ws.Cell(CodeRow, colNo).SetValue(c.ColumnName)
                Next

                With ws.Range(HeaderRow, 1, HeaderRow, lastCol).Style
                    .Font.Bold = True
                    .Alignment.WrapText = True
                    .Alignment.Horizontal = XLAlignmentHorizontalValues.Center
                    .Alignment.Vertical = XLAlignmentVerticalValues.Center
                    .Border.OutsideBorder = XLBorderStyleValues.Thin
                    .Border.InsideBorder = XLBorderStyleValues.Thin
                End With
                ws.Range(HeaderRow, 1, HeaderRow, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9")
                With ws.Range(CodeRow, 1, CodeRow, lastCol).Style
                    .Font.FontColor = XLColor.FromHtml("#595959")
                    .Font.FontSize = 8
                    .Alignment.Horizontal = XLAlignmentHorizontalValues.Center
                    .Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2")
                End With
                ws.Row(HeaderRow).Height = 42

                ' ---- Data ----
                Dim r = FirstDataRow
                For Each row As DataRow In table.Rows
                    Dim recordId = CInt(row("RecordId"))
                    ws.Cell(r, 1).SetValue(Convert.ToString(row("EmployeeNo")))
                    ws.Cell(r, 2).SetValue(Convert.ToString(row("EmployeeName")))

                    For i = 0 To exportColumns.Count - 1
                        Dim c = exportColumns(i)
                        Dim cell = ws.Cell(r, 3 + i)
                        Dim v = row(c.ColumnName)
                        If v IsNot Nothing AndAlso v IsNot DBNull.Value Then cell.Value = CDbl(Convert.ToDecimal(v))

                        Dim hint As Decimal
                        If fixHints IsNot Nothing AndAlso fixHints.TryGetValue(PayrollInputSheet.HintKey(recordId, c.ColumnName), hint) Then
                            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E7E6E6")
                            cell.CreateComment().AddText($"Fix Transaction: {hint:N2}" & Environment.NewLine &
                                                         "Blank = the Fix applies. A value = replaces it this cutoff.")
                        End If
                    Next
                    r += 1
                Next

                ws.Range(FirstDataRow, 1, lastDataRow, 1).Style.NumberFormat.Format = "@"
                If exportColumns.Count > 0 Then
                    Dim body = ws.Range(FirstDataRow, 3, lastDataRow, lastCol)
                    body.Style.NumberFormat.Format = "#,##0.00"
                    body.Style.Border.OutsideBorder = XLBorderStyleValues.Thin
                    body.Style.Border.InsideBorder = XLBorderStyleValues.Hair

                    For i = 0 To exportColumns.Count - 1
                        Dim c = exportColumns(i)
                        Dim colRange = ws.Range(FirstDataRow, 3 + i, lastDataRow, 3 + i)
                        Dim dv = colRange.CreateDataValidation()
                        If c.IsBasicDays Then
                            dv.Decimal.Between(0.0, CDbl(daysInCutoff))
                            dv.ErrorMessage = $"Days Worked: 0 to {daysInCutoff} only."
                        Else
                            dv.Decimal.EqualOrGreaterThan(0.0)
                            dv.ErrorMessage = "Numbers only, 0 or more."
                        End If
                        dv.ErrorStyle = XLErrorStyle.Stop
                        dv.ShowErrorMessage = True
                        dv.ErrorTitle = "Invalid value"
                    Next
                End If

                ws.Column(1).Width = 14
                ws.Column(2).Width = 32
                For colNo = 3 To lastCol
                    ws.Column(colNo).Width = 14
                Next
                ws.SheetView.FreezeRows(CodeRow)
                ws.SheetView.FreezeColumns(2)

                ' ---- Codes sheet (reference) ----
                Dim codes = wb.Worksheets.Add("Codes")
                codes.Cell(1, 1).Value = "Code"
                codes.Cell(1, 2).Value = "Description"
                codes.Cell(1, 3).Value = "Category"
                codes.Cell(1, 4).Value = "Unit"
                codes.Cell(1, 5).Value = "In this file"
                codes.Range(1, 1, 1, 5).Style.Font.Bold = True
                codes.Range(1, 1, 1, 5).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9")
                Dim inFile As New HashSet(Of String)(exportColumns.Select(Function(c) c.ColumnName), StringComparer.OrdinalIgnoreCase)
                Dim cr = 2
                For Each c In allColumns
                    codes.Cell(cr, 1).SetValue(c.ColumnName)
                    codes.Cell(cr, 2).SetValue(c.Caption)
                    codes.Cell(cr, 3).SetValue(CategoryText(c))
                    codes.Cell(cr, 4).SetValue(PayrollInputUnits.Text(c.InputUnit))
                    codes.Cell(cr, 5).SetValue(If(inFile.Contains(c.ColumnName), "Yes", "No - add a column with this code in row 7 to use it"))
                    cr += 1
                Next
                codes.Columns(1, 5).AdjustToContents()

                ws.SetTabActive()
                wb.SaveAs(filePath)
            End Using
        End Sub

        Private Shared Function CategoryText(c As PayrollInputColumnModel) As String
            If c.IsBasicDays Then Return "Days Worked"
            Return c.Category.ToString()
        End Function

        Private Shared Function CategoryColor(c As PayrollInputColumnModel) As String
            If c.IsBasicDays Then Return "#C6E0B4"
            Select Case c.Category
                Case PayrollInputCategory.Overtime : Return "#DDEBF7"
                Case PayrollInputCategory.Holiday : Return "#E2EFDA"
                Case PayrollInputCategory.Compensation : Return "#FFF2CC"
                Case PayrollInputCategory.Bonus : Return "#EDE2F6"
                Case PayrollInputCategory.Deduction : Return "#FCE4D6"
                Case Else : Return "#F2F2F2"
            End Select
        End Function

        ' =============================================
        ' READ
        ' =============================================

        ''' <param name="knownCodes">Lahat ng active na code (para mahanap ang "Code" row).</param>
        Public Shared Function Read(filePath As String, knownCodes As ISet(Of String)) As PayrollInputImportFile
            Dim result As New PayrollInputImportFile()

            ' FileShare.ReadWrite: para mabasa kahit bukas pa ang file sa Excel.
            Using fs As New IO.FileStream(filePath, IO.FileMode.Open, IO.FileAccess.Read, IO.FileShare.ReadWrite)
                Using wb As New XLWorkbook(fs)
                    Dim ws As IXLWorksheet = Nothing
                    If Not wb.Worksheets.TryGetWorksheet(SheetName, ws) AndAlso
                       Not wb.Worksheets.TryGetWorksheet("Main", ws) Then ws = wb.Worksheet(1)
                    result.SheetName = ws.Name

                    Dim lastRowUsed = ws.LastRowUsed()
                    Dim lastColUsed = ws.LastColumnUsed()
                    If lastRowUsed Is Nothing OrElse lastColUsed Is Nothing Then Return result
                    Dim lastRow = lastRowUsed.RowNumber()
                    Dim lastCol = lastColUsed.ColumnNumber()
                    Dim scanRows = Math.Min(MaxScanRows, lastRow)

                    ' 1. Header row: ang may "Employee No"
                    Dim headerRowNo = 0, empCol = 0, nameCol = 0
                    For r = 1 To scanRows
                        For c = 1 To lastCol
                            Dim key = Normalize(ws.Cell(r, c).GetString())
                            If key = "employeeno" OrElse key = "empno" OrElse key = "employeenumber" Then
                                headerRowNo = r : empCol = c : Exit For
                            End If
                        Next
                        If headerRowNo > 0 Then Exit For
                    Next
                    If headerRowNo = 0 Then
                        Throw New InvalidOperationException(
                            $"There is no 'Employee No' header in the first {MaxScanRows} rows of sheet '{ws.Name}'. Use 'Export template'.")
                    End If
                    For c = 1 To lastCol
                        Dim key = Normalize(ws.Cell(headerRowNo, c).GetString())
                        If key = "name" OrElse key = "employeename" OrElse key = "fullname" Then nameCol = c : Exit For
                    Next

                    ' 2. Cutoff ID (template lang)
                    For r = 1 To headerRowNo - 1
                        For c = 1 To Math.Min(lastCol, 10)
                            If Normalize(ws.Cell(r, c).GetString()) = "cutoffid" Then
                                Dim idValue = CellValue(ws.Cell(r, c + 1))
                                Dim id As Integer
                                If idValue IsNot Nothing AndAlso Integer.TryParse(Convert.ToString(idValue, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, id) Then
                                    result.CutoffId = id
                                End If
                            End If
                        Next
                    Next

                    ' 3. Code row: ang row (sa unang 20) na may pinakamaraming kilalang code
                    Dim codeRowNo = 0, bestCount = 0
                    For r = 1 To scanRows
                        Dim count = 0
                        For c = 1 To lastCol
                            If c = empCol OrElse c = nameCol Then Continue For
                            If knownCodes.Contains(ws.Cell(r, c).GetString().Trim()) Then count += 1
                        Next
                        If count > bestCount Then bestCount = count : codeRowNo = r
                    Next
                    If codeRowNo = 0 Then
                        Throw New InvalidOperationException(
                            "None of the column codes in this file match the active codes in Payroll Settings. " &
                            "Use 'Export template' to get a file with the current codes.")
                    End If

                    Dim codeCols As New List(Of (Col As Integer, Code As String))
                    Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    For c = 1 To lastCol
                        If c = empCol OrElse c = nameCol Then Continue For
                        Dim code = ws.Cell(codeRowNo, c).GetString().Trim()
                        If code = "" Then Continue For
                        If Not seen.Add(code) Then
                            result.FileErrors.Add($"Code '{code}' appears in more than one column. Keep only one.")
                            Continue For
                        End If
                        codeCols.Add((c, code))
                        result.Codes.Add(code)
                    Next

                    ' 4. Data: simula sa row pagkatapos ng header/code row; laktawan ang walang Employee No
                    Dim firstData = Math.Max(headerRowNo, codeRowNo) + 1
                    For r = firstData To lastRow
                        Dim empNo = EmployeeNoText(ws.Cell(r, empCol))
                        If empNo = "" Then Continue For

                        Dim row As New PayrollInputImportRow With {
                            .RowNo = r,
                            .EmployeeNo = empNo,
                            .EmployeeName = If(nameCol > 0, ws.Cell(r, nameCol).GetString().Trim(), "")
                        }
                        For Each cc In codeCols
                            Dim parsed As Decimal? = Nothing
                            Dim problem As String = Nothing
                            ParseNumber(ws.Cell(r, cc.Col), parsed, problem)
                            If problem IsNot Nothing Then
                                row.ParseErrors.Add($"{cc.Code}: '{problem}' is not a number")
                            End If
                            row.Values(cc.Code) = parsed
                        Next
                        result.Rows.Add(row)
                    Next
                End Using
            End Using

            Return result
        End Function

        Private Shared Function Normalize(text As String) As String
            If text Is Nothing Then Return ""
            Return New String(text.Where(Function(ch) Char.IsLetterOrDigit(ch)).ToArray()).ToLowerInvariant()
        End Function

        ''' <summary>Employee No bilang text (620092 na number -> "620092").</summary>
        Private Shared Function EmployeeNoText(cell As IXLCell) As String
            Dim v = CellValue(cell)
            If v Is Nothing Then Return ""
            If TypeOf v Is Double Then
                Dim d = CDbl(v)
                If d = Math.Floor(d) Then Return d.ToString("0", CultureInfo.InvariantCulture)
                Return d.ToString(CultureInfo.InvariantCulture)
            End If
            Return Convert.ToString(v, CultureInfo.InvariantCulture).Trim()
        End Function

        ''' <summary>Blangko / "-" = Nothing. Number = Decimal. Iba = problem (ang text mismo).</summary>
        Private Shared Sub ParseNumber(cell As IXLCell, ByRef value As Decimal?, ByRef problem As String)
            value = Nothing : problem = Nothing
            Dim v = CellValue(cell)
            If v Is Nothing Then Return
            If TypeOf v Is Double Then
                value = Math.Round(CDec(CDbl(v)), 4)
                Return
            End If
            If TypeOf v Is DateTime Then
                problem = CDate(v).ToString("MM/dd/yyyy")
                Return
            End If

            Dim text = Convert.ToString(v, CultureInfo.InvariantCulture).Trim()
            If text = "" OrElse text = "-" Then Return
            Dim d As Decimal
            If Decimal.TryParse(text.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, d) Then
                value = d
            Else
                problem = text
            End If
        End Sub

        ''' <summary>Date / Double / String ng cell; Nothing kapag blangko o error (kapareho ng EmployeeImportExcel).</summary>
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
            If v.IsBoolean Then Return If(v.GetBoolean(), "TRUE", "FALSE")
            If v.IsText Then Return v.GetText()
            If v.IsError Then Return Nothing
            Return cell.GetString()
        End Function

    End Class

End Namespace
