' File: Modules/Reports/PayrollReports/Services/PayrollRegisterBuilder.vb
Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Services

    ''' <summary>
    ''' PURE LOGIC (walang database, walang UI): ginagawang Payroll Register ang naka-save na results
    ''' (tblPayrollResult + tblPayrollResultLine). Isang row = isang empleyado sa isang cutoff.
    '''
    ''' Columns (kaliwa pakanan):
    '''   Earnings  : isang column kada code na may laman (BASIC, Overtime, Holiday, Compensation, Bonus, iba pa)
    '''   GROSS
    '''   Statutory : SSS (EE + MPF), PhilHealth, Pag-IBIG, Withholding Tax   - galing sa header
    '''   Loans     : isang column kada loan code
    '''   Deductions: isang column kada deduction code (late, absent, uniform, cash advance...)
    '''   TOTAL DEDUCTIONS, NET PAY
    '''   (opsyonal) Employer share: SSS ER, MPF ER, ECC, PhilHealth ER, Pag-IBIG ER, Total ER
    ''' Snapshot ang amounts (hindi nagbabago kahit magbago ang settings). Live ang Department/Branch/Position.
    ''' </summary>
    Public NotInheritable Class PayrollRegisterBuilder

        Private Sub New()
        End Sub

        ' Fixed keys
        Public Const KeyGross As String = "GROSS"
        Public Const KeySss As String = "SSS"
        Public Const KeyPhilHealth As String = "PHIC"
        Public Const KeyPagIbig As String = "HDMF"
        Public Const KeyTax As String = "TAX"
        Public Const KeyTotalDeduction As String = "TOTDED"
        Public Const KeyNet As String = "NET"
        Public Const KeySssER As String = "SSS_ER"
        Public Const KeyMpfER As String = "MPF_ER"
        Public Const KeyEcc As String = "ECC"
        Public Const KeyPhilHealthER As String = "PHIC_ER"
        Public Const KeyPagIbigER As String = "HDMF_ER"
        Public Const KeyTotalER As String = "TOT_ER"

        Private Const Tolerance As Decimal = 0.005D

        ' Mga category na galing sa header (hindi dynamic column)
        Private Shared ReadOnly StatutoryCategories As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ResultCategory.SSS, ResultCategory.PhilHealth, ResultCategory.PagIbig, ResultCategory.Tax}

        Private Class DynamicCol
            Public Key As String
            Public LineType As String
            Public Category As String
            Public Code As String
            Public Caption As String
            Public Unit As String
            Public MinSeq As Integer
            Public HasQty As Boolean
        End Class

        ''' <summary>Key ng amount column ng isang linya (E| = earning, D| = deduction). Nothing = hindi dynamic column.</summary>
        Public Shared Function LineKey(ln As PayrollResultLineModel) As String
            If ln Is Nothing Then Return Nothing
            Dim cat = If(ln.Category, "").Trim().ToUpperInvariant()
            Dim code = If(ln.Code, "").Trim().ToUpperInvariant()
            If String.Equals(ln.LineType, ResultLineType.Earning, StringComparison.OrdinalIgnoreCase) Then
                Return "E|" & cat & "|" & code
            End If
            If String.Equals(ln.LineType, ResultLineType.Deduction, StringComparison.OrdinalIgnoreCase) Then
                If StatutoryCategories.Contains(cat) Then Return Nothing
                Return "D|" & cat & "|" & code
            End If
            Return Nothing      ' EMPLOYER: galing sa header
        End Function

        Public Shared Function QtyKey(amountKey As String) As String
            Return "Q:" & amountKey
        End Function

        Private Shared Function EarningRank(category As String) As Integer
            Select Case category
                Case ResultCategory.Basic : Return 0
                Case ResultCategory.Overtime : Return 1
                Case ResultCategory.Holiday : Return 2
                Case ResultCategory.Compensation : Return 3
                Case ResultCategory.Bonus : Return 4
                Case Else : Return 5
            End Select
        End Function

        ''' <summary>Allowance line = Compensation na naka-check ang "Allowance (Payslip)" (parehong patakaran ng Payslip).</summary>
        Public Shared Function IsAllowance(ln As PayrollResultLineModel, allowanceCodes As HashSet(Of String)) As Boolean
            Return allowanceCodes IsNot Nothing AndAlso
                   String.Equals(ln.LineType, ResultLineType.Earning, StringComparison.OrdinalIgnoreCase) AndAlso
                   String.Equals(ln.Category, ResultCategory.Compensation, StringComparison.OrdinalIgnoreCase) AndAlso
                   Not String.IsNullOrWhiteSpace(ln.Code) AndAlso allowanceCodes.Contains(ln.Code.Trim())
        End Function

        Public Shared Function Build(source As RegisterSource, options As RegisterOptions) As RegisterTable
            If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
            If options Is Nothing Then options = New RegisterOptions()

            Dim table As New RegisterTable With {
                .Cutoffs = source.Cutoffs.OrderBy(Function(c) c.CutoffStart).ThenBy(Function(c) c.CycleType).ToList(),
                .Company = If(source.Company, New ReportCompanyInfo()),
                .Options = options
            }

            Dim cutoffById = source.Cutoffs.GroupBy(Function(c) c.CutoffID).ToDictionary(Function(g) g.Key, Function(g) g.First())
            Dim empById = source.Employees.GroupBy(Function(e) e.RecordId).ToDictionary(Function(g) g.Key, Function(g) g.First())
            ' Allowance na hindi isasama: tinatanggal na rito para walang column, walang Detail line at wala sa check
            Dim allowanceCodes = If(source.AllowanceCodes, New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))
            Dim excludedByResult As New Dictionary(Of Integer, Decimal)()
            Dim keptLines = source.Lines
            If Not options.IncludeAllowance Then
                keptLines = New List(Of PayrollResultLineModel)()
                For Each ln In source.Lines
                    If IsAllowance(ln, allowanceCodes) Then
                        Dim cur As Decimal
                        excludedByResult.TryGetValue(ln.ResultId, cur)
                        excludedByResult(ln.ResultId) = cur + ln.Amount
                    Else
                        keptLines.Add(ln)
                    End If
                Next
            End If

            Dim linesByResult = keptLines.GroupBy(Function(l) l.ResultId).ToDictionary(Function(g) g.Key, Function(g) g.OrderBy(Function(x) x.SeqNo).ToList())

            ' ---------- 1. Dynamic columns (mga code na may laman lang) ----------
            Dim dyn As New Dictionary(Of String, DynamicCol)(StringComparer.Ordinal)
            For Each ln In keptLines
                Dim key = LineKey(ln)
                If key Is Nothing Then Continue For
                Dim col As DynamicCol = Nothing
                If Not dyn.TryGetValue(key, col) Then
                    col = New DynamicCol With {
                        .Key = key,
                        .LineType = ln.LineType.ToUpperInvariant(),
                        .Category = If(ln.Category, "").Trim().ToUpperInvariant(),
                        .Code = If(ln.Code, "").Trim(),
                        .Caption = If(String.IsNullOrWhiteSpace(ln.Description), If(ln.Code, ""), ln.Description.Trim()),
                        .Unit = If(ln.Unit, "").Trim(),
                        .MinSeq = ln.SeqNo}
                    dyn.Add(key, col)
                Else
                    col.MinSeq = Math.Min(col.MinSeq, ln.SeqNo)
                    If String.IsNullOrWhiteSpace(col.Unit) AndAlso Not String.IsNullOrWhiteSpace(ln.Unit) Then col.Unit = ln.Unit.Trim()
                End If
                ' Qty column: may saysay lang kapag may unit (Hours/Days/Minutes) at hindi loan
                If col.Category <> ResultCategory.Loan AndAlso Not String.IsNullOrWhiteSpace(ln.Unit) AndAlso ln.Qty <> 0D Then col.HasQty = True
            Next

            ' Parehong caption sa dalawang code: idagdag ang code para hindi malito
            For Each grp In dyn.Values.GroupBy(Function(d) d.Caption, StringComparer.OrdinalIgnoreCase).Where(Function(g) g.Count() > 1)
                For Each d In grp
                    If Not String.IsNullOrWhiteSpace(d.Code) Then d.Caption = $"{d.Caption} ({d.Code})"
                Next
            Next

            Dim earnings = dyn.Values.Where(Function(d) d.LineType = ResultLineType.Earning).
                OrderBy(Function(d) EarningRank(d.Category)).ThenBy(Function(d) d.MinSeq).ThenBy(Function(d) d.Code).ToList()
            Dim loans = dyn.Values.Where(Function(d) d.LineType = ResultLineType.Deduction AndAlso d.Category = ResultCategory.Loan).
                OrderBy(Function(d) d.Caption).ToList()
            Dim deductions = dyn.Values.Where(Function(d) d.LineType = ResultLineType.Deduction AndAlso d.Category <> ResultCategory.Loan).
                OrderBy(Function(d) d.MinSeq).ThenBy(Function(d) d.Code).ToList()

            Dim cols = table.Columns
            For Each d In earnings
                AddDynamic(cols, d, RegisterSection.Earning, options.ShowQuantities)
            Next
            cols.Add(Fixed(KeyGross, "GROSS PAY", RegisterSection.Total))
            cols.Add(Fixed(KeySss, "SSS", RegisterSection.Statutory))
            cols.Add(Fixed(KeyPhilHealth, "PhilHealth", RegisterSection.Statutory))
            cols.Add(Fixed(KeyPagIbig, "Pag-IBIG", RegisterSection.Statutory))
            cols.Add(Fixed(KeyTax, "W/Tax", RegisterSection.Statutory))
            For Each d In loans
                AddDynamic(cols, d, RegisterSection.Loan, False)
            Next
            For Each d In deductions
                AddDynamic(cols, d, RegisterSection.Deduction, options.ShowQuantities)
            Next
            cols.Add(Fixed(KeyTotalDeduction, "TOTAL DEDUCTIONS", RegisterSection.Total))
            cols.Add(Fixed(KeyNet, "NET PAY", RegisterSection.Total))
            If options.ShowEmployerShare Then
                cols.Add(Fixed(KeySssER, "SSS ER", RegisterSection.Employer))
                cols.Add(Fixed(KeyMpfER, "MPF ER", RegisterSection.Employer))
                cols.Add(Fixed(KeyEcc, "ECC", RegisterSection.Employer))
                cols.Add(Fixed(KeyPhilHealthER, "PhilHealth ER", RegisterSection.Employer))
                cols.Add(Fixed(KeyPagIbigER, "Pag-IBIG ER", RegisterSection.Employer))
                cols.Add(Fixed(KeyTotalER, "TOTAL ER", RegisterSection.Employer))
            End If

            ' ---------- 2. Rows ----------
            For Each h In source.Headers
                Dim c As CutoffModel = Nothing
                cutoffById.TryGetValue(h.CutoffID, c)
                Dim e As ReportEmployeeInfo = Nothing
                empById.TryGetValue(h.RecordId, e)

                Dim row As New RegisterRow With {
                    .CutoffID = h.CutoffID,
                    .CutoffLabel = If(c Is Nothing, h.CutoffLabel, If(String.IsNullOrWhiteSpace(c.CutoffLabel), c.DisplayLabel, c.CutoffLabel)),
                    .RecordId = h.RecordId,
                    .EmployeeNo = h.EmployeeNo,
                    .EmployeeName = h.EmployeeName,
                    .DepartmentName = If(e?.DepartmentName, ""),
                    .BranchName = If(e?.BranchName, ""),
                    .PositionName = If(e?.PositionName, ""),
                    .PayCycle = h.PayCycle,
                    .IsMinimumWage = h.IsMinimumWage,
                    .WarningText = If(h.HasWarnings, h.WarningText, Nothing)}

                Dim lines As List(Of PayrollResultLineModel) = Nothing
                If Not linesByResult.TryGetValue(h.ResultId, lines) Then lines = New List(Of PayrollResultLineModel)()

                Dim sumEarn As Decimal = 0D, sumDed As Decimal = 0D
                For Each ln In lines
                    If String.Equals(ln.LineType, ResultLineType.Earning, StringComparison.OrdinalIgnoreCase) Then sumEarn += ln.Amount
                    If String.Equals(ln.LineType, ResultLineType.Deduction, StringComparison.OrdinalIgnoreCase) Then sumDed += ln.Amount
                    Dim key = LineKey(ln)
                    If key Is Nothing Then Continue For
                    AddTo(row.Values, key, ln.Amount)
                    If ln.Qty <> 0D AndAlso Not String.IsNullOrWhiteSpace(ln.Unit) Then AddTo(row.Values, QtyKey(key), ln.Qty)
                Next

                Dim excluded As Decimal = 0D
                excludedByResult.TryGetValue(h.ResultId, excluded)
                table.ExcludedAllowance += excluded

                row.Values(KeyGross) = h.GrossPay - excluded
                row.Values(KeySss) = h.SSSEE + h.SSSMPFEE
                row.Values(KeyPhilHealth) = h.PhilHealthEE
                row.Values(KeyPagIbig) = h.PagIbigEE
                row.Values(KeyTax) = h.WithholdingTax
                row.Values(KeyTotalDeduction) = h.TotalDeduction
                row.Values(KeyNet) = h.NetPay - excluded
                If options.ShowEmployerShare Then
                    row.Values(KeySssER) = h.SSSER
                    row.Values(KeyMpfER) = h.SSSMPFER
                    row.Values(KeyEcc) = h.ECC
                    row.Values(KeyPhilHealthER) = h.PhilHealthER
                    row.Values(KeyPagIbigER) = h.PagIbigER
                    row.Values(KeyTotalER) = h.SSSER + h.SSSMPFER + h.ECC + h.PhilHealthER + h.PagIbigER
                End If

                ' Check laban sa header: ibalik ang allowance na tinanggal para tugma pa rin sa naka-save na Gross
                row.CheckText = CheckRow(h, sumEarn + excluded, sumDed, lines.Count + If(excluded <> 0D, 1, 0))
                row.GroupText = GroupTextOf(row, c, options.GroupBy)
                table.Rows.Add(row)

                ' Detail sheet
                Dim payDate = If(c Is Nothing, Date.MinValue, If(c.PayDate.HasValue, c.PayDate.Value, c.CutoffEnd).Date)
                For Each ln In lines
                    table.Lines.Add(New RegisterDetailLine With {
                        .CutoffLabel = row.CutoffLabel, .PayDate = payDate,
                        .EmployeeNo = row.EmployeeNo, .EmployeeName = row.EmployeeName, .DepartmentName = row.DepartmentName,
                        .LineType = ln.LineType, .Category = ln.Category, .Code = ln.Code, .Description = ln.Description,
                        .Qty = ln.Qty, .Unit = ln.Unit, .RateUsed = ln.RateUsed, .Amount = ln.Amount, .Remark = ln.Remark})
                Next
            Next

            ' ---------- 3. Ayos: grupo, pangalan, cutoff ----------
            Dim cutoffOrder = table.Cutoffs.Select(Function(x, i) New With {x.CutoffID, i}).ToDictionary(Function(a) a.CutoffID, Function(a) a.i)
            table.Rows = table.Rows.
                OrderBy(Function(r) If(options.GroupBy = RegisterGroupBy.Cutoff, OrderOf(cutoffOrder, r.CutoffID), 0)).
                ThenBy(Function(r) r.GroupText, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) r.EmployeeName, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) r.EmployeeNo).
                ThenBy(Function(r) OrderOf(cutoffOrder, r.CutoffID)).ToList()
            For i = 0 To table.Rows.Count - 1
                table.Rows(i).No = i + 1
            Next
            table.Lines = table.Lines.OrderBy(Function(l) l.EmployeeName, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(l) l.PayDate).ThenBy(Function(l) l.CutoffLabel).ToList()

            Return table
        End Function

        Private Shared Function OrderOf(map As Dictionary(Of Integer, Integer), id As Integer) As Integer
            Dim i As Integer
            Return If(map.TryGetValue(id, i), i, Integer.MaxValue)
        End Function

        ''' <summary>Dapat tugma ang mga linya at ang header. Blangko = OK.</summary>
        Public Shared Function CheckRow(h As PayrollResultModel, sumEarnings As Decimal, sumDeductions As Decimal, lineCount As Integer) As String
            If lineCount = 0 Then Return "No detail lines"
            Dim issues As New List(Of String)()
            If Math.Abs(sumEarnings - h.GrossPay) > Tolerance Then issues.Add($"Earnings {sumEarnings:N2} <> Gross {h.GrossPay:N2}")
            If Math.Abs(sumDeductions - h.TotalDeduction) > Tolerance Then issues.Add($"Deduction lines {sumDeductions:N2} <> Total {h.TotalDeduction:N2}")
            If Math.Abs(h.GrossPay - h.TotalDeduction - h.NetPay) > Tolerance Then issues.Add($"Gross - Deductions <> Net {h.NetPay:N2}")
            Return String.Join("; ", issues)
        End Function

        Public Shared Function GroupTextOf(row As RegisterRow, c As CutoffModel, groupBy As RegisterGroupBy) As String
            Select Case groupBy
                Case RegisterGroupBy.Department : Return Blank(row.DepartmentName, "(No department)")
                Case RegisterGroupBy.Branch : Return Blank(row.BranchName, "(No branch)")
                Case RegisterGroupBy.PayCycle : Return Blank(row.PayCycle, "(No pay cycle)")
                Case RegisterGroupBy.Cutoff : Return Blank(If(c?.DisplayLabel, row.CutoffLabel), "(No cutoff)")
                Case RegisterGroupBy.TaxStatus : Return TaxStatusText(row.IsMinimumWage)
                Case Else : Return ""
            End Select
        End Function

        ''' <summary>D15: grupo ng "Group by Taxable / MWE".</summary>
        Public Shared Function TaxStatusText(isMinimumWage As Boolean) As String
            Return If(isMinimumWage, "Minimum Wage Earner (MWE)", "Taxable")
        End Function

        Private Shared Function Blank(value As String, fallback As String) As String
            Return If(String.IsNullOrWhiteSpace(value), fallback, value.Trim())
        End Function

        Private Shared Sub AddTo(values As Dictionary(Of String, Decimal), key As String, amount As Decimal)
            Dim cur As Decimal
            values.TryGetValue(key, cur)
            values(key) = cur + amount
        End Sub

        Private Shared Function Fixed(key As String, caption As String, section As RegisterSection) As RegisterColumn
            Return New RegisterColumn With {.Key = key, .Caption = caption, .Section = section}
        End Function

        Private Shared Sub AddDynamic(cols As List(Of RegisterColumn), d As DynamicCol, section As RegisterSection, withQty As Boolean)
            If withQty AndAlso d.HasQty Then
                Dim unit = If(String.IsNullOrWhiteSpace(d.Unit), "Qty", d.Unit)
                cols.Add(New RegisterColumn With {
                    .Key = QtyKey(d.Key), .Caption = $"{d.Caption} ({unit})", .Section = section,
                    .IsQuantity = True, .Category = d.Category, .Code = d.Code})
            End If
            cols.Add(New RegisterColumn With {.Key = d.Key, .Caption = d.Caption, .Section = section, .Category = d.Category, .Code = d.Code})
        End Sub

    End Class

End Namespace
