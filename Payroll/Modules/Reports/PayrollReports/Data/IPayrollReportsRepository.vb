Imports Payroll.GlobalShared.Models

Namespace PayrollReports.Data

    ''' <summary>Read-only na pinagkukunan ng Payroll Register at Remittance Summary (snapshot sa tblPayrollResult / Line).</summary>
    Public Interface IPayrollReportsRepository

        ''' <summary>Mga cutoff na Processed o Posted na may results (pinakabago ang una).</summary>
        Function GetCutoffsWithResultsAsync() As Task(Of List(Of CutoffModel))

        ''' <summary>Mga Draft na cutoff (para sa babala ng Remittance: "not processed").</summary>
        Function GetDraftCutoffsAsync() As Task(Of List(Of CutoffModel))

        Function LoadRegisterSourceAsync(cutoffIds As IList(Of Integer)) As Task(Of RegisterSource)

        ''' <summary>D18: previous = naunang pay month (para sa Variance); Nothing = walang ikukumpara.</summary>
        Function LoadRemittanceSourceAsync(month As RemittanceMonthModel, previous As RemittanceMonthModel) As Task(Of RemittanceSource)

        ''' <summary>D15: results + lines ng lahat ng cutoff ng mga pay month (Withholding Tax on Compensation).</summary>
        Function LoadWithholdingTaxSourceAsync(months As IList(Of RemittanceMonthModel)) As Task(Of WithholdingTaxSource)

        ''' <summary>D18: Alphalist (1604-C) ng isang taon: results ng mga pay month + 13th month + employment details + Yearly tax table.</summary>
        Function LoadAlphalistSourceAsync(year As Integer, months As IList(Of RemittanceMonthModel)) As Task(Of AlphalistSource)

    End Interface

End Namespace
