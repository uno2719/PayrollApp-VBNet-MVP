' File: Modules/MainMenu/Employee/Models/EmployeeImportModels.vb
' Bulk Import ng employees mula sa Excel (Employee_Import_Template.xlsx o ang C1Pay-style na file ni HR).
' Dito ang mga model lang: options, isang row ng file (raw + na-parse na models), at reference data galing DB.

Namespace Employee.Models

    Public Enum EmployeeImportMode
        ''' <summary>Default: kapag existing na ang Employee No, nilalaktawan (walang binabago).</summary>
        SkipExisting = 0
        ''' <summary>Ina-update ang existing (blangkong cell = hindi gagalawin; sinusunod pa rin ang Employment/Rate locks).</summary>
        UpdateExisting = 1
    End Enum

    Public Enum EmployeeImportRowStatus
        [New] = 0
        Update = 1
        Skip = 2
        [Error] = 3
    End Enum

    Public Class EmployeeImportOptions
        Public Property Mode As EmployeeImportMode = EmployeeImportMode.SkipExisting

        ''' <summary>Regular na walang Date Regularization: Date Joined + ganitong bilang ng buwan. Default 6.</summary>
        Public Property RegularizationMonths As Integer = 6
    End Class

    ''' <summary>Isang data row ng Excel file, pagkatapos i-parse at i-validate.</summary>
    Public Class EmployeeImportRow

        ''' <summary>Row number sa Excel (para madaling hanapin ng user).</summary>
        Public Property RowNo As Integer

        Public Property Status As EmployeeImportRowStatus = EmployeeImportRowStatus.New

        ''' <summary>RecordId ng existing employee (Update/Skip). 0 kapag bago.</summary>
        Public Property ExistingRecordId As Integer

        ''' <summary>Raw values: key = canonical header (hal. "Employee No"), value = text o Date/Decimal galing sa cell.</summary>
        Public Property Raw As New Dictionary(Of String, Object)(StringComparer.OrdinalIgnoreCase)

        Public ReadOnly Property Errors As New List(Of String)
        Public ReadOnly Property Warnings As New List(Of String)

        ' Na-parse na laman (RecordId = 0 hanggang ma-save)
        Public Property Personal As EmployeeModel
        Public Property Employment As EmployeeEmploymentModel
        Public Property Earnings As EmployeeEarningsModel
        Public Property Statutory As EmployeeStatutoryModel

        ''' <summary>Employee No ng superior; nire-resolve pagkatapos ma-insert lahat (pwedeng kasama rin sa file).</summary>
        Public Property SuperiorEmployeeNo As String

        ''' <summary>Mga cell na may laman (canonical header). Sa Update mode, ang blangkong cell ay hindi gagalawin.</summary>
        Public Property FilledColumns As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        ' ---- Para sa preview grid ----
        Public ReadOnly Property StatusText As String
            Get
                Select Case Status
                    Case EmployeeImportRowStatus.New : Return "New"
                    Case EmployeeImportRowStatus.Update : Return "Update"
                    Case EmployeeImportRowStatus.Skip : Return "Skip"
                    Case Else : Return "Error"
                End Select
            End Get
        End Property

        Public ReadOnly Property EmployeeNo As String
            Get
                Return If(Personal?.EmployeeNo, String.Empty)
            End Get
        End Property

        Public ReadOnly Property FullName As String
            Get
                If Personal Is Nothing Then Return String.Empty
                Return $"{Personal.LastName}, {Personal.FirstName} {Personal.MiddleName}".Trim().Trim(","c).Trim()
            End Get
        End Property

        Public ReadOnly Property EmploymentTypeText As String
            Get
                Return If(Employment?.EmployeeStatus, String.Empty)
            End Get
        End Property

        Public ReadOnly Property PayCycleText As String
            Get
                Return If(Earnings?.PayCycle, String.Empty)
            End Get
        End Property

        Public ReadOnly Property DateJoined As Date?
            Get
                Return Employment?.DateJoined
            End Get
        End Property

        Public ReadOnly Property DateRegularization As Date?
            Get
                Return Employment?.DateRegularization
            End Get
        End Property

        ''' <summary>Lahat ng errors at warnings sa isang linya (Errors muna).</summary>
        Public ReadOnly Property Messages As String
            Get
                Dim parts As New List(Of String)
                parts.AddRange(Errors)
                parts.AddRange(Warnings)
                Return String.Join(" | ", parts)
            End Get
        End Property

    End Class

    ''' <summary>Isang Id/Code/Name galing sa Settings lookup table (Branch, Department, Bank, atbp.).</summary>
    Public Class ImportLookupItem
        Public Property Id As Integer
        Public Property Code As String
        Public Property Name As String
    End Class

    ''' <summary>Existing na employee sa DB (kasama ang deleted) para sa Skip/Update.</summary>
    Public Class ImportExistingEmployee
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property IsDeleted As Boolean
        Public Property IsActive As Boolean
    End Class

    ''' <summary>Lahat ng kailangan galing DB para ma-validate ang file nang hindi paulit-ulit nagqu-query.</summary>
    Public Class EmployeeImportReferenceData

        ''' <summary>Key = table name sa LookupTableRegistry (hal. "tblBranch").</summary>
        Public Property Lookups As New Dictionary(Of String, List(Of ImportLookupItem))(StringComparer.OrdinalIgnoreCase)

        ''' <summary>Active pay cycles at ang Rate Basis nila (0 = Basic Salary, 1 = Daily Rate).</summary>
        Public Property ActivePayCycles As New Dictionary(Of String, Byte)(StringComparer.OrdinalIgnoreCase)

        ''' <summary>Key = Employee No (trimmed).</summary>
        Public Property Existing As New Dictionary(Of String, ImportExistingEmployee)(StringComparer.OrdinalIgnoreCase)

        Public Property ContractMonths As Integer = 3
    End Class

    Public Class EmployeeImportResult
        Public Property Inserted As Integer
        Public Property Updated As Integer
        Public Property Skipped As Integer
    End Class

End Namespace
