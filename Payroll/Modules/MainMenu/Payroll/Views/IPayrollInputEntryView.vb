Imports Payroll.GlobalShared.Models
Imports System.Data
Imports Payroll.PayrollProcessing.Models

Namespace PayrollProcessing.Views

    Public Interface IPayrollInputEntryView

        Sub DisplayCutoffs(cutoffs As List(Of CutoffModel))

        ''' <summary>Builds the grid's columns (core fixed + dynamic catalog-driven) and sets up the Column Chooser.</summary>
        Sub DisplayColumns(columns As List(Of PayrollInputColumnModel))

        Sub DisplayData(table As DataTable)

        ''' <summary>
        ''' Employee > Fix Transactions na papasok kapag blangko ang cell (key = PayrollInputSheet.HintKey). Tinatawag BAGO ang DisplayData:
        ''' ipinapakita bilang gray na hint, at kusang inilalabas ang column ng mga code na may Fix sa cutoff na ito.
        ''' </summary>
        Sub DisplayFixHints(hints As Dictionary(Of String, Decimal))

        ''' <summary>Mga empleyadong hindi naisama sa grid dahil kulang ang setup (walang laman = walang babala).</summary>
        Sub DisplayEligibilityWarnings(warnings As List(Of GlobalShared.Models.PayrollEligibilityWarning))

        ''' <summary>Reads whatever the user has typed/edited back out of the grid.</summary>
        Function GetEditedData() As DataTable

        Function GetSelectedCutoffId() As Integer?

        ''' <summary>Ipinapakita ang buod ng computation; True kung pumayag ang user na i-save.</summary>
        Function ConfirmProcess(summary As String) As Boolean

        ''' <summary>OK / Cancel (default ay Cancel). True kapag OK.</summary>
        Function AskConfirm(message As String, title As String) As Boolean

        Sub ShowMessage(message As String)
        Sub ShowError(message As String)

        ''' <summary>May binago sa grid na hindi pa naka-save.</summary>
        ReadOnly Property HasUnsavedChanges As Boolean

        ''' <summary>Tinatawag pagkatapos ma-save ang grid (Save / Process).</summary>
        Sub MarkSaved()

        ''' <summary>Mga code ng column na nakikita ngayon sa grid (para sa Export template).</summary>
        Function GetVisibleColumnCodes() As List(Of String)

        ''' <summary>Save dialog para sa Excel. Nothing kapag Cancel.</summary>
        Function PromptSaveExcelFile(defaultFileName As String) As String

        ''' <summary>Binubuksan ang Import form. True kapag may na-import (na-save na).</summary>
        Function ShowImportDialog(context As Services.PayrollInputImportContext) As Boolean

    End Interface

End Namespace