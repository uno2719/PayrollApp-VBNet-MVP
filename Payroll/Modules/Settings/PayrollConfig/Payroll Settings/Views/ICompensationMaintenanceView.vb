Imports Payroll.GlobalShared.Models

Namespace PayrollSettings.Views
    Public Interface ICompensationMaintenanceView

        ' Form fields
        Property Code As String
        Property Description As String
        Property TaxFlag As Boolean
        Property SSSFlag As Boolean
        Property PhilHealthFlag As Boolean
        Property PagIbigFlag As Boolean
        Property Component2316 As String
        Property DeminimisFlag As Boolean
        Property IsPayslipAllowance As Boolean
        Property CeilingAmount As Decimal
        Property Frequency As String
        Property IsActive As Boolean
        Property IsEssential As Boolean
        Property InputUnit As PayrollInputUnit
        ''' <summary>D22: multiplier ng employee rate (1 = 100%, 0.10 = 10%). Hindi ginagamit kapag Amount.</summary>
        Property Rate As Decimal

        ' Grid
        Sub BindList(items As List(Of CompensationModel))

        ' State/UX
        Sub SetFormMode(isEditable As Boolean, isNewRecord As Boolean)
        Sub ClearFields()
        Sub ShowMessage(message As String)
        Sub ShowError(message As String)

        ''' <summary>Tanong na Yes/No (hal. i-clear ang draft entries kapag pinalitan ang Input Unit).</summary>
        Function ConfirmUnitChange(message As String) As Boolean

    End Interface
End Namespace
