' ============================================================
' Modules/MainMenu/Loans/Services/IEmployeeLoanService.vb
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace Loans.Services

    Public Interface IEmployeeLoanService

        Function GetByEmployeeAsync(employeeRecordId As Integer, statusFilter As String) _
            As Task(Of List(Of EmployeeLoanModel))

        Function GetDetailAsync(loanId As Integer) As Task(Of EmployeeLoanDetailModel)

        ''' <summary>
        ''' Purong kalkulasyon - WALANG database. Tinatawag ito ng View
        ''' habang nagta-type si user para live ang preview ng Interest,
        ''' Total Loan Amount, at Amortization.
        '''
        ''' Binabago nito ang mismong object na ipinasa mo.
        ''' </summary>
        Function Compute(item As EmployeeLoanModel) As LoanComputationResult

        ''' <summary>
        ''' Gumagawa ng listahan ng hulugan base sa nakuwentang loan.
        ''' Public ito (hindi Private) para magamit ng Details preview
        ''' bago pa man i-save.
        ''' </summary>
        Function GenerateSchedule(item As EmployeeLoanModel) As List(Of EmployeeLoanScheduleModel)

        Function SaveAsync(item As EmployeeLoanModel, userName As String) As Task(Of LoanSaveResult)
        Function DeleteAsync(loanId As Integer, userName As String) As Task(Of LoanSaveResult)

        Function ToggleActiveStatusAsync(loanId As Integer, userName As String) As Task(Of LoanSaveResult)

        ' Opening payments: mga hulog na nabayaran na sa C1Pay bago ginamit ang app na ito.
        Function MarkOpeningPaidAsync(loanId As Integer, upToInstallmentNo As Integer, userName As String) _
            As Task(Of LoanSaveResult)

        Function UndoOpeningPaidAsync(loanId As Integer, userName As String) As Task(Of LoanSaveResult)

        ' Offset (renewal ng parehong LoanCode): mga Active na lumang loan na pwedeng i-offset ng bagong loan.
        Function GetOffsetCandidatesAsync(employeeRecordId As Integer, loanCode As String, excludeLoanId As Integer) _
            As Task(Of List(Of LoanOffsetCandidate))

        ' Ibalik ang offset na ginawa ng bagong loan (Admin + password ang check sa View).
        Function UndoOffsetAsync(newLoanId As Integer, userName As String) As Task(Of LoanSaveResult)

        ''' <summary>D17: mga hulog na nasa Processed (hindi pa Posted) na cutoff - hindi pwedeng galawin.</summary>
        Function GetLockedScheduleIdsAsync(loanId As Integer) As Task(Of List(Of Integer))

        ''' <summary>D17: palitan ang kaltas/frequency ng mga hindi pa bayad na hulog.</summary>
        Function ChangeDeductionAsync(loanId As Integer, request As Models.LoanChangeRequest, userName As String) As Task(Of LoanSaveResult)

        Function RecordPaymentAsync(scheduleId As Integer, loanId As Integer,
                                    amountPaid As Decimal, paidDate As Date,
                                    payrollRefNo As String, userName As String) As Task(Of LoanSaveResult)

    End Interface


    Public Class LoanSaveResult
        Public Property Success As Boolean
        Public Property ErrorMessage As String
        Public Property NewStatus As String

        ' Impormasyon para sa user (hal. "7 installments marked as paid").
        Public Property Message As String
        Public Property AffectedCount As Integer
    End Class

    ''' <summary>
    ''' Iba ito sa LoanSaveResult: ang Compute ay pwedeng "may mali sa
    ''' input" nang hindi naman ibig sabihing hindi na dapat ipakita ang
    ''' resulta. Halimbawa: 0 pa ang Terms habang nagta-type pa lang si
    ''' user - hindi iyon error na dapat may message box, pero hindi rin
    ''' pwedeng mag-divide by zero.
    ''' </summary>
    Public Class LoanComputationResult
        Public Property IsComplete As Boolean
        Public Property Warning As String
    End Class

End Namespace