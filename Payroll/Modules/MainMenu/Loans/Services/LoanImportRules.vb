' ============================================================
' Modules/MainMenu/Loans/Services/LoanImportRules.vb
' ============================================================
' D16: lahat ng rules ng Loan Import. PURE LOGIC - walang database, walang UI, kaya nasusubok sa
' Payroll.Tests (LoanImportTests).
'
' Bawat row = isang BAGONG loan na ang Principal ay ang NATITIRANG balanse:
'   Interest 0, Straight Line, Based on Amort, Per Deduction; ang Start Date ay ang susunod na kaltas.
' ============================================================
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Models

Namespace Loans.Services

    Public NotInheritable Class LoanImportRules

        Private Sub New()
        End Sub

        ' ========================================================
        ' LOAN CODE
        ' ========================================================
        ' Panimulang hula lang: kapag may ganitong code sa Payroll Settings > Loan. Napapalitan sa mapping grid.
        Private Shared ReadOnly SuggestedCodes As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
            {"SSS Loan", "SSSLOAN"},
            {"SSS Calamity Loan", "SSSCAL"},
            {"SSS Emergency Loan", "SSSEMER"},
            {"PAG-IBIG Loan", "HDMFLOAN"},
            {"PAG-IBIG Calamity Loan", "HDMFCAL"},
            {"SSS Loan - Advances to Empl.", "SSSADV"},
            {"Pag-Ibig Loan - Advances to Empl.", "HDMFADV"},
            {"Chinabank Salary loan", "CBSLOAN"},
            {"Staff Loan - HMO", "SLHMO"},
            {"Staff Loan - Robinsons Magnolia", "SLROB"},
            {"Staff Loan - GM Ayala Mall May 2026", "SLAYALA"},
            {"Staff Loan - Variance", "SLVAR"},
            {"Staff Loan - Others", "SLOTH"}
        }

        ''' <summary>
        ''' Hulaan ang Loan Code ng isang Description: (1) parehong Description sa Settings, (2) suggested code na
        ''' nasa Settings, (3) mismong code ang nakasulat. Nothing kapag wala - ang user ang pipili sa mapping grid.
        ''' </summary>
        Public Shared Function GuessCode(description As String, codes As IEnumerable(Of LoanModel)) As String
            Dim text = Clean(description)
            If text.Length = 0 OrElse codes Is Nothing Then Return Nothing
            Dim active = codes.Where(Function(c) c.IsActive).ToList()

            Dim sameDescription = active.Where(Function(c) Same(Clean(c.Description), text)).ToList()
            If sameDescription.Count = 1 Then Return sameDescription(0).Code

            Dim suggested As String = Nothing
            If SuggestedCodes.TryGetValue(text, suggested) Then
                Dim bySuggested = active.FirstOrDefault(Function(c) Same(Clean(c.Code), suggested))
                If bySuggested IsNot Nothing Then Return bySuggested.Code
            End If

            Return active.FirstOrDefault(Function(c) Same(Clean(c.Code), text))?.Code
        End Function

        ''' <summary>Isang mapping row kada Description, kasama ang bilang at kabuuan. Ang walang sariling Loan Code lang.</summary>
        Public Shared Function BuildMappings(rows As IEnumerable(Of LoanImportRow), codes As IEnumerable(Of LoanModel),
                                             previous As IDictionary(Of String, String)) As List(Of LoanImportMapping)
            Dim result As New List(Of LoanImportMapping)

            For Each g In rows.Where(Function(r) Clean(r.LoanCodeText).Length = 0 AndAlso Clean(r.Description).Length > 0).
                               GroupBy(Function(r) Clean(r.Description), StringComparer.OrdinalIgnoreCase)

                Dim chosen As String = Nothing
                If previous IsNot Nothing Then previous.TryGetValue(g.Key, chosen)
                If Not IsActiveCode(chosen, codes) Then chosen = GuessCode(g.Key, codes)

                result.Add(New LoanImportMapping With {
                    .Description = g.Key,
                    .LoanCode = chosen,
                    .Loans = g.Count(),
                    .Balance = g.Sum(Function(r) Money(r.Balance)),
                    .Deduction = g.Sum(Function(r) Money(r.Deduction))})
            Next

            Return result.OrderBy(Function(m) m.Description, StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ' ========================================================
        ' FREQUENCY / PETSA
        ' ========================================================
        ''' <summary>"Both Cycle" (Excel ng Accounting) = Every Cycle. Nothing kapag hindi kilala.</summary>
        Public Shared Function ParseFrequency(text As String) As String
            Select Case Clean(text).ToUpperInvariant()
                Case "BOTH CYCLE", "BOTH CYCLES", "EVERY CYCLE" : Return LoanFrequency.EveryCycle
                Case "FIRST CYCLE ONLY", "FIRST CYCLE" : Return LoanFrequency.FirstCycleOnly
                Case "SECOND CYCLE ONLY", "SECOND CYCLE" : Return LoanFrequency.SecondCycleOnly
                Case "MONTHLY" : Return LoanFrequency.Monthly
                Case Else : Return Nothing
            End Select
        End Function

        ''' <summary>Susunod na payday (ika-15 o katapusan) mula sa petsa, kasama ang petsang iyon.</summary>
        Public Shared Function NextPayday(fromDate As Date) As Date
            If fromDate.Day <= 15 Then Return New Date(fromDate.Year, fromDate.Month, 15)
            Return New Date(fromDate.Year, fromDate.Month, Date.DaysInMonth(fromDate.Year, fromDate.Month))
        End Function

        ' ========================================================
        ' VALIDATE
        ' ========================================================
        Public Shared Sub Validate(rows As List(Of LoanImportRow), reference As LoanImportReference,
                                   options As LoanImportOptions, loanService As IEmployeeLoanService)

            Dim employees As New Dictionary(Of String, LoanImportEmployee)(StringComparer.OrdinalIgnoreCase)
            ' Kung may doble ang Employee No, ang hindi deleted ang mananaig (huling nailagay).
            For Each emp In reference.Employees.OrderBy(Function(x) If(x.IsDeleted, 0, 1))
                If Clean(emp.EmployeeNo).Length > 0 Then employees(Clean(emp.EmployeeNo)) = emp
            Next

            Dim seen As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)

            For Each row In rows
                ValidateRow(row, reference, options, loanService, employees, seen)
            Next
        End Sub

        Private Shared Sub ValidateRow(row As LoanImportRow, reference As LoanImportReference, options As LoanImportOptions,
                                       loanService As IEmployeeLoanService,
                                       employees As Dictionary(Of String, LoanImportEmployee),
                                       seen As Dictionary(Of String, Integer))

            Dim errors As New List(Of String)(row.ReadErrors)
            Dim warnings As New List(Of String)
            Dim skipReason As String = Nothing

            row.RecordId = 0 : row.EmployeeName = Nothing : row.LoanCode = Nothing : row.Frequency = Nothing
            row.Installments = 0 : row.LastAmount = Nothing : row.FirstDate = Nothing : row.LastDate = Nothing
            row.Loan = Nothing : row.Schedule = Nothing

            ' --- Empleyado ---
            Dim emp = FindEmployee(row.EmployeeNo, employees)
            If Clean(row.EmployeeNo).Length = 0 Then
                errors.Add("Employee No is blank.")
            ElseIf emp Is Nothing Then
                errors.Add($"Employee No {Clean(row.EmployeeNo)} is not in the Employee list.")
            ElseIf emp.IsDeleted Then
                errors.Add("Employee is deleted.")
            Else
                row.RecordId = emp.RecordId
                row.EmployeeName = emp.FullName
                If Not emp.IsActive Then warnings.Add("Employee is Inactive, so payroll will not deduct this.")
                If emp.IsActive AndAlso Not emp.PayrollFlag Then warnings.Add("'Include in payroll' is off for this employee.")
                If Clean(emp.PayCycle).Length = 0 Then warnings.Add("Employee has no Pay Cycle yet.")
            End If

            ' --- Loan Code ---
            row.LoanCode = ResolveCode(row, options)
            If Clean(row.LoanCode).Length = 0 Then
                errors.Add($"No Loan Code for '{Clean(row.Description)}'. Choose one in the mapping list.")
            ElseIf Not IsActiveCode(row.LoanCode, reference.LoanCodes) Then
                errors.Add($"Loan Code '{row.LoanCode}' is not an active code in Payroll Settings > Loan.")
            Else
                Dim wanted = Clean(row.LoanCode)
                row.LoanCode = reference.LoanCodes.First(Function(c) c.IsActive AndAlso Same(Clean(c.Code), wanted)).Code
            End If

            ' --- Halaga ---
            Dim balance = Money(row.Balance)
            Dim deduction = Money(row.Deduction)
            If row.Balance Is Nothing Then
                errors.Add("Loan Balance is blank.")
            ElseIf balance <= 0D Then
                errors.Add("Loan Balance must be greater than zero.")
            End If
            If row.Deduction Is Nothing Then
                errors.Add("Deduction per payday is blank.")
            ElseIf deduction <= 0D Then
                errors.Add("Deduction per payday must be greater than zero.")
            End If

            ' --- Frequency ---
            row.Frequency = ParseFrequency(row.FrequencyText)
            If row.Frequency Is Nothing Then
                errors.Add($"Frequency '{Clean(row.FrequencyText)}' is not recognized (Both Cycle / First Cycle Only / Second Cycle Only).")
            End If

            ' --- Doble ---
            If row.RecordId > 0 AndAlso Clean(row.LoanCode).Length > 0 Then
                Dim code = Clean(row.LoanCode)
                Dim key = row.RecordId.ToString() & "|" & code
                Dim firstRow As Integer
                If seen.TryGetValue(key, firstRow) Then
                    errors.Add($"Duplicate of row {firstRow} (same employee and Loan Code).")
                Else
                    seen(key) = row.RowNo
                End If

                Dim sameLoans = reference.ExistingLoans.Where(Function(l) l.EmployeeRecordId = row.RecordId AndAlso
                                                                          Same(Clean(l.LoanCode), code)).ToList()
                Dim activeLoan = sameLoans.FirstOrDefault(Function(l) LoanStatus.IsDeductible(l.Status))
                If activeLoan IsNot Nothing Then
                    skipReason = $"Already has an Active {row.LoanCode} loan (#{activeLoan.LoanId})."
                    If Not options.SkipExisting Then errors.Add(skipReason)
                ElseIf sameLoans.Any(Function(l) String.Equals(l.Status, LoanStatus.Inactive, StringComparison.OrdinalIgnoreCase)) Then
                    warnings.Add($"Has an Inactive {row.LoanCode} loan. Check that this is not the same loan.")
                End If
            End If

            ' Skip: hindi na kailangang kwentahin. Ang ibang error (hal. doble sa file) ay ipinapakita pa rin.
            If skipReason IsNot Nothing AndAlso options.SkipExisting AndAlso errors.Count = 0 Then
                row.Status = LoanImportStatus.Skip
                row.Messages = skipReason & " Not imported."
                Return
            End If

            ' --- Loan + schedule (parehong engine ng Loans screen) ---
            If errors.Count = 0 Then
                Dim loan = BuildLoan(row, balance, deduction, options)
                Dim computed = loanService.Compute(loan)

                If Not computed.IsComplete Then
                    errors.Add(If(computed.Warning, "Unable to compute the loan."))
                Else
                    Dim schedule = loanService.GenerateSchedule(loan)

                    ' Bantay: ang kabuuan ng hulog ay dapat EKSAKTONG kapareho ng balanse.
                    If schedule.Count = 0 OrElse schedule.Sum(Function(s) s.AmountDue) <> balance Then
                        errors.Add("The generated installments do not add up to the Loan Balance.")
                    Else
                        row.Loan = loan
                        row.Schedule = schedule
                        row.Installments = schedule.Count
                        row.FirstDate = schedule.First().ScheduledDate
                        row.LastDate = schedule.Last().ScheduledDate
                        row.LastAmount = schedule.Last().AmountDue

                        If row.Term.HasValue AndAlso row.Term.Value <> schedule.Count Then
                            warnings.Add($"Excel says {row.Term.Value} payday(s); the balance needs {schedule.Count}.")
                        End If

                        CheckFirstDate(row, emp, reference, options, errors, warnings)
                    End If
                End If
            End If

            If errors.Count > 0 Then
                row.Status = LoanImportStatus.Error
            ElseIf warnings.Count > 0 Then
                row.Status = LoanImportStatus.Warning
            Else
                row.Status = LoanImportStatus.Ready
            End If
            row.Messages = String.Join("  ", errors.Concat(warnings))
        End Sub

        ''' <summary>
        ''' Ang hulog na lampas na sa payday ay nagiging "overdue": hindi kinakaltas at hinaharang ang Post. Kaya error
        ''' kapag ang unang kaltas ay hindi lampas sa PayDate ng huling Posted/Closed na cutoff ng pay cycle niya.
        ''' </summary>
        Private Shared Sub CheckFirstDate(row As LoanImportRow, emp As LoanImportEmployee, reference As LoanImportReference,
                                          options As LoanImportOptions, errors As List(Of String), warnings As List(Of String))

            Dim cycle = PayCycleChoices.Normalize(emp.PayCycle)
            Dim mine = reference.Cutoffs.Where(Function(c) Same(PayCycleChoices.Normalize(c.CycleType), cycle)).ToList()

            Dim done = mine.Where(Function(c) (c.Status = CutoffStatus.Posted OrElse c.Status = CutoffStatus.Closed) AndAlso
                                              c.LoanDueDate >= row.FirstDate.Value).
                            OrderByDescending(Function(c) c.LoanDueDate).FirstOrDefault()
            If done IsNot Nothing Then
                errors.Add($"First deduction {Fmt(row.FirstDate.Value)} is too early: cutoff {done.CutoffLabel} (pay date {Fmt(done.PayDate)}) is already {done.Status}. Use a later date.")
                Return
            End If

            Dim processed = mine.FirstOrDefault(Function(c) c.Status = CutoffStatus.Processed AndAlso c.LoanDueDate >= row.FirstDate.Value)
            If processed IsNot Nothing Then
                warnings.Add($"Cutoff {processed.CutoffLabel} is already Processed. Process it again after the import.")
            ElseIf row.FirstDate.Value < options.Today.Date Then
                warnings.Add($"First deduction {Fmt(row.FirstDate.Value)} is in the past.")
            End If
        End Sub

        Private Shared Function BuildLoan(row As LoanImportRow, balance As Decimal, deduction As Decimal,
                                          options As LoanImportOptions) As EmployeeLoanModel
            Return New EmployeeLoanModel With {
                .EmployeeRecordId = row.RecordId,
                .LoanCode = row.LoanCode,
                .InputDate = options.Today.Date,
                .LoanStartDate = options.StartDate.Date,
                .Frequency = row.Frequency,
                .AmortizationMethod = LoanAmortizationMethod.BasedOnAmort,
                .InterestMethod = LoanInterestMethod.StraightLine,
                .InterestRate = 0D,
                .RatePeriod = LoanRatePeriod.PerPeriod,
                .AmortBasis = LoanAmortBasis.PerDeduction,
                .PrincipalAmount = balance,
                .TotalAmortization = deduction,
                .Status = LoanStatus.Active,
                .Remark = $"Imported remaining balance: {Clean(row.Description)} (Excel row {row.RowNo})"
            }
        End Function

        ' ========================================================
        ' TOTALS
        ' ========================================================
        Public Shared Function Totals(rows As IEnumerable(Of LoanImportRow)) As LoanImportTotals
            Dim list = rows.ToList()
            Dim result As New LoanImportTotals With {
                .Loans = list.Count,
                .Employees = list.Select(Function(r) Clean(r.EmployeeNo)).Where(Function(n) n.Length > 0).
                                  Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                .Balance = list.Sum(Function(r) Money(r.Balance)),
                .Deduction = list.Sum(Function(r) Money(r.Deduction))
            }
            For Each r In list.Where(Function(x) x.LastAmount.HasValue)
                If r.LastAmount.Value = Money(r.Deduction) Then
                    result.ExactCount += 1
                Else
                    result.SmallerLastCount += 1
                End If
            Next
            Return result
        End Function

        ' ========================================================
        ' HELPERS
        ' ========================================================
        ''' <summary>Trim + pinagsasama ang magkakasunod na space (kasama ang non-breaking space ng Excel).</summary>
        Public Shared Function Clean(text As String) As String
            If text Is Nothing Then Return String.Empty
            Return String.Join(" ", text.Replace(ChrW(160), " "c).Split(New Char() {" "c, ChrW(9), ChrW(10), ChrW(13)},
                                                                      StringSplitOptions.RemoveEmptyEntries))
        End Function

        ''' <summary>Eksaktong Employee No muna; kung numero at nawala ang leading zeros, subukan ang 6 digits.</summary>
        Private Shared Function FindEmployee(employeeNo As String, employees As Dictionary(Of String, LoanImportEmployee)) As LoanImportEmployee
            Dim key = Clean(employeeNo)
            Dim found As LoanImportEmployee = Nothing
            If key.Length = 0 Then Return Nothing
            If employees.TryGetValue(key, found) Then Return found
            If key.Length < 6 AndAlso key.All(Function(ch) Char.IsDigit(ch)) Then employees.TryGetValue(key.PadLeft(6, "0"c), found)
            Return found
        End Function

        Private Shared Function ResolveCode(row As LoanImportRow, options As LoanImportOptions) As String
            If Clean(row.LoanCodeText).Length > 0 Then Return Clean(row.LoanCodeText)
            Dim code As String = Nothing
            options.Mapping.TryGetValue(Clean(row.Description), code)
            Return code
        End Function

        Private Shared Function IsActiveCode(code As String, codes As IEnumerable(Of LoanModel)) As Boolean
            Dim text = Clean(code)
            If text.Length = 0 OrElse codes Is Nothing Then Return False
            Return codes.Any(Function(c) c.IsActive AndAlso Same(Clean(c.Code), text))
        End Function

        Private Shared Function Same(a As String, b As String) As Boolean
            Return String.Equals(a, b, StringComparison.OrdinalIgnoreCase)
        End Function

        ' Ang mga formula sa Excel ay may maliit na sobra (12345.600000000001), kaya 2 decimals lang.
        Private Shared Function Money(value As Decimal?) As Decimal
            Return Math.Round(If(value, 0D), 2, MidpointRounding.AwayFromZero)
        End Function

        Private Shared Function Fmt(value As Date) As String
            Return value.ToString(AppConstants.DisplayDateFormat, Globalization.CultureInfo.InvariantCulture)
        End Function

    End Class

End Namespace
