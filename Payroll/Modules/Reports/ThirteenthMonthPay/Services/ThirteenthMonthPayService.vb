Imports Payroll.GeneralSettings.Data
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Logging
Imports Payroll.GlobalShared.Models
Imports Payroll.IncomeTaxTable.Data
Imports Payroll.PayrollProcessing.Services
Imports Payroll.PayrollSettings.Data
Imports Payroll.Payslips.Services
Imports Payroll.ThirteenthMonthPay.Data

Namespace ThirteenthMonthPay.Services

    ''' <summary>Resulta ng Compare sa Excel ng Accounting.</summary>
    Public Class ThirteenthMonthCompareResult
        Public Property Matched As Integer
        Public Property NotInApp As New List(Of String)()
        Public Property NotInExcel As New List(Of String)()
    End Class

    ''' <summary>D14: 13th Month Pay. Ang computation ay nasa ThirteenthMonthRules (pure logic, may tests).</summary>
    Public Class ThirteenthMonthPayService

        Private ReadOnly _repo As ThirteenthMonthPayRepository
        Private ReadOnly _generalRepo As IGeneralSettingsRepository
        Private ReadOnly _payCycleRepo As IPayCycleRepository
        Private ReadOnly _taxRepo As IIncomeTaxTableRepository
        Private ReadOnly _payrollService As IPayrollProcessService

        Public Sub New(repo As ThirteenthMonthPayRepository, generalRepo As IGeneralSettingsRepository, payCycleRepo As IPayCycleRepository,
                       taxRepo As IIncomeTaxTableRepository, payrollService As IPayrollProcessService)
            _repo = repo
            _generalRepo = generalRepo
            _payCycleRepo = payCycleRepo
            _taxRepo = taxRepo
            _payrollService = payrollService
        End Sub

        ' =============================================
        ' SETTINGS / RELEASE
        ' =============================================

        Public Function GetSettingsAsync() As Task(Of ThirteenthMonthSettings)
            Return _repo.GetSettingsAsync()
        End Function

        Public Function GetBonusFlagsAsync() As Task(Of List(Of ThirteenthMonthBonusFlag))
            Return _repo.GetBonusFlagsAsync()
        End Function

        Public Async Function SaveSettingsAsync(s As ThirteenthMonthSettings, bonuses As List(Of ThirteenthMonthBonusFlag), userName As String) As Task
            Await _repo.SaveSettingsAsync(s, bonuses, userName)
            Dim codes = String.Join(", ", bonuses.Where(Function(b) b.CountsToCeiling).Select(Function(b) b.Code))
            Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Update, "13th Month Settings", "1",
                $"Min service {s.MinServiceMonths:0.##}, LWOP {s.DeductLwop}, late {s.DeductLate}, estimate from {s.EstimateCutoffs} cutoffs, bonus in ceiling: {codes}",
                userName:=userName)
        End Function

        Public Function GetReleasesAsync() As Task(Of List(Of ThirteenthMonthRelease))
            Return _repo.GetReleasesAsync()
        End Function

        ''' <summary>Bago o binago na release. Ibinabalik ang ReleaseId.</summary>
        Public Async Function SaveReleaseAsync(r As ThirteenthMonthRelease, userName As String) As Task(Of Integer)
            If r.ReleaseId = 0 Then
                Dim id = Await _repo.InsertReleaseAsync(r, userName)
                Await AuditTrail.WriteAsync(AuditModule.Payroll, AuditAction.Create, "13th Month", "#" & id, r.Title, userName:=userName)
                Return id
            End If
            Await _repo.UpdateReleaseAsync(r)
            Return r.ReleaseId
        End Function

        Public Async Function DeleteReleaseAsync(r As ThirteenthMonthRelease, userName As String) As Task
            Await _repo.DeleteReleaseAsync(r.ReleaseId)
            Await AuditTrail.WriteAsync(AuditModule.Payroll, AuditAction.Delete, "13th Month", "#" & r.ReleaseId, r.Title, userName:=userName)
        End Function

        ' =============================================
        ' COMPUTE / SAVE / POST
        ' =============================================

        ''' <summary>Kinukuwenta muli ang lahat ng empleyado (nananatili ang mga in-edit) at sine-save.</summary>
        Public Async Function ComputeAsync(r As ThirteenthMonthRelease, userName As String) As Task(Of List(Of ThirteenthMonthPayRow))
            If r.IsPosted Then Throw New InvalidOperationException("This release is already Posted.")
            Dim general = Await _generalRepo.GetAsync()
            If general Is Nothing OrElse general.BonusCeiling <= 0D Then
                Throw New InvalidOperationException("Set the Bonus Ceiling first (Settings > General), e.g. 90,000.")
            End If

            Dim settings = Await _repo.GetSettingsAsync()
            Dim src = Await _repo.LoadSourceAsync(r)
            Dim cycles = Await _payCycleRepo.GetAllAsync()
            For Each c In cycles.Where(Function(x) x.RateBasis = PayRateBasis.DailyRate)
                src.DailyCycles.Add(PayCycleChoices.Normalize(c.PayCycleType))
            Next
            src.TaxBrackets = Await LoadTaxBracketsAsync(r.PayDate)

            If settings.DeductLwop AndAlso String.IsNullOrWhiteSpace(src.LwopCode) Then
                Throw New InvalidOperationException("LWOP is deducted from the 13th month, but the Absent Code is not set (Settings > General > Code Mapping). " &
                                                    "Set it, or turn off ""Deduct LWOP"" in the 13th Month Settings.")
            End If

            r.Ceiling = general.BonusCeiling
            r.MinServiceMonths = settings.MinServiceMonths
            r.DeductLwop = settings.DeductLwop
            r.DeductLate = settings.DeductLate

            Dim rows = Await Task.Run(Function() ThirteenthMonthRules.Build(src, r, settings))
            Await _repo.SaveRowsAsync(r, rows, userName)
            Await AuditTrail.WriteAsync(AuditModule.Payroll, AuditAction.Process, "13th Month", "#" & r.ReleaseId,
                $"{r.Title}: computed {rows.Where(Function(x) x.IsIncluded).Count()} employee(s), net {rows.Sum(Function(x) x.NetPay):N2}", userName:=userName)
            Return rows
        End Function

        ''' <summary>Tax tables na umiiral sa Pay Date, kada pay cycle.</summary>
        Public Async Function LoadTaxBracketsAsync(payDate As Date) As Task(Of Dictionary(Of String, List(Of IncomeTaxBracketModel)))
            Dim result As New Dictionary(Of String, List(Of IncomeTaxBracketModel))(StringComparer.OrdinalIgnoreCase)
            For Each c In Await _payCycleRepo.GetAllAsync()
                Dim key = PayCycleChoices.Normalize(c.PayCycleType)
                Dim table = PayrollComputationRules.TaxTableNameFor(c.PayCycleType)
                If table Is Nothing OrElse result.ContainsKey(key) Then Continue For
                result(key) = EffectiveTableRules.RowsFor(Await _taxRepo.GetAllAsync(table), payDate)
            Next
            Return result
        End Function

        ''' <summary>Naka-save na rows. Ang Draft ay muling kinukuwenta (walang save) para lumabas ang mga babala.</summary>
        Public Async Function GetRowsAsync(r As ThirteenthMonthRelease, brackets As Dictionary(Of String, List(Of IncomeTaxBracketModel))) As Task(Of List(Of ThirteenthMonthPayRow))
            Dim rows = Await _repo.GetRowsAsync(r.ReleaseId)
            If Not r.IsPosted Then
                For Each row In rows
                    ThirteenthMonthRules.Compute(row, r, brackets)
                Next
            End If
            Return rows
        End Function

        Public Function SaveRowsAsync(r As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthPayRow), userName As String) As Task
            Return _repo.SaveRowsAsync(r, rows, userName)
        End Function

        ''' <summary>Mga humaharang sa Post (walang laman = pwede).</summary>
        Public Shared Function PostBlockers(r As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthPayRow)) As List(Of String)
            Dim list As New List(Of String)()
            If r.IsPosted Then list.Add("Already Posted.")
            Dim included = rows.Where(Function(x) x.IsIncluded).ToList()
            If included.Count = 0 Then list.Add("No employees are included. Click Compute first.")
            Dim bad = included.Where(Function(x) x.NetPay <= 0D).ToList()
            If bad.Count > 0 Then
                list.Add($"{bad.Count} included employee(s) have no net pay: " & String.Join("; ", bad.Take(5).Select(Function(x) x.EmployeeName)) &
                         If(bad.Count > 5, "; ...", "") & ". Uncheck Include or fix them.")
            End If
            Return list
        End Function

        Public Async Function PostAsync(r As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthPayRow), userName As String) As Task
            Dim blockers = PostBlockers(r, rows)
            If blockers.Count > 0 Then Throw New InvalidOperationException(String.Join(Environment.NewLine, blockers))
            Await _repo.PostAsync(r.ReleaseId, userName)
            Await AuditTrail.WriteAsync(AuditModule.Payroll, AuditAction.Post, "13th Month", "#" & r.ReleaseId,
                $"{r.Title}: posted {rows.Where(Function(x) x.IsIncluded).Count()} employee(s), net {rows.Sum(Function(x) x.NetPay):N2}", userName:=userName)
        End Function

        ' =============================================
        ' BANK FILE (parehong format ng payroll)
        ' =============================================

        Public Async Function BuildExportPlanAsync(r As ThirteenthMonthRelease, kind As String) As Task(Of PayrollExportPlan)
            Dim payouts = Await _repo.GetPayoutsAsync(r.ReleaseId)
            Dim pseudo As New CutoffModel With {.CutoffID = 0, .CutoffLabel = "13thMonth " & r.PayYear, .CycleType = "13thMonth",
                                                .CutoffStart = r.PayDate, .CutoffEnd = r.PayDate, .PayDate = r.PayDate}
            Return PayrollExportBuilder.BuildPlan(kind, New List(Of CutoffModel) From {pseudo}, payouts)
        End Function

        Public Function GetBdoDirectNamingAsync() As Task(Of BdoDirectNaming)
            Return _payrollService.GetBdoDirectNamingAsync()
        End Function

        Public Async Function WriteExportAsync(r As ThirteenthMonthRelease, plan As PayrollExportPlan, filePath As String, userName As String) As Task
            Await Task.Run(Sub()
                               Select Case plan.Kind
                                   Case ExportFormat.BdoConverter
                                       PayrollExportBuilder.WriteBdoConverter(filePath, plan.Rows)
                                   Case ExportFormat.BdoDirect
                                       PayrollExportBuilder.WriteBdoDirect(filePath, plan.Rows)
                                   Case Else
                                       PayrollExportBuilder.WriteOtherLists(filePath, plan)
                               End Select
                           End Sub)
            Dim fileName = IO.Path.GetFileName(filePath)
            Await _repo.InsertExportLogAsync(r.ReleaseId, plan.Kind, fileName, plan.Rows.Count, plan.TotalAmount, userName)
            Await AuditTrail.WriteAsync(AuditModule.Payroll, AuditAction.Export, "13th Month", "#" & r.ReleaseId,
                $"{plan.Kind}: {plan.Rows.Count} employee(s), total {plan.TotalAmount:N2} -> {fileName}", userName:=userName)
        End Function

        ' =============================================
        ' REGISTER / OPENING / COMPARE
        ' =============================================

        Public Async Function ExportRegisterAsync(r As ThirteenthMonthRelease, rows As List(Of ThirteenthMonthPayRow), filePath As String, userName As String) As Task
            Dim company = Await _repo.GetCompanyNameAsync()
            Await Task.Run(Sub() ThirteenthMonthPayExcel.WriteRegister(filePath, company, r, rows, userName))
        End Function

        Public Function GetCompanyNameAsync() As Task(Of String)
            Return _repo.GetCompanyNameAsync()
        End Function

        Public Async Function WriteOpeningTemplateAsync(payYear As Integer, filePath As String) As Task
            Dim employees = Await _repo.GetEmployeesAsync()
            Dim existing = Await _repo.GetOpeningsAsync(payYear)
            Await Task.Run(Sub() ThirteenthMonthPayExcel.WriteOpeningTemplate(filePath, employees, existing))
        End Function

        ''' <summary>Nag-i-import ng opening. Kapag may mali sa file, WALANG nase-save at ibinabalik ang mga mali.</summary>
        Public Async Function ImportOpeningAsync(payYear As Integer, filePath As String, userName As String) As Task(Of List(Of String))
            Dim employees = Await _repo.GetEmployeesAsync()
            Dim errors As New List(Of String)()
            Dim items = Await Task.Run(Function() ThirteenthMonthPayExcel.ReadOpening(filePath, employees, errors))
            If errors.Count > 0 Then Return errors
            Await _repo.SaveOpeningsAsync(payYear, items, userName)
            Await AuditTrail.WriteAsync(AuditModule.Payroll, AuditAction.Update, "13th Month Opening", payYear.ToString(),
                                        $"Imported {items.Count} row(s) from {IO.Path.GetFileName(filePath)}", userName:=userName)
            Return errors
        End Function

        ''' <summary>Inilalagay ang Excel ng Accounting sa tabi ng kuwenta ng app (parehong columns ng payslip Excel).</summary>
        Public Async Function CompareAsync(rows As List(Of ThirteenthMonthPayRow), filePath As String) As Task(Of ThirteenthMonthCompareResult)
            Dim xl = Await Task.Run(Function() ThirteenthMonthExcel.Read(filePath))
            Dim result As New ThirteenthMonthCompareResult()
            Dim byNo As New Dictionary(Of String, ThirteenthMonthPayRow)(StringComparer.OrdinalIgnoreCase)
            For Each row In rows
                row.RefGross = Nothing
                row.RefLwop = Nothing
                row.RefTax = Nothing
                row.RefNet = Nothing
                byNo(NoKey(row.EmployeeNo)) = row
            Next
            For Each x In xl.Rows
                Dim hit As ThirteenthMonthPayRow = Nothing
                If Not byNo.TryGetValue(NoKey(x.EmployeeNo), hit) Then
                    result.NotInApp.Add($"{x.EmployeeNo} {x.ExcelName}".Trim())
                    Continue For
                End If
                hit.RefGross = x.ThirteenthMonth
                hit.RefLwop = x.Lwop
                hit.RefTax = x.WithholdingTax
                hit.RefNet = x.ExcelNet
                result.Matched += 1
            Next
            result.NotInExcel.AddRange(rows.Where(Function(y) y.IsIncluded AndAlso Not y.RefGross.HasValue).Select(Function(y) $"{y.EmployeeNo} {y.EmployeeName}"))
            Return result
        End Function

        Private Shared Function NoKey(value As String) As String
            Dim s = If(value, "").Trim().TrimStart("0"c)
            Return If(s.Length = 0, "0", s)
        End Function

    End Class

End Namespace
