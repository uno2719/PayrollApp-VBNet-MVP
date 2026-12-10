' ============================================================
' Modules/MainMenu/Loans/Services/LoanChangeRules.vb
' ============================================================
' D17: rules ng Change deduction. PURE LOGIC - may LoanChangeTests.
'
' Ang prinsipyo: HINDI nagbabago ang kabuuang utang. Ang natitirang hulog lang (hindi pa bayad) ang hinahati nang iba.
'   UntilPaid : bagong halaga/frequency mula sa payday hanggang matapos. Mas malaki = mas maagang matatapos.
'   OneTime   : iba ang kaltas sa isang payday. Ang sobra ay ibinabawas sa HULING mga hulog; ang kulang ay idinadagdag sa dulo.
' Hindi ginagalaw: bayad na, partly paid, at ang nasa Processed (hindi pa Posted) na cutoff.
' ============================================================
Imports System.Globalization
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.Loans.Models

Namespace Loans.Services

    Public NotInheritable Class LoanChangeRules

        Private Sub New()
        End Sub

        Private Const MaxInstallments As Integer = 600

        Public Shared Function Build(loan As EmployeeLoanModel, schedule As IEnumerable(Of EmployeeLoanScheduleModel),
                                     lockedIds As ICollection(Of Integer), request As LoanChangeRequest, today As Date) As LoanChangePlan

            If Not LoanStatus.IsToggleable(loan.Status) Then Return Fail($"This loan is already {loan.Status}.")

            ' Sa Diminishing, ang interes ay nakadepende sa balanse kada hulog, kaya mag-iiba ang kabuuang utang.
            If loan.InterestRate > 0D AndAlso String.Equals(loan.InterestMethod, LoanInterestMethod.Diminishing, StringComparison.OrdinalIgnoreCase) Then
                Return Fail("Not available for loans with diminishing interest, because the interest would also change.")
            End If

            Dim all = schedule.ToList()
            Dim unpaid = all.Where(Function(s) Not s.IsPaid).ToList()
            Dim locked = unpaid.Where(Function(s) s.AmountPaid > 0D OrElse lockedIds.Contains(s.Id)).ToList()
            Dim fromDate = request.EffectiveDate.Date

            If locked.Count > 0 Then
                Dim lastLocked = locked.Max(Function(s) s.ScheduledDate.Date)
                If fromDate <= lastLocked Then
                    Return Fail($"The {Fmt(lastLocked)} deduction is already in a Processed cutoff (or partly paid). Choose a later payday.")
                End If
            End If

            Dim moveOverdue = request.MoveOverdue AndAlso request.Mode = LoanChangeMode.UntilPaid
            Dim replaced = unpaid.Where(Function(s) Not locked.Contains(s) AndAlso
                                                    (s.ScheduledDate.Date >= fromDate OrElse (moveOverdue AndAlso s.ScheduledDate.Date < today.Date))).
                                  OrderBy(Function(s) s.ScheduledDate).ThenBy(Function(s) s.InstallmentNo).ToList()
            If replaced.Count = 0 Then Return Fail($"There are no unpaid deductions on or after {Fmt(fromDate)}.")

            Dim total = replaced.Sum(Function(s) s.AmountDue)
            Dim amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero)

            ' --- Petsa at halaga ng mga bagong hulog ---
            Dim newRows As List(Of EmployeeLoanScheduleModel)
            Dim problem As String = Nothing
            If request.Mode = LoanChangeMode.OneTime Then
                newRows = OneTimeRows(loan, replaced, total, amount, fromDate, problem)
            Else
                newRows = UntilPaidRows(total, amount, fromDate, request.Frequency, problem)
            End If
            If problem IsNot Nothing Then Return Fail(problem)

            If newRows.Count = replaced.Count Then
                Dim same = True
                For i = 0 To newRows.Count - 1
                    If newRows(i).ScheduledDate <> replaced(i).ScheduledDate.Date OrElse newRows(i).AmountDue <> replaced(i).AmountDue Then same = False
                Next
                If same Then Return Fail("Nothing will change: this is already the current deduction.")
            End If

            SplitInterest(newRows, total, replaced.Sum(Function(s) s.InterestDue))

            ' Bantay: hindi dapat magbago ang utang.
            If newRows.Sum(Function(s) s.AmountDue) <> total Then Return Fail("The new installments do not add up to the remaining balance.")

            Dim removedIds = New HashSet(Of Integer)(replaced.Select(Function(s) s.Id))
            Dim kept = all.Where(Function(s) Not removedIds.Contains(s.Id)).ToList()
            Dim nextNo = kept.Select(Function(s) s.InstallmentNo).DefaultIfEmpty(0).Max() + 1
            For Each r In newRows
                r.InstallmentNo = nextNo
                nextNo += 1
            Next

            Dim plan As New LoanChangePlan With {
                .Success = True,
                .RemoveIds = removedIds.ToList(),
                .NewRows = newRows,
                .Total = total,
                .OldCount = replaced.Count,
                .OldLastDate = replaced.Max(Function(s) s.ScheduledDate.Date),
                .NewLastDate = newRows.Max(Function(s) s.ScheduledDate),
                .OverdueLeft = kept.Where(Function(s) Not s.IsPaid AndAlso s.ScheduledDate.Date < today.Date).Count(),
                .Terms = kept.Count + newRows.Count,
                .Frequency = loan.Frequency,
                .AmortizationMethod = loan.AmortizationMethod,
                .AmortBasis = loan.AmortBasis,
                .TotalAmortization = loan.TotalAmortization,
                .PrincipalAmortization = loan.PrincipalAmortization,
                .InterestAmortization = loan.InterestAmortization
            }

            If request.Mode = LoanChangeMode.UntilPaid Then
                plan.Frequency = request.Frequency
                plan.AmortizationMethod = LoanAmortizationMethod.BasedOnAmort
                plan.AmortBasis = LoanAmortBasis.PerDeduction
                plan.TotalAmortization = amount
                plan.InterestAmortization = newRows(0).InterestDue
                plan.PrincipalAmortization = newRows(0).PrincipalDue
                plan.Summary = $"Deduction changed to {Num(amount)} ({request.Frequency}) starting {Fmt(newRows(0).ScheduledDate)}."
            ElseIf amount = 0D Then
                plan.Summary = $"No deduction on {Fmt(fromDate)} only."
            Else
                plan.Summary = $"Deduction on {Fmt(fromDate)} only changed to {Num(Math.Min(amount, total))}."
            End If

            plan.Remark = plan.Summary.TrimEnd("."c) & If(String.IsNullOrWhiteSpace(request.Reason), "", " - " & request.Reason.Trim())
            Return plan
        End Function

        Private Shared Function UntilPaidRows(total As Decimal, amount As Decimal, fromDate As Date, frequency As String,
                                              ByRef problem As String) As List(Of EmployeeLoanScheduleModel)
            Dim rows As New List(Of EmployeeLoanScheduleModel)
            If amount <= 0D Then
                problem = "The deduction must be greater than zero."
                Return rows
            End If
            If Not LoanFrequency.All.Contains(frequency) Then
                problem = "Choose a frequency."
                Return rows
            End If
            If Math.Ceiling(total / amount) > MaxInstallments Then
                problem = $"The deduction is too small: it needs more than {MaxInstallments} paydays."
                Return rows
            End If

            Dim dates = EmployeeLoanService.BuildDeductionDates(fromDate, frequency, CInt(Math.Ceiling(total / amount)))
            Dim remaining = total
            For Each payday In dates
                Dim due = Math.Min(amount, remaining)
                rows.Add(New EmployeeLoanScheduleModel With {.ScheduledDate = payday, .AmountDue = due})
                remaining -= due
            Next
            Return rows
        End Function

        Private Shared Function OneTimeRows(loan As EmployeeLoanModel, replaced As List(Of EmployeeLoanScheduleModel), total As Decimal,
                                            amount As Decimal, fromDate As Date, ByRef problem As String) As List(Of EmployeeLoanScheduleModel)
            Dim rows As New List(Of EmployeeLoanScheduleModel)
            If amount < 0D Then
                problem = "The deduction can't be negative."
                Return rows
            End If
            If replaced(0).ScheduledDate.Date <> fromDate Then
                problem = $"This loan has no deduction on {Fmt(fromDate)}."
                Return rows
            End If

            Dim remaining = total
            For i = 0 To replaced.Count - 1
                Dim due = Math.Min(If(i = 0, amount, replaced(i).AmountDue), remaining)
                If due <= 0D Then Continue For
                rows.Add(New EmployeeLoanScheduleModel With {.ScheduledDate = replaced(i).ScheduledDate.Date, .AmountDue = due})
                remaining -= due
            Next

            ' Kulang ang ibinigay sa payday na iyon: idagdag sa dulo, kasinlaki ng regular na hulog.
            If remaining > 0D Then
                Dim regular = replaced.Max(Function(s) s.AmountDue)
                Dim lastDate = replaced.Last().ScheduledDate.Date
                Dim monthly = String.Equals(loan.Frequency, LoanFrequency.Monthly, StringComparison.OrdinalIgnoreCase)
                Dim startDate = If(monthly, lastDate.AddMonths(1), lastDate.AddDays(1))
                For Each payday In EmployeeLoanService.BuildDeductionDates(startDate, loan.Frequency, CInt(Math.Ceiling(remaining / regular)))
                    Dim due = Math.Min(regular, remaining)
                    rows.Add(New EmployeeLoanScheduleModel With {.ScheduledDate = payday, .AmountDue = due})
                    remaining -= due
                Next
            End If
            Return rows
        End Function

        ''' <summary>Hatiin ang interes ayon sa laki ng hulog (cumulative), kaya eksakto ang kabuuan ng principal at interes.</summary>
        Private Shared Sub SplitInterest(rows As List(Of EmployeeLoanScheduleModel), total As Decimal, interest As Decimal)
            Dim paid = 0D
            Dim paidInterest = 0D
            For Each r In rows
                paid += r.AmountDue
                Dim toDate = If(paid >= total, interest, Math.Round(interest * paid / total, 2, MidpointRounding.AwayFromZero))
                r.InterestDue = toDate - paidInterest
                r.PrincipalDue = r.AmountDue - r.InterestDue
                paidInterest = toDate
            Next
        End Sub

        ''' <summary>
        ''' Mga payday na pwedeng piliin. OneTime: mga naka-schedule na hulog lang. UntilPaid: kasama ang lahat ng 15 at
        ''' katapusan sa susunod na 12 buwan (para pwedeng lumipat ng Frequency).
        ''' </summary>
        Public Shared Function PaydayChoices(schedule As IEnumerable(Of EmployeeLoanScheduleModel), lockedIds As ICollection(Of Integer),
                                             mode As LoanChangeMode, today As Date) As List(Of Date)
            Dim all = schedule.ToList()
            Dim unpaid = all.Where(Function(s) Not s.IsPaid).ToList()
            Dim locked = unpaid.Where(Function(s) s.AmountPaid > 0D OrElse lockedIds.Contains(s.Id)).ToList()
            Dim open = unpaid.Where(Function(s) Not locked.Contains(s)).Select(Function(s) s.ScheduledDate.Date).ToList()

            ' Pagkatapos ng huling nakaltas/naka-lock, at hindi bago ang araw na ito.
            Dim minimum = today.Date
            Dim busy = all.Where(Function(s) (s.IsPaid AndAlso Not LoanPaymentRef.IsCredit(s.PayrollRefNo)) OrElse locked.Contains(s)).ToList()
            If busy.Count > 0 Then
                Dim after = busy.Max(Function(s) s.ScheduledDate.Date).AddDays(1)
                If after > minimum Then minimum = after
            End If

            Dim result As New List(Of Date)(open)
            If mode = LoanChangeMode.UntilPaid Then
                result.AddRange(EmployeeLoanService.BuildDeductionDates(minimum, LoanFrequency.EveryCycle, 24))
            End If
            Return result.Where(Function(d) d >= minimum).Distinct().OrderBy(Function(d) d).ToList()
        End Function

        Private Shared Function Fail(message As String) As LoanChangePlan
            Return New LoanChangePlan With {.Success = False, .ErrorMessage = message}
        End Function

        Private Shared Function Fmt(value As Date) As String
            Return value.ToString(AppConstants.DisplayDateFormat, CultureInfo.InvariantCulture)
        End Function

        Private Shared Function Num(value As Decimal) As String
            Return value.ToString("N2", CultureInfo.InvariantCulture)
        End Function

    End Class

End Namespace
