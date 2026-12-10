' ============================================================
' Modules/MainMenu/Loans/Services/LoanImportExcel.vb
' ============================================================
' D16: pagbasa ng Excel ng loan balances (ClosedXML). Walang rules dito - nasa LoanImportRules lahat.
' ============================================================
Imports System.Globalization
Imports ClosedXML.Excel
Imports Payroll.Loans.Models

Namespace Loans.Services

    Public NotInheritable Class LoanImportExcel

        Private Sub New()
        End Sub

        Public Const PreferredSheet As String = "Employee Loan List (Final)"
        Private Const MaxHeaderScanRows As Integer = 10

        ' Canonical na column -> mga tinatanggap na header (letters at digits lang, lowercase).
        Private Shared ReadOnly Headers As New Dictionary(Of String, String()) From {
            {"EmployeeNo", New String() {"employeeno", "employeenumber", "empno", "employeeid"}},
            {"Description", New String() {"description", "loandescription"}},
            {"LoanCode", New String() {"loancode", "code"}},
            {"Balance", New String() {"loanbalance", "balance", "remainingbalance"}},
            {"Term", New String() {"remainingterm", "remainingterms", "term", "terms"}},
            {"Deduction", New String() {"deductionperpayday", "deduction", "amortization"}},
            {"Frequency", New String() {"frequency"}}
        }

        Public Shared Function Read(filePath As String) As LoanImportReadResult

            ' FileShare.ReadWrite: mababasa kahit bukas pa ang file sa Excel.
            Using fs As New System.IO.FileStream(filePath, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite)
                Using wb As New XLWorkbook(fs)

                    Dim map As Dictionary(Of String, Integer) = Nothing
                    Dim headerRow As Integer = 0

                    ' Ang "(Final)" muna, saka ang unang sheet na kumpleto ang headers.
                    Dim sheets = wb.Worksheets.OrderBy(Function(s) If(String.Equals(s.Name.Trim(), PreferredSheet, StringComparison.OrdinalIgnoreCase), 0, 1)).ToList()
                    For Each ws In sheets
                        If FindHeaders(ws, headerRow, map) Then Return ReadSheet(ws, headerRow, map)
                    Next
                End Using
            End Using

            Throw New InvalidOperationException(
                "No sheet has the needed headers: Employee No, Description (or Loan Code), Loan Balance, Deduction per payday, Frequency.")
        End Function

        Private Shared Function FindHeaders(ws As IXLWorksheet, ByRef headerRow As Integer, ByRef map As Dictionary(Of String, Integer)) As Boolean
            Dim lastRowUsed = ws.LastRowUsed()
            Dim lastColUsed = ws.LastColumnUsed()
            If lastRowUsed Is Nothing OrElse lastColUsed Is Nothing Then Return False

            For r = 1 To Math.Min(MaxHeaderScanRows, lastRowUsed.RowNumber())
                Dim found As New Dictionary(Of String, Integer)
                For c = 1 To lastColUsed.ColumnNumber()
                    Dim key = HeaderKey(CellText(ws.Cell(r, c)))
                    If key.Length = 0 Then Continue For
                    For Each h In Headers
                        If h.Value.Contains(key) AndAlso Not found.ContainsKey(h.Key) Then found(h.Key) = c
                    Next
                Next

                If found.ContainsKey("EmployeeNo") AndAlso found.ContainsKey("Balance") AndAlso
                   found.ContainsKey("Deduction") AndAlso found.ContainsKey("Frequency") AndAlso
                   (found.ContainsKey("Description") OrElse found.ContainsKey("LoanCode")) Then
                    headerRow = r
                    map = found
                    Return True
                End If
            Next
            Return False
        End Function

        Private Shared Function ReadSheet(ws As IXLWorksheet, headerRow As Integer, map As Dictionary(Of String, Integer)) As LoanImportReadResult
            Dim result As New LoanImportReadResult With {.SheetName = ws.Name}

            For r = headerRow + 1 To ws.LastRowUsed().RowNumber()

                Dim rowNo = r
                If map.Values.All(Function(col) CellText(ws.Cell(rowNo, col)).Length = 0) Then Continue For

                Dim row As New LoanImportRow With {
                    .RowNo = r,
                    .EmployeeNo = TextAt(ws, r, map, "EmployeeNo"),
                    .Description = TextAt(ws, r, map, "Description"),
                    .LoanCodeText = TextAt(ws, r, map, "LoanCode"),
                    .FrequencyText = TextAt(ws, r, map, "Frequency")
                }

                ' TOTAL row sa ilalim: walang Employee No, Description at Loan Code.
                If row.EmployeeNo.Length = 0 AndAlso row.Description.Length = 0 AndAlso row.LoanCodeText.Length = 0 Then
                    result.IgnoredRows.Add(r)
                    Continue For
                End If

                row.Balance = NumberAt(ws, r, map, "Balance", "Loan Balance", row.ReadErrors)
                row.Deduction = NumberAt(ws, r, map, "Deduction", "Deduction per payday", row.ReadErrors)
                Dim term = NumberAt(ws, r, map, "Term", "Remaining Term", row.ReadErrors)
                If term.HasValue AndAlso Math.Abs(term.Value) < 100000D Then row.Term = CInt(Math.Round(term.Value))

                result.Rows.Add(row)
            Next

            Return result
        End Function

        Private Shared Function TextAt(ws As IXLWorksheet, r As Integer, map As Dictionary(Of String, Integer), key As String) As String
            Dim col As Integer
            If Not map.TryGetValue(key, col) Then Return String.Empty
            Return CellText(ws.Cell(r, col))
        End Function

        Private Shared Function NumberAt(ws As IXLWorksheet, r As Integer, map As Dictionary(Of String, Integer), key As String,
                                         caption As String, errors As List(Of String)) As Decimal?
            Dim col As Integer
            If Not map.TryGetValue(key, col) Then Return Nothing

            Dim v = SafeValue(ws.Cell(r, col))
            If v.IsBlank Then Return Nothing
            Try
                ' CDec ng Double = hanggang 15 significant digits, kaya nawawala ang floating-point na sobra.
                If v.IsNumber Then Return CDec(v.GetNumber())
                If v.IsText Then
                    Dim text = v.GetText().Trim()
                    If text.Length = 0 Then Return Nothing
                    Dim parsed As Decimal
                    If Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, parsed) Then Return parsed
                End If
            Catch ex As OverflowException
            End Try

            errors.Add($"{caption} is not a number.")
            Return Nothing
        End Function

        Private Shared Function CellText(cell As IXLCell) As String
            Dim v = SafeValue(cell)
            If v.IsBlank OrElse v.IsError Then Return String.Empty
            ' Employee No na naka-Number sa Excel: walang decimal o comma.
            If v.IsNumber Then Return v.GetNumber().ToString("0.##########", CultureInfo.InvariantCulture)
            If v.IsText Then Return LoanImportRules.Clean(v.GetText())
            Return LoanImportRules.Clean(v.ToString())
        End Function

        ''' <summary>Value ng cell; kung hindi makuwenta ni ClosedXML ang formula, ang huling value na naka-save ni Excel.</summary>
        Private Shared Function SafeValue(cell As IXLCell) As XLCellValue
            Try
                Return cell.Value
            Catch ex As Exception
                Return cell.CachedValue
            End Try
        End Function

        Private Shared Function HeaderKey(text As String) As String
            Return New String(text.ToLowerInvariant().Where(Function(ch) Char.IsLetterOrDigit(ch)).ToArray())
        End Function

    End Class

End Namespace
