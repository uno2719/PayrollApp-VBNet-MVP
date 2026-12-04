' File: GlobalShared/Models/ThirteenthMonthModels.vb
Namespace GlobalShared.Models

    ''' <summary>
    ''' Isang row ng 13th month Excel ni Accounting, pagkatapos itugma sa tblEmployee.
    ''' Hindi ito sine-save sa DB (manual pa ang 13th month ngayong taon) - pang-payslip at pang-email lang.
    ''' </summary>
    Public Class ThirteenthMonthRow
        Public Property Selected As Boolean

        ' ---- Galing sa Excel ----
        Public Property ExcelRowNo As Integer
        Public Property EmployeeNo As String
        Public Property ExcelName As String
        Public Property ThirteenthMonth As Decimal
        Public Property WithholdingTax As Decimal
        Public Property Lwop As Decimal
        Public Property ExcelNet As Decimal?

        ' ---- Galing sa DB (Nothing/0 kapag hindi nag-match) ----
        Public Property RecordId As Integer
        Public Property EmployeeName As String
        Public Property PositionName As String
        Public Property DepartmentName As String
        Public Property BranchName As String
        Public Property SSSNo As String
        Public Property PhilHealthNo As String
        Public Property PagIBIGNo As String
        Public Property TIN As String
        Public Property EmailAddress As String
        Public Property BirthDate As Date?

        ''' <summary>Huling pagpapadala para sa parehong taon (galing sa tbl13thMonthEmailLog).</summary>
        Public Property LastEmailDate As DateTime?
        Public Property LastEmailSuccess As Boolean?
        Public Property LastEmailError As String

        ''' <summary>Mga problema na pumipigil sa pagpapadala (blangko = OK).</summary>
        Public Property Problem As String

        ''' <summary>Net = 13th Month - LWOP - Withholding tax (sagot ni Accounting: option a).</summary>
        Public ReadOnly Property ComputedNet As Decimal
            Get
                Return Math.Round(ThirteenthMonth - Lwop - WithholdingTax, 2, MidpointRounding.AwayFromZero)
            End Get
        End Property

        Public ReadOnly Property IsMatched As Boolean
            Get
                Return RecordId > 0
            End Get
        End Property

        Public ReadOnly Property HasEmail As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(EmailAddress)
            End Get
        End Property

        Public ReadOnly Property IsOk As Boolean
            Get
                Return String.IsNullOrEmpty(Problem)
            End Get
        End Property

        Public ReadOnly Property StatusText As String
            Get
                If Not IsOk Then Return Problem
                If Not LastEmailDate.HasValue Then Return If(HasEmail, "Ready", "No email address")
                Dim stamp = LastEmailDate.Value.ToString("MMM d, yyyy h:mm tt")
                If LastEmailSuccess.GetValueOrDefault() Then Return "Sent " & stamp
                Return "Failed " & stamp & If(String.IsNullOrWhiteSpace(LastEmailError), "", ": " & LastEmailError)
            End Get
        End Property
    End Class

    ''' <summary>Detalye ng empleyado mula sa DB (hinahanap gamit ang EmployeeNo).</summary>
    Public Class ThirteenthMonthEmployeeInfo
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmployeeName As String
        Public Property PositionName As String
        Public Property DepartmentName As String
        Public Property BranchName As String
        Public Property SSSNo As String
        Public Property PhilHealthNo As String
        Public Property PagIBIGNo As String
        Public Property TIN As String
        Public Property EmailAddress As String
        Public Property BirthDate As Date?
        Public Property IsActive As Boolean
    End Class

    Public Class ThirteenthMonthLastEmail
        Public Property RecordId As Integer
        Public Property SentDate As DateTime
        Public Property IsSuccess As Boolean
        Public Property ErrorMessage As String
    End Class

    ''' <summary>Mga setting ng release (galing sa dialog).</summary>
    Public Class ThirteenthMonthOptions
        Public Property PayYear As Integer
        Public Property PayDate As Date
        Public Property ProtectPdf As Boolean = True
        Public Property SourceFile As String
        Public Property PrintedBy As String
        ''' <summary>False = "Printed [date]." lang, walang "by [user]".</summary>
        Public Property ShowPrintedBy As Boolean

        ''' <summary>True = "PRORATED 13TH MONTH PAY" sa title at "13th Month Pay (Prorated)" sa Earnings.</summary>
        Public Property Prorated As Boolean = True

        Public ReadOnly Property TitleText As String
            Get
                Return If(Prorated, "PRORATED 13TH MONTH PAY", "13TH MONTH PAY")
            End Get
        End Property

        Public ReadOnly Property EarningText As String
            Get
                Return If(Prorated, "13th Month Pay (Prorated)", "13th Month Pay")
            End Get
        End Property

        ''' <summary>Para sa email subject/body: "Prorated 13th Month Pay" o "13th Month Pay".</summary>
        Public ReadOnly Property NameText As String
            Get
                Return If(Prorated, "Prorated 13th Month Pay", "13th Month Pay")
            End Get
        End Property

        Public ReadOnly Property PeriodText As String
            Get
                Return "Year " & PayYear.ToString()
            End Get
        End Property
    End Class

    ''' <summary>Isang entry sa tbl13thMonthEmailLog (kasama ang amounts na ipinadala, pang-audit).</summary>
    Public Class ThirteenthMonthEmailLogEntry
        Public Property PayYear As Integer
        Public Property RecordId As Integer
        Public Property EmployeeNo As String
        Public Property EmailAddress As String
        Public Property ThirteenthMonth As Decimal
        Public Property Lwop As Decimal
        Public Property WithholdingTax As Decimal
        Public Property NetPay As Decimal
        Public Property PayDate As Date
        Public Property IsSuccess As Boolean
        Public Property ErrorMessage As String
        Public Property SourceFile As String
        Public Property SentBy As String
    End Class

End Namespace
