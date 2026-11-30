' ============================================================
' Modules/MainMenu/Payroll/Models/PayrollInputImportModels.vb
' ============================================================
' Payroll Input Entry > Import (Excel). Isang file = isang cutoff.
' ============================================================
Imports System.Data

Namespace PayrollProcessing.Models

    Public Enum PayrollInputImportRowStatus
        Update
        NoChange
        [Error]
    End Enum

    ''' <summary>Isang employee row sa Excel file.</summary>
    Public Class PayrollInputImportRow
        Public Property RowNo As Integer
        Public Property EmployeeNo As String = ""
        Public Property EmployeeName As String = ""
        Public Property RecordId As Integer?

        ''' <summary>Code -> halaga sa file (Nothing = blangko). Para lang sa mga code column na nasa file.</summary>
        Public Property Values As New Dictionary(Of String, Decimal?)(StringComparer.OrdinalIgnoreCase)

        ''' <summary>Mga cell na hindi number (hal. "abc"), galing sa pagbasa ng file.</summary>
        Public Property ParseErrors As New List(Of String)

        Public Property Status As PayrollInputImportRowStatus = PayrollInputImportRowStatus.NoChange
        Public Property ChangeCount As Integer
        Public Property Messages As New List(Of String)

        Public ReadOnly Property StatusText As String
            Get
                Select Case Status
                    Case PayrollInputImportRowStatus.Error : Return "Error"
                    Case PayrollInputImportRowStatus.Update : Return "Update"
                    Case Else : Return "No change"
                End Select
            End Get
        End Property

        Public ReadOnly Property MessagesText As String
            Get
                Return String.Join("  |  ", Messages)
            End Get
        End Property
    End Class

    ''' <summary>Ang nabasa sa Excel (hindi pa na-validate).</summary>
    Public Class PayrollInputImportFile
        Public Property SheetName As String = ""
        ''' <summary>Galing sa "Cutoff ID" ng template. Nothing = lumang format / walang Cutoff ID.</summary>
        Public Property CutoffId As Integer?
        ''' <summary>Mga code column sa file, sa pagkakasunod sa file.</summary>
        Public Property Codes As New List(Of String)
        Public Property Rows As New List(Of PayrollInputImportRow)
        ''' <summary>Mga problema sa buong file (hal. dobleng code column).</summary>
        Public Property FileErrors As New List(Of String)
    End Class

    Public Class PayrollInputImportOptions
        ''' <summary>True = ang may laman lang ang ia-update (blangko/0 = huwag galawin ang kasalukuyang input).</summary>
        Public Property OnlyNonBlank As Boolean = False
        ''' <summary>True = ang 0 sa cell na may Fix Transaction = huwag ibigay ang Fix ngayong cutoff.</summary>
        Public Property ZeroSkipsFix As Boolean = False
    End Class

    Public Class PayrollInputImportPreview
        Public Property Rows As New List(Of PayrollInputImportRow)
        ''' <summary>Babala tungkol sa buong file (hindi kilalang code, BASIC na auto, atbp).</summary>
        Public Property Notes As New List(Of String)
        ''' <summary>Kapag may laman: hindi puwedeng i-import ang file (hal. ibang cutoff).</summary>
        Public Property BlockingError As String
        ''' <summary>Mga column ng grid na nasa file (ito ang ina-update).</summary>
        Public Property MatchedColumns As New List(Of PayrollInputColumnModel)
        ''' <summary>Lahat ng column ng cutoff (kailangan sa pag-save).</summary>
        Public Property AllColumns As New List(Of PayrollInputColumnModel)
        ''' <summary>Buong table ng cutoff (DB + mga pagbabago galing sa file) - ito ang ise-save.</summary>
        Public Property NewTable As DataTable
        ''' <summary>Mga nagbagong cell (PayrollInputSheet.HintKey).</summary>
        Public Property ChangedCells As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        ''' <summary>Ilang empleyado sa cutoff ang wala sa file (hindi gagalawin).</summary>
        Public Property NotInFileCount As Integer

        Public ReadOnly Property ErrorCount As Integer
            Get
                Return Rows.Where(Function(r) r.Status = PayrollInputImportRowStatus.Error).Count()
            End Get
        End Property

        Public ReadOnly Property UpdateCount As Integer
            Get
                Return Rows.Where(Function(r) r.Status = PayrollInputImportRowStatus.Update).Count()
            End Get
        End Property

        Public ReadOnly Property CanImport As Boolean
            Get
                Return String.IsNullOrEmpty(BlockingError) AndAlso ErrorCount = 0 AndAlso ChangedCells.Count > 0
            End Get
        End Property
    End Class

End Namespace
