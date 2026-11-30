' File: Modules/MainMenu/Employee/Services/EmployeeImportValidator.vb
' PURONG LOGIC (walang DB, walang control): ginagawang models ang Raw values ng bawat row at
' nilalagyan ng Errors/Warnings. Sinusunod ang parehong rules ng Employee screen (EmployeeService).
Imports System.Globalization
Imports System.Text.RegularExpressions

Namespace Employee.Services

    Public NotInheritable Class EmployeeImportValidator

        Private Sub New()
        End Sub

        Private Shared ReadOnly EmailRegex As New Regex("^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled)

        Public Shared Function IsValidEmail(value As String) As Boolean
            Return Not String.IsNullOrWhiteSpace(value) AndAlso EmailRegex.IsMatch(value.Trim())
        End Function

        ''' <summary>Vina-validate lahat ng rows (kasama ang duplicate sa loob ng file at Superior).</summary>
        Public Shared Sub ValidateAll(rows As List(Of Models.EmployeeImportRow),
                                      reference As Models.EmployeeImportReferenceData,
                                      options As Models.EmployeeImportOptions,
                                      today As Date)

            For Each row In rows
                ValidateRow(row, reference, options, today)
            Next

            ' Duplicate Employee No sa loob ng file
            Dim dupes = rows.Where(Function(r) r.EmployeeNo.Length > 0 AndAlso r.Status <> Models.EmployeeImportRowStatus.Skip).
                             GroupBy(Function(r) r.EmployeeNo, StringComparer.OrdinalIgnoreCase).
                             Where(Function(g) g.Count() > 1)
            For Each g In dupes
                Dim rowNos = String.Join(", ", g.Select(Function(r) r.RowNo))
                For Each r In g
                    AddError(r, $"Duplicate Employee No in file (rows {rowNos}).")
                Next
            Next

            ' Superior: existing (active) sa DB o kasama sa file (New/Update)
            Dim inFile As New HashSet(Of String)(
                rows.Where(Function(r) r.Status = Models.EmployeeImportRowStatus.New OrElse r.Status = Models.EmployeeImportRowStatus.Update).
                     Select(Function(r) r.EmployeeNo), StringComparer.OrdinalIgnoreCase)

            For Each row In rows.Where(Function(r) r.Status <> Models.EmployeeImportRowStatus.Skip)
                Dim sup = row.SuperiorEmployeeNo
                If String.IsNullOrWhiteSpace(sup) Then Continue For
                If String.Equals(sup, row.EmployeeNo, StringComparison.OrdinalIgnoreCase) Then
                    AddError(row, "Superior can't be the employee himself.")
                    Continue For
                End If
                Dim ex As Models.ImportExistingEmployee = Nothing
                Dim existsActive = reference.Existing.TryGetValue(sup, ex) AndAlso Not ex.IsDeleted AndAlso ex.IsActive
                If Not existsActive AndAlso Not inFile.Contains(sup) Then
                    AddError(row, $"Superior Employee No '{sup}' not found (active employee or in this file).")
                End If
            Next
        End Sub

        Private Shared Sub AddError(row As Models.EmployeeImportRow, message As String)
            row.Errors.Add(message)
            row.Status = Models.EmployeeImportRowStatus.Error
        End Sub

        Private Shared Function Txt(row As Models.EmployeeImportRow, header As String) As String
            Dim v As Object = Nothing
            If Not row.Raw.TryGetValue(header, v) Then Return String.Empty
            Return EmployeeImportColumns.AsText(v)
        End Function

        Private Shared Function OrNothing(value As String) As String
            Return If(String.IsNullOrWhiteSpace(value), Nothing, value.Trim())
        End Function

        Private Shared Function GetDate(row As Models.EmployeeImportRow, header As String) As Date?
            Dim v As Object = Nothing
            If Not row.Raw.TryGetValue(header, v) Then Return Nothing
            Dim d As Date
            If EmployeeImportColumns.TryParseDate(v, d) Then
                If d.Year < 1900 OrElse d.Year > 2100 Then
                    AddError(row, $"{header}: '{EmployeeImportColumns.AsText(v)}' is out of range.")
                    Return Nothing
                End If
                Return d
            End If
            AddError(row, $"{header}: '{EmployeeImportColumns.AsText(v)}' is not a valid date (MM/DD/YYYY).")
            Return Nothing
        End Function

        Private Shared Function GetDecimal(row As Models.EmployeeImportRow, header As String) As Decimal?
            Dim v As Object = Nothing
            If Not row.Raw.TryGetValue(header, v) Then Return Nothing
            Dim d As Decimal
            If EmployeeImportColumns.TryParseDecimal(v, d) Then
                If d < 0D Then
                    AddError(row, $"{header} can't be negative.")
                    Return Nothing
                End If
                Return Math.Round(d, 2, MidpointRounding.AwayFromZero)
            End If
            AddError(row, $"{header}: '{EmployeeImportColumns.AsText(v)}' is not a number.")
            Return Nothing
        End Function

        ''' <summary>Fixed list value (Gender, Pay By, atbp.). Blangko = Nothing; hindi kilala = error.</summary>
        Private Shared Function GetListValue(row As Models.EmployeeImportRow, header As String,
                                             normalizer As Func(Of String, String)) As String
            Dim raw = Txt(row, header)
            If raw.Length = 0 Then Return Nothing
            Dim v = normalizer(raw)
            If v Is Nothing Then
                Dim def = EmployeeImportColumns.FindByHeader(header)
                Dim allowed = If(def?.ListName IsNot Nothing, String.Join(", ", EmployeeImportColumns.Lists(def.ListName)), "")
                AddError(row, $"{header}: '{raw}' is not valid. Use: {allowed}.")
            End If
            Return v
        End Function

        Private Shared Function GetFlag(row As Models.EmployeeImportRow, header As String) As Boolean?
            Dim raw = Txt(row, header)
            If raw.Length = 0 Then Return Nothing
            Dim v = EmployeeImportColumns.NormalizeYesNo(raw)
            If Not v.HasValue Then AddError(row, $"{header}: '{raw}' is not valid. Use Y/N (or 1/0).")
            Return v
        End Function

        ''' <summary>Hinahanap ang Id sa Settings lookup: Code muna, saka Name. Blangko = Nothing.</summary>
        Private Shared Function GetLookupId(row As Models.EmployeeImportRow, header As String, tableName As String,
                                            reference As Models.EmployeeImportReferenceData) As Integer?
            Dim raw = Txt(row, header)
            If raw.Length = 0 Then Return Nothing

            Dim items As List(Of Models.ImportLookupItem) = Nothing
            If Not reference.Lookups.TryGetValue(tableName, items) Then items = New List(Of Models.ImportLookupItem)

            Dim hit = items.FirstOrDefault(Function(i) String.Equals(If(i.Code, "").Trim(), raw, StringComparison.OrdinalIgnoreCase))
            If hit Is Nothing Then
                hit = items.FirstOrDefault(Function(i) String.Equals(If(i.Name, "").Trim(), raw, StringComparison.OrdinalIgnoreCase))
            End If
            If hit Is Nothing Then
                AddError(row, $"{header} '{raw}' not found (or inactive) in Settings.")
                Return Nothing
            End If
            Return hit.Id
        End Function

        Private Shared Function Fmt(d As Date) As String
            Return d.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
        End Function

        Public Shared Sub ValidateRow(row As Models.EmployeeImportRow,
                                      reference As Models.EmployeeImportReferenceData,
                                      options As Models.EmployeeImportOptions,
                                      today As Date)

            row.Errors.Clear()
            row.Warnings.Clear()
            row.Status = Models.EmployeeImportRowStatus.New
            row.ExistingRecordId = 0

            ' ---------------- Identity / Skip checks ----------------
            Dim empNo = Txt(row, EmployeeImportColumns.EmployeeNo)

            row.Personal = New Models.EmployeeModel With {
                .EmployeeNo = empNo,
                .LastName = Txt(row, EmployeeImportColumns.LastName),
                .FirstName = Txt(row, EmployeeImportColumns.FirstName),
                .IsActive = True
            }

            If empNo.Length = 0 Then
                row.Status = Models.EmployeeImportRowStatus.Skip
                row.Warnings.Add("No Employee No (blank or legend row) - skipped.")
                Return
            End If
            If empNo.Length > 20 Then
                ' Proteksyon lang sa obvious na maling column (hal. pangalan sa Employee No).
                row.Warnings.Add("Employee No is unusually long - please check.")
            End If

            Dim statusRaw = Txt(row, EmployeeImportColumns.Status)
            If statusRaw.Length > 0 Then
                Dim active = EmployeeImportColumns.NormalizeStatus(statusRaw)
                If Not active.HasValue Then
                    AddError(row, $"Status: '{statusRaw}' is not valid. Use Active/Inactive (A/X).")
                ElseIf Not active.Value Then
                    row.Status = Models.EmployeeImportRowStatus.Skip
                    row.Warnings.Add("Inactive employee - skipped.")
                    Return
                End If
            End If

            Dim existing As Models.ImportExistingEmployee = Nothing
            If reference.Existing.TryGetValue(empNo, existing) Then
                row.ExistingRecordId = existing.RecordId
                If existing.IsDeleted Then
                    row.Status = Models.EmployeeImportRowStatus.Skip
                    row.Warnings.Add("Employee No belongs to a deleted record - skipped.")
                    Return
                End If
                If options.Mode = Models.EmployeeImportMode.SkipExisting Then
                    row.Status = Models.EmployeeImportRowStatus.Skip
                    row.Warnings.Add("Already exists - skipped.")
                    Return
                End If
                row.Status = Models.EmployeeImportRowStatus.Update
            End If

            Dim isNew = (row.Status = Models.EmployeeImportRowStatus.New)

            ' ---------------- Personal Info ----------------
            If row.Personal.LastName.Length = 0 AndAlso isNew Then AddError(row, "Last Name is required.")
            If row.Personal.FirstName.Length = 0 AndAlso isNew Then AddError(row, "First Name is required.")

            Dim email = Txt(row, EmployeeImportColumns.EmailAddress)
            If email.Length > 0 AndAlso Not IsValidEmail(email) Then
                AddError(row, $"Email Address '{email}' is not valid.")
            ElseIf email.Length = 0 AndAlso isNew Then
                row.Warnings.Add("No email - Payslip can't be emailed.")
            End If

            With row.Personal
                .MiddleName = OrNothing(Txt(row, EmployeeImportColumns.MiddleName))
                .Suffix = OrNothing(Txt(row, EmployeeImportColumns.Suffix))
                .BirthDate = GetDate(row, EmployeeImportColumns.BirthDate)
                .BirthPlace = OrNothing(Txt(row, EmployeeImportColumns.BirthPlace))
                .Gender = GetListValue(row, EmployeeImportColumns.Gender, AddressOf EmployeeImportColumns.NormalizeGender)
                .CivilStatus = GetListValue(row, EmployeeImportColumns.CivilStatus, Function(v) EmployeeImportColumns.MatchList("CivilStatus", v))
                ' Religion: tinatanggap kahit wala sa listahan (malayang text ang combo)
                Dim religion = Txt(row, EmployeeImportColumns.Religion)
                .Religion = If(EmployeeImportColumns.MatchList("Religion", religion), OrNothing(religion))
                .Citizenship = OrNothing(Txt(row, EmployeeImportColumns.Citizenship))
                .EmailAddress = OrNothing(email)
                .ContactNo = OrNothing(Txt(row, EmployeeImportColumns.ContactNo))
                .MailAddress1 = OrNothing(Txt(row, EmployeeImportColumns.MailAddress1))
                .MailAddress2 = OrNothing(Txt(row, EmployeeImportColumns.MailAddress2))
                .MailZipCode = OrNothing(Txt(row, EmployeeImportColumns.MailZipCode))
                .PermanentAddress1 = OrNothing(Txt(row, EmployeeImportColumns.PermAddress1))
                .PermanentAddress2 = OrNothing(Txt(row, EmployeeImportColumns.PermAddress2))
                .PermanentZipCode = OrNothing(Txt(row, EmployeeImportColumns.PermZipCode))
            End With

            If row.Personal.BirthDate.HasValue AndAlso row.Personal.BirthDate.Value > today Then
                AddError(row, "Birth Date can't be in the future.")
            End If

            ' ---------------- Employment ----------------
            Dim empType = GetListValue(row, EmployeeImportColumns.EmploymentType, AddressOf EmployeeImportColumns.NormalizeEmploymentType)
            If empType Is Nothing AndAlso isNew AndAlso Txt(row, EmployeeImportColumns.EmploymentType).Length = 0 Then
                AddError(row, "Employment Type is required.")
            End If

            Dim joined = GetDate(row, EmployeeImportColumns.DateJoined)
            If Not joined.HasValue AndAlso isNew AndAlso Not row.Raw.ContainsKey(EmployeeImportColumns.DateJoined) Then
                AddError(row, "Date Joined is required.")
            End If

            row.Employment = New Models.EmployeeEmploymentModel With {
                .EmployeeStatus = empType,
                .EmploymentType = GetListValue(row, EmployeeImportColumns.WorkSchedule, AddressOf EmployeeImportColumns.NormalizeWorkSchedule),
                .BranchId = GetLookupId(row, EmployeeImportColumns.Branch, "tblBranch", reference),
                .DepartmentId = GetLookupId(row, EmployeeImportColumns.Department, "tblDepartment", reference),
                .PositionId = GetLookupId(row, EmployeeImportColumns.Position, "tblPosition", reference),
                .CategoryId = GetLookupId(row, EmployeeImportColumns.Category, "tblCategoryCode", reference),
                .JobClassId = GetLookupId(row, EmployeeImportColumns.JobClass, "tblJobClass", reference),
                .LeaveGroupId = GetLookupId(row, EmployeeImportColumns.LeaveGroup, "tblLeaveGroup", reference),
                .ScheduleGroupId = GetLookupId(row, EmployeeImportColumns.ScheduleGroup, "tblScheduleGroup", reference),
                .DateJoined = joined,
                .DateRegularization = GetDate(row, EmployeeImportColumns.DateRegularization),
                .ContractEndDate = GetDate(row, EmployeeImportColumns.ContractEndDate),
                .TimekeepingControlNo = OrNothing(Txt(row, EmployeeImportColumns.TimekeepingControlNo))
            }
            row.SuperiorEmployeeNo = OrNothing(Txt(row, EmployeeImportColumns.SuperiorEmployeeNo))

            With row.Employment
                If joined.HasValue AndAlso joined.Value > today Then
                    row.Warnings.Add($"Date Joined {Fmt(joined.Value)} is in the future.")
                End If

                If .DateRegularization.HasValue AndAlso joined.HasValue AndAlso .DateRegularization.Value < joined.Value Then
                    AddError(row, "Date Regularization can't be earlier than Date Joined.")
                End If
                If .ContractEndDate.HasValue AndAlso joined.HasValue AndAlso .ContractEndDate.Value < joined.Value Then
                    AddError(row, "Contract End Date can't be earlier than Date Joined.")
                End If

                Dim isRegular = Models.EmployeeMovementRules.IsRegularType(empType)

                ' Regular na walang Date Regularization: Date Joined + N months (sinabi ng HR: puro Date Joined lang ang meron)
                If isRegular AndAlso Not .DateRegularization.HasValue AndAlso joined.HasValue Then
                    Dim months = Math.Max(0, options.RegularizationMonths)
                    .DateRegularization = joined.Value.AddMonths(months)
                    row.Warnings.Add($"Date Regularization auto-set to {Fmt(.DateRegularization.Value)} (Date Joined + {months} months).")
                    If .DateRegularization.Value > today Then
                        row.Warnings.Add("Auto Date Regularization is in the future - please check.")
                    End If
                End If

                If empType IsNot Nothing AndAlso Not isRegular AndAlso .DateRegularization.HasValue Then
                    row.Warnings.Add($"Date Regularization ignored ({empType}, not Regular).")
                    .DateRegularization = Nothing
                End If

                If Models.EmployeeMovementRules.IsContractualType(empType) Then
                    If Not .ContractEndDate.HasValue AndAlso joined.HasValue Then
                        .ContractEndDate = Models.EmployeeMovementRules.DefaultContractEnd(joined.Value, reference.ContractMonths)
                        row.Warnings.Add($"Contract End auto-set to {Fmt(.ContractEndDate.Value)}.")
                    End If
                ElseIf .ContractEndDate.HasValue AndAlso empType IsNot Nothing Then
                    row.Warnings.Add($"Contract End Date ignored ({empType}, not Contractual).")
                    .ContractEndDate = Nothing
                End If
            End With

            ' ---------------- Earnings ----------------
            Dim cycleRaw = Txt(row, EmployeeImportColumns.PayCycle)
            Dim cycle As String = Nothing
            If cycleRaw.Length > 0 Then
                cycle = EmployeeImportColumns.NormalizePayCycle(cycleRaw)
                If cycle Is Nothing Then cycle = GlobalShared.Models.PayCycleChoices.Normalize(cycleRaw)
                Dim match = reference.ActivePayCycles.Keys.FirstOrDefault(Function(k) String.Equals(k, cycle, StringComparison.OrdinalIgnoreCase))
                If match Is Nothing Then
                    AddError(row, $"Pay Cycle '{cycleRaw}' is not active. Active: {String.Join(", ", reference.ActivePayCycles.Keys)}.")
                    cycle = Nothing
                Else
                    cycle = match
                End If
            ElseIf isNew Then
                AddError(row, "Pay Cycle is required.")
            End If

            Dim basic = GetDecimal(row, EmployeeImportColumns.BasicSalary)
            Dim daily = GetDecimal(row, EmployeeImportColumns.DailyRate)
            Dim daysInYear As Integer? = Nothing
            Dim diy = GetDecimal(row, EmployeeImportColumns.DaysInYear)
            If diy.HasValue Then
                If diy.Value <> Decimal.Truncate(diy.Value) OrElse diy.Value < 1D OrElse diy.Value > 366D Then
                    AddError(row, "Days In Year must be a whole number from 1 to 366.")
                Else
                    daysInYear = CInt(diy.Value)
                End If
            End If
            Dim hours = GetDecimal(row, EmployeeImportColumns.WorkHoursPerDay)
            If hours.HasValue AndAlso (hours.Value <= 0D OrElse hours.Value > 24D) Then
                AddError(row, "Work Hours Per Day must be from 0 to 24.")
                hours = Nothing
            End If

            Dim minWage = GetFlag(row, EmployeeImportColumns.MinimumWage)
            If Not minWage.HasValue AndAlso Not row.FilledColumns.Contains(EmployeeImportColumns.MinimumWage) AndAlso
               String.Equals(Txt(row, EmployeeImportColumns.TaxFlag), "Z", StringComparison.OrdinalIgnoreCase) Then
                minWage = True
                row.Warnings.Add("Tax Flag Z (zero rated) -> Minimum Wage = Y.")
            End If

            Dim payBy = GetListValue(row, EmployeeImportColumns.PayBy, AddressOf EmployeeImportColumns.NormalizePayBy)
            Dim bankId = GetLookupId(row, EmployeeImportColumns.Bank, "tblBank", reference)
            Dim bankAcct = OrNothing(Txt(row, EmployeeImportColumns.BankAccountNo))

            If basic.HasValue AndAlso basic.Value > Models.EmployeeMovementRules.MaxSalaryAmount Then AddError(row, "Basic Salary is too large.")
            If daily.HasValue AndAlso daily.Value > Models.EmployeeMovementRules.MaxSalaryAmount Then AddError(row, "Daily Rate is too large.")

            Dim hourly As Decimal? = Nothing
            If cycle IsNot Nothing Then
                Dim basis As Byte = reference.ActivePayCycles(cycle)
                If basis = CByte(GlobalShared.Models.PayRateBasis.DailyRate) Then
                    ' Daily Rate cycle: Daily Rate ang input; hindi ginagamit ang Basic Salary at Days in Year (gaya ng Earnings tab)
                    If Not daily.HasValue OrElse daily.Value <= 0D Then
                        If isNew OrElse row.FilledColumns.Contains(EmployeeImportColumns.DailyRate) Then
                            AddError(row, $"Daily Rate must be greater than zero for the {cycle} pay cycle.")
                        End If
                    End If
                    If basic.HasValue AndAlso basic.Value > 0D Then row.Warnings.Add($"Basic Salary ignored ({cycle} uses Daily Rate).")
                    basic = Nothing
                    daysInYear = Nothing
                    If daily.HasValue AndAlso hours.HasValue Then hourly = Math.Round(daily.Value / hours.Value, 2)
                Else
                    If Not basic.HasValue OrElse basic.Value <= 0D Then
                        If isNew OrElse row.FilledColumns.Contains(EmployeeImportColumns.BasicSalary) Then
                            AddError(row, "Basic Salary must be greater than zero.")
                        End If
                    ElseIf daysInYear.HasValue AndAlso hours.HasValue Then
                        ' Kaparehong formula ng Earnings tab
                        daily = Math.Round(basic.Value * 12D / daysInYear.Value, 2)
                        hourly = Math.Round(daily.Value / hours.Value, 2)
                    Else
                        If daily.HasValue AndAlso hours.HasValue Then hourly = Math.Round(daily.Value / hours.Value, 2)
                        If Not daily.HasValue Then row.Warnings.Add("Days In Year / Work Hours blank - Daily/Hourly Rate not computed.")
                    End If
                End If
            End If

            row.Earnings = New Models.EmployeeEarningsModel With {
                .PayCycle = cycle,
                .BasicSalary = basic,
                .DailyRate = daily,
                .HourlyRate = hourly,
                .DaysInYear = daysInYear,
                .WorkHourPer = hours,
                .MinimumWage = minWage.GetValueOrDefault(False),
                .PayrollFlag = GetFlag(row, EmployeeImportColumns.IncludeInPayroll).GetValueOrDefault(True),
                .PayBy = If(payBy, "Bank"),
                .BankId = bankId,
                .BankAccount = bankAcct
            }

            If row.Earnings.PayBy = "Bank" AndAlso isNew Then
                If Not bankId.HasValue Then row.Warnings.Add("Pay By Bank but no Bank.")
                If bankAcct Is Nothing Then row.Warnings.Add("Pay By Bank but no Bank Account No.")
            End If

            ' ---------------- Statutory ----------------
            row.Statutory = New Models.EmployeeStatutoryModel With {
                .TIN = OrNothing(Txt(row, EmployeeImportColumns.TIN)),
                .SSSNo = OrNothing(Txt(row, EmployeeImportColumns.SSSNo)),
                .PhilHealthNo = OrNothing(Txt(row, EmployeeImportColumns.PhilHealthNo)),
                .PagIBIGNo = OrNothing(Txt(row, EmployeeImportColumns.PagIbigNo)),
                .PagIBIGVoluntary = GetDecimal(row, EmployeeImportColumns.PagIbigVoluntary)
            }
        End Sub

    End Class

End Namespace
