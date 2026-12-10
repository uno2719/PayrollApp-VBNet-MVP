Imports System.Net
Imports System.Net.Mail
Imports System.Threading
Imports Payroll.EmailSettings.Services
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.Payslips.Data

Namespace Payslips.Services

    ''' <summary>
    ''' 13th month payslip mula sa Excel ni Accounting. Ginagamit ang PAREHONG design (rptPayslip) at PAREHONG
    ''' PDF password rule ng karaniwang payslip; ang pinagkaiba lang: galing sa Excel ang amounts, hindi sa cutoff.
    ''' Net = 13th Month - LWOP - Withholding tax.
    ''' </summary>
    Public Class ThirteenthMonthPayslipService

        Private Const NetTolerance As Decimal = 0.01D

        Private ReadOnly _repo As ThirteenthMonthRepository
        Private ReadOnly _emailSettings As IEmailSettingsService
        Private ReadOnly _payslipService As IPayslipService

        Public Sub New(repo As ThirteenthMonthRepository, emailSettings As IEmailSettingsService, payslipService As IPayslipService)
            _repo = repo
            _emailSettings = emailSettings
            _payslipService = payslipService
        End Sub

        ' =============================================
        ' LOAD: basahin ang Excel + itugma sa tblEmployee
        ' =============================================

        Public Async Function LoadAsync(filePath As String, payYear As Integer) As Task(Of ThirteenthMonthExcel.ReadResult)
            Dim res = Await Task.Run(Function() ThirteenthMonthExcel.Read(filePath))
            Await MatchAsync(res.Rows, payYear)
            Return res
        End Function

        ''' <summary>Itinutugma ang mga row sa tblEmployee (galing sa Excel, o sa Posted na release ng Reports > 13th Month Pay).</summary>
        Public Async Function MatchAsync(rows As IList(Of ThirteenthMonthRow), payYear As Integer) As Task
            Dim employees = Await _repo.GetEmployeesAsync()

            ' Exact (case-insensitive) muna; kapag wala, walang leading zeros (hal. "00123" vs "123").
            Dim exact As New Dictionary(Of String, ThirteenthMonthEmployeeInfo)(StringComparer.OrdinalIgnoreCase)
            Dim loose As New Dictionary(Of String, ThirteenthMonthEmployeeInfo)(StringComparer.OrdinalIgnoreCase)
            For Each e In employees
                Dim no = If(e.EmployeeNo, "").Trim()
                If no.Length = 0 Then Continue For
                If Not exact.ContainsKey(no) Then exact(no) = e
                Dim lz = StripZeros(no)
                If Not loose.ContainsKey(lz) Then loose(lz) = e
            Next

            Dim seen As New Dictionary(Of Integer, Integer)()   ' RecordId -> unang Excel row
            For Each row In rows
                Dim info As ThirteenthMonthEmployeeInfo = Nothing
                If Not exact.TryGetValue(row.EmployeeNo, info) Then loose.TryGetValue(StripZeros(row.EmployeeNo), info)

                If info Is Nothing Then
                    AddProblem(row, "Employee No. not found")
                    Continue For
                End If

                row.RecordId = info.RecordId
                row.EmployeeName = info.EmployeeName
                row.PositionName = info.PositionName
                row.DepartmentName = info.DepartmentName
                row.BranchName = info.BranchName
                row.SSSNo = info.SSSNo
                row.PhilHealthNo = info.PhilHealthNo
                row.PagIBIGNo = info.PagIBIGNo
                row.TIN = info.TIN
                row.EmailAddress = info.EmailAddress
                row.BirthDate = info.BirthDate

                If seen.ContainsKey(info.RecordId) Then
                    AddProblem(row, $"Duplicate employee (also on Excel row {seen(info.RecordId)})")
                Else
                    seen(info.RecordId) = row.ExcelRowNo
                End If

                If row.ExcelNet.HasValue AndAlso Math.Abs(row.ExcelNet.Value - row.ComputedNet) > NetTolerance Then
                    AddProblem(row, $"Net mismatch: Excel {row.ExcelNet.Value:N2} vs 13th - LWOP - Tax = {row.ComputedNet:N2}")
                End If
                If row.ComputedNet <= 0D Then AddProblem(row, "Net is zero or negative")
            Next

            Await ApplyEmailStatusAsync(rows, payYear)

            ' Default na naka-check: OK, may email, at hindi pa naipadala nang matagumpay ngayong taon.
            For Each row In rows
                row.Selected = row.IsOk AndAlso row.HasEmail AndAlso Not row.LastEmailSuccess.GetValueOrDefault()
            Next
        End Function

        Public Async Function ApplyEmailStatusAsync(rows As IList(Of ThirteenthMonthRow), payYear As Integer) As Task
            Dim last = (Await _repo.GetLastEmailsAsync(payYear)).ToDictionary(Function(x) x.RecordId)
            For Each row In rows
                Dim hit As ThirteenthMonthLastEmail = Nothing
                If row.IsMatched AndAlso last.TryGetValue(row.RecordId, hit) Then
                    row.LastEmailDate = hit.SentDate
                    row.LastEmailSuccess = hit.IsSuccess
                    row.LastEmailError = hit.ErrorMessage
                Else
                    row.LastEmailDate = Nothing
                    row.LastEmailSuccess = Nothing
                    row.LastEmailError = Nothing
                End If
            Next
        End Function

        ' =============================================
        ' TEMPLATE: Excel na may Employee No. + Full Name ng lahat ng Active na empleyado
        ' =============================================

        ''' <summary>Ibinabalik kung ilang empleyado ang nailagay sa template.</summary>
        Public Async Function CreateTemplateAsync(filePath As String, payYear As Integer) As Task(Of Integer)
            Dim employees = (Await _repo.GetEmployeesAsync()).
                Where(Function(e) e.IsActive).
                OrderBy(Function(e) e.EmployeeName).ThenBy(Function(e) e.EmployeeNo).ToList()
            Await Task.Run(Sub() ThirteenthMonthExcel.WriteTemplate(filePath, employees, payYear))
            Return employees.Count
        End Function

        ' =============================================
        ' BUILD: PayslipBatch para sa rptPayslip
        ' =============================================

        Public Async Function BuildBatchAsync(rows As IList(Of ThirteenthMonthRow), options As ThirteenthMonthOptions) As Task(Of PayslipBatch)
            Dim company = Await _repo.GetCompanyAsync()
            Dim batch As New PayslipBatch With {
                .Company = company,
                .IsDraft = False,
                .Title = options.TitleText
            }

            For Each row In rows.Where(Function(r) r.IsMatched).OrderBy(Function(r) r.EmployeeName).ThenBy(Function(r) r.EmployeeNo)
                batch.Documents.Add(BuildOne(row, company, options))
            Next
            Return batch
        End Function

        Private Shared Function BuildOne(row As ThirteenthMonthRow, company As PayslipCompanyInfo, options As ThirteenthMonthOptions) As PayslipDocument
            Dim doc As New PayslipDocument With {
                .CutoffID = 0,
                .RecordId = row.RecordId,
                .IsDraft = False,
                .CompanyName = company?.CompanyName,
                .CompanyAddress = JoinNonBlank("  |  ", company?.AddressText, company?.ContactText),
                .EmployeeNo = row.EmployeeNo,
                .EmployeeName = row.EmployeeName,
                .Designation = Dash(row.PositionName),
                .Department = Dash(row.DepartmentName),
                .Branch = Dash(row.BranchName),
                .SSSNo = Dash(row.SSSNo),
                .PhilHealthNo = Dash(row.PhilHealthNo),
                .PagIBIGNo = Dash(row.PagIBIGNo),
                .TIN = Dash(row.TIN),
                .PayPeriod = options.PeriodText,
                .PayDate = options.PayDate.Date,
                .PayDateText = options.PayDate.ToString("MMM d, yyyy"),
                .PayCycle = options.NameText,
                .RefNo = "13M-" & options.PayYear.ToString(),
                .EmailAddress = row.EmailAddress,
                .BirthDate = row.BirthDate
            }

            Dim left As New List(Of PayslipPairRow)()
            Dim right As New List(Of (Text As String, Amount As Decimal))()
            If row.Lwop <> 0D Then right.Add(("Leave without pay (LWOP)", row.Lwop))
            If row.WithholdingTax <> 0D Then right.Add(("Withholding tax", row.WithholdingTax))

            doc.GrossPay = row.ThirteenthMonth
            doc.TotalDeduction = row.Lwop + row.WithholdingTax
            doc.NetPay = row.ComputedNet

            Dim bodyCount = Math.Max(PayslipDocumentBuilder.MinBodyRows, Math.Max(1, right.Count))
            For i = 0 To bodyCount - 1
                Dim pr As New PayslipPairRow With {.LeftKind = PayslipCellKind.Blank, .RightKind = PayslipCellKind.Blank}
                If i = 0 Then
                    pr.LeftText = options.EarningText
                    pr.LeftAmount = row.ThirteenthMonth
                    pr.LeftKind = PayslipCellKind.Line
                End If
                If i < right.Count Then
                    pr.RightText = right(i).Text
                    pr.RightAmount = right(i).Amount
                    pr.RightKind = PayslipCellKind.Line
                End If
                doc.Rows.Add(pr)
            Next
            doc.Rows.Add(New PayslipPairRow With {
                .LeftText = "Gross pay", .LeftAmount = doc.GrossPay, .LeftKind = PayslipCellKind.Total,
                .RightText = "Total deductions", .RightAmount = doc.TotalDeduction, .RightKind = PayslipCellKind.Total})
            doc.Rows.Add(New PayslipPairRow With {
                .LeftKind = PayslipCellKind.Outside,
                .RightText = "Net pay", .RightAmount = doc.NetPay, .RightKind = PayslipCellKind.Net})

            doc.Footer.Add(New PayslipFooterRow With {
                .ShowYtd = False,
                .PrintedText = "System-generated 13th month pay slip. Printed " & DateTime.Now.ToString("MMM d, yyyy h:mm tt") &
                               If(Not options.ShowPrintedBy OrElse String.IsNullOrWhiteSpace(options.PrintedBy), "", " by " & options.PrintedBy) & ".",
                .AllowanceNote = "",
                .ShowReceivedBy = False
            })

            Return doc
        End Function

        ' =============================================
        ' EMAIL
        ' =============================================

        Public Function CheckEmailReadyAsync() As Task(Of String)
            Return _payslipService.CheckEmailReadyAsync()
        End Function

        Public Shared Function FileNameFor(doc As PayslipDocument, payYear As Integer) As String
            Dim name = SharedFileStorage.SanitizeFileName(If(doc.EmployeeName, "").Replace(",", "").Replace(" ", ""))
            Dim no = SharedFileStorage.SanitizeFileName(If(doc.EmployeeNo, doc.RecordId.ToString()))
            Return $"13thMonth_{payYear}_{no}_{name}.pdf"
        End Function

        ''' <summary>Isa-isang padala. rowsById = para makuha ang amounts na ilo-log.</summary>
        Public Async Function SendEmailsAsync(batch As PayslipBatch, rowsById As Dictionary(Of Integer, ThirteenthMonthRow),
                                              options As ThirteenthMonthOptions, userName As String,
                                              progress As IProgress(Of PayslipEmailProgress), ct As CancellationToken) As Task(Of List(Of PayslipEmailResult))
            Dim results As New List(Of PayslipEmailResult)()
            Dim notReady = Await CheckEmailReadyAsync()
            If notReady IsNot Nothing Then Throw New InvalidOperationException(notReady)

            Dim settings = Await _emailSettings.GetAsync()
            Dim password = _emailSettings.GetDecryptedPassword(settings)
            Dim senderName = If(String.IsNullOrWhiteSpace(batch.Company?.CompanyName), "Payroll", batch.Company.CompanyName.Trim())
            Dim sender As New MailAddress(settings.SmtpUsername.Trim(), senderName)

            Dim total = batch.Documents.Count
            Dim done = 0

            Using client As New SmtpClient(settings.SmtpHost, settings.SmtpPort)
                client.EnableSsl = settings.UseSsl
                client.Credentials = New NetworkCredential(settings.SmtpUsername, password)

                For Each doc In batch.Documents
                    If ct.IsCancellationRequested Then Exit For
                    progress?.Report(New PayslipEmailProgress With {.Done = done, .Total = total, .CurrentName = doc.EmployeeName})

                    Dim r As New PayslipEmailResult With {
                        .RecordId = doc.RecordId, .EmployeeName = doc.EmployeeName, .EmailAddress = If(doc.EmailAddress, "").Trim()}

                    If Not IsValidEmail(r.EmailAddress) Then
                        r.Success = False
                        r.Message = If(String.IsNullOrWhiteSpace(r.EmailAddress), "No email address (Employee > Personal Info).",
                                       "Invalid email address: " & r.EmailAddress)
                    Else
                        Try
                            Dim pdfPassword = If(options.ProtectPdf, PayslipPdf.PasswordFor(doc), Nothing)
                            Dim pdf = Await Task.Run(Function() PayslipPdf.ExportOne(batch, doc, pdfPassword))

                            Using ms As New IO.MemoryStream(pdf)
                                Using msg As New MailMessage()
                                    msg.From = sender
                                    msg.To.Add(New MailAddress(r.EmailAddress, doc.EmployeeName))
                                    msg.Subject = $"{options.NameText} - {options.PeriodText} (Pay date {doc.PayDateText})"
                                    msg.Body = BuildBody(doc, options, senderName)
                                    msg.IsBodyHtml = False
                                    msg.Attachments.Add(New Attachment(ms, FileNameFor(doc, options.PayYear), "application/pdf"))
                                    Await client.SendMailAsync(msg)
                                End Using
                            End Using

                            r.Success = True
                            r.Message = "Sent"
                        Catch ex As SmtpException
                            r.Success = False
                            r.Message = "SMTP error: " & ex.Message
                        Catch ex As Exception
                            r.Success = False
                            r.Message = ex.Message
                        End Try

                        Try
                            Dim src As ThirteenthMonthRow = Nothing
                            rowsById.TryGetValue(doc.RecordId, src)
                            Await _repo.InsertEmailLogAsync(New ThirteenthMonthEmailLogEntry With {
                                .PayYear = options.PayYear, .RecordId = doc.RecordId, .EmployeeNo = doc.EmployeeNo,
                                .EmailAddress = r.EmailAddress,
                                .ThirteenthMonth = If(src Is Nothing, doc.GrossPay, src.ThirteenthMonth),
                                .Lwop = If(src Is Nothing, 0D, src.Lwop),
                                .WithholdingTax = If(src Is Nothing, 0D, src.WithholdingTax),
                                .NetPay = doc.NetPay, .PayDate = doc.PayDate,
                                .IsSuccess = r.Success, .ErrorMessage = If(r.Success, Nothing, r.Message),
                                .SourceFile = options.SourceFile, .SentBy = userName})
                        Catch ex As Exception
                            r.Message &= " (log not saved: " & ex.Message & ")"
                        End Try
                    End If

                    results.Add(r)
                    done += 1
                    progress?.Report(New PayslipEmailProgress With {.Done = done, .Total = total, .CurrentName = doc.EmployeeName})
                Next
            End Using

            Return results
        End Function

        Private Shared Function BuildBody(doc As PayslipDocument, options As ThirteenthMonthOptions, companyName As String) As String
            Dim nl = Environment.NewLine
            Dim sb As New System.Text.StringBuilder()
            sb.Append("Hi ").Append(doc.EmployeeName).Append(",").Append(nl).Append(nl)
            sb.Append("Attached is your ").Append(options.NameText.ToLowerInvariant()).Append(" slip for ").Append(options.PeriodText).
               Append(" (pay date ").Append(doc.PayDateText).Append(").").Append(nl)
            If options.ProtectPdf Then
                sb.Append(nl).Append("The PDF is password-protected. To open it, use ").Append(PayslipPdf.PasswordHintFor(doc)).Append(".").Append(nl)
            End If
            sb.Append(nl).Append("For questions about your ").Append(options.NameText.ToLowerInvariant()).Append(", please contact HR / Accounting.").Append(nl)
            sb.Append("This is a system-generated email. Please do not reply.").Append(nl).Append(nl)
            sb.Append(companyName)
            Return sb.ToString()
        End Function

        ' =============================================
        ' Helpers
        ' =============================================

        Private Shared Sub AddProblem(row As ThirteenthMonthRow, text As String)
            row.Problem = If(String.IsNullOrEmpty(row.Problem), text, row.Problem & "; " & text)
        End Sub

        Private Shared Function StripZeros(value As String) As String
            Dim s = If(value, "").Trim().TrimStart("0"c)
            Return If(s.Length = 0, "0", s)
        End Function

        Private Shared Function Dash(value As String) As String
            Return If(String.IsNullOrWhiteSpace(value), "-", value.Trim())
        End Function

        Private Shared Function JoinNonBlank(separator As String, ParamArray parts As String()) As String
            Return String.Join(separator, parts.Where(Function(p) Not String.IsNullOrWhiteSpace(p)).Select(Function(p) p.Trim()))
        End Function

        Private Shared Function IsValidEmail(value As String) As Boolean
            If String.IsNullOrWhiteSpace(value) Then Return False
            Try
                Dim a As New MailAddress(value.Trim())
                Return String.Equals(a.Address, value.Trim(), StringComparison.OrdinalIgnoreCase)
            Catch
                Return False
            End Try
        End Function

    End Class

End Namespace
