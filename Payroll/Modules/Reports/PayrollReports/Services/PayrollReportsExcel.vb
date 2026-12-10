' File: Modules/Reports/PayrollReports/Services/PayrollReportsExcel.vb
Imports System.Globalization
Imports ClosedXML.Excel
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    ''' <summary>
    ''' Nagsusulat ng Excel (ClosedXML) ng Payroll Register at Remittance Summary. Walang database, walang UI.
    '''   Register  : sheets "Register" (may subtotal kada grupo), "Summary" (totals kada column at grupo), "Detail" (bawat linya - pang-pivot)
    '''   Remittance: sheets "Summary", "SSS", "PhilHealth", "Pag-IBIG", "Withholding Tax"
    '''   W/Tax (D15): sheets "1601-C Summary", "Employees"
    ''' Kapag may cutoff na hindi pa Posted, may pulang "DRAFT" sa title (at sa file name - ang presenter ang bahala doon).
    ''' </summary>
    Public NotInheritable Class PayrollReportsExcel

        Private Sub New()
        End Sub

        Private Const MoneyFormat As String = "#,##0.00;-#,##0.00;""-"""
        Private Const QtyFormat As String = "#,##0.00##;-#,##0.00##;""-"""
        Private Const HeaderRow As Integer = 6

        Private Shared ReadOnly Inv As CultureInfo = CultureInfo.InvariantCulture

        ' Kulay ng header kada section (mapusyaw para mabasa kahit naka-print nang itim at puti)
        Private Shared Function SectionColor(section As RegisterSection) As XLColor
            Select Case section
                Case RegisterSection.Earning : Return XLColor.FromHtml("#E2EFDA")
                Case RegisterSection.Statutory : Return XLColor.FromHtml("#DDEBF7")
                Case RegisterSection.Loan, RegisterSection.Deduction : Return XLColor.FromHtml("#FCE4D6")
                Case RegisterSection.Employer : Return XLColor.FromHtml("#EDE7F6")
                Case Else : Return XLColor.FromHtml("#D9D9D9")
            End Select
        End Function

        ' =====================================================================
        ' PAYROLL REGISTER
        ' =====================================================================

        ''' <summary>Bakas sa log (%LOCALAPPDATA%\PayrollApp\Logs) para makita kung saang hakbang huminto kapag nag-crash.</summary>
        Private Shared Sub StepLog(message As String)
            AppLog.Info(message, "D12 Excel")
        End Sub

        Public Shared Sub WriteRegister(table As RegisterTable, path As String)
            StepLog($"Register: start ({table.Rows.Count} rows, {table.Columns.Count} columns, {table.Lines.Count} lines, group={table.Options.GroupBy})")
            Using wb As New XLWorkbook()
                StepLog("Register: sheet Register")
                WriteRegisterSheet(wb, table)
                StepLog("Register: sheet Summary")
                WriteRegisterSummary(wb, table)
                StepLog("Register: sheet Detail")
                WriteRegisterDetail(wb, table)
                wb.Worksheet(1).SetTabActive()
                StepLog("Register: SaveAs " & path)
                wb.SaveAs(path)
            End Using
            StepLog("Register: saved")
        End Sub

        Private Shared Sub WriteTitle(ws As IXLWorksheet, company As ReportCompanyInfo, title As String, isDraft As Boolean,
                                      line3 As String, line4 As String)
            ws.Cell(1, 1).Value = If(company?.CompanyName, "")
            ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14)
            ws.Cell(2, 1).Value = title & If(isDraft, "  -  DRAFT (not yet posted)", "")
            ws.Cell(2, 1).Style.Font.SetBold().Font.SetFontSize(12)
            If isDraft Then ws.Cell(2, 1).Style.Font.SetFontColor(XLColor.Red)
            ws.Cell(3, 1).Value = If(line3, "")
            ws.Cell(4, 1).Value = If(line4, "")
            ws.Cell(4, 1).Style.Font.SetFontColor(XLColor.Gray)
        End Sub

        Private Shared Function GeneratedText(at As DateTime, by As String) As String
            Return "Generated " & at.ToString("MMM d, yyyy h:mm tt", Inv) & If(String.IsNullOrWhiteSpace(by), "", " by " & by)
        End Function

        Private Shared Sub WriteRegisterSheet(wb As XLWorkbook, t As RegisterTable)
            Dim ws = wb.Worksheets.Add("Register")
            WriteTitle(ws, t.Company, "PAYROLL REGISTER" & t.AllowanceNote.ToUpperInvariant(), t.IsDraft,
                       "Period: " & t.PeriodText,
                       "Pay date: " & t.PayDateText & "     " & GeneratedText(t.GeneratedAt, t.Options.GeneratedBy))

            Dim multiCutoff = t.Cutoffs.Count > 1
            Dim showCheck = t.MismatchCount > 0
            Dim showWarn = t.Rows.Any(Function(x) Not String.IsNullOrWhiteSpace(x.WarningText))

            ' ---- Info columns ----
            Dim info As New List(Of Tuple(Of String, Func(Of RegisterRow, Object), Double)) From {
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("No.", Function(x) x.No, 5),
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("Employee ID", Function(x) x.EmployeeNo, 12),
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("Name", Function(x) x.EmployeeName, 30),
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("Department", Function(x) x.DepartmentName, 18),
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("Position", Function(x) x.PositionName, 18),
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("Pay Cycle", Function(x) x.PayCycle, 12),
                Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("MWE", Function(x) If(x.IsMinimumWage, "Yes", ""), 6)}
            If multiCutoff Then info.Add(Tuple.Create(Of String, Func(Of RegisterRow, Object), Double)("Cutoff", Function(x) x.CutoffLabel, 14))

            Dim firstAmountCol = info.Count + 1
            Dim lastAmountCol = info.Count + t.Columns.Count
            Dim checkCol = lastAmountCol + 1
            Dim warnCol = If(showCheck, checkCol + 1, checkCol)
            Dim lastCol = lastAmountCol + If(showCheck, 1, 0) + If(showWarn, 1, 0)

            ' ---- Header ----
            For i = 0 To info.Count - 1
                ws.Cell(HeaderRow, i + 1).Value = info(i).Item1
                ws.Column(i + 1).Width = info(i).Item3
                ws.Cell(HeaderRow, i + 1).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#D9D9D9"))
            Next
            For j = 0 To t.Columns.Count - 1
                Dim col = t.Columns(j)
                Dim cell = ws.Cell(HeaderRow, firstAmountCol + j)
                cell.Value = col.Caption
                cell.Style.Fill.SetBackgroundColor(SectionColor(col.Section))
                ws.Column(firstAmountCol + j).Width = If(col.IsQuantity, 10, 13)
                If col.Section = RegisterSection.Total Then cell.Style.Font.SetBold()
            Next
            If showCheck Then
                ws.Cell(HeaderRow, checkCol).Value = "Check"
                ws.Column(checkCol).Width = 40
            End If
            If showWarn Then
                ws.Cell(HeaderRow, warnCol).Value = "Warnings"
                ws.Column(warnCol).Width = 50
            End If
            With ws.Range(HeaderRow, 1, HeaderRow, lastCol).Style
                .Font.SetBold()
                .Alignment.SetWrapText(True)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With
            ws.Row(HeaderRow).Height = 45

            ' ---- Body ----
            Dim r = HeaderRow + 1
            Dim grouped = t.Options.GroupBy <> RegisterGroupBy.None
            Dim groups = If(grouped,
                            t.Rows.GroupBy(Function(x) x.GroupText).Select(Function(g) Tuple.Create(g.Key, g.ToList())).ToList(),
                            New List(Of Tuple(Of String, List(Of RegisterRow))) From {Tuple.Create("", t.Rows)})

            For Each grp In groups
                If grouped Then
                    ws.Cell(r, 1).Value = t.GroupCaption & ": " & grp.Item1 & $"  ({grp.Item2.Count})"
                    ws.Range(r, 1, r, lastCol).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#F2F2F2"))
                    r += 1
                End If

                For Each row In grp.Item2
                    For i = 0 To info.Count - 1
                        SetValue(ws.Cell(r, i + 1), info(i).Item2(row))
                    Next
                    For j = 0 To t.Columns.Count - 1
                        Dim col = t.Columns(j)
                        Dim cell = ws.Cell(r, firstAmountCol + j)
                        cell.Value = row.GetValue(col.Key)
                        cell.Style.NumberFormat.Format = If(col.IsQuantity, QtyFormat, MoneyFormat)
                        If col.Key = PayrollRegisterBuilder.KeyNet Then cell.Style.Font.SetBold()
                    Next
                    If showCheck AndAlso Not String.IsNullOrEmpty(row.CheckText) Then
                        ws.Cell(r, checkCol).Value = row.CheckText
                        ws.Range(r, 1, r, lastCol).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFC7CE"))
                    End If
                    If showWarn AndAlso Not String.IsNullOrWhiteSpace(row.WarningText) Then
                        ws.Cell(r, warnCol).Value = row.WarningText.Replace(vbCrLf, " | ").Replace(vbLf, " | ")
                        ws.Cell(r, warnCol).Style.Font.SetFontColor(XLColor.DarkOrange)
                    End If
                    r += 1
                Next

                If grouped Then
                    WriteTotalRow(ws, r, t, grp.Item2, "Subtotal - " & grp.Item1, firstAmountCol, lastAmountCol, info.Count, False)
                    r += 2
                End If
            Next

            WriteTotalRow(ws, r, t, t.Rows, $"GRAND TOTAL  ({t.Rows.Count} employee row(s))", firstAmountCol, lastAmountCol, info.Count, True)

            ' Pirma (para sa naka-print na register)
            r += 3
            ws.Cell(r, 2).Value = "Prepared by:"
            ws.Cell(r, 5).Value = "Checked by:"
            ws.Cell(r, firstAmountCol + 1).Value = "Approved by:"
            ws.Range(r, 1, r, lastCol).Style.Font.SetFontColor(XLColor.Gray)

            ' ---- Layout ----
            ws.SheetView.FreezeRows(HeaderRow)
            ws.SheetView.FreezeColumns(3)
            If Not grouped AndAlso t.Rows.Count > 0 Then ws.Range(HeaderRow, 1, HeaderRow + t.Rows.Count, lastCol).SetAutoFilter()
            With ws.PageSetup
                .PageOrientation = XLPageOrientation.Landscape
                .PaperSize = XLPaperSize.LegalPaper
                .FitToPages(1, 0)
                .SetRowsToRepeatAtTop(HeaderRow, HeaderRow)
                .Margins.SetLeft(0.3).SetRight(0.3).SetTop(0.4).SetBottom(0.4)
                .Footer.Center.AddText("Page ", XLHFOccurrence.AllPages)
                .Footer.Center.AddText(XLHFPredefinedText.PageNumber, XLHFOccurrence.AllPages)
                .Footer.Center.AddText(" of ", XLHFOccurrence.AllPages)
                .Footer.Center.AddText(XLHFPredefinedText.NumberOfPages, XLHFOccurrence.AllPages)
            End With
        End Sub

        Private Shared Sub WriteTotalRow(ws As IXLWorksheet, r As Integer, t As RegisterTable, rows As List(Of RegisterRow),
                                         label As String, firstAmountCol As Integer, lastAmountCol As Integer,
                                         labelSpan As Integer, isGrand As Boolean)
            ws.Cell(r, 1).Value = label
            For j = 0 To t.Columns.Count - 1
                Dim col = t.Columns(j)
                Dim cell = ws.Cell(r, firstAmountCol + j)
                cell.Value = t.Total(col.Key, rows)
                cell.Style.NumberFormat.Format = If(col.IsQuantity, QtyFormat, MoneyFormat)
            Next
            Dim rng = ws.Range(r, 1, r, Math.Max(lastAmountCol, labelSpan))
            rng.Style.Font.SetBold()
            rng.Style.Border.SetTopBorder(If(isGrand, XLBorderStyleValues.Double, XLBorderStyleValues.Thin))
            If isGrand Then
                rng.Style.Border.SetBottomBorder(XLBorderStyleValues.Double)
                rng.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFF2CC"))
            End If
        End Sub

        Private Shared Sub SetValue(cell As IXLCell, value As Object)
            If value Is Nothing Then Return
            If TypeOf value Is Integer Then
                cell.Value = CInt(value)
            ElseIf TypeOf value Is Decimal Then
                cell.Value = CDec(value)
            Else
                ' Text (hal. Employee ID na may leading zeros): huwag gawing number
                cell.Value = CStr(value)
                cell.Style.NumberFormat.Format = "@"
            End If
        End Sub

        Private Shared Sub WriteRegisterSummary(wb As XLWorkbook, t As RegisterTable)
            Dim ws = wb.Worksheets.Add("Summary")
            WriteTitle(ws, t.Company, "PAYROLL REGISTER SUMMARY" & t.AllowanceNote.ToUpperInvariant(), t.IsDraft,
                       "Period: " & t.PeriodText,
                       "Pay date: " & t.PayDateText & "     " & GeneratedText(t.GeneratedAt, t.Options.GeneratedBy))

            Dim grouped = t.Options.GroupBy <> RegisterGroupBy.None
            Dim groups = If(grouped, t.Rows.GroupBy(Function(x) x.GroupText).Select(Function(g) Tuple.Create(g.Key, g.ToList())).ToList(),
                            New List(Of Tuple(Of String, List(Of RegisterRow)))())

            ws.Cell(HeaderRow, 1).Value = "Section"
            ws.Cell(HeaderRow, 2).Value = "Column"
            For i = 0 To groups.Count - 1
                ws.Cell(HeaderRow, 3 + i).Value = groups(i).Item1
                ws.Column(3 + i).Width = 15
            Next
            Dim totalCol = 3 + groups.Count
            ws.Cell(HeaderRow, totalCol).Value = "TOTAL"
            ws.Column(totalCol).Width = 16
            ws.Column(1).Width = 14
            ws.Column(2).Width = 32
            With ws.Range(HeaderRow, 1, HeaderRow, totalCol).Style
                .Font.SetBold()
                .Alignment.SetWrapText(True)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#D9D9D9"))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With

            Dim r = HeaderRow + 1
            ws.Cell(r, 1).Value = "Headcount"
            ws.Cell(r, 2).Value = "Employee rows"
            For i = 0 To groups.Count - 1
                ws.Cell(r, 3 + i).Value = groups(i).Item2.Count
            Next
            ws.Cell(r, totalCol).Value = t.Rows.Count
            ws.Range(r, 1, r, totalCol).Style.Font.SetBold()
            r += 1

            For Each col In t.Columns
                ws.Cell(r, 1).Value = SectionText(col.Section)
                ws.Cell(r, 2).Value = col.Caption
                For i = 0 To groups.Count - 1
                    ws.Cell(r, 3 + i).Value = t.Total(col.Key, groups(i).Item2)
                    ws.Cell(r, 3 + i).Style.NumberFormat.Format = If(col.IsQuantity, QtyFormat, MoneyFormat)
                Next
                ws.Cell(r, totalCol).Value = t.Total(col.Key)
                ws.Cell(r, totalCol).Style.NumberFormat.Format = If(col.IsQuantity, QtyFormat, MoneyFormat)
                ws.Cell(r, 1).Style.Fill.SetBackgroundColor(SectionColor(col.Section))
                If col.Section = RegisterSection.Total Then ws.Range(r, 1, r, totalCol).Style.Font.SetBold()
                r += 1
            Next

            ' Mga cutoff na kasama
            r += 2
            ws.Cell(r, 1).Value = "Cutoffs included"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            Dim heads = {"Cutoff", "Cycle", "Period", "Pay date", "Status", "Processed", "Posted"}
            For i = 0 To heads.Length - 1
                ws.Cell(r, 1 + i).Value = heads(i)
            Next
            ws.Range(r, 1, r, heads.Length).Style.Font.SetBold().Border.SetBottomBorder(XLBorderStyleValues.Thin)
            r += 1
            For Each c In t.Cutoffs
                ws.Cell(r, 1).Value = If(c.CutoffLabel, "")
                ws.Cell(r, 2).Value = If(c.CycleType, "")
                ws.Cell(r, 3).Value = c.CutoffStart.ToString("MM/dd/yyyy", Inv) & " - " & c.CutoffEnd.ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 4).Value = If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 5).Value = c.Status.ToString()
                If c.Status <> CutoffStatus.Posted Then ws.Cell(r, 5).Style.Font.SetFontColor(XLColor.Red)
                ws.Cell(r, 6).Value = Stamp(c.LastProcessedDate, c.LastProcessedBy)
                ws.Cell(r, 7).Value = Stamp(c.PostedDate, c.PostedBy)
                r += 1
            Next

            If Not t.Options.IncludeAllowance Then
                r += 1
                ws.Cell(r, 1).Value = $"Allowance excluded: {t.ExcludedAllowance:N2} was left out of Gross and Net (codes with ""Allowance (Payslip)"" in Payroll Settings > Compensation)."
                ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.DarkOrange)
            End If

            If t.MismatchCount > 0 Then
                r += 1
                ws.Cell(r, 1).Value = $"WARNING: {t.MismatchCount} row(s) where the detail lines do not match Gross / Deductions / Net. See the Check column of the Register sheet and re-process the cutoff."
                ws.Cell(r, 1).Style.Font.SetBold().Font.SetFontColor(XLColor.Red)
            End If

            ws.SheetView.FreezeRows(HeaderRow)
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        Private Shared Function Stamp(at As DateTime?, by As String) As String
            If Not at.HasValue Then Return ""
            Return at.Value.ToString("MM/dd/yyyy h:mm tt", Inv) & If(String.IsNullOrWhiteSpace(by), "", " - " & by)
        End Function

        Private Shared Function SectionText(s As RegisterSection) As String
            Select Case s
                Case RegisterSection.Earning : Return "Earnings"
                Case RegisterSection.Statutory : Return "Statutory"
                Case RegisterSection.Loan : Return "Loans"
                Case RegisterSection.Deduction : Return "Deductions"
                Case RegisterSection.Employer : Return "Employer"
                Case Else : Return "Totals"
            End Select
        End Function

        Private Shared Sub WriteRegisterDetail(wb As XLWorkbook, t As RegisterTable)
            Dim ws = wb.Worksheets.Add("Detail")
            Dim heads = {"Cutoff", "Pay Date", "Employee ID", "Name", "Department", "Line Type", "Category", "Code",
                         "Description", "Qty", "Unit", "Rate Used", "Amount", "Remark"}
            For i = 0 To heads.Length - 1
                ws.Cell(1, i + 1).Value = heads(i)
            Next

            Dim r = 2
            For Each ln In t.Lines
                ws.Cell(r, 1).Value = If(ln.CutoffLabel, "")
                If ln.PayDate > Date.MinValue Then
                    ws.Cell(r, 2).Value = ln.PayDate
                    ws.Cell(r, 2).Style.DateFormat.Format = "MM/dd/yyyy"
                End If
                ws.Cell(r, 3).Value = If(ln.EmployeeNo, "")
                ws.Cell(r, 3).Style.NumberFormat.Format = "@"
                ws.Cell(r, 4).Value = If(ln.EmployeeName, "")
                ws.Cell(r, 5).Value = If(ln.DepartmentName, "")
                ws.Cell(r, 6).Value = If(ln.LineType, "")
                ws.Cell(r, 7).Value = If(ln.Category, "")
                ws.Cell(r, 8).Value = If(ln.Code, "")
                ws.Cell(r, 9).Value = If(ln.Description, "")
                ws.Cell(r, 10).Value = ln.Qty
                ws.Cell(r, 10).Style.NumberFormat.Format = "#,##0.00##"
                ws.Cell(r, 11).Value = If(ln.Unit, "")
                ws.Cell(r, 12).Value = ln.RateUsed
                ws.Cell(r, 12).Style.NumberFormat.Format = "#,##0.00##"
                ws.Cell(r, 13).Value = ln.Amount
                ws.Cell(r, 13).Style.NumberFormat.Format = "#,##0.00"
                ws.Cell(r, 14).Value = If(ln.Remark, "")
                r += 1
            Next

            If t.Lines.Count > 0 Then
                Dim tbl = ws.Range(1, 1, r - 1, heads.Length).CreateTable("tblDetail")
                tbl.Theme = XLTableTheme.TableStyleLight9
            Else
                ws.Range(1, 1, 1, heads.Length).Style.Font.SetBold()
            End If
            Dim widths = {14, 12, 12, 28, 16, 11, 14, 12, 30, 10, 10, 12, 13, 40}
            For i = 0 To widths.Length - 1
                ws.Column(i + 1).Width = widths(i)
            Next
            ws.SheetView.FreezeRows(1)
        End Sub

        ' =====================================================================
        ' REMITTANCE SUMMARY
        ' =====================================================================

        Private Class RCol
            Public Header As String
            Public Getter As Func(Of RemittanceRow, Object)
            Public Width As Double
            Public IsMoney As Boolean
            Public IsId As Boolean
            Sub New(header As String, getter As Func(Of RemittanceRow, Object), width As Double,
                    Optional isMoney As Boolean = False, Optional isId As Boolean = False)
                Me.Header = header : Me.Getter = getter : Me.Width = width : Me.IsMoney = isMoney : Me.IsId = isId
            End Sub
        End Class

        ''' <summary>Mga column ng bawat agency (iisa ang ginagamit ng grid at ng Excel para pareho ang laman).</summary>
        Public Shared Function RemittanceColumnFields(agency As RemittanceAgency) As List(Of Tuple(Of String, String, Boolean))
            ' (FieldName ng RemittanceRow, Caption, IsMoney)
            Dim list As New List(Of Tuple(Of String, String, Boolean)) From {
                Tuple.Create(NameOf(RemittanceRow.No), "No.", False),
                Tuple.Create(NameOf(RemittanceRow.IdNumber), RemittanceReport.IdCaption(agency), False),
                Tuple.Create(NameOf(RemittanceRow.LastName), "Last Name", False),
                Tuple.Create(NameOf(RemittanceRow.FirstName), "First Name", False),
                Tuple.Create(NameOf(RemittanceRow.MiddleName), "Middle Name", False),
                Tuple.Create(NameOf(RemittanceRow.EmployeeNo), "Employee ID", False)}

            Select Case agency
                Case RemittanceAgency.SSS
                    list.Add(Tuple.Create(NameOf(RemittanceRow.Basis), "Monthly Basis", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.EE), "EE", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.ER), "ER", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.ECC), "ECC", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.MpfEE), "MPF EE", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.MpfER), "MPF ER", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.TotalEE), "Total EE", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.TotalER), "Total ER", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.Total), "TOTAL", True))
                Case RemittanceAgency.PhilHealth, RemittanceAgency.PagIbig
                    list.Add(Tuple.Create(NameOf(RemittanceRow.Basis), "Monthly Basis", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.EE), "EE", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.ER), "ER", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.Total), "TOTAL", True))
                Case Else
                    list.Add(Tuple.Create(NameOf(RemittanceRow.IsMinimumWage), "MWE", False))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.GrossPay), "Gross Compensation", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.EE), "EE Contributions", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.NonTaxable), "Non-taxable (incl. contributions)", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.TaxableIncome), "Taxable Compensation", True))
                    list.Add(Tuple.Create(NameOf(RemittanceRow.WithholdingTax), "Tax Withheld", True))
            End Select
            list.Add(Tuple.Create(NameOf(RemittanceRow.CutoffCount), "Cutoffs", False))
            Return list
        End Function

        Private Shared Function ColumnsFor(agency As RemittanceAgency) As List(Of RCol)
            Dim result As New List(Of RCol)()
            Dim props = GetType(RemittanceRow)
            For Each f In RemittanceColumnFields(agency)
                Dim p = props.GetProperty(f.Item1)
                Dim getter As Func(Of RemittanceRow, Object)
                If f.Item1 = NameOf(RemittanceRow.IsMinimumWage) Then
                    getter = Function(x) If(x.IsMinimumWage, "Yes", "")
                Else
                    getter = Function(x) p.GetValue(x)
                End If
                Dim width As Double = 14
                Select Case f.Item1
                    Case NameOf(RemittanceRow.No), NameOf(RemittanceRow.CutoffCount), NameOf(RemittanceRow.IsMinimumWage) : width = 7
                    Case NameOf(RemittanceRow.IdNumber) : width = 17
                    Case NameOf(RemittanceRow.LastName), NameOf(RemittanceRow.FirstName) : width = 18
                    Case NameOf(RemittanceRow.MiddleName) : width = 15
                    Case NameOf(RemittanceRow.EmployeeNo) : width = 12
                End Select
                result.Add(New RCol(f.Item2, getter, width, isMoney:=f.Item3, isId:=f.Item1 = NameOf(RemittanceRow.IdNumber)))
            Next
            Return result
        End Function

        Public Shared Function MonthTitle(report As RemittanceReport) As String
            Return report.Month.MonthStart.ToString("MMMM yyyy", Inv)
        End Function

        Private Shared Function CutoffsText(report As RemittanceReport) As String
            Return "Cutoffs: " & If(report.IncludedCutoffs.Count = 0, "(none)",
                String.Join(", ", report.IncludedCutoffs.Select(Function(c) $"{If(c.CutoffLabel, c.CycleType)} [{c.Status}]")))
        End Function

        Public Shared Sub WriteRemittance(report As RemittanceReport, path As String)
            StepLog($"Remittance: start {report.Month?.MonthKey}")
            Using wb As New XLWorkbook()
                StepLog("Remittance: sheet Summary")
                WriteRemittanceSummary(wb, report)
                For Each agency In {RemittanceAgency.SSS, RemittanceAgency.PhilHealth, RemittanceAgency.PagIbig, RemittanceAgency.Tax}
                    StepLog("Remittance: sheet " & agency.ToString())
                    WriteAgencySheet(wb, report, agency)
                Next
                wb.Worksheet(1).SetTabActive()
                StepLog("Remittance: SaveAs " & path)
                wb.SaveAs(path)
            End Using
            StepLog("Remittance: saved")
        End Sub

        Private Shared Sub WriteAgencySheet(wb As XLWorkbook, report As RemittanceReport, agency As RemittanceAgency)
            Dim name = RemittanceReport.AgencyName(agency)
            Dim ws = wb.Worksheets.Add(name)
            Dim title = If(agency = RemittanceAgency.Tax, "WITHHOLDING TAX ON COMPENSATION", name.ToUpperInvariant() & " CONTRIBUTIONS") &
                        " - " & MonthTitle(report)
            Dim employerNo = report.Company.AgencyNo(RemittanceReport.AgencyType(agency))
            WriteTitle(ws, report.Company, title, report.IsDraft,
                       If(agency = RemittanceAgency.Tax, "Employer TIN: ", "Employer No.: ") & If(String.IsNullOrWhiteSpace(employerNo), "(not set in Company Profile)", employerNo),
                       CutoffsText(report) & "     " & GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim cols = ColumnsFor(agency)
            Dim rows = report.RowsFor(agency)
            For i = 0 To cols.Count - 1
                ws.Cell(HeaderRow, i + 1).Value = cols(i).Header
                ws.Column(i + 1).Width = cols(i).Width
            Next
            With ws.Range(HeaderRow, 1, HeaderRow, cols.Count).Style
                .Font.SetBold()
                .Alignment.SetWrapText(True)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#DDEBF7"))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With
            ws.Row(HeaderRow).Height = 30

            Dim r = HeaderRow + 1
            For Each row In rows
                For i = 0 To cols.Count - 1
                    Dim cell = ws.Cell(r, i + 1)
                    Dim v = cols(i).Getter(row)
                    If cols(i).IsMoney Then
                        cell.Value = CDec(v)
                        cell.Style.NumberFormat.Format = MoneyFormat
                    ElseIf cols(i).IsId Then
                        cell.Style.NumberFormat.Format = "@"
                        If row.MissingId Then
                            cell.Value = "(missing)"
                            cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFEB9C"))
                            cell.Style.Font.SetFontColor(XLColor.Red)
                        Else
                            cell.Value = CStr(v)
                        End If
                    Else
                        SetValue(cell, v)
                    End If
                Next
                r += 1
            Next

            ' Total
            ws.Cell(r, 1).Value = $"TOTAL  ({rows.Count} employee(s))"
            For i = 0 To cols.Count - 1
                If Not cols(i).IsMoney Then Continue For
                Dim getter = cols(i).Getter
                ws.Cell(r, i + 1).Value = rows.Sum(Function(x) CDec(getter(x)))
                ws.Cell(r, i + 1).Style.NumberFormat.Format = MoneyFormat
            Next
            With ws.Range(r, 1, r, cols.Count).Style
                .Font.SetBold()
                .Border.SetTopBorder(XLBorderStyleValues.Double)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#FFF2CC"))
            End With

            ws.SheetView.FreezeRows(HeaderRow)
            If rows.Count > 0 Then ws.Range(HeaderRow, 1, HeaderRow + rows.Count, cols.Count).SetAutoFilter()
            With ws.PageSetup
                .PageOrientation = XLPageOrientation.Landscape
                .FitToPages(1, 0)
                .SetRowsToRepeatAtTop(HeaderRow, HeaderRow)
            End With
        End Sub

        Private Shared Sub WriteRemittanceSummary(wb As XLWorkbook, report As RemittanceReport)
            Dim ws = wb.Worksheets.Add("Summary")
            WriteTitle(ws, report.Company, "REMITTANCE SUMMARY - " & MonthTitle(report), report.IsDraft,
                       CutoffsText(report), GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim heads = {"Agency", "Employer No.", "Employees", "Missing ID", "Employee Share", "Employer Share", "ECC", "TOTAL"}
            For i = 0 To heads.Length - 1
                ws.Cell(HeaderRow, i + 1).Value = heads(i)
            Next
            With ws.Range(HeaderRow, 1, HeaderRow, heads.Length).Style
                .Font.SetBold()
                .Fill.SetBackgroundColor(XLColor.FromHtml("#D9D9D9"))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With

            Dim r = HeaderRow + 1
            For Each agency In {RemittanceAgency.SSS, RemittanceAgency.PhilHealth, RemittanceAgency.PagIbig}
                Dim rows = report.RowsFor(agency)
                ws.Cell(r, 1).Value = RemittanceReport.AgencyName(agency)
                ws.Cell(r, 2).Value = report.Company.AgencyNo(RemittanceReport.AgencyType(agency))
                ws.Cell(r, 3).Value = rows.Count
                Dim missing = rows.Where(Function(x) x.MissingId).Count()
                ws.Cell(r, 4).Value = missing
                ws.Cell(r, 5).Value = rows.Sum(Function(x) x.TotalEE)
                ws.Cell(r, 6).Value = rows.Sum(Function(x) x.ER + x.MpfER)
                ws.Cell(r, 7).Value = rows.Sum(Function(x) x.ECC)
                ws.Cell(r, 8).Value = rows.Sum(Function(x) x.Total)
                If missing > 0 Then ws.Cell(r, 4).Style.Font.SetFontColor(XLColor.Red).Font.SetBold()
                r += 1
            Next
            ws.Range(HeaderRow + 1, 5, r - 1, 8).Style.NumberFormat.Format = MoneyFormat

            r += 1
            Dim tax = report.Tax
            ws.Cell(r, 1).Value = "Withholding Tax"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            Dim taxHeads = {"Employees", "Missing TIN", "Gross Compensation", "Non-taxable", "Taxable", "Tax Withheld"}
            For i = 0 To taxHeads.Length - 1
                ws.Cell(r, 2 + i).Value = taxHeads(i)
            Next
            ws.Range(r, 2, r, 1 + taxHeads.Length).Style.Font.SetBold().Border.SetBottomBorder(XLBorderStyleValues.Thin)
            r += 1
            ws.Cell(r, 2).Value = tax.Count
            ws.Cell(r, 3).Value = tax.Where(Function(x) x.MissingId).Count()
            ws.Cell(r, 4).Value = tax.Sum(Function(x) x.GrossPay)
            ws.Cell(r, 5).Value = tax.Sum(Function(x) x.NonTaxable)
            ws.Cell(r, 6).Value = tax.Sum(Function(x) x.TaxableIncome)
            ws.Cell(r, 7).Value = tax.Sum(Function(x) x.WithholdingTax)
            ws.Range(r, 4, r, 7).Style.NumberFormat.Format = MoneyFormat

            ' Mga cutoff
            r += 3
            ws.Cell(r, 1).Value = "Cutoffs of this pay month"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            Dim cHeads = {"Cutoff", "Cycle", "Period", "Pay date", "Status", "Included?"}
            For i = 0 To cHeads.Length - 1
                ws.Cell(r, 1 + i).Value = cHeads(i)
            Next
            ws.Range(r, 1, r, cHeads.Length).Style.Font.SetBold().Border.SetBottomBorder(XLBorderStyleValues.Thin)
            r += 1
            Dim all = report.IncludedCutoffs.Select(Function(c) Tuple.Create(c, "Yes")).
                Concat(report.ExcludedCutoffs.Select(Function(c) Tuple.Create(c, "No - not yet Posted"))).
                Concat(report.Month.DraftCutoffs.Select(Function(c) Tuple.Create(c, "No - not processed"))).
                OrderBy(Function(x) x.Item1.CutoffStart).ThenBy(Function(x) x.Item1.CycleType).ToList()
            For Each x In all
                Dim c = x.Item1
                ws.Cell(r, 1).Value = If(c.CutoffLabel, "")
                ws.Cell(r, 2).Value = If(c.CycleType, "")
                ws.Cell(r, 3).Value = c.CutoffStart.ToString("MM/dd/yyyy", Inv) & " - " & c.CutoffEnd.ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 4).Value = If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 5).Value = c.Status.ToString()
                ws.Cell(r, 6).Value = x.Item2
                If x.Item2 <> "Yes" Then ws.Range(r, 1, r, 6).Style.Font.SetFontColor(XLColor.Red)
                r += 1
            Next

            r += 1
            ws.Cell(r, 1).Value = "Notes: Pay month = month of the cutoff's Pay Date. Monthly Basis = the highest lookup base used for the bracket in the month. " &
                                  "Employees are listed only when they have a contribution in that agency."
            ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Gray).Font.SetItalic()

            Dim widths = {18, 18, 12, 18, 16, 16, 14, 16}
            For i = 0 To widths.Length - 1
                ws.Column(i + 1).Width = widths(i)
            Next
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ' =====================================================================
        ' WITHHOLDING TAX ON COMPENSATION (D15)
        ' =====================================================================

        ''' <summary>Columns ng Withholding Tax (grid, Excel at PDF): field, header, pera?</summary>
        Public Shared Function WithholdingTaxColumns() As List(Of Tuple(Of String, String, Boolean))
            Return New List(Of Tuple(Of String, String, Boolean)) From {
                Tuple.Create(NameOf(WithholdingTaxRow.No), "No.", False),
                Tuple.Create(NameOf(WithholdingTaxRow.EmployeeNo), "Employee ID", False),
                Tuple.Create(NameOf(WithholdingTaxRow.FullName), "Name", False),
                Tuple.Create(NameOf(WithholdingTaxRow.Tin), "TIN", False),
                Tuple.Create(NameOf(WithholdingTaxRow.IsMinimumWage), "MWE", False),
                Tuple.Create(NameOf(WithholdingTaxRow.Compensation), "Total Compensation", True),
                Tuple.Create(NameOf(WithholdingTaxRow.MweBasic), "MWE: Minimum Wage", True),
                Tuple.Create(NameOf(WithholdingTaxRow.MweHolidayOvertime), "MWE: Holiday / OT", True),
                Tuple.Create(NameOf(WithholdingTaxRow.ThirteenthMonthBenefits), "13th Month & Other Benefits", True),
                Tuple.Create(NameOf(WithholdingTaxRow.DeMinimis), "De Minimis", True),
                Tuple.Create(NameOf(WithholdingTaxRow.Contributions), "SSS / PhilHealth / Pag-IBIG (EE)", True),
                Tuple.Create(NameOf(WithholdingTaxRow.OtherNonTaxable), "Other Non-Taxable", True),
                Tuple.Create(NameOf(WithholdingTaxRow.TotalNonTaxable), "Total Non-Taxable", True),
                Tuple.Create(NameOf(WithholdingTaxRow.TaxableCompensation), "Taxable Compensation", True),
                Tuple.Create(NameOf(WithholdingTaxRow.TaxWithheld), "Tax Withheld", True)}
        End Function

        Private Shared Function WtaxValue(row As WithholdingTaxRow, field As String) As Object
            Select Case field
                Case NameOf(WithholdingTaxRow.No) : Return row.No
                Case NameOf(WithholdingTaxRow.EmployeeNo) : Return row.EmployeeNo
                Case NameOf(WithholdingTaxRow.FullName) : Return row.FullName
                Case NameOf(WithholdingTaxRow.Tin) : Return If(row.MissingTin, "(missing)", row.Tin)
                Case NameOf(WithholdingTaxRow.IsMinimumWage) : Return If(row.IsMinimumWage, "Yes", "")
                Case NameOf(WithholdingTaxRow.Compensation) : Return row.Compensation
                Case NameOf(WithholdingTaxRow.MweBasic) : Return row.MweBasic
                Case NameOf(WithholdingTaxRow.MweHolidayOvertime) : Return row.MweHolidayOvertime
                Case NameOf(WithholdingTaxRow.ThirteenthMonthBenefits) : Return row.ThirteenthMonthBenefits
                Case NameOf(WithholdingTaxRow.DeMinimis) : Return row.DeMinimis
                Case NameOf(WithholdingTaxRow.Contributions) : Return row.Contributions
                Case NameOf(WithholdingTaxRow.OtherNonTaxable) : Return row.OtherNonTaxable
                Case NameOf(WithholdingTaxRow.TotalNonTaxable) : Return row.TotalNonTaxable
                Case NameOf(WithholdingTaxRow.TaxableCompensation) : Return row.TaxableCompensation
                Case NameOf(WithholdingTaxRow.TaxWithheld) : Return row.TaxWithheld
                Case Else : Return Nothing
            End Select
        End Function

        ''' <summary>Mga linya ng BIR 1601-C (Part II computation) mula sa totals ng report.</summary>
        Public Shared Function WithholdingTaxSummaryLines(report As WithholdingTaxReport) As List(Of Tuple(Of String, Decimal))
            Return New List(Of Tuple(Of String, Decimal)) From {
                Tuple.Create("Total Amount of Compensation", report.Total(Function(x) x.Compensation)),
                Tuple.Create("Less: Statutory Minimum Wage (MWEs)", report.Total(Function(x) x.MweBasic)),
                Tuple.Create("Less: Holiday Pay, Overtime Pay, Night Shift Differential Pay, Hazard Pay (MWEs)", report.Total(Function(x) x.MweHolidayOvertime)),
                Tuple.Create("Less: 13th Month Pay and Other Benefits", report.Total(Function(x) x.ThirteenthMonthBenefits)),
                Tuple.Create("Less: De Minimis Benefits", report.Total(Function(x) x.DeMinimis)),
                Tuple.Create("Less: SSS, GSIS, PHIC, HDMF Mandatory Contributions & Union Dues (employee's share only)", report.Total(Function(x) x.Contributions)),
                Tuple.Create("Less: Other Non-Taxable Compensation", report.Total(Function(x) x.OtherNonTaxable)),
                Tuple.Create("Total Non-Taxable Compensation", report.Total(Function(x) x.TotalNonTaxable)),
                Tuple.Create("Total Taxable Compensation", report.Total(Function(x) x.TaxableCompensation)),
                Tuple.Create("Total Taxes Withheld", report.Total(Function(x) x.TaxWithheld))}
        End Function

        Public Shared Sub WriteWithholdingTax(report As WithholdingTaxReport, path As String)
            StepLog($"WithholdingTax: start {report.PeriodText} ({report.Rows.Count} rows)")
            Using wb As New XLWorkbook()
                WriteWithholdingTaxSummary(wb, report)
                WriteWithholdingTaxEmployees(wb, report)
                wb.Worksheet(1).SetTabActive()
                StepLog("WithholdingTax: SaveAs " & path)
                wb.SaveAs(path)
            End Using
            StepLog("WithholdingTax: saved")
        End Sub

        Private Shared Function WtaxCutoffsText(report As WithholdingTaxReport) As String
            Return "Cutoffs: " & If(report.IncludedCutoffs.Count = 0, "(none)",
                String.Join(", ", report.IncludedCutoffs.Select(Function(c) $"{If(c.CutoffLabel, c.CycleType)} [{c.Status}]")))
        End Function

        Private Shared Sub WriteWithholdingTaxSummary(wb As XLWorkbook, report As WithholdingTaxReport)
            Dim ws = wb.Worksheets.Add("1601-C Summary")
            Dim tin = report.Company.AgencyNo(RemittanceReport.AgencyType(RemittanceAgency.Tax))
            WriteTitle(ws, report.Company, "WITHHOLDING TAX ON COMPENSATION - " & report.PeriodText.ToUpperInvariant(), report.IsDraft,
                       "Employer TIN: " & If(String.IsNullOrWhiteSpace(tin), "(not set in Company Profile)", tin),
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim r = HeaderRow
            ws.Cell(r, 1).Value = "Computation (BIR Form 1601-C)"
            ws.Cell(r, 2).Value = "Amount"
            ws.Range(r, 1, r, 2).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#DDEBF7"))
            r += 1
            For Each ln In WithholdingTaxSummaryLines(report)
                ws.Cell(r, 1).Value = ln.Item1
                ws.Cell(r, 2).Value = ln.Item2
                ws.Cell(r, 2).Style.NumberFormat.Format = MoneyFormat
                If Not ln.Item1.StartsWith("Less:", StringComparison.Ordinal) Then ws.Range(r, 1, r, 2).Style.Font.SetBold()
                r += 1
            Next

            r += 1
            ws.Cell(r, 1).Value = "Employees"
            ws.Cell(r, 2).Value = report.Rows.Count
            r += 1
            ws.Cell(r, 1).Value = "Minimum wage earners"
            ws.Cell(r, 2).Value = report.Rows.Where(Function(x) x.IsMinimumWage).Count()
            r += 1
            ws.Cell(r, 1).Value = "Missing TIN"
            ws.Cell(r, 2).Value = report.Rows.Where(Function(x) x.MissingTin).Count()
            r += 1
            Dim diff = report.Rows.Where(Function(x) Math.Abs(x.Difference) >= 0.01D).Count()
            ws.Cell(r, 1).Value = "Rows that do not balance (Compensation - Non-taxable <> Taxable)"
            ws.Cell(r, 2).Value = diff
            If diff > 0 Then ws.Range(r, 1, r, 2).Style.Font.SetFontColor(XLColor.Red).Font.SetBold()

            r += 2
            ws.Cell(r, 1).Value = WtaxCutoffsText(report)
            r += 1
            If report.ExcludedCutoffs.Count > 0 Then
                ws.Cell(r, 1).Value = "Not included (not yet Posted): " & String.Join(", ", report.ExcludedCutoffs.Select(Function(c) If(c.CutoffLabel, c.CycleType)))
                ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Red)
                r += 1
            End If
            ws.Cell(r, 1).Value = "Notes: Total Compensation = Gross pay less taxable late/absent deductions. The P90,000 ceiling for 13th month " &
                                  "and other benefits is not applied yet (coming with 13th Month). De minimis = Compensation codes marked De minimis."
            ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Gray).Font.SetItalic()

            ws.Column(1).Width = 90
            ws.Column(2).Width = 18
            ws.PageSetup.PageOrientation = XLPageOrientation.Portrait
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        Private Shared Sub WriteWithholdingTaxEmployees(wb As XLWorkbook, report As WithholdingTaxReport)
            Dim ws = wb.Worksheets.Add("Employees")
            WriteTitle(ws, report.Company, "WITHHOLDING TAX ON COMPENSATION - " & report.PeriodText.ToUpperInvariant(), report.IsDraft,
                       WtaxCutoffsText(report), GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim cols = WithholdingTaxColumns()
            Dim showDiff = report.Rows.Any(Function(x) Math.Abs(x.Difference) >= 0.01D)
            Dim lastCol = cols.Count + If(showDiff, 1, 0)
            For i = 0 To cols.Count - 1
                ws.Cell(HeaderRow, i + 1).Value = cols(i).Item2
                ws.Column(i + 1).Width = If(cols(i).Item3, 15, If(cols(i).Item1 = NameOf(WithholdingTaxRow.FullName), 32, 12))
            Next
            If showDiff Then
                ws.Cell(HeaderRow, lastCol).Value = "Difference (check)"
                ws.Column(lastCol).Width = 15
            End If
            With ws.Range(HeaderRow, 1, HeaderRow, lastCol).Style
                .Font.SetBold()
                .Alignment.SetWrapText(True)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#DDEBF7"))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With
            ws.Row(HeaderRow).Height = 45

            Dim r = HeaderRow + 1
            For Each row In report.Rows
                For i = 0 To cols.Count - 1
                    Dim cell = ws.Cell(r, i + 1)
                    Dim v = WtaxValue(row, cols(i).Item1)
                    If cols(i).Item3 Then
                        cell.Value = CDec(v)
                        cell.Style.NumberFormat.Format = MoneyFormat
                    Else
                        SetValue(cell, v)
                    End If
                    If cols(i).Item1 = NameOf(WithholdingTaxRow.Tin) AndAlso row.MissingTin Then
                        cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFEB9C"))
                        cell.Style.Font.SetFontColor(XLColor.Red)
                    End If
                Next
                If showDiff Then
                    ws.Cell(r, lastCol).Value = row.Difference
                    ws.Cell(r, lastCol).Style.NumberFormat.Format = MoneyFormat
                    If Math.Abs(row.Difference) >= 0.01D Then ws.Cell(r, lastCol).Style.Font.SetFontColor(XLColor.Red)
                End If
                r += 1
            Next

            ws.Cell(r, 1).Value = $"TOTAL  ({report.Rows.Count} employee(s))"
            For i = 0 To cols.Count - 1
                If Not cols(i).Item3 Then Continue For
                Dim field = cols(i).Item1
                ws.Cell(r, i + 1).Value = report.Rows.Sum(Function(x) CDec(WtaxValue(x, field)))
                ws.Cell(r, i + 1).Style.NumberFormat.Format = MoneyFormat
            Next
            With ws.Range(r, 1, r, lastCol).Style
                .Font.SetBold()
                .Border.SetTopBorder(XLBorderStyleValues.Double)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#FFF2CC"))
            End With

            ws.SheetView.FreezeRows(HeaderRow)
            If report.Rows.Count > 0 Then ws.Range(HeaderRow, 1, HeaderRow + report.Rows.Count, lastCol).SetAutoFilter()
            With ws.PageSetup
                .PageOrientation = XLPageOrientation.Landscape
                .FitToPages(1, 0)
                .SetRowsToRepeatAtTop(HeaderRow, HeaderRow)
            End With
        End Sub

    End Class

End Namespace
