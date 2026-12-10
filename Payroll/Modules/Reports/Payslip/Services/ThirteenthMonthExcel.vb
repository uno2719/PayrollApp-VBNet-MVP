Imports System.Globalization
Imports System.IO
Imports ClosedXML.Excel
Imports Payroll.GlobalShared.Models

Namespace Payslips.Services

    ''' <summary>
    ''' Binabasa ang 13th month Excel ni Accounting:
    '''   Employee No. | Full Name | 13th Month Pay | Withholding Tax | LWOP | Net Amount
    ''' Hindi kailangang nasa row 1 ang headers: hinahanap ang header row sa unang 30 rows ng bawat sheet
    ''' (para OK lang kung may title/company name sa itaas). Hindi rin mahalaga ang ayos ng columns.
    ''' Binubuksan nang read-only + shared, kaya OK lang kahit bukas pa ang file sa Excel.
    ''' </summary>
    Public Module ThirteenthMonthExcel

        Private Const HeaderScanRows As Integer = 30

        ' Mga katanggap-tanggap na header (normalized: lowercase, letters/digits lang).
        Private ReadOnly EmpNoNames As String() = {"employeeno", "employeenumber", "employeeid", "empno", "empid", "idno"}
        Private ReadOnly NameNames As String() = {"fullname", "employeename", "name"}
        Private ReadOnly ThirteenthNames As String() = {"13thmonthpay", "13thmonth", "thirteenthmonthpay", "thirteenthmonth", "13thmonthamount", "gross13thmonthpay", "gross13thmonth", "gross13th"}
        Private ReadOnly TaxNames As String() = {"withholdingtax", "wtax", "wht", "tax", "withholding"}
        Private ReadOnly LwopNames As String() = {"lwop", "leavewithoutpay"}
        Private ReadOnly NetNames As String() = {"netamount", "netpay", "net", "netamt"}

        Public Class ReadResult
            Public Property Rows As New List(Of ThirteenthMonthRow)()
            Public Property SheetName As String
            Public Property HeaderRow As Integer
            ''' <summary>Mga row na hindi nabasa (hal. text sa amount) - ipinapakita sa user.</summary>
            Public Property Warnings As New List(Of String)()
            ''' <summary>Mga row na may Employee No. pero walang amount (hal. hindi pinunan sa template).</summary>
            Public Property SkippedBlank As Integer
        End Class

        Public Function Read(filePath As String) As ReadResult
            Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                Using wb As New XLWorkbook(fs)
                    For Each ws In wb.Worksheets
                        Dim map = FindHeader(ws)
                        If map Is Nothing Then Continue For
                        Return ReadSheet(ws, map)
                    Next
                End Using
            End Using

            Throw New InvalidOperationException(
                "Hindi makita ang header row sa Excel. Kailangan ng columns na:" & Environment.NewLine &
                "Employee No. | Full Name | 13th Month Pay | Withholding Tax | LWOP | Net Amount" & Environment.NewLine &
                "(kahit anong ayos, at kahit may title sa itaas - basta nasa unang 30 rows ang headers).")
        End Function

        Private Class HeaderMap
            Public RowNo As Integer
            Public EmpNo As Integer
            Public Name As Integer
            Public Thirteenth As Integer
            Public Tax As Integer
            Public Lwop As Integer
            Public Net As Integer
        End Class

        ' Kailangan: Employee No + 13th Month. Optional: Name, Tax, LWOP, Net (0 kapag wala ang column).
        Private Function FindHeader(ws As IXLWorksheet) As HeaderMap
            Dim lastCol = ws.LastColumnUsed()
            Dim lastRow = ws.LastRowUsed()
            If lastCol Is Nothing OrElse lastRow Is Nothing Then Return Nothing
            Dim maxCol = lastCol.ColumnNumber()
            Dim maxRow = Math.Min(HeaderScanRows, lastRow.RowNumber())

            For r = 1 To maxRow
                Dim m As New HeaderMap With {.RowNo = r}
                For c = 1 To maxCol
                    Dim key = Normalize(ws.Cell(r, c).GetString())
                    If key.Length = 0 Then Continue For
                    If m.EmpNo = 0 AndAlso EmpNoNames.Contains(key) Then
                        m.EmpNo = c
                    ElseIf m.Name = 0 AndAlso NameNames.Contains(key) Then
                        m.Name = c
                    ElseIf m.Thirteenth = 0 AndAlso ThirteenthNames.Contains(key) Then
                        m.Thirteenth = c
                    ElseIf m.Tax = 0 AndAlso TaxNames.Contains(key) Then
                        m.Tax = c
                    ElseIf m.Lwop = 0 AndAlso LwopNames.Contains(key) Then
                        m.Lwop = c
                    ElseIf m.Net = 0 AndAlso NetNames.Contains(key) Then
                        m.Net = c
                    End If
                Next
                If m.EmpNo > 0 AndAlso m.Thirteenth > 0 Then Return m
            Next
            Return Nothing
        End Function

        Private Function ReadSheet(ws As IXLWorksheet, m As HeaderMap) As ReadResult
            Dim res As New ReadResult With {.SheetName = ws.Name, .HeaderRow = m.RowNo}
            Dim lastRow = ws.LastRowUsed().RowNumber()

            For r = m.RowNo + 1 To lastRow
                Dim empNo = ws.Cell(r, m.EmpNo).GetString().Trim()
                ' Numeric na Employee No (hal. 123.0) -> "123"
                Dim asNum As Double
                If ws.Cell(r, m.EmpNo).Value.IsNumber Then
                    asNum = ws.Cell(r, m.EmpNo).Value.GetNumber()
                    empNo = asNum.ToString("0", CultureInfo.InvariantCulture)
                End If
                If empNo.Length = 0 Then Continue For                     ' blank row / total row na walang Employee No
                If Normalize(empNo).StartsWith("total") Then Continue For

                Dim row As New ThirteenthMonthRow With {
                    .ExcelRowNo = r,
                    .EmployeeNo = empNo,
                    .ExcelName = If(m.Name > 0, ws.Cell(r, m.Name).GetString().Trim(), "")
                }

                Dim errs As New List(Of String)()
                row.ThirteenthMonth = ReadAmount(ws.Cell(r, m.Thirteenth), "13th Month Pay", errs)
                row.WithholdingTax = If(m.Tax > 0, ReadAmount(ws.Cell(r, m.Tax), "Withholding Tax", errs), 0D)
                row.Lwop = If(m.Lwop > 0, ReadAmount(ws.Cell(r, m.Lwop), "LWOP", errs), 0D)
                If m.Net > 0 Then row.ExcelNet = ReadAmount(ws.Cell(r, m.Net), "Net Amount", errs)

                ' Row ng template na hindi pinunan (walang 13th month) - laktawan, hindi problema.
                If errs.Count = 0 AndAlso row.ThirteenthMonth = 0D AndAlso row.WithholdingTax = 0D AndAlso
                   row.Lwop = 0D AndAlso row.ExcelNet.GetValueOrDefault() = 0D Then
                    res.SkippedBlank += 1
                    Continue For
                End If

                If errs.Count > 0 Then
                    row.Problem = "Excel: " & String.Join("; ", errs)
                    res.Warnings.Add($"Row {r} ({empNo}): {String.Join("; ", errs)}")
                End If
                res.Rows.Add(row)
            Next

            Return res
        End Function

        ' Number cell, o text na may comma / peso sign / (negative). Blangko o "-" = 0.
        Private Function ReadAmount(cell As IXLCell, caption As String, errs As List(Of String)) As Decimal
            Dim v = cell.Value
            If v.IsBlank Then Return 0D
            If v.IsNumber Then Return Math.Round(CDec(v.GetNumber()), 2, MidpointRounding.AwayFromZero)
            If v.IsError Then
                errs.Add($"{caption} has an Excel error")
                Return 0D
            End If

            Dim text = cell.GetString().Trim().Replace(",", "").Replace(ChrW(&H20B1), "").Replace("PHP", "").Replace("P", "").Trim()
            If text.Length = 0 OrElse text = "-" Then Return 0D
            Dim negative = text.StartsWith("(") AndAlso text.EndsWith(")")
            If negative Then text = text.Trim("("c, ")"c)
            Dim d As Decimal
            If Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, d) Then
                d = Math.Round(d, 2, MidpointRounding.AwayFromZero)
                Return If(negative, -d, d)
            End If
            errs.Add($"{caption} is not a number ('{cell.GetString().Trim()}')")
            Return 0D
        End Function

        ''' <summary>
        ''' Template: Employee No. | Full Name | 13th Month Pay | Withholding Tax | LWOP | Net Amount.
        ''' Naka-fill na ang Employee No. (text, para hindi mawala ang leading zeros) at Full Name ng Active employees;
        ''' Net Amount = formula (13th - Tax - LWOP). Amounts lang ang pupunan ni Accounting.
        ''' Pwedeng burahin ang row ng walang 13th month, o magdagdag ng resigned (Employee No. lang ang kailangan).
        ''' </summary>
        Public Sub WriteTemplate(filePath As String, employees As IList(Of ThirteenthMonthEmployeeInfo), payYear As Integer)
            Using wb As New XLWorkbook()
                Dim ws = wb.Worksheets.Add("13th Month " & payYear.ToString())
                Dim headers = {"Employee No.", "Full Name", "13th Month Pay", "Withholding Tax", "LWOP", "Net Amount"}
                For c = 0 To headers.Length - 1
                    ws.Cell(1, c + 1).Value = headers(c)
                Next
                Dim hdr = ws.Range(1, 1, 1, headers.Length)
                hdr.Style.Font.Bold = True
                hdr.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2")
                hdr.Style.Border.BottomBorder = XLBorderStyleValues.Thin

                Dim r = 2
                For Each e In employees
                    ws.Cell(r, 1).SetValue(If(e.EmployeeNo, "").Trim())
                    ws.Cell(r, 1).Style.NumberFormat.Format = "@"
                    ws.Cell(r, 2).Value = If(e.EmployeeName, "")
                    ws.Cell(r, 6).FormulaA1 = $"ROUND(C{r}-D{r}-E{r},2)"
                    r += 1
                Next
                Dim lastRow = Math.Max(2, r - 1)

                ' Para sa mga row na idadagdag pa (hal. resigned): text format sa Employee No., number format sa amounts.
                ws.Range(2, 1, lastRow + 50, 1).Style.NumberFormat.Format = "@"
                ws.Range(2, 3, lastRow + 50, 6).Style.NumberFormat.Format = "#,##0.00"
                ws.Range(2, 6, lastRow, 6).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2")

                ws.Column(1).Width = 14
                ws.Column(2).Width = 36
                For c = 3 To 6
                    ws.Column(c).Width = 16
                Next
                ws.SheetView.FreezeRows(1)
                wb.SaveAs(filePath)
            End Using
        End Sub

        Public Function Normalize(value As String) As String
            If String.IsNullOrEmpty(value) Then Return String.Empty
            Return New String(value.ToLowerInvariant().Where(Function(ch) Char.IsLetterOrDigit(ch)).ToArray())
        End Function

    End Module

End Namespace
