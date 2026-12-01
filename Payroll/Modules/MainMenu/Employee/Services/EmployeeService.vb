Imports Payroll.GlobalShared.Logging
Namespace Employee.Services
    Public Class EmployeeService
        Implements IEmployeeService

        Private ReadOnly _repo As Data.IEmployeeRepository

        Public Sub New()
            _repo = New Data.EmployeeRepository()
        End Sub

        ' Constructor overload — para sa testing (dependency injection)
        Public Sub New(repo As Data.IEmployeeRepository)
            _repo = repo
        End Sub

        ' =============================================
        ' PERSONAL INFO
        ' =============================================

        Public Async Function GetAllRecordsAsync(Optional filter As String = "Active") As Task(Of List(Of Models.EmployeeModel)) _
            Implements IEmployeeService.GetAllRecordsAsync
            Return Await _repo.GetAllRecordsAsync(filter)
        End Function

        Public Async Function GetByIdAsync(recordId As Integer, Optional filter As String = "Active") As Task(Of Models.EmployeeModel) _
            Implements IEmployeeService.GetByIdAsync
            Return Await _repo.GetByIdAsync(recordId)
        End Function

        Public Async Function InsertAsync(model As Models.EmployeeModel) As Task(Of Integer) _
            Implements IEmployeeService.InsertAsync

            ' Validation
            If String.IsNullOrWhiteSpace(model.EmployeeNo) Then
                Throw New Exception("Employee No. is required.")
            End If
            If String.IsNullOrWhiteSpace(model.FirstName) Then
                Throw New Exception("First Name is required.")
            End If
            If String.IsNullOrWhiteSpace(model.LastName) Then
                Throw New Exception("Last Name is required.")
            End If
            ' Email: optional na (walang email = hindi ma-email ang Payslip), pero kapag may laman, dapat valid.
            ValidateOptionalEmail(model)

            ' Set audit fields
            model.CreatedBy = AppSession.CurrentUser

            Return Await _repo.InsertAsync(model)

        End Function

        Public Async Function UpdateAsync(model As Models.EmployeeModel) As Task(Of Boolean) _
            Implements IEmployeeService.UpdateAsync

            ' Validation
            If String.IsNullOrWhiteSpace(model.EmployeeNo) Then
                Throw New Exception("Employee No. is required.")
            End If
            If String.IsNullOrWhiteSpace(model.FirstName) Then
                Throw New Exception("First Name is required.")
            End If
            If String.IsNullOrWhiteSpace(model.LastName) Then
                Throw New Exception("Last Name is required.")
            End If
            ValidateOptionalEmail(model)

            ' Set audit fields
            model.UpdatedBy = AppSession.CurrentUser

            Return Await _repo.UpdateAsync(model)

        End Function

        ''' <summary>Blangko = OK (NULL sa DB). May laman = dapat valid na email (kailangan ng Payslip email).</summary>
        Private Shared Sub ValidateOptionalEmail(model As Models.EmployeeModel)
            If String.IsNullOrWhiteSpace(model.EmailAddress) Then
                model.EmailAddress = Nothing
                Return
            End If
            model.EmailAddress = model.EmailAddress.Trim()
            If Not EmployeeImportValidator.IsValidEmail(model.EmailAddress) Then
                Throw New Exception($"Email Address '{model.EmailAddress}' is not valid.")
            End If
        End Sub

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa DeleteAsyncCore.
        Public Async Function DeleteAsync(recordId As Integer) As Task(Of Boolean) _
            Implements IEmployeeService.DeleteAsync
            Dim key = Await EmployeeKeyAsync(recordId)
            Dim ok = Await DeleteAsyncCore(recordId)
            If ok Then Await AuditTrail.WriteAsync(AuditModule.Employee, AuditAction.Delete, "Employee", key, "Employee deleted")
            Return ok
        End Function

        Private Async Function DeleteAsyncCore(recordId As Integer) As Task(Of Boolean)

            ' Huling harang kahit lusutan ang UI: admin lang ang puwedeng mag-delete
            ' (parehong rule ng RecordDeleter sa Settings). Soft delete pa rin ang ginagawa ng repository.
            If Not GlobalShared.Constants.AppSession.IsAdmin Then
                Throw New UnauthorizedAccessException("Only administrators can delete records.")
            End If

            Return Await _repo.DeleteAsync(recordId)
        End Function

        Public Async Function GetHeaderAsync(recordId As Integer) As Task(Of Models.EmployeeHeaderModel) _
            Implements IEmployeeService.GetHeaderAsync
            Return Await _repo.GetHeaderAsync(recordId)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SetActiveStatusAsyncCore.
        Public Async Function SetActiveStatusAsync(recordId As Integer, isActive As Boolean) As Task(Of Boolean) _
            Implements IEmployeeService.SetActiveStatusAsync
            Dim ok = Await SetActiveStatusAsyncCore(recordId, isActive)
            If ok Then
                Await AuditTrail.WriteAsync(AuditModule.Employee, If(isActive, AuditAction.Activate, AuditAction.Deactivate), "Employee",
                                            Await EmployeeKeyAsync(recordId), If(isActive, "Set active", "Set inactive"))
            End If
            Return ok
        End Function

        Private Async Function SetActiveStatusAsyncCore(recordId As Integer, isActive As Boolean) As Task(Of Boolean)

            ' Huling harang kahit lusutan ang UI: Admin o may "Employee Actions" (Can Edit) lang.
            If Not GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees_Actions) Then
                Throw New UnauthorizedAccessException("You are not allowed to change an employee's status.")
            End If

            ' Ang Reactivate ay hindi para sa may separation: mananatili ang petsa ng pag-alis kaya hindi pa rin siya
            ' papasok sa payroll. Ang daan ay Actions > Rehire.
            If isActive Then
                Dim header = Await _repo.GetHeaderAsync(recordId)
                If header IsNot Nothing Then
                    Dim reason = Models.EmployeeMovementRules.ReactivateBlockedReason(Models.MovementContext.FromHeader(header))
                    If reason.Length > 0 Then Throw New InvalidOperationException(reason)
                End If
            End If

            Return Await _repo.SetActiveAsync(recordId, isActive)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa ApplyMovementAsyncCore.
        Public Async Function ApplyMovementAsync(request As Models.EmployeeMovementRequest) As Task(Of Boolean) _
            Implements IEmployeeService.ApplyMovementAsync
            Dim ok = Await ApplyMovementAsyncCore(request)
            If ok Then
                Await AuditTrail.WriteAsync(AuditModule.Employee, AuditAction.Movement, "Employee", Await EmployeeKeyAsync(request.RecordId),
                                            $"{request.MovementType} effective {request.EffectiveDate:yyyy-MM-dd}", AuditTrail.Changes(Nothing, request))
            End If
            Return ok
        End Function

        Private Async Function ApplyMovementAsyncCore(request As Models.EmployeeMovementRequest) As Task(Of Boolean)

            ' Huling harang kahit lusutan ang UI (parehong rule ng SetActiveStatusAsync).
            If Not GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees_Actions) Then
                Throw New UnauthorizedAccessException("You are not allowed to perform employee actions.")
            End If

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.RecordId <= 0 Then Throw New InvalidOperationException("No employee selected.")

            ' Salary adjustment: kailangan ng DAGDAG na "Employee Salary" (Can Edit) - Admin laging meron.
            If Models.MovementTypes.IsSalary(request.MovementType) AndAlso
               Not GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees_Salary) Then
                Throw New UnauthorizedAccessException("You are not allowed to adjust an employee's salary.")
            End If

            ' Pay cycle change (Actions > Change pay cycle, o Regularize / Promote na may bagong Pay Cycle): may kasamang
            ' bagong rate, kaya "Employee Salary" (Can Edit) din ang kailangan. Ang NewPayCycle ay para lang sa tatlong action na ito.
            If request.MovementType <> Models.MovementTypes.PayCycleChange AndAlso
               request.MovementType <> Models.MovementTypes.Regularize AndAlso
               request.MovementType <> Models.MovementTypes.Promote Then
                request.NewPayCycle = Nothing
            End If
            request.NewPayCycle = If(String.IsNullOrWhiteSpace(request.NewPayCycle), Nothing, request.NewPayCycle.Trim())

            If (request.MovementType = Models.MovementTypes.PayCycleChange OrElse request.NewPayCycle IsNot Nothing) AndAlso
               Not GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees_Salary) Then
                Throw New UnauthorizedAccessException("You are not allowed to change an employee's pay cycle.")
            End If

            ' Minimum Wage Earner (tax-exempt): para lang sa Tax status change, Salary adjustment at Transfer, at kailangan ng
            ' "Employee Salary" (Can Edit) dahil nakakaapekto sa buwis. Sa Transfer na walang Salary access, hindi ito ginagalaw.
            Dim canEditSalary = GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees_Salary)
            If request.MovementType = Models.MovementTypes.TaxStatusChange Then
                If Not canEditSalary Then Throw New UnauthorizedAccessException("You are not allowed to change an employee's tax status.")
            ElseIf (request.MovementType <> Models.MovementTypes.SalaryAdjustment AndAlso
                    request.MovementType <> Models.MovementTypes.Transfer) OrElse Not canEditSalary Then
                request.NewMinimumWage = Nothing
            End If
            If request.MovementType <> Models.MovementTypes.ContractEndChange Then request.NewContractEndDate = Nothing

            request.Remarks = If(String.IsNullOrWhiteSpace(request.Remarks), Nothing, request.Remarks.Trim())
            request.CreatedBy = AppSession.CurrentUser

            ' Ang buong validation (petsa, remarks, kung available ang action) ay nasa
            ' EmployeeMovementRules at tinatawag ng repository sa loob ng transaction.
            Return Await _repo.ApplyMovementAsync(request)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa ApplyCorrectionAsyncCore.
        Public Async Function ApplyCorrectionAsync(request As Models.EmploymentCorrectionRequest) As Task(Of Boolean) _
            Implements IEmployeeService.ApplyCorrectionAsync
            Dim ok = Await ApplyCorrectionAsyncCore(request)
            If ok Then
                Await AuditTrail.WriteAsync(AuditModule.Employee, AuditAction.Correction, "Employee", Await EmployeeKeyAsync(request.RecordId),
                                            "Employment correction", AuditTrail.Changes(Nothing, request))
            End If
            Return ok
        End Function

        Private Async Function ApplyCorrectionAsyncCore(request As Models.EmploymentCorrectionRequest) As Task(Of Boolean)

            ' Huling harang kahit lusutan ang UI: Admin lang (parehong rule ng Delete).
            If Not GlobalShared.Constants.AppSession.IsAdmin Then
                Throw New UnauthorizedAccessException("Only administrators can correct an employee record.")
            End If

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.RecordId <= 0 Then Throw New InvalidOperationException("No employee selected.")

            request.Remarks = If(String.IsNullOrWhiteSpace(request.Remarks), Nothing, request.Remarks.Trim())
            request.CreatedBy = AppSession.CurrentUser

            ' Ang buong validation ay nasa EmployeeEmploymentLockRules.ValidateCorrection at tinatawag ng
            ' repository sa loob ng transaction.
            Return Await _repo.ApplyCorrectionAsync(request)
        End Function

        Public Async Function GetMovementHistoryAsync(recordId As Integer) As Task(Of List(Of Models.EmployeeMovementModel)) _
            Implements IEmployeeService.GetMovementHistoryAsync
            Dim rows = Await _repo.GetMovementHistoryAsync(recordId)

            ' Itinatago sa SERVICE (hindi lang sa grid) ang halaga ng sahod kung walang "Employee Salary" na View,
            ' para hindi man lang makarating sa screen. Nakikita pa rin na may nangyaring adjustment at kailan.
            If Not GlobalShared.Security.PermissionService.CanView(GlobalShared.Constants.ModuleCodes.Main_Employees_Salary) Then
                For Each row In rows
                    If Models.MovementTypes.IsSalarySensitive(row.MovementType) Then
                        row.FromValue = "(hidden)"
                        row.ToValue = "(hidden)"
                    End If
                Next
            End If

            Return rows
        End Function

        ' =============================================
        ' EMPLOYMENT
        ' =============================================

        Public Async Function GetEmploymentAsync(recordId As Integer) As Task(Of Models.EmployeeEmploymentModel) _
            Implements IEmployeeService.GetEmploymentAsync
            Return Await _repo.GetEmploymentAsync(recordId)
        End Function

        Public Async Function SaveEmploymentAsync(model As Models.EmployeeEmploymentModel) As Task(Of Boolean) _
            Implements IEmployeeService.SaveEmploymentAsync

            ' Date Joined: kailangan ng payroll para malaman kung kailan magsisimula ang sahod ng empleyado.
            If Not model.DateJoined.HasValue Then
                Throw New Exception("Date Joined is required.")
            End If

            ' Employment Type (nakalagay sa EmployeeStatus column): kailangan, at isa sa mga kilalang uri.
            ' Dito napapalitan ang lumang "Active" / blangko na lumalabas na "Type not set" sa header.
            If Not Employee.Models.EmployeeMovementRules.IsKnownEmploymentType(model.EmployeeStatus) Then
                Throw New Exception("Employment Type is required. Choose one of: " &
                                    String.Join(", ", Employee.Models.EmployeeMovementRules.EmploymentTypes) & ".")
            End If

            ' Hindi pwedeng mas maaga sa Date Joined ang pag-alis ng empleyado.
            Dim joined = model.DateJoined.Value.Date
            If model.DateResigned.HasValue AndAlso model.DateResigned.Value.Date < joined Then
                Throw New Exception("Date Resigned can't be earlier than Date Joined.")
            End If
            If model.DateRetired.HasValue AndAlso model.DateRetired.Value.Date < joined Then
                Throw New Exception("Date Retired can't be earlier than Date Joined.")
            End If
            If model.DateTerminated.HasValue AndAlso model.DateTerminated.Value.Date < joined Then
                Throw New Exception("Date Terminated can't be earlier than Date Joined.")
            End If
            If model.DateEndOfContract.HasValue AndAlso model.DateEndOfContract.Value.Date < joined Then
                Throw New Exception("Date End of Contract can't be earlier than Date Joined.")
            End If

            ' Set audit fields. Ang EmploymentId ay hindi kailanman nata-tag ng presenter (laging 0), kaya dati
            ' hindi nasusulat ang UpdatedBy sa pag-edit; ang repository ay UPSERT, kaya parehong itakda.
            model.CreatedBy = AppSession.CurrentUser
            model.UpdatedBy = AppSession.CurrentUser

            Return Await _repo.SaveEmploymentAsync(model)

        End Function

        ' =============================================
        ' EARNINGS
        ' =============================================

        Public Async Function GetEarningsAsync(recordId As Integer) As Task(Of Models.EmployeeEarningsModel) _
            Implements IEmployeeService.GetEarningsAsync
            Return Await _repo.GetEarningsAsync(recordId)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SaveEarningsAsyncCore. Itinatala ang mga binagong field.
        Public Async Function SaveEarningsAsync(model As Models.EmployeeEarningsModel) As Task(Of Boolean) _
            Implements IEmployeeService.SaveEarningsAsync
            Dim before = Await GetEarningsAsync(model.RecordId)
            Dim ok = Await SaveEarningsAsyncCore(model)
            If ok Then
                Dim changed = AuditTrail.Changes(before, model)
                If changed.Count > 0 Then
                    Await AuditTrail.WriteAsync(AuditModule.Employee, If(before Is Nothing, AuditAction.Create, AuditAction.Update),
                                                "Employee earnings", Await EmployeeKeyAsync(model.RecordId),
                                                "Earnings: " & String.Join(", ", changed.Keys), changed)
                End If
            End If
            Return ok
        End Function

        ''' <summary>"EmployeeNo - Apelyido, Pangalan" para sa audit (RecordId kung hindi mahanap).</summary>
        Private Async Function EmployeeKeyAsync(recordId As Integer) As Task(Of String)
            Try
                Dim h = Await GetHeaderAsync(recordId)
                If h IsNot Nothing Then Return $"{h.EmployeeNo} - {h.LastName}, {h.FirstName}"
            Catch
            End Try
            Return $"RecordId {recordId}"
        End Function

        Private Async Function SaveEarningsAsyncCore(model As Models.EmployeeEarningsModel) As Task(Of Boolean)

            ' Iisang spelling ng pay cycle (hal. lumang "Semi-Monthly" -> "SemiMonthly")
            model.PayCycle = GlobalShared.Models.PayCycleChoices.Normalize(model.PayCycle)

            ' Ang required na input ay ayon sa Rate Basis ng Pay Cycle: Basic Salary para sa Basic Salary
            ' cycle, Daily Rate para sa Daily Rate cycle. (Kapag wala pang Pay Cycle, Basic Salary ang batayan.)
            Dim bases = Await GetPayCycleRateBasesAsync()
            Dim basis As GlobalShared.Models.PayRateBasis = GlobalShared.Models.PayRateBasis.BasicSalary
            If Not String.IsNullOrWhiteSpace(model.PayCycle) Then
                bases.TryGetValue(model.PayCycle, basis)
            End If

            If basis = GlobalShared.Models.PayRateBasis.DailyRate Then
                If Not model.DailyRate.HasValue OrElse model.DailyRate.Value <= 0D Then
                    Throw New Exception($"Daily Rate must be greater than zero for the {model.PayCycle} pay cycle.")
                End If
            ElseIf Not model.BasicSalary.HasValue OrElse model.BasicSalary.Value <= 0D Then
                Throw New Exception("Basic Salary must be greater than zero.")
            End If

            ' Ang Pay Cycle: dapat Active sa Payroll Settings > Pay Cycle.
            ' Pinapayagan ang kasalukuyang naka-save na value ng employee (kahit na-deactivate na
            ' ang cycle) para hindi ma-block ang pag-edit ng ibang detalye ng earnings niya.
            Dim activeCycles = Await _repo.GetActivePayCyclesAsync()
            Dim stored = Await _repo.GetEarningsAsync(model.RecordId)

            ValidateActivePayCycle("Pay Cycle", model.PayCycle,
                                   If(stored Is Nothing, "", GlobalShared.Models.PayCycleChoices.Normalize(stored.PayCycle)), activeCycles)

            ' Naka-lock ang Pay Cycle kapag may naka-save nang rate (hindi lang sa screen): ang pagpalit ay dumadaan sa
            ' Actions > Change pay cycle o sa Regularize, kasama ang bagong rate at may History. Bukas pa rin ito kung wala
            ' pang rate o wala pang naka-save na cycle.
            If stored IsNot Nothing Then
                Dim storedCycle = GlobalShared.Models.PayCycleChoices.Normalize(stored.PayCycle)
                Dim storedHasRate As Boolean = (stored.BasicSalary.HasValue AndAlso stored.BasicSalary.Value > 0D) OrElse
                                               (stored.DailyRate.HasValue AndAlso stored.DailyRate.Value > 0D)

                If storedHasRate AndAlso storedCycle.Length > 0 AndAlso
                   Not String.Equals(storedCycle, model.PayCycle, StringComparison.OrdinalIgnoreCase) Then
                    Throw New Exception("The Pay Cycle is locked because this employee already has a rate. " &
                                        "Use Actions > Change pay cycle (or Regularize) so the new rate is set and recorded in History.")
                End If
            End If

            ' Naka-lock din ang "Minimum Wage Earner" kapag may naka-save nang rate: ang pagbago ay sa Actions > Change tax status
            ' (o kasama ng Salary adjustment / Transfer), para may History. Bukas habang wala pang rate (unang setup).
            If stored IsNot Nothing Then
                Dim storedHasRateForMwe As Boolean = (stored.BasicSalary.HasValue AndAlso stored.BasicSalary.Value > 0D) OrElse
                                                     (stored.DailyRate.HasValue AndAlso stored.DailyRate.Value > 0D)
                If storedHasRateForMwe Then model.MinimumWage = stored.MinimumWage
            End If

            ' Set audit fields
            If model.EarningsId = 0 Then
                model.CreatedBy = AppSession.CurrentUser
            Else
                model.UpdatedBy = AppSession.CurrentUser
            End If

            Return Await _repo.SaveEarningsAsync(model)

        End Function

        Private Shared Sub ValidateActivePayCycle(fieldName As String, value As String, storedValue As String, activeCycles As List(Of String))
            If String.IsNullOrWhiteSpace(value) Then Return
            If activeCycles.Any(Function(c) String.Equals(c, value, StringComparison.OrdinalIgnoreCase)) Then Return
            If String.Equals(value, storedValue, StringComparison.OrdinalIgnoreCase) Then Return

            Throw New Exception($"{fieldName} '{value}' is not active. Choose one of the active pay cycles ({String.Join(", ", activeCycles)}), or activate it in Payroll Settings > Pay Cycle.")
        End Sub

        ' =============================================
        ' STATUTORY
        ' =============================================

        Public Async Function GetStatutoryAsync(recordId As Integer) As Task(Of Models.EmployeeStatutoryModel) _
            Implements IEmployeeService.GetStatutoryAsync
            Return Await _repo.GetStatutoryAsync(recordId)
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SaveStatutoryAsyncCore.
        Public Async Function SaveStatutoryAsync(model As Models.EmployeeStatutoryModel) As Task(Of Boolean) _
            Implements IEmployeeService.SaveStatutoryAsync
            Dim before = Await GetStatutoryAsync(model.RecordId)
            Dim ok = Await SaveStatutoryAsyncCore(model)
            If ok Then
                Dim changed = AuditTrail.Changes(before, model)
                If changed.Count > 0 Then
                    Await AuditTrail.WriteAsync(AuditModule.Employee, If(before Is Nothing, AuditAction.Create, AuditAction.Update),
                                                "Employee statutory", Await EmployeeKeyAsync(model.RecordId),
                                                "Statutory: " & String.Join(", ", changed.Keys), changed)
                End If
            End If
            Return ok
        End Function

        Private Async Function SaveStatutoryAsyncCore(model As Models.EmployeeStatutoryModel) As Task(Of Boolean)

            ' Set audit fields
            If model.StatutoryId = 0 Then
                model.CreatedBy = AppSession.CurrentUser
            Else
                model.UpdatedBy = AppSession.CurrentUser
            End If

            Return Await _repo.SaveStatutoryAsync(model)

        End Function


        ' =============================================
        ' LOOKUPS
        ' =============================================

        Public Async Function GetActivePayCyclesAsync() As Task(Of List(Of String)) _
            Implements IEmployeeService.GetActivePayCyclesAsync
            Return Await _repo.GetActivePayCyclesAsync()
        End Function

        Public Async Function GetPayCycleRateBasesAsync() As Task(Of Dictionary(Of String, GlobalShared.Models.PayRateBasis)) _
            Implements IEmployeeService.GetPayCycleRateBasesAsync

            Dim infos = Await _repo.GetPayCycleInfoAsync()
            Dim result As New Dictionary(Of String, GlobalShared.Models.PayRateBasis)(StringComparer.OrdinalIgnoreCase)
            For Each info In infos
                result(GlobalShared.Models.PayCycleChoices.Normalize(info.PayCycleType)) =
                    CType(info.RateBasis, GlobalShared.Models.PayRateBasis)
            Next
            Return result
        End Function

        Public Async Function GetDailyRateMonthlyFactorAsync() As Task(Of Decimal) _
            Implements IEmployeeService.GetDailyRateMonthlyFactorAsync
            Return Await _repo.GetDailyRateMonthlyFactorAsync()
        End Function

        Public Async Function GetLookupsAsync(tableName As String) As Task(Of List(Of GlobalShared.Models.LookupModel)) _
            Implements IEmployeeService.GetLookupsAsync
            Return Await _repo.GetLookupsAsync(tableName)
        End Function

        Public Async Function GetEmployeeLookupAsync() As Task(Of List(Of GlobalShared.Models.EmployeeLookupModel)) _
    Implements IEmployeeService.GetEmployeeLookupAsync
            Return Await _repo.GetEmployeeLookupAsync()
        End Function

        Public Async Function GetWageReferenceAsync(branchId As Integer?, onDate As Date) As Task(Of Models.WageReference) _
            Implements IEmployeeService.GetWageReferenceAsync
            Dim result As Models.WageReference = Nothing
            Try
                result = Await _repo.GetWageReferenceAsync(branchId, onDate)
            Catch ex As Exception
                ' Hindi pa na-run ang SQL (walang WageArea / tblMinimumWage): walang mungkahi, manual na lang.
                Debug.WriteLine($"Wage reference not available: {ex.Message}")
            End Try
            Return If(result, New Models.WageReference())
        End Function

    End Class
End Namespace