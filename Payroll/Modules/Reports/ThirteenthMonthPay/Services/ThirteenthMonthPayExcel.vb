Imports System.Globalization
Imports System.IO
Imports ClosedXML.Excel
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Namespace ThirteenthMonthPay.Services

    Public Enum ThirteenthMonthColumnKind
        Text = 0
        Money = 1
        Number = 2
        DateValue = 3
        Check = 4
        ''' <summary>Jan-Dec na BASIC (naitatago).</summary>
        Month = 5
        ''' <summary>Compare sa Excel ng Accounting (lalabas lang kapag may laman).</summary>
        Compare = 6
    End Enum

    Public Class ThirteenthMonthColumn
        Public Property Field As String
        Public Property Caption As String
        Public Property Kind As ThirteenthMonthColumnKind
        Public Property Width As Integer
        Public Property Value As Func(Of ThirteenthMonthPayRow, Object)
    End Class

    ''' <summary>D14: 13th Month Register (.xlsx) at ang Opening template/import.</summary>
    Public NotInheritable Class ThirteenthMonthPayExcel

        Private Sub New()
        End Sub

        Public Const CompareField As String = "CompareText"
        Private Const MoneyFormat As String = "#,##0.00;-#,##0.00;""-"""

        Private Shared Function Col(field As String, caption As String, kind As ThirteenthMonthColumnKind, width As Integer,
                                    value As Func(Of ThirteenthMonthPayRow, Object)) As ThirteenthMonthColumn
            Return New ThirteenthMonthColumn With {.Field = field, .Caption = caption, .Kind = kind, .Width = width, .Value = value}
        End Function

        ''' <summary>Iisang listahan ng columns para sa grid at Excel.</summary>
        Public Shared Function Columns() As List(Of ThirteenthMonthColumn)
            Dim k = ThirteenthMonthColumnKind.Money
            Dim m = ThirteenthMonthColumnKind.Month
            Dim c = ThirteenthMonthColumnKind.Compare
            Return New List(Of ThirteenthMonthColumn) From {
                Col(NameOf(ThirteenthMonthPayRow.IsIncluded), "Include", ThirteenthMonthColumnKind.Check, 55, Function(x) x.IsIncluded),
                Col(NameOf(ThirteenthMonthPayRow.EmployeeNo), "Employee No.", ThirteenthMonthColumnKind.Text, 85, Function(x) x.EmployeeNo),
                Col(NameOf(ThirteenthMonthPayRow.EmployeeName), "Name", ThirteenthMonthColumnKind.Text, 180, Function(x) x.EmployeeName),
                Col(NameOf(ThirteenthMonthPayRow.StatusText), "Status", ThirteenthMonthColumnKind.Text, 200, Function(x) x.StatusText),
                Col(NameOf(ThirteenthMonthPayRow.DepartmentName), "Department", ThirteenthMonthColumnKind.Text, 110, Function(x) x.DepartmentName),
                Col(NameOf(ThirteenthMonthPayRow.RateType), "Type", ThirteenthMonthColumnKind.Text, 60, Function(x) x.RateType),
                Col(NameOf(ThirteenthMonthPayRow.DateJoined), "Date Joined", ThirteenthMonthColumnKind.DateValue, 80, Function(x) x.DateJoined),
                Col(NameOf(ThirteenthMonthPayRow.LatestBasic), "Latest Basic", k, 90, Function(x) x.LatestBasic),
                Col(NameOf(ThirteenthMonthPayRow.MonthlyMonths), "Months", ThirteenthMonthColumnKind.Number, 60, Function(x) x.MonthlyMonths),
                Col(NameOf(ThirteenthMonthPayRow.MonthlyPart), "Monthly Part", k, 95, Function(x) x.MonthlyPart),
                Col(NameOf(ThirteenthMonthPayRow.M01), "Jan", m, 75, Function(x) x.M01),
                Col(NameOf(ThirteenthMonthPayRow.M02), "Feb", m, 75, Function(x) x.M02),
                Col(NameOf(ThirteenthMonthPayRow.M03), "Mar", m, 75, Function(x) x.M03),
                Col(NameOf(ThirteenthMonthPayRow.M04), "Apr", m, 75, Function(x) x.M04),
                Col(NameOf(ThirteenthMonthPayRow.M05), "May", m, 75, Function(x) x.M05),
                Col(NameOf(ThirteenthMonthPayRow.M06), "Jun", m, 75, Function(x) x.M06),
                Col(NameOf(ThirteenthMonthPayRow.M07), "Jul", m, 75, Function(x) x.M07),
                Col(NameOf(ThirteenthMonthPayRow.M08), "Aug", m, 75, Function(x) x.M08),
                Col(NameOf(ThirteenthMonthPayRow.M09), "Sep", m, 75, Function(x) x.M09),
                Col(NameOf(ThirteenthMonthPayRow.M10), "Oct", m, 75, Function(x) x.M10),
                Col(NameOf(ThirteenthMonthPayRow.M11), "Nov", m, 75, Function(x) x.M11),
                Col(NameOf(ThirteenthMonthPayRow.M12), "Dec", m, 75, Function(x) x.M12),
                Col(NameOf(ThirteenthMonthPayRow.DailyActual), "Daily Basic (app)", k, 95, Function(x) x.DailyActual),
                Col(NameOf(ThirteenthMonthPayRow.DailyOpening), "Daily Basic (opening)", k, 95, Function(x) x.DailyOpening),
                Col(NameOf(ThirteenthMonthPayRow.DailyEstimateAuto), "Daily Estimate (auto)", k, 95, Function(x) x.DailyEstimateAuto),
                Col(NameOf(ThirteenthMonthPayRow.DailyEstimateOverride), "Daily Estimate (edit)", k, 95, Function(x) x.DailyEstimateOverride),
                Col(NameOf(ThirteenthMonthPayRow.DailyPart), "Daily Part", k, 90, Function(x) x.DailyPart),
                Col(NameOf(ThirteenthMonthPayRow.FullAmount), "Full-Year 13th", k, 95, Function(x) x.FullAmount),
                Col(NameOf(ThirteenthMonthPayRow.PriorGross), "Already Given", k, 90, Function(x) x.PriorGross),
                Col(NameOf(ThirteenthMonthPayRow.Gross), "Gross 13th", k, 95, Function(x) x.Gross),
                Col(NameOf(ThirteenthMonthPayRow.LwopTotal), "Total LWOP", k, 85, Function(x) x.LwopTotal),
                Col(NameOf(ThirteenthMonthPayRow.Lwop), "Less: LWOP / 12", k, 85, Function(x) x.Lwop),
                Col(NameOf(ThirteenthMonthPayRow.Late), "Less: Late / 12", k, 85, Function(x) x.Late),
                Col(NameOf(ThirteenthMonthPayRow.OtherBenefits), "Other Benefits", k, 85, Function(x) x.OtherBenefits),
                Col(NameOf(ThirteenthMonthPayRow.NonTaxable), "Non-Taxable", k, 95, Function(x) x.NonTaxable),
                Col(NameOf(ThirteenthMonthPayRow.Taxable), "Over the Ceiling", k, 90, Function(x) x.Taxable),
                Col(NameOf(ThirteenthMonthPayRow.TaxAuto), "Tax (auto)", k, 80, Function(x) x.TaxAuto),
                Col(NameOf(ThirteenthMonthPayRow.TaxOverride), "Tax (edit)", k, 80, Function(x) x.TaxOverride),
                Col(NameOf(ThirteenthMonthPayRow.Tax), "W/Tax", k, 80, Function(x) x.Tax),
                Col(NameOf(ThirteenthMonthPayRow.NetPay), "Net Pay", k, 100, Function(x) x.NetPay),
                Col(NameOf(ThirteenthMonthPayRow.Remarks), "Remarks", ThirteenthMonthColumnKind.Text, 150, Function(x) x.Remarks),
                Col(NameOf(ThirteenthMonthPayRow.RefGross), "Excel Gross", c, 95, Function(x) x.RefGross),
                Col(NameOf(ThirteenthMonthPayRow.RefDifference), "Difference", c, 90, Function(x) x.RefDifference),
                Col(CompareField, "Compare", c, 230, Function(x) ThirteenthMonthRules.CompareText(x))}
        End Function

        ' =============================================
        ' REGISTER
        ' =============================================

        Public Shared Sub WriteRegister(path As String, companyName As String, rel As ThirteenthMonthRelease,
                                        rows As IList(Of ThirteenthMonthPayRow), generatedBy As String)
            Dim hasCompare = rows.Any(Function(x) x.RefGross.HasValue)
            Dim cols = Columns().Where(Function(x) hasCompare OrElse x.Kind <> ThirteenthMonthColumnKind.Compare).ToList()
            Const HeaderRow As Integer = 6
            Dim inv = CultureInfo.InvariantCulture

            Using wb As New XLWorkbook()
                Dim ws = wb.Worksheets.Add("13th Month Register")
                ws.Cell(1, 1).Value = If(companyName, "")
                ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14)
                ws.Cell(2, 1).Value = "13TH MONTH REGISTER - " & If(rel.Title, "").ToUpperInvariant() & If(rel.IsPosted, "", "  -  DRAFT (not yet posted)")
                ws.Cell(2, 1).Style.Font.SetBold().Font.SetFontSize(12)
                If Not rel.IsPosted Then ws.Cell(2, 1).Style.Font.SetFontColor(XLColor.Red)
                ws.Cell(3, 1).Value = $"Year {rel.PayYear}     Pay date: {rel.PayDate.ToString("MMM d, yyyy", inv)}     Months counted up to {rel.CoverTo.ToString("MMM d, yyyy", inv)}     Release: {rel.PercentToDate:0.##}% of the full-year amount"
                ws.Cell(4, 1).Value = "Generated " & DateTime.Now.ToString("MMM d, yyyy h:mm tt", inv) & If(String.IsNullOrWhiteSpace(generatedBy), "", " by " & generatedBy)
                ws.Cell(4, 1).Style.Font.SetFontColor(XLColor.Gray)

                For i = 0 To cols.Count - 1
                    ws.Cell(HeaderRow, i + 1).Value = cols(i).Caption
                    ws.Column(i + 1).Width = Math.Max(8, cols(i).Width / 7.0)
                Next
                With ws.Range(HeaderRow, 1, HeaderRow, cols.Count).Style
                    .Font.SetBold()
                    .Alignment.SetWrapText(True)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                    .Fill.SetBackgroundColor(XLColor.FromHtml("#DDEBF7"))
                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                    .Border.SetInsideBorder(XLBorderStyleValues.Thin)
                End With

                Dim r = HeaderRow + 1
                For Each row In rows
                    For i = 0 To cols.Count - 1
                        SetValue(ws.Cell(r, i + 1), cols(i).Value(row))
                    Next
                    If Not row.IsIncluded Then ws.Range(r, 1, r, cols.Count).Style.Font.SetFontColor(XLColor.Gray)
                    r += 1
                Next

                ws.Cell(r, 3).Value = $"TOTAL ({rows.Where(Function(x) x.IsIncluded).Count()} included)"
                For i = 0 To cols.Count - 1
                    If Not IsTotalled(cols(i)) Then Continue For
                    Dim total As Decimal = 0D
                    For Each row In rows.Where(Function(x) x.IsIncluded)
                        Dim v = cols(i).Value(row)
                        If v IsNot Nothing Then total += CDec(v)
                    Next
                    SetValue(ws.Cell(r, i + 1), total)
                Next
                With ws.Range(r, 1, r, cols.Count).Style
                    .Font.SetBold()
                    .Border.SetTopBorder(XLBorderStyleValues.Double)
                    .Fill.SetBackgroundColor(XLColor.FromHtml("#FFF2CC"))
                End With

                ws.SheetView.Freeze(HeaderRow, 3)
                If rows.Count > 0 Then ws.Range(HeaderRow, 1, HeaderRow + rows.Count, cols.Count).SetAutoFilter()
                With ws.PageSetup
                    .PageOrientation = XLPageOrientation.Landscape
                    .FitToPages(1, 0)
                    .SetRowsToRepeatAtTop(HeaderRow, HeaderRow)
                End With
                wb.SaveAs(path)
            End Using
        End Sub

        Public Shared Function IsTotalled(c As ThirteenthMonthColumn) As Boolean
            If c.Field = NameOf(ThirteenthMonthPayRow.LatestBasic) OrElse c.Field = CompareField Then Return False
            Return c.Kind = ThirteenthMonthColumnKind.Money OrElse c.Kind = ThirteenthMonthColumnKind.Month OrElse c.Kind = ThirteenthMonthColumnKind.Compare
        End Function

        Private Shared Sub SetValue(cell As IXLCell, v As Object)
            If v Is Nothing Then Return
            If TypeOf v Is Decimal Then
                cell.Value = CDec(v)
                cell.Style.NumberFormat.Format = MoneyFormat
            ElseIf TypeOf v Is Date Then
                cell.Value = CDate(v)
                cell.Style.DateFormat.Format = "MM/dd/yyyy"
            ElseIf TypeOf v Is Boolean Then
                cell.Value = If(CBool(v), "Yes", "No")
            Else
                cell.Style.NumberFormat.Format = "@"
                cell.Value = CStr(v)
            End If
        End Sub

        ' =============================================
        ' OPENING (template / import)
        ' =============================================

        Private Shared ReadOnly OpeningHeaders As String() = {
            "Employee No.", "Full Name", "Daily Basic (total)", "Monthly Since", "Total LWOP", "Total Late", "Other Benefits (90k)", "13th Month Paid"}

        Public Shared Sub WriteOpeningTemplate(path As String, employees As IEnumerable(Of ThirteenthMonthEmployee), existing As IEnumerable(Of ThirteenthMonthOpening))
            Dim byId = existing.GroupBy(Function(o) o.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Using wb As New XLWorkbook()
                Dim ws = wb.Worksheets.Add("Opening")
                For i = 0 To OpeningHeaders.Length - 1
                    ws.Cell(1, i + 1).Value = OpeningHeaders(i)
                    ws.Column(i + 1).Width = If(i = 1, 34, 18)
                Next
                ws.Range(1, 1, 1, OpeningHeaders.Length).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#D9E1F2"))

                Dim r = 2
                For Each e In employees
                    ws.Cell(r, 1).Style.NumberFormat.Format = "@"
                    ws.Cell(r, 1).Value = If(e.EmployeeNo, "")
                    ws.Cell(r, 2).Value = If(e.EmployeeName, "")
                    Dim o As ThirteenthMonthOpening = Nothing
                    If byId.TryGetValue(e.RecordId, o) Then
                        If o.DailyBasic <> 0D Then ws.Cell(r, 3).Value = o.DailyBasic
                        If o.MonthlySince.HasValue Then ws.Cell(r, 4).Value = o.MonthlySince.Value
                        If o.Lwop <> 0D Then ws.Cell(r, 5).Value = o.Lwop
                        If o.Late <> 0D Then ws.Cell(r, 6).Value = o.Late
                        If o.OtherBenefits <> 0D Then ws.Cell(r, 7).Value = o.OtherBenefits
                        If o.Paid13th <> 0D Then ws.Cell(r, 8).Value = o.Paid13th
                    End If
                    r += 1
                Next
                ws.Range(2, 3, Math.Max(2, r), 3).Style.NumberFormat.Format = "#,##0.00"
                ws.Range(2, 5, Math.Max(2, r), 8).Style.NumberFormat.Format = "#,##0.00"
                ws.Range(2, 4, Math.Max(2, r), 4).Style.DateFormat.Format = "MM/dd/yyyy"
                ws.SheetView.Freeze(1, 2)
                wb.SaveAs(path)
            End Using
        End Sub

        ''' <summary>Binabasa ang template. errors = mga row na may mali (walang ise-save kapag may laman).</summary>
        Public Shared Function ReadOpening(path As String, employees As IEnumerable(Of ThirteenthMonthEmployee), errors As List(Of String)) As List(Of ThirteenthMonthOpening)
            Dim byNo As New Dictionary(Of String, ThirteenthMonthEmployee)(StringComparer.OrdinalIgnoreCase)
            For Each e In employees
                Dim no = If(e.EmployeeNo, "").Trim()
                If no.Length > 0 Then byNo(no) = e
            Next
            Dim result As New List(Of ThirteenthMonthOpening)()
            Dim seen As New HashSet(Of Integer)()

            Using fs As New FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                Using wb As New XLWorkbook(fs)
                    Dim ws = wb.Worksheet(1)
                    For i = 0 To OpeningHeaders.Length - 1
                        If Not String.Equals(ws.Cell(1, i + 1).GetString().Trim(), OpeningHeaders(i), StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidOperationException("This is not the Opening template. Use Opening > Save template, fill it in, then import it.")
                        End If
                    Next
                    Dim lastUsed = ws.LastRowUsed()
                    If lastUsed Is Nothing Then Return result
                    For r = 2 To lastUsed.RowNumber()
                        Dim no = ws.Cell(r, 1).GetString().Trim()
                        If no.Length = 0 Then Continue For
                        Dim emp As ThirteenthMonthEmployee = Nothing
                        If Not byNo.TryGetValue(no, emp) Then
                            errors.Add($"Row {r}: Employee No. {no} not found")
                            Continue For
                        End If
                        If Not seen.Add(emp.RecordId) Then
                            errors.Add($"Row {r}: Employee No. {no} appears twice")
                            Continue For
                        End If
                        Dim o As New ThirteenthMonthOpening With {.RecordId = emp.RecordId, .EmployeeNo = no}
                        o.DailyBasic = ReadAmount(ws.Cell(r, 3), r, OpeningHeaders(2), errors)
                        o.MonthlySince = ReadDate(ws.Cell(r, 4), r, errors)
                        o.Lwop = ReadAmount(ws.Cell(r, 5), r, OpeningHeaders(4), errors)
                        o.Late = ReadAmount(ws.Cell(r, 6), r, OpeningHeaders(5), errors)
                        o.OtherBenefits = ReadAmount(ws.Cell(r, 7), r, OpeningHeaders(6), errors)
                        o.Paid13th = ReadAmount(ws.Cell(r, 8), r, OpeningHeaders(7), errors)
                        result.Add(o)
                    Next
                End Using
            End Using
            Return result
        End Function

        Private Shared Function ReadAmount(cell As IXLCell, r As Integer, caption As String, errors As List(Of String)) As Decimal
            Dim v = cell.Value
            If v.IsBlank Then Return 0D
            Dim d As Decimal
            If v.IsNumber Then
                d = Math.Round(CDec(v.GetNumber()), 2, MidpointRounding.AwayFromZero)
            Else
                Dim text = cell.GetString().Trim().Replace(",", "")
                If text.Length = 0 OrElse text = "-" Then Return 0D
                If Not Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, d) Then
                    errors.Add($"Row {r}: {caption} is not a number")
                    Return 0D
                End If
            End If
            If d < 0D Then errors.Add($"Row {r}: {caption} can't be negative")
            Return d
        End Function

        Private Shared Function ReadDate(cell As IXLCell, r As Integer, errors As List(Of String)) As Date?
            Dim v = cell.Value
            If v.IsBlank Then Return Nothing
            If v.IsDateTime Then Return v.GetDateTime().Date
            Dim text = cell.GetString().Trim()
            If text.Length = 0 Then Return Nothing
            Dim d As Date
            If Date.TryParseExact(text, {"MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd"}, CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then Return d
            errors.Add($"Row {r}: Monthly Since must be a date (MM/DD/YYYY)")
            Return Nothing
        End Function

    End Class

End Namespace
