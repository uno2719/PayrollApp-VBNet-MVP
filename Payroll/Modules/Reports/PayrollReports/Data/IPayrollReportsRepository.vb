Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Data

    ''' <summary>Read-only na pinagkukunan ng Payroll Register at Remittance Summary (snapshot sa tblPayrollResult / Line).</summary>
    Public Interface IPayrollReportsRepository

        ''' <summary>Mga cutoff na Processed o Posted na may results (pinakabago ang una).</summary>
        Function GetCutoffsWithResultsAsync() As Task(Of List(Of CutoffModel))

        ''' <summary>Mga Draft na cutoff (para sa babala ng Remittance: "not processed").</summary>
        Function GetDraftCutoffsAsync() As Task(Of List(Of CutoffModel))

        Function LoadRegisterSourceAsync(cutoffIds As IList(Of Integer)) As Task(Of RegisterSource)

        Function LoadRemittanceSourceAsync(month As RemittanceMonthModel) As Task(Of RemittanceSource)

    End Interface

End Namespace
