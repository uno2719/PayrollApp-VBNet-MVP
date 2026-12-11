' File: Modules/Reports/PayrollReports/Services/PayrollReportsExcel.vb
Imports System.Globalization
Imports ClosedXML.Excel
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    ''' <summary>
    ''' Nagsusulat ng Excel (ClosedXML) ng Payroll Register at Remittance Summary. Walang database, walang UI.
    '''   Register  : sheets "Register" (may subtotal kada grupo), "Summary" (totals kada column at grupo), "Detail" (bawat linya - pang-pivot)
    '''   Remittance: sheets "Summary" (transmittal), "SSS", "PhilHealth", "Pag-IBIG", "Withholding Tax",
    '''               + D18: "By Cutoff", "By Department", "Variance"
    '''   W/Tax (D15): sheets "1601-C" (D18: item 14-27), "Employees", + D18: "By Cutoff", "Monthly" (Year to date)
    '''   Alphalist (D18): sheets "Summary", "Schedule 1", "Schedule 2 (MWE)", "Year-end Adjustment"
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
                Tuple.Create(NameOf(RemittanceRow.Suffix), "Ext", False),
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
                    ' D18: Period Covered (YYYYMM) - parehong column ng Pag-IBIG MCRF
                    If agency = RemittanceAgency.PagIbig Then list.Add(Tuple.Create(NameOf(RemittanceRow.PeriodCovered), "Period Covered", False))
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
                    Case NameOf(RemittanceRow.No), NameOf(RemittanceRow.CutoffCount), NameOf(RemittanceRow.IsMinimumWage),
                         NameOf(RemittanceRow.Suffix) : width = 7
                    Case NameOf(RemittanceRow.PeriodCovered) : width = 10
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
                StepLog("Remittance: D18 sheets")
                WriteRemittanceByCutoff(wb, report)
                WriteRemittanceByDepartment(wb, report)
                WriteRemittanceVariance(wb, report)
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

        ' ---- D18: maliliit na helper ng Excel ----

        Private Shared Sub HeaderCells(ws As IXLWorksheet, r As Integer, heads As IList(Of String), Optional firstCol As Integer = 1,
                                       Optional color As String = "#DDEBF7")
            For i = 0 To heads.Count - 1
                ws.Cell(r, firstCol + i).Value = heads(i)
            Next
            With ws.Range(r, firstCol, r, firstCol + heads.Count - 1).Style
                .Font.SetBold()
                .Alignment.SetWrapText(True)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.FromHtml(color))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With
        End Sub

        Private Shared Sub Money(cell As IXLCell, value As Decimal)
            cell.Value = value
            cell.Style.NumberFormat.Format = MoneyFormat
        End Sub

        Private Shared Sub TotalStyle(ws As IXLWorksheet, r As Integer, c1 As Integer, c2 As Integer)
            With ws.Range(r, c1, r, c2).Style
                .Font.SetBold()
                .Border.SetTopBorder(XLBorderStyleValues.Double)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#FFF2CC"))
            End With
        End Sub

        Private Shared Sub Note(ws As IXLWorksheet, r As Integer, text As String)
            ws.Cell(r, 1).Value = text
            ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Gray).Font.SetItalic()
        End Sub

        ''' <summary>D18: Prepared / Checked / Approved by (pirma ng Payroll, Accounting at Head).</summary>
        Private Shared Function SignatureBlock(ws As IXLWorksheet, r As Integer, preparedBy As String, Optional firstCol As Integer = 1,
                                               Optional gap As Integer = 3) As Integer
            Dim labels = {"Prepared by:", "Checked by:", "Approved by:"}
            If gap <= 1 Then
                ' Patayo (para sa makitid na sheet): label sa firstCol, linya ng pirma sa kasunod na column
                For i = 0 To labels.Length - 1
                    ws.Cell(r, firstCol).Value = labels(i)
                    ws.Cell(r, firstCol + 1).Value = If(i = 0, If(preparedBy, ""), "")
                    ws.Cell(r, firstCol + 1).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin)
                    r += 2
                Next
                ws.Cell(r - 1, firstCol + 1).Value = "Signature over printed name / Date"
                ws.Cell(r - 1, firstCol + 1).Style.Font.SetFontColor(XLColor.Gray).Font.SetFontSize(8)
                Return r
            End If
            For i = 0 To labels.Length - 1
                Dim c = firstCol + i * gap
                ws.Cell(r, c).Value = labels(i)
                ws.Cell(r + 2, c).Value = If(i = 0, If(preparedBy, ""), "")
                ws.Range(r + 2, c, r + 2, c + gap - 2).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin)
                ws.Cell(r + 3, c).Value = "Signature over printed name / Date"
                ws.Cell(r + 3, c).Style.Font.SetFontColor(XLColor.Gray).Font.SetFontSize(8)
            Next
            Return r + 4
        End Function

        ''' <summary>
        ''' D18: "Summary" = transmittal ng Accounting. Kada agency: Employer No., bilang, EE / ER / ECC, halagang ire-remit,
        ''' at blangkong Amount Paid / Date Paid / Reference No. (PRN / SBR / OR) na pupunan pagkabayad. Kasunod: kumpara sa
        ''' naunang buwan, mga cutoff ng buwan, at pirma.
        ''' </summary>
        Private Shared Sub WriteRemittanceSummary(wb As XLWorkbook, report As RemittanceReport)
            Dim ws = wb.Worksheets.Add("Summary")
            WriteTitle(ws, report.Company, "REMITTANCE SUMMARY / TRANSMITTAL - " & MonthTitle(report), report.IsDraft,
                       CutoffsText(report), GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim heads = {"Agency", "Employer No. / TIN", "Employees", "Missing ID", "Employee Share", "Employer Share", "ECC",
                         "TOTAL TO REMIT", "Amount Paid", "Date Paid", "Reference No. (PRN / SBR / OR)", "Remarks"}
            HeaderCells(ws, HeaderRow, heads, color:="#D9D9D9")
            ws.Row(HeaderRow).Height = 30

            Dim r = HeaderRow + 1
            Dim first = r
            Dim totals(3) As Decimal   ' EE, ER, ECC, TOTAL
            For Each agency In {RemittanceAgency.SSS, RemittanceAgency.PhilHealth, RemittanceAgency.PagIbig, RemittanceAgency.Tax}
                Dim rows = report.RowsFor(agency)
                Dim missing = rows.Where(Function(x) x.MissingId).Count()
                Dim ee = If(agency = RemittanceAgency.Tax, rows.Sum(Function(x) x.WithholdingTax), rows.Sum(Function(x) x.TotalEE))
                Dim er = If(agency = RemittanceAgency.Tax, 0D, rows.Sum(Function(x) x.ER + x.MpfER))
                Dim ecc = If(agency = RemittanceAgency.Tax, 0D, rows.Sum(Function(x) x.ECC))
                Dim due = report.AmountToRemit(agency)
                totals(0) += ee : totals(1) += er : totals(2) += ecc : totals(3) += due
                ws.Cell(r, 1).Value = If(agency = RemittanceAgency.Tax, "BIR - Withholding Tax (1601-C)", RemittanceReport.AgencyName(agency))
                ws.Cell(r, 2).Value = report.Company.AgencyNo(RemittanceReport.AgencyType(agency))
                ws.Cell(r, 2).Style.NumberFormat.Format = "@"
                ws.Cell(r, 3).Value = rows.Count
                ws.Cell(r, 4).Value = missing
                Money(ws.Cell(r, 5), ee)
                Money(ws.Cell(r, 6), er)
                Money(ws.Cell(r, 7), ecc)
                Money(ws.Cell(r, 8), due)
                ws.Cell(r, 9).Style.NumberFormat.Format = MoneyFormat
                ws.Cell(r, 10).Style.NumberFormat.Format = "mm/dd/yyyy"
                If missing > 0 Then ws.Cell(r, 4).Style.Font.SetFontColor(XLColor.Red).Font.SetBold()
                ws.Range(r, 9, r, 12).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFFDE7"))
                r += 1
            Next
            ws.Range(first, 1, r - 1, heads.Length).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
            ws.Range(first, 1, r - 1, heads.Length).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin)
            ws.Cell(r, 1).Value = "GRAND TOTAL"
            For c = 0 To 3
                Money(ws.Cell(r, 5 + c), totals(c))
            Next
            TotalStyle(ws, r, 1, heads.Length)
            r += 1
            Note(ws, r, "Employee Share = EE + MPF EE (Tax = tax withheld, incl. Posted 13th month). Employer Share = ER + MPF ER. " &
                        "Fill in Amount Paid, Date Paid and the Reference No. after payment.")

            ' Kumpara sa naunang buwan
            r += 2
            ws.Cell(r, 1).Value = If(report.PreviousMonth Is Nothing, "Compared with the previous month: (no previous pay month with results)",
                                     "Compared with " & report.PreviousMonth.MonthStart.ToString("MMMM yyyy", Inv))
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            If report.PreviousMonth IsNot Nothing Then
                HeaderCells(ws, r, {"Agency", "Previous Month", "This Month", "Difference", "New", "Not in this month", "Changed"}, color:="#EDE7F6")
                r += 1
                For Each agency In {RemittanceAgency.SSS, RemittanceAgency.PhilHealth, RemittanceAgency.PagIbig, RemittanceAgency.Tax}
                    Dim ag = agency
                    Dim prevTotal As Decimal = 0D
                    report.PreviousTotals.TryGetValue(agency, prevTotal)
                    Dim v = report.Variance.Where(Function(x) x.Agency = ag).ToList()
                    ws.Cell(r, 1).Value = RemittanceReport.AgencyName(agency)
                    Money(ws.Cell(r, 2), prevTotal)
                    Money(ws.Cell(r, 3), report.AmountToRemit(agency))
                    Money(ws.Cell(r, 4), report.AmountToRemit(agency) - prevTotal)
                    ws.Cell(r, 5).Value = v.Where(Function(x) x.Remark = "New").Count()
                    ws.Cell(r, 6).Value = v.Where(Function(x) x.Remark = "Not in this month").Count()
                    ws.Cell(r, 7).Value = v.Where(Function(x) x.Remark = "Changed").Count()
                    r += 1
                Next
                Note(ws, r, "Details per employee: see the Variance sheet.")
                r += 1
            End If

            ' Mga cutoff
            r += 1
            ws.Cell(r, 1).Value = "Cutoffs of this pay month"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            HeaderCells(ws, r, {"Cutoff", "Cycle", "Period", "Pay date", "Status", "Included?"}, color:="#D9D9D9")
            r += 1
            Dim all = report.IncludedCutoffs.Select(Function(c) Tuple.Create(c, "Yes")).
                Concat(report.ExcludedCutoffs.Select(Function(c) Tuple.Create(c, "No - not yet Posted"))).
                Concat(report.Month.DraftCutoffs.Select(Function(c) Tuple.Create(c, "No - not processed"))).
                OrderBy(Function(x) x.Item1.CutoffStart).ThenBy(Function(x) x.Item1.CycleType).ToList()
            For Each x In all
                Dim c = x.Item1
                ws.Cell(r, 1).Value = If(c.CutoffLabel, "")
                ws.Cell(r, 2).Value = If(c.CycleType, "")
                ws.Cell(r, 3).Value = c.CutoffStart.ToString("MM/dd", Inv) & " - " & c.CutoffEnd.ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 4).Value = If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 5).Value = c.Status.ToString()
                ws.Cell(r, 6).Value = x.Item2
                If x.Item2 <> "Yes" Then ws.Range(r, 1, r, 6).Style.Font.SetFontColor(XLColor.Red)
                r += 1
            Next

            r += 1
            Note(ws, r, "Notes: Pay month = month of the cutoff's Pay Date. Monthly Basis = the highest lookup base used for the bracket in the month. " &
                        "Employees are listed only when they have a contribution in that agency.")
            r += 2
            SignatureBlock(ws, r, report.Options.GeneratedBy, 1, 4)

            Dim widths = {30, 18, 17, 11, 15, 15, 12, 16, 15, 12, 24, 20}
            For i = 0 To widths.Length - 1
                ws.Column(i + 1).Width = widths(i)
            Next
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ''' <summary>D18: "By Cutoff" - kabuuan kada cutoff (pang-journal entry at pang-reconcile sa Payroll Register).</summary>
        Private Shared Sub WriteRemittanceByCutoff(wb As XLWorkbook, report As RemittanceReport)
            Dim ws = wb.Worksheets.Add("By Cutoff")
            WriteTitle(ws, report.Company, "REMITTANCE BY CUTOFF - " & MonthTitle(report), report.IsDraft,
                       "Amounts deducted / accrued in each payroll (matches the Payroll Register of each cutoff).",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))
            Dim heads = {"Cutoff", "Cycle", "Pay Date", "Status", "Employees", "SSS EE (incl. MPF)", "SSS ER (incl. MPF)", "ECC", "SSS Total",
                         "PhilHealth EE", "PhilHealth ER", "PhilHealth Total", "Pag-IBIG EE", "Pag-IBIG ER", "Pag-IBIG Total", "Tax Withheld"}
            HeaderCells(ws, HeaderRow, heads)
            ws.Row(HeaderRow).Height = 30
            Dim getters As New List(Of Func(Of RemittanceCutoffRow, Decimal)) From {
                Function(x) x.SssEE, Function(x) x.SssER, Function(x) x.Ecc, Function(x) x.SssTotal,
                Function(x) x.PhilHealthEE, Function(x) x.PhilHealthER, Function(x) x.PhilHealthTotal,
                Function(x) x.PagIbigEE, Function(x) x.PagIbigER, Function(x) x.PagIbigTotal, Function(x) x.Tax}

            Dim r = HeaderRow + 1
            For Each row In report.ByCutoff
                ws.Cell(r, 1).Value = If(row.Label, "")
                ws.Cell(r, 2).Value = If(row.CycleType, "")
                If row.PayDate.HasValue Then ws.Cell(r, 3).Value = row.PayDate.Value.ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 4).Value = If(row.StatusText, "")
                ws.Cell(r, 5).Value = row.Employees
                For i = 0 To getters.Count - 1
                    Money(ws.Cell(r, 6 + i), getters(i)(row))
                Next
                r += 1
            Next
            ws.Cell(r, 1).Value = "TOTAL"
            For i = 0 To getters.Count - 1
                Dim g = getters(i)
                Money(ws.Cell(r, 6 + i), report.ByCutoff.Sum(Function(x) g(x)))
            Next
            TotalStyle(ws, r, 1, heads.Length)
            r += 2
            Note(ws, r, "The TOTAL row must equal the agency totals in the Summary sheet. Use it for the journal entry of each payroll.")

            ws.Column(1).Width = 28
            ws.Column(2).Width = 13
            ws.Column(3).Width = 11
            ws.Column(4).Width = 10
            ws.Column(5).Width = 10
            For c = 6 To heads.Length
                ws.Column(c).Width = 13
            Next
            ws.SheetView.FreezeRows(HeaderRow)
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ''' <summary>D18: "By Department" - EE at ER kada department (pang-allocation ng employer share sa expense).</summary>
        Private Shared Sub WriteRemittanceByDepartment(wb As XLWorkbook, report As RemittanceReport)
            Dim ws = wb.Worksheets.Add("By Department")
            WriteTitle(ws, report.Company, "REMITTANCE BY DEPARTMENT - " & MonthTitle(report), report.IsDraft,
                       "Employer share = company expense (SSS ER + MPF ER + ECC + PhilHealth ER + Pag-IBIG ER). Department = current department of the employee.",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))
            Dim heads = {"Department", "Employees", "SSS EE (incl. MPF)", "PhilHealth EE", "Pag-IBIG EE", "Total EE",
                         "SSS ER (incl. MPF)", "ECC", "PhilHealth ER", "Pag-IBIG ER", "Total ER (Expense)"}
            HeaderCells(ws, HeaderRow, heads)
            ws.Row(HeaderRow).Height = 30
            Dim getters As New List(Of Func(Of RemittanceDepartmentRow, Decimal)) From {
                Function(x) x.SssEE, Function(x) x.PhilHealthEE, Function(x) x.PagIbigEE, Function(x) x.TotalEE,
                Function(x) x.SssER, Function(x) x.Ecc, Function(x) x.PhilHealthER, Function(x) x.PagIbigER, Function(x) x.TotalER}

            Dim r = HeaderRow + 1
            For Each row In report.ByDepartment
                ws.Cell(r, 1).Value = row.DepartmentName
                ws.Cell(r, 2).Value = row.Employees
                For i = 0 To getters.Count - 1
                    Money(ws.Cell(r, 3 + i), getters(i)(row))
                Next
                r += 1
            Next
            ws.Cell(r, 1).Value = "TOTAL"
            ws.Cell(r, 2).Value = report.ByDepartment.Sum(Function(x) x.Employees)
            For i = 0 To getters.Count - 1
                Dim g = getters(i)
                Money(ws.Cell(r, 3 + i), report.ByDepartment.Sum(Function(x) g(x)))
            Next
            TotalStyle(ws, r, 1, heads.Length)

            ws.Column(1).Width = 28
            ws.Column(2).Width = 10
            For c = 3 To heads.Length
                ws.Column(c).Width = 14
            Next
            ws.SheetView.FreezeRows(HeaderRow)
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ''' <summary>D18: "Variance" - mga empleyadong bago / wala na / nagbago ang halaga kumpara sa naunang buwan.</summary>
        Private Shared Sub WriteRemittanceVariance(wb As XLWorkbook, report As RemittanceReport)
            Dim ws = wb.Worksheets.Add("Variance")
            Dim prevText = If(report.PreviousMonth Is Nothing, "(no previous month)", report.PreviousMonth.MonthStart.ToString("MMMM yyyy", Inv))
            WriteTitle(ws, report.Company, "VARIANCE - " & MonthTitle(report) & " vs " & prevText, report.IsDraft,
                       "Total per employee (EE + ER + ECC; Withholding Tax = tax withheld). Employees with the same amount are not listed.",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))
            Dim heads = {"Agency", "Employee ID", "Name", "ID Number", "Previous Month", "This Month", "Difference", "Remark"}
            HeaderCells(ws, HeaderRow, heads)
            Dim r = HeaderRow + 1
            If report.PreviousMonth Is Nothing Then
                ws.Cell(r, 1).Value = "No previous pay month with results to compare."
            ElseIf report.Variance.Count = 0 Then
                ws.Cell(r, 1).Value = "No changes - every employee has the same amount as the previous month."
            End If
            For Each v In report.Variance
                ws.Cell(r, 1).Value = v.AgencyName
                ws.Cell(r, 2).Value = If(v.EmployeeNo, "")
                ws.Cell(r, 2).Style.NumberFormat.Format = "@"
                ws.Cell(r, 3).Value = If(v.EmployeeName, "")
                ws.Cell(r, 4).Value = If(String.IsNullOrWhiteSpace(v.IdNumber), "(missing)", v.IdNumber)
                ws.Cell(r, 4).Style.NumberFormat.Format = "@"
                Money(ws.Cell(r, 5), v.PreviousAmount)
                Money(ws.Cell(r, 6), v.CurrentAmount)
                Money(ws.Cell(r, 7), v.Difference)
                ws.Cell(r, 8).Value = v.Remark
                If v.Remark <> "Changed" Then ws.Cell(r, 8).Style.Font.SetFontColor(XLColor.DarkOrange).Font.SetBold()
                r += 1
            Next
            Dim widths = {16, 12, 32, 17, 15, 15, 15, 18}
            For i = 0 To widths.Length - 1
                ws.Column(i + 1).Width = widths(i)
            Next
            ws.SheetView.FreezeRows(HeaderRow)
            If report.Variance.Count > 0 Then ws.Range(HeaderRow, 1, HeaderRow + report.Variance.Count, heads.Length).SetAutoFilter()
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
                Tuple.Create(NameOf(WithholdingTaxRow.Compensation), "(14) Total Compensation", True),
                Tuple.Create(NameOf(WithholdingTaxRow.MweBasic), "(15) MWE: Minimum Wage", True),
                Tuple.Create(NameOf(WithholdingTaxRow.MweHolidayOvertime), "(16) MWE: Holiday / OT", True),
                Tuple.Create(NameOf(WithholdingTaxRow.ThirteenthMonthBenefits), "(17) 13th Month & Other Benefits", True),
                Tuple.Create(NameOf(WithholdingTaxRow.DeMinimis), "(18) De Minimis", True),
                Tuple.Create(NameOf(WithholdingTaxRow.Contributions), "(19) SSS / PhilHealth / Pag-IBIG (EE)", True),
                Tuple.Create(NameOf(WithholdingTaxRow.OtherNonTaxable), "(20) Other Non-Taxable", True),
                Tuple.Create(NameOf(WithholdingTaxRow.TotalNonTaxable), "(21) Total Non-Taxable", True),
                Tuple.Create(NameOf(WithholdingTaxRow.TaxableCompensation), "(22) Taxable Compensation", True),
                Tuple.Create(NameOf(WithholdingTaxRow.NotSubjectToWithholding), "(23) Taxable Not Subject to W/Tax", True),
                Tuple.Create(NameOf(WithholdingTaxRow.TaxWithheld), "(25) Tax Withheld", True)}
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
                Case NameOf(WithholdingTaxRow.NotSubjectToWithholding) : Return row.NotSubjectToWithholding
                Case NameOf(WithholdingTaxRow.TaxWithheld) : Return row.TaxWithheld
                Case Else : Return Nothing
            End Select
        End Function

        ''' <summary>
        ''' D18: mga linya ng BIR Form 1601-C (January 2018 ENCS) Part II, items 14-27, mula sa totals ng report.
        ''' Item 22 = 14 - 21 (ayon sa form). Item 26 (adjustment ng naunang buwan) ay manual. Items 28 pataas = sa eBIRForms na.
        ''' </summary>
        Public Shared Function Form1601CLines(report As WithholdingTaxReport) As List(Of Form1601CLine)
            Dim t14 = report.Total(Function(x) x.Compensation)
            Dim t21 = report.Total(Function(x) x.TotalNonTaxable)
            Dim t22 = t14 - t21
            Dim t23 = report.Total(Function(x) x.NotSubjectToWithholding)
            Dim t25 = report.Total(Function(x) x.TaxWithheld)
            Return New List(Of Form1601CLine) From {
                L("14", "Total Amount of Compensation", t14, True),
                L("15", "Statutory Minimum Wage (for Minimum Wage Earners)", report.Total(Function(x) x.MweBasic)),
                L("16", "Holiday Pay, Overtime Pay, Night Shift Differential Pay, Hazard Pay (for MWEs)", report.Total(Function(x) x.MweHolidayOvertime)),
                L("17", "13th Month Pay and Other Benefits", report.Total(Function(x) x.ThirteenthMonthBenefits)),
                L("18", "De Minimis Benefits", report.Total(Function(x) x.DeMinimis)),
                L("19", "SSS, GSIS, PHIC, HDMF Mandatory Contributions & Union Dues (employee's share only)", report.Total(Function(x) x.Contributions)),
                L("20", "Other Non-Taxable Compensation", report.Total(Function(x) x.OtherNonTaxable)),
                L("21", "Total Non-Taxable Compensation (Sum of Items 15 to 20)", t21, True),
                L("22", "Total Taxable Compensation (Item 14 Less Item 21)", t22, True),
                L("23", "Less: Taxable Compensation Not Subject to Withholding Tax (employees, other than MWEs, receiving P250,000 & below for the year)", t23,
                  note:="Guess: taxable pay of non-MWEs with no tax withheld in the period. Accounting to confirm."),
                L("24", "Net Taxable Compensation (Item 22 Less Item 23)", t22 - t23, True),
                L("25", "Total Taxes Withheld", t25, True),
                L("26", "Add/(Less): Adjustment of Taxes Withheld from Previous Month/s", Nothing, note:="Manual (from the previous return, if any)."),
                L("27", "Taxes Withheld for Remittance (Sum of Items 25 and 26)", t25, True, "Add item 26 if there is an adjustment.")}
        End Function

        Private Shared Function L(item As String, label As String, amount As Decimal?, Optional isTotal As Boolean = False,
                                  Optional note As String = Nothing) As Form1601CLine
            Return New Form1601CLine With {.Item = item, .Label = label, .Amount = amount, .IsTotal = isTotal, .Note = note}
        End Function

        Public Shared Sub WriteWithholdingTax(report As WithholdingTaxReport, path As String)
            StepLog($"WithholdingTax: start {report.PeriodText} ({report.Rows.Count} rows)")
            Using wb As New XLWorkbook()
                WriteWithholdingTaxSummary(wb, report)
                WriteWithholdingTaxEmployees(wb, report)
                WriteWithholdingTaxByCutoff(wb, report)
                If report.Options.YearToDate Then WriteWithholdingTaxMonthly(wb, report)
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

        ''' <summary>D18: "1601-C" - ang mga item ng form (14-27) na handang i-encode sa eBIRForms.</summary>
        Private Shared Sub WriteWithholdingTaxSummary(wb As XLWorkbook, report As WithholdingTaxReport)
            Dim ws = wb.Worksheets.Add("1601-C")
            Dim tin = report.Company.AgencyNo(RemittanceReport.AgencyType(RemittanceAgency.Tax))
            WriteTitle(ws, report.Company, "WITHHOLDING TAX ON COMPENSATION - " & report.PeriodText.ToUpperInvariant(), report.IsDraft,
                       "Employer TIN: " & If(String.IsNullOrWhiteSpace(tin), "(not set in Company Profile)", tin),
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim r = HeaderRow
            If report.Options.YearToDate Then
                ws.Cell(r, 1).Value = "Year to date - for checking only. File the 1601-C per month (uncheck Year to Date)."
                ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.DarkOrange).Font.SetBold()
                r += 1
            End If
            HeaderCells(ws, r, {"Item", "BIR Form 1601-C Part II - Computation of Tax", "Amount", "Note"})
            r += 1
            For Each ln In Form1601CLines(report)
                ws.Cell(r, 1).Value = ln.Item
                ws.Cell(r, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                ws.Cell(r, 2).Value = ln.Label
                ws.Cell(r, 2).Style.Alignment.SetWrapText(True)
                If ln.Amount.HasValue Then
                    Money(ws.Cell(r, 3), ln.Amount.Value)
                Else
                    ws.Cell(r, 3).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFFDE7"))
                    ws.Cell(r, 3).Style.NumberFormat.Format = MoneyFormat
                End If
                If Not String.IsNullOrEmpty(ln.Note) Then
                    ws.Cell(r, 4).Value = ln.Note
                    ws.Cell(r, 4).Style.Font.SetFontColor(XLColor.Gray).Font.SetItalic().Alignment.SetWrapText(True)
                End If
                If ln.IsTotal Then ws.Range(r, 1, r, 3).Style.Font.SetBold()
                ws.Range(r, 1, r, 4).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin)
                r += 1
            Next

            ' Checks
            r += 1
            ws.Cell(r, 1).Value = "Checks"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            Dim sumTaxable = report.Total(Function(x) x.TaxableCompensation)
            Dim t22 = report.Total(Function(x) x.Compensation) - report.Total(Function(x) x.TotalNonTaxable)
            Dim checks As New List(Of Tuple(Of String, Object, Boolean)) From {
                Tuple.Create("Employees", CObj(report.Rows.Count), False),
                Tuple.Create("Minimum wage earners", CObj(report.Rows.Where(Function(x) x.IsMinimumWage).Count()), False),
                Tuple.Create("Missing TIN", CObj(report.Rows.Where(Function(x) x.MissingTin).Count()), report.Rows.Any(Function(x) x.MissingTin)),
                Tuple.Create("Rows that do not balance (Compensation - Non-taxable <> Taxable)",
                             CObj(report.Rows.Where(Function(x) Math.Abs(x.Difference) >= 0.01D).Count()),
                             report.Rows.Any(Function(x) Math.Abs(x.Difference) >= 0.01D)),
                Tuple.Create("Taxable used by the payroll (sum per employee) - should equal item 22", CObj(sumTaxable), Math.Abs(sumTaxable - t22) >= 0.01D)}
            For Each c In checks
                ws.Cell(r, 2).Value = c.Item1
                If TypeOf c.Item2 Is Decimal Then
                    Money(ws.Cell(r, 3), CDec(c.Item2))
                Else
                    ws.Cell(r, 3).Value = CInt(c.Item2)
                End If
                If c.Item3 Then ws.Range(r, 2, r, 3).Style.Font.SetFontColor(XLColor.Red).Font.SetBold()
                r += 1
            Next

            r += 1
            ws.Cell(r, 1).Value = WtaxCutoffsText(report)
            r += 1
            If report.ExcludedCutoffs.Count > 0 Then
                ws.Cell(r, 1).Value = "Not included (not yet Posted): " & String.Join(", ", report.ExcludedCutoffs.Select(Function(c) If(c.CutoffLabel, c.CycleType)))
                ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Red)
                r += 1
            End If
            Note(ws, r, "Notes: Total Compensation = Gross pay less taxable late/absent deductions. 13th month = Posted releases with a Pay Date in " &
                        "this period (non-taxable up to the Bonus Ceiling). De minimis = Compensation codes marked De minimis.")
            r += 2
            SignatureBlock(ws, r, report.Options.GeneratedBy, 2, 1)

            ws.Column(1).Width = 7
            ws.Column(2).Width = 70
            ws.Column(3).Width = 18
            ws.Column(4).Width = 40
            ws.PageSetup.PageOrientation = XLPageOrientation.Portrait
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ''' <summary>D18: "By Cutoff" - tax kada cutoff + 13th month release (pang-reconcile sa Payroll Register / GL).</summary>
        Private Shared Sub WriteWithholdingTaxByCutoff(wb As XLWorkbook, report As WithholdingTaxReport)
            Dim ws = wb.Worksheets.Add("By Cutoff")
            WriteTitle(ws, report.Company, "WITHHOLDING TAX BY CUTOFF - " & report.PeriodText.ToUpperInvariant(), report.IsDraft,
                       "Tax withheld in each payroll (matches the Payroll Register) and in each Posted 13th month release.",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))
            HeaderCells(ws, HeaderRow, {"Cutoff / Release", "Pay Date", "Status", "Employees", "Gross Pay", "Taxable Compensation", "Tax Withheld"})
            Dim r = HeaderRow + 1
            For Each c In report.ByCutoff
                ws.Cell(r, 1).Value = If(c.Label, "")
                If c.PayDate.HasValue Then ws.Cell(r, 2).Value = c.PayDate.Value.ToString("MM/dd/yyyy", Inv)
                ws.Cell(r, 3).Value = If(c.StatusText, "")
                ws.Cell(r, 4).Value = c.Employees
                Money(ws.Cell(r, 5), c.GrossPay)
                Money(ws.Cell(r, 6), c.TaxableCompensation)
                Money(ws.Cell(r, 7), c.TaxWithheld)
                r += 1
            Next
            ws.Cell(r, 1).Value = "TOTAL"
            Money(ws.Cell(r, 5), report.ByCutoff.Sum(Function(x) x.GrossPay))
            Money(ws.Cell(r, 6), report.ByCutoff.Sum(Function(x) x.TaxableCompensation))
            Money(ws.Cell(r, 7), report.ByCutoff.Sum(Function(x) x.TaxWithheld))
            TotalStyle(ws, r, 1, 7)
            r += 2
            Note(ws, r, "Tax Withheld TOTAL must equal item 25 of the 1601-C sheet.")
            Dim widths = {34, 12, 10, 11, 16, 18, 15}
            For i = 0 To widths.Length - 1
                ws.Column(i + 1).Width = widths(i)
            Next
            ws.SheetView.FreezeRows(HeaderRow)
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ''' <summary>D18: "Monthly" (Year to date lang) - tax withheld kada empleyado kada buwan (pang-check ng alphalist).</summary>
        Private Shared Sub WriteWithholdingTaxMonthly(wb As XLWorkbook, report As WithholdingTaxReport)
            Dim ws = wb.Worksheets.Add("Monthly")
            WriteTitle(ws, report.Company, "TAX WITHHELD PER MONTH - " & report.PeriodText.ToUpperInvariant(), report.IsDraft,
                       "Pay month = month of the Pay Date (13th month = month of its Pay Date).",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))
            Dim keys = report.Months.Select(Function(m) m.MonthKey).
                Union(report.Rows.SelectMany(Function(x) x.TaxByMonth.Keys).Where(Function(k) k > 0)).Distinct().OrderBy(Function(k) k).ToList()
            Dim heads As New List(Of String) From {"No.", "Employee ID", "Name", "TIN"}
            heads.AddRange(keys.Select(Function(k) New Date(k \ 100, k Mod 100, 1).ToString("MMM yyyy", Inv)))
            heads.Add("TOTAL")
            HeaderCells(ws, HeaderRow, heads)
            Dim r = HeaderRow + 1
            For Each row In report.Rows
                ws.Cell(r, 1).Value = row.No
                ws.Cell(r, 2).Value = If(row.EmployeeNo, "")
                ws.Cell(r, 2).Style.NumberFormat.Format = "@"
                ws.Cell(r, 3).Value = row.FullName
                ws.Cell(r, 4).Value = If(row.MissingTin, "(missing)", row.Tin)
                For i = 0 To keys.Count - 1
                    Money(ws.Cell(r, 5 + i), row.TaxInMonth(keys(i)))
                Next
                Money(ws.Cell(r, 5 + keys.Count), row.TaxWithheld)
                r += 1
            Next
            ws.Cell(r, 1).Value = $"TOTAL  ({report.Rows.Count} employee(s))"
            For i = 0 To keys.Count - 1
                Dim k = keys(i)
                Money(ws.Cell(r, 5 + i), report.Rows.Sum(Function(x) x.TaxInMonth(k)))
            Next
            Money(ws.Cell(r, 5 + keys.Count), report.Total(Function(x) x.TaxWithheld))
            TotalStyle(ws, r, 1, heads.Count)

            ws.Column(1).Width = 6
            ws.Column(2).Width = 12
            ws.Column(3).Width = 32
            ws.Column(4).Width = 16
            For c = 5 To heads.Count
                ws.Column(c).Width = 12
            Next
            ws.SheetView.FreezeRows(HeaderRow)
            ws.SheetView.FreezeColumns(3)
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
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

        ' =====================================================================
        ' ALPHALIST (D18) - BIR 1604-C
        ' =====================================================================

        Private Enum AKind
            Text = 0
            Money = 1
            [Date] = 2
            Number = 3
        End Enum

        Private Class ACol
            Public Item As String
            Public Header As String
            Public Getter As Func(Of AlphalistRow, Object)
            Public Kind As AKind
            Public Width As Double
            ''' <summary>True = column ng previous employer (laging blangko - walang data).</summary>
            Public Blank As Boolean
            Sub New(item As String, header As String, getter As Func(Of AlphalistRow, Object), kind As AKind, width As Double,
                    Optional blank As Boolean = False)
                Me.Item = item : Me.Header = header : Me.Getter = getter : Me.Kind = kind : Me.Width = width : Me.Blank = blank
            End Sub
        End Class

        Private Shared Function BlankCol(item As String, header As String, kind As AKind) As ACol
            Return New ACol(item, header, Function(x) Nothing, kind, If(kind = AKind.Money, 13, 11), blank:=True)
        End Function

        Private Shared Function NameCols() As List(Of ACol)
            Return New List(Of ACol) From {
                New ACol("1", "Seq. No.", Function(x) x.SeqNo, AKind.Number, 6),
                New ACol("", "TIN", Function(x) If(x.MissingTin, "(missing)", x.Tin), AKind.Text, 16),
                New ACol("2a", "Last Name", Function(x) x.LastName, AKind.Text, 16),
                New ACol("2b", "First Name", Function(x) String.Join(" ", {x.FirstName, x.Suffix}.Where(Function(s) Not String.IsNullOrWhiteSpace(s))), AKind.Text, 18),
                New ACol("2c", "Middle Name", Function(x) x.MiddleName, AKind.Text, 14)}
        End Function

        Private Shared Function PreviousEmployerCols(mwe As Boolean) As List(Of ACol)
            Dim list As New List(Of ACol) From {
                BlankCol("8", "TIN (Previous Employer)", AKind.Text),
                BlankCol("9", "Employment Status", AKind.Text),
                BlankCol("10a", "Period From (MM/DD)", AKind.Text),
                BlankCol("10b", "Period To (MM/DD)", AKind.Text),
                BlankCol("11", "Reason of Separation", AKind.Text),
                BlankCol("12a", "Gross Compensation (Previous)", AKind.Money)}
            If mwe Then
                For Each x In {Tuple.Create("12b", "Basic/SMW"), Tuple.Create("12c", "Holiday Pay"), Tuple.Create("12d", "Overtime Pay"),
                               Tuple.Create("12e", "Night Shift Differential"), Tuple.Create("12f", "Hazard Pay"),
                               Tuple.Create("12g", "13th Month & Other Benefits"), Tuple.Create("12h", "De Minimis"),
                               Tuple.Create("12i", "SSS/PHIC/HDMF & Union Dues"), Tuple.Create("12j", "Salaries & Other Forms"),
                               Tuple.Create("12k", "Total Non-Taxable"), Tuple.Create("12l", "13th Month (Excess)"),
                               Tuple.Create("12m", "Salaries & Other Forms (Taxable)"), Tuple.Create("12n", "Total Taxable")}
                    list.Add(BlankCol(x.Item1, x.Item2 & " (Previous)", AKind.Money))
                Next
            Else
                For Each x In {Tuple.Create("12b", "13th Month & Other Benefits"), Tuple.Create("12c", "De Minimis"),
                               Tuple.Create("12d", "SSS/PHIC/HDMF & Union Dues"), Tuple.Create("12e", "Salaries (P250,000 & below) & Other"),
                               Tuple.Create("12f", "Total Non-Taxable"), Tuple.Create("12g", "Basic Salary"),
                               Tuple.Create("12h", "13th Month & Other Benefits (Taxable)"), Tuple.Create("12i", "Salaries & Other Forms (Taxable)"),
                               Tuple.Create("12j", "Total Taxable")}
                    list.Add(BlankCol(x.Item1, x.Item2 & " (Previous)", AKind.Money))
                Next
            End If
            Return list
        End Function

        Private Shared Function TaxCols(withSubstituted As Boolean) As List(Of ACol)
            Dim list As New List(Of ACol) From {
                New ACol("13", "Total Taxable (Present & Previous)", Function(x) x.TotalTaxable, AKind.Money, 15),
                New ACol("14", "Tax Due (Jan - Dec)", Function(x) x.TaxDue, AKind.Money, 14),
                BlankCol("15a", "Tax Withheld Jan - Nov (Previous Employer)", AKind.Money),
                New ACol("15b", "Tax Withheld Jan - Nov (Present Employer)", Function(x) x.TaxWithheldJanNov, AKind.Money, 15),
                New ACol("16a", "Year-End Adj.: Withheld & Paid in Dec / Last Salary", Function(x) x.YearEndWithheld, AKind.Money, 15),
                New ACol("16b", "Year-End Adj.: Over-Withheld Refunded", Function(x) x.YearEndRefund, AKind.Money, 15),
                New ACol("17", "Tax Withheld as Adjusted (BIR 2316)", Function(x) x.TaxWithheldAsAdjusted, AKind.Money, 15)}
            If withSubstituted Then list.Add(New ACol("18", "Substituted Filing? (Yes/No)", Function(x) x.SubstitutedFiling, AKind.Text, 11))
            Return list
        End Function

        Private Shared Function Schedule1Cols() As List(Of ACol)
            Dim list = NameCols()
            list.AddRange({
                New ACol("3", "Nationality / Resident (foreigners only)", Function(x) x.Nationality, AKind.Text, 12),
                New ACol("4", "Current Employment Status", Function(x) x.StatusCode, AKind.Text, 10),
                New ACol("5a", "Period of Employment From", Function(x) x.PeriodFrom, AKind.Date, 11),
                New ACol("5b", "Period of Employment To", Function(x) x.PeriodTo, AKind.Date, 11),
                New ACol("6", "Reason of Separation", Function(x) x.SeparationCode, AKind.Text, 10),
                New ACol("7a", "Gross Compensation Income", Function(x) x.GrossCompensation, AKind.Money, 15),
                New ACol("7b", "13th Month Pay & Other Benefits", Function(x) x.C7b13thMonth, AKind.Money, 14),
                New ACol("7c", "De Minimis Benefits", Function(x) x.C7cDeMinimis, AKind.Money, 13),
                New ACol("7d", "SSS, GSIS, PHIC, HDMF Contributions & Union Dues (EE)", Function(x) x.C7dContributions, AKind.Money, 15),
                New ACol("7e", "Salaries (P250,000 & below) & Other Forms of Compensation", Function(x) x.C7eSalariesAndOther, AKind.Money, 15),
                New ACol("7f", "Total Non-Taxable / Exempt", Function(x) x.C7fTotalNonTaxable, AKind.Money, 15),
                New ACol("7g", "Basic Salary (net of contributions)", Function(x) x.C7gBasicSalary, AKind.Money, 15),
                New ACol("7h", "13th Month Pay & Other Benefits (in excess of threshold)", Function(x) x.C7h13thMonthExcess, AKind.Money, 15),
                New ACol("7i", "Salaries & Other Forms of Compensation", Function(x) x.C7iSalariesAndOther, AKind.Money, 15),
                New ACol("7j", "Total Taxable (Present Employer)", Function(x) x.C7jTotalTaxable, AKind.Money, 15)})
            list.AddRange(PreviousEmployerCols(False))
            list.AddRange(TaxCols(True))
            list.Add(New ACol("", "Employee ID", Function(x) x.EmployeeNo, AKind.Text, 11))
            list.Add(New ACol("", "Remarks / Checks", Function(x) x.Remarks, AKind.Text, 40))
            Return list
        End Function

        Private Shared Function Schedule2Cols() As List(Of ACol)
            Dim list = NameCols()
            list.AddRange({
                New ACol("3", "Current Employment Status", Function(x) x.StatusCode, AKind.Text, 10),
                New ACol("4", "Region No. Where Assigned", Function(x) x.Region, AKind.Text, 10),
                New ACol("5a", "Period of Employment From", Function(x) x.PeriodFrom, AKind.Date, 11),
                New ACol("5b", "Period of Employment To", Function(x) x.PeriodTo, AKind.Date, 11),
                New ACol("6", "Reason of Separation", Function(x) x.SeparationCode, AKind.Text, 10),
                New ACol("7a", "Gross Compensation Income", Function(x) x.GrossCompensation, AKind.Money, 15),
                New ACol("7b", "Basic / SMW per Day", Function(x) x.SmwPerDay, AKind.Money, 12),
                New ACol("7c", "Basic / SMW per Month", Function(x) x.SmwPerMonth, AKind.Money, 13),
                New ACol("7d", "Basic / SMW per Year", Function(x) x.SmwPerYear, AKind.Money, 14),
                New ACol("7e", "Factor Used (No. of Days / Year)", Function(x) x.FactorUsed, AKind.Number, 10),
                New ACol("7f", "Basic / SMW (actual, net of contributions)", Function(x) x.MweBasic, AKind.Money, 15),
                New ACol("7g", "Holiday Pay", Function(x) x.MweHoliday, AKind.Money, 13),
                New ACol("7h", "Overtime Pay", Function(x) x.MweOvertime, AKind.Money, 13),
                New ACol("7i", "Night Shift Differential", Function(x) x.MweNightDiff, AKind.Money, 13),
                New ACol("7j", "Hazard Pay", Function(x) x.MweHazard, AKind.Money, 12),
                New ACol("7k", "13th Month Pay & Other Benefits", Function(x) x.Mwe13thMonth, AKind.Money, 14),
                New ACol("7l", "De Minimis Benefits", Function(x) x.MweDeMinimis, AKind.Money, 13),
                New ACol("7m", "SSS, GSIS, PHIC, HDMF Contributions & Union Dues (EE)", Function(x) x.MweContributions, AKind.Money, 15),
                New ACol("7n", "Salaries & Other Forms of Compensation", Function(x) x.MweOtherNonTaxable, AKind.Money, 15),
                New ACol("7o", "Total Non-Taxable / Exempt", Function(x) x.C7oMweTotalNonTaxable, AKind.Money, 15),
                New ACol("7p", "13th Month Pay & Other Benefits (in excess of threshold)", Function(x) x.Mwe13thMonthExcess, AKind.Money, 15),
                New ACol("7q", "Salaries & Other Forms of Compensation (Taxable)", Function(x) x.MweTaxableOther, AKind.Money, 15),
                New ACol("7r", "Total Taxable (Present Employer)", Function(x) x.C7rMweTotalTaxable, AKind.Money, 15)})
            list.AddRange(PreviousEmployerCols(True))
            list.AddRange(TaxCols(False))
            list.Add(New ACol("", "Employee ID", Function(x) x.EmployeeNo, AKind.Text, 11))
            list.Add(New ACol("", "Remarks / Checks", Function(x) x.Remarks, AKind.Text, 40))
            Return list
        End Function

        Public Shared Sub WriteAlphalist(report As AlphalistReport, path As String)
            StepLog($"Alphalist: start {report.Year} (S1 {report.Schedule1.Count}, S2 {report.Schedule2.Count})")
            Using wb As New XLWorkbook()
                WriteAlphalistSummary(wb, report)
                WriteAlphalistSchedule(wb, report, "Schedule 1", "SCHEDULE 1 - ALPHALIST OF EMPLOYEES", report.Schedule1, Schedule1Cols())
                WriteAlphalistSchedule(wb, report, "Schedule 2 (MWE)", "SCHEDULE 2 - ALPHALIST OF MINIMUM WAGE EARNERS", report.Schedule2, Schedule2Cols())
                WriteAlphalistYearEnd(wb, report)
                wb.Worksheet(1).SetTabActive()
                StepLog("Alphalist: SaveAs " & path)
                wb.SaveAs(path)
            End Using
            StepLog("Alphalist: saved")
        End Sub

        Private Shared Function AlphalistTitle(report As AlphalistReport, text As String) As String
            Return $"{text} - TAXABLE YEAR {report.Year} (BIR FORM 1604-C)"
        End Function

        ''' <summary>"Summary": totals ng dalawang schedule, mga babala, at notes kung paano binuo.</summary>
        Private Shared Sub WriteAlphalistSummary(wb As XLWorkbook, report As AlphalistReport)
            Dim ws = wb.Worksheets.Add("Summary")
            Dim tin = report.Company.AgencyNo(RemittanceReport.AgencyType(RemittanceAgency.Tax))
            WriteTitle(ws, report.Company, AlphalistTitle(report, "ALPHALIST SUMMARY"), report.IsDraft,
                       "Employer TIN: " & If(String.IsNullOrWhiteSpace(tin), "(not set in Company Profile)", tin),
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            HeaderCells(ws, HeaderRow, {"", "Schedule 1 (Employees)", "Schedule 2 (MWE)", "TOTAL"})
            Dim lines As New List(Of Tuple(Of String, Func(Of IEnumerable(Of AlphalistRow), Decimal), Boolean)) From {
                Tuple.Create("Number of employees", CType(Function(rs As IEnumerable(Of AlphalistRow)) CDec(rs.Count()), Func(Of IEnumerable(Of AlphalistRow), Decimal)), False),
                Tuple.Create("Gross compensation (7a)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.GrossCompensation), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Total non-taxable / exempt (7f / 7o)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) If(x.IsMwe, x.C7oMweTotalNonTaxable, x.C7fTotalNonTaxable)), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Total taxable (7j / 7r)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.TotalTaxable), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Tax due (14)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.TaxDue), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Tax withheld Jan - Nov (15b)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.TaxWithheldJanNov), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Year-end: withheld in Dec / last salary (16a)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.YearEndWithheld), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Year-end: refunded (16b)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.YearEndRefund), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Tax withheld as adjusted (17)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.TaxWithheldAsAdjusted), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Tax actually withheld in December (payroll)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.TaxWithheldDecActual), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True),
                Tuple.Create("Still to withhold (+) / refund (-)", CType(Function(rs As IEnumerable(Of AlphalistRow)) rs.Sum(Function(x) x.StillToAdjust), Func(Of IEnumerable(Of AlphalistRow), Decimal)), True)}
            Dim r = HeaderRow + 1
            For Each ln In lines
                ws.Cell(r, 1).Value = ln.Item1
                Dim v1 = ln.Item2(report.Schedule1)
                Dim v2 = ln.Item2(report.Schedule2)
                If ln.Item3 Then
                    Money(ws.Cell(r, 2), v1) : Money(ws.Cell(r, 3), v2) : Money(ws.Cell(r, 4), v1 + v2)
                Else
                    ws.Cell(r, 2).Value = CInt(v1) : ws.Cell(r, 3).Value = CInt(v2) : ws.Cell(r, 4).Value = CInt(v1 + v2)
                End If
                ws.Range(r, 1, r, 4).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin)
                r += 1
            Next
            ws.Range(r - 1, 1, r - 1, 4).Style.Font.SetBold()

            r += 1
            ws.Cell(r, 1).Value = "Warnings / to check before filing"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            If report.Warnings.Count = 0 Then
                ws.Cell(r, 1).Value = "(none)"
                r += 1
            End If
            For Each w In report.Warnings
                ws.Cell(r, 1).Value = "- " & w
                ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Red)
                r += 1
            Next

            r += 1
            ws.Cell(r, 1).Value = "How the alphalist is computed"
            ws.Cell(r, 1).Style.Font.SetBold()
            r += 1
            For Each n In {
                "Source: all cutoffs with a Pay Date in " & report.Year & " (same figures as Reports > Withholding Tax, Year to date) + Posted 13th month releases.",
                "Schedule 2 = minimum wage earner in ALL cutoffs of the year; partly-MWE employees are in Schedule 1 (their MWE pay is in 7e).",
                "7e = non-taxable salaries/other + the whole taxable pay when it is P250,000 or below for the year (no tax due).",
                "7g = taxable Basic + Retro less late/absent and less employee contributions. 7h = taxable Bonus / 13th month above the ceiling. 7i = the rest.",
                "14 Tax due = annual tax table: " & If(report.TaxTableSource, "") & ".",
                "15b = tax withheld with a Pay Date of Jan - Nov. 16a/16b = difference to tax due. Previous employer columns (8 - 12, 15a) are blank: no data in the app.",
                "5a/5b = Date Joined (or Jan 1) to the separation date (or Dec 31). 6: T = resigned/terminated/end of contract, R = retired.",
                "4 Employment status from Employees > Employment > Employee Status: Regular = R, Probationary = P, Contractual/Project = CP, Casual = C, Seasonal = S, Apprentice = AL.",
                "18 Substituted filing = Yes when employed the whole year (Jan 1 - Dec 31) and not MWE. Guess: Accounting to confirm per employee."}
                ws.Cell(r, 1).Value = "- " & n
                ws.Cell(r, 1).Style.Font.SetFontColor(XLColor.Gray)
                r += 1
            Next
            r += 1
            SignatureBlock(ws, r, report.Options.GeneratedBy, 1, 1)

            ws.Column(1).Width = 60
            ws.Column(2).Width = 22
            ws.Column(3).Width = 22
            ws.Column(4).Width = 22
            ws.PageSetup.PageOrientation = XLPageOrientation.Portrait
            ws.PageSetup.FitToPages(1, 0)
        End Sub

        ''' <summary>Isang schedule: row 6 = column no. ng BIR (7a, 7b ...), row 7 = caption. Kulay abo ang previous-employer columns.</summary>
        Private Shared Sub WriteAlphalistSchedule(wb As XLWorkbook, report As AlphalistReport, sheetName As String, title As String,
                                                  rows As List(Of AlphalistRow), cols As List(Of ACol))
            Dim ws = wb.Worksheets.Add(sheetName)
            Dim tin = report.Company.AgencyNo(RemittanceReport.AgencyType(RemittanceAgency.Tax))
            WriteTitle(ws, report.Company, AlphalistTitle(report, title), report.IsDraft,
                       "Employer TIN: " & If(String.IsNullOrWhiteSpace(tin), "(not set in Company Profile)", tin) &
                       "     Grey columns = previous employer (no data in the app; fill in for new hires with a previous employer this year).",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))

            Dim itemRow = HeaderRow
            Dim capRow = HeaderRow + 1
            For i = 0 To cols.Count - 1
                ws.Cell(itemRow, i + 1).Value = cols(i).Item
                ws.Cell(capRow, i + 1).Value = cols(i).Header
                ws.Column(i + 1).Width = cols(i).Width
            Next
            With ws.Range(itemRow, 1, capRow, cols.Count).Style
                .Font.SetBold()
                .Alignment.SetWrapText(True)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Fill.SetBackgroundColor(XLColor.FromHtml("#DDEBF7"))
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            End With
            For i = 0 To cols.Count - 1
                If cols(i).Blank Then ws.Range(itemRow, i + 1, capRow, i + 1).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#E7E6E6"))
            Next
            ws.Row(capRow).Height = 54

            Dim r = capRow + 1
            For Each row In rows
                For i = 0 To cols.Count - 1
                    Dim col = cols(i)
                    Dim cell = ws.Cell(r, i + 1)
                    If col.Blank Then
                        cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#F2F2F2"))
                        If col.Kind = AKind.Money Then cell.Style.NumberFormat.Format = MoneyFormat
                        Continue For
                    End If
                    Dim v = col.Getter(row)
                    Select Case col.Kind
                        Case AKind.Money
                            Money(cell, If(v Is Nothing, 0D, CDec(v)))
                        Case AKind.Date
                            If v IsNot Nothing Then cell.Value = CDate(v).ToString("MM/dd/yyyy", Inv)
                        Case AKind.Number
                            If v IsNot Nothing Then cell.Value = CDec(v)
                        Case Else
                            If v IsNot Nothing Then cell.Value = CStr(v)
                            cell.Style.NumberFormat.Format = "@"
                    End Select
                Next
                If row.MissingTin Then
                    ws.Cell(r, 2).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFEB9C"))
                    ws.Cell(r, 2).Style.Font.SetFontColor(XLColor.Red)
                End If
                If Not String.IsNullOrEmpty(row.Remarks) Then ws.Cell(r, cols.Count).Style.Font.SetFontColor(XLColor.Red)
                r += 1
            Next

            ws.Cell(r, 1).Value = $"TOTAL ({rows.Count})"
            For i = 0 To cols.Count - 1
                Dim col = cols(i)
                If col.Kind <> AKind.Money OrElse col.Blank Then Continue For
                Money(ws.Cell(r, i + 1), rows.Sum(Function(x) CDec(If(col.Getter(x), 0D))))
            Next
            TotalStyle(ws, r, 1, cols.Count)
            If rows.Count = 0 Then
                ws.Cell(r + 2, 1).Value = "No employees in this schedule."
            End If

            ws.SheetView.FreezeRows(capRow)
            ws.SheetView.FreezeColumns(3)
            If rows.Count > 0 Then ws.Range(capRow, 1, capRow + rows.Count, cols.Count).SetAutoFilter()
            With ws.PageSetup
                .PageOrientation = XLPageOrientation.Landscape
                .PaperSize = XLPaperSize.LegalPaper
                .FitToPages(1, 0)
                .SetRowsToRepeatAtTop(itemRow, capRow)
            End With
        End Sub

        ''' <summary>"Year-end Adjustment": kada empleyado - tax due vs withheld, at ang kakaltasin / ibabalik pa sa huling sahod.</summary>
        Private Shared Sub WriteAlphalistYearEnd(wb As XLWorkbook, report As AlphalistReport)
            Dim ws = wb.Worksheets.Add("Year-end Adjustment")
            WriteTitle(ws, report.Company, AlphalistTitle(report, "YEAR-END ADJUSTMENT"), report.IsDraft,
                       "Still to withhold (+) / refund (-) = Tax due - (Jan-Nov withheld + December actually withheld). Should be 0 after the last payroll of the year.",
                       GeneratedText(report.GeneratedAt, report.Options.GeneratedBy))
            Dim heads = {"Sched.", "Employee ID", "Name", "TIN", "Total Taxable", "Tax Due", "Withheld Jan - Nov", "Withheld December (actual)",
                         "Total Withheld", "Still to Withhold (+) / Refund (-)", "Remarks"}
            HeaderCells(ws, HeaderRow, heads)
            ws.Row(HeaderRow).Height = 30
            Dim r = HeaderRow + 1
            Dim all = report.AllRows.OrderBy(Function(x) x.FullName, StringComparer.OrdinalIgnoreCase).ToList()
            For Each row In all
                ws.Cell(r, 1).Value = If(row.IsMwe, "2", "1")
                ws.Cell(r, 2).Value = If(row.EmployeeNo, "")
                ws.Cell(r, 2).Style.NumberFormat.Format = "@"
                ws.Cell(r, 3).Value = row.FullName
                ws.Cell(r, 4).Value = If(row.MissingTin, "(missing)", row.Tin)
                Money(ws.Cell(r, 5), row.TotalTaxable)
                Money(ws.Cell(r, 6), row.TaxDue)
                Money(ws.Cell(r, 7), row.TaxWithheldJanNov)
                Money(ws.Cell(r, 8), row.TaxWithheldDecActual)
                Money(ws.Cell(r, 9), row.TaxWithheldTotal)
                Money(ws.Cell(r, 10), row.StillToAdjust)
                If Math.Abs(row.StillToAdjust) >= 0.01D Then ws.Cell(r, 10).Style.Font.SetFontColor(XLColor.Red).Font.SetBold()
                ws.Cell(r, 11).Value = If(row.Remarks, "")
                r += 1
            Next
            ws.Cell(r, 1).Value = "TOTAL"
            Dim getters As New List(Of Func(Of AlphalistRow, Decimal)) From {
                Function(x) x.TotalTaxable, Function(x) x.TaxDue, Function(x) x.TaxWithheldJanNov, Function(x) x.TaxWithheldDecActual,
                Function(x) x.TaxWithheldTotal, Function(x) x.StillToAdjust}
            For i = 0 To getters.Count - 1
                Dim g = getters(i)
                Money(ws.Cell(r, 5 + i), all.Sum(Function(x) g(x)))
            Next
            TotalStyle(ws, r, 1, heads.Length)
            Dim widths = {7, 12, 32, 16, 15, 14, 15, 15, 15, 17, 45}
            For i = 0 To widths.Length - 1
                ws.Column(i + 1).Width = widths(i)
            Next
            ws.SheetView.FreezeRows(HeaderRow)
            If all.Count > 0 Then ws.Range(HeaderRow, 1, HeaderRow + all.Count, heads.Length).SetAutoFilter()
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape
            ws.PageSetup.FitToPages(1, 0)
        End Sub

    End Class

End Namespace
