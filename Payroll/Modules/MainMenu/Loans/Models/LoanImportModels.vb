' ============================================================
' Modules/MainMenu/Loans/Models/LoanImportModels.vb
' ============================================================
' D16: Loan Import (Excel). Mga modelong ginagamit ng preview, validation at pag-save.
' ============================================================
Imports System.ComponentModel
Imports Payroll.GlobalShared.Models

Namespace Loans.Models

    Public Enum LoanImportStatus
        Ready = 0
        ''' <summary>Pwedeng i-import pero may dapat tingnan.</summary>
        Warning = 1
        ''' <summary>May Active na loan na pareho (kapag naka-check ang "Skip").</summary>
        Skip = 2
        [Error] = 3
    End Enum

    ''' <summary>Isang row ng Excel file, kasama ang resulta ng validation.</summary>
    Public Class LoanImportRow

        ' --- Mula sa Excel ---
        Public Property RowNo As Integer
        Public Property EmployeeNo As String
        Public Property Description As String
        ''' <summary>Laman ng optional na "Loan Code" column (mas sinusunod kaysa sa mapping).</summary>
        Public Property LoanCodeText As String
        Public Property Balance As Decimal?
        Public Property Term As Integer?
        Public Property Deduction As Decimal?
        Public Property FrequencyText As String

        ' --- Resulta ng validation ---
        Public Property EmployeeName As String
        Public Property LoanCode As String
        Public Property Frequency As String
        Public Property Installments As Integer
        Public Property LastAmount As Decimal?
        Public Property FirstDate As Date?
        Public Property LastDate As Date?
        Public Property Status As LoanImportStatus
        Public Property Messages As String

        Public ReadOnly Property StatusText As String
            Get
                Return Status.ToString()
            End Get
        End Property

        ' --- Hindi ipinapakita sa grid ---
        <Browsable(False)> Public Property RecordId As Integer
        ''' <summary>Mga cell na hindi mabasa bilang numero (hal. "#REF!").</summary>
        <Browsable(False)> Public Property ReadErrors As New List(Of String)
        <Browsable(False)> Public Property Loan As EmployeeLoanModel
        <Browsable(False)> Public Property Schedule As List(Of EmployeeLoanScheduleModel)

        <Browsable(False)>
        Public ReadOnly Property WillImport As Boolean
            Get
                Return Status = LoanImportStatus.Ready OrElse Status = LoanImportStatus.Warning
            End Get
        End Property

    End Class

    ''' <summary>Isang Description sa Excel -> Loan Code, kasama ang control totals ng grupong iyon.</summary>
    Public Class LoanImportMapping
        Public Property Description As String
        Public Property LoanCode As String
        Public Property Loans As Integer
        Public Property Balance As Decimal
        Public Property Deduction As Decimal
    End Class

    Public Class LoanImportReadResult
        Public Property SheetName As String
        Public Property Rows As New List(Of LoanImportRow)
        ''' <summary>Mga row na walang Employee No at Description (hal. TOTAL row) - hindi ini-import.</summary>
        Public Property IgnoredRows As New List(Of Integer)
    End Class

    Public Class LoanImportOptions
        Public Property StartDate As Date
        Public Property SkipExisting As Boolean
        Public Property Today As Date = Date.Today
        ''' <summary>Description -> Loan Code.</summary>
        Public Property Mapping As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Class

    Public Class LoanImportEmployee
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property FullName As String
        Public Property IsActive As Boolean
        Public Property IsDeleted As Boolean
        Public Property PayrollFlag As Boolean
        Public Property PayCycle As String
    End Class

    Public Class LoanImportExistingLoan
        Public Property LoanId As Integer
        Public Property EmployeeRecordId As Integer
        Public Property LoanCode As String
        Public Property Status As String
    End Class

    Public Class LoanImportCutoff
        Public Property CycleType As String
        Public Property CutoffLabel As String
        Public Property CutoffStart As Date
        Public Property CutoffEnd As Date
        Public Property PayDate As Date
        ''' <summary>Regular na payday (LoanDueRules); Nothing = ang PayDate.</summary>
        Public Property RegularPayDate As Date?
        Public Property Status As CutoffStatus

        Public ReadOnly Property LoanDueDate As Date
            Get
                Return If(RegularPayDate, PayDate).Date
            End Get
        End Property
    End Class

    ''' <summary>Kasalukuyang laman ng database na kailangan ng validation.</summary>
    Public Class LoanImportReference
        Public Property Employees As New List(Of LoanImportEmployee)
        Public Property LoanCodes As New List(Of LoanModel)
        Public Property ExistingLoans As New List(Of LoanImportExistingLoan)
        ''' <summary>Mga cutoff na Processed, Posted o Closed (may PayDate).</summary>
        Public Property Cutoffs As New List(Of LoanImportCutoff)
    End Class

    ''' <summary>Control totals ng mga row na mai-import.</summary>
    Public Class LoanImportTotals
        Public Property Loans As Integer
        Public Property Employees As Integer
        Public Property Balance As Decimal
        Public Property Deduction As Decimal
        ''' <summary>Balance = kaltas x bilang ng hulog.</summary>
        Public Property ExactCount As Integer
        Public Property SmallerLastCount As Integer
    End Class

End Namespace
