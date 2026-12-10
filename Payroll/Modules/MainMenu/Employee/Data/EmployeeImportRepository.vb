' File: Modules/MainMenu/Employee/Data/EmployeeImportRepository.vb
' Bulk Import ng employees: reference data para sa validation, at ang pag-save ng LAHAT ng rows
' sa iisang transaction (all-or-nothing). Kapag may pumalya, walang matitirang kalahating batch.
Imports Dapper
Imports System.Data.SqlClient
Imports EmpCols = Payroll.Employee.Services.EmployeeImportColumns

Namespace Employee.Data

    Public Class EmployeeImportRepository
        Inherits GlobalShared.Base.BaseRepository(Of Models.EmployeeModel)

        Private Shared ReadOnly LookupTables As String() = {
            "tblBranch", "tblDepartment", "tblPosition", "tblCategoryCode",
            "tblJobClass", "tblLeaveGroup", "tblScheduleGroup", "tblBank"}

        ' =============================================
        ' REFERENCE DATA
        ' =============================================
        Public Async Function GetReferenceDataAsync() As Task(Of Models.EmployeeImportReferenceData)

            Dim ref As New Models.EmployeeImportReferenceData()

            Using conn = GetConnection()

                For Each table In LookupTables
                    Dim info = GlobalShared.Constants.LookupTableRegistry.GetInfo(table)
                    Dim sql = $"
                        SELECT {info.IdColumn} AS Id, {info.CodeColumn} AS Code, {info.NameColumn} AS Name
                        FROM {table}
                        WHERE IsActive = 1
                        ORDER BY {info.NameColumn}"
                    Dim items = Await conn.QueryAsync(Of Models.ImportLookupItem)(sql)
                    ref.Lookups(table) = items.ToList()
                Next

                Dim cycles = Await conn.QueryAsync(Of Models.PayCycleInfoModel)(
                    "SELECT PayCycleType, RateBasis, IsActive FROM tblPayCycle WHERE IsActive = 1 ORDER BY PayCycleId")
                For Each c In cycles
                    Dim name = GlobalShared.Models.PayCycleChoices.Normalize(c.PayCycleType)
                    If name.Length > 0 AndAlso Not ref.ActivePayCycles.ContainsKey(name) Then ref.ActivePayCycles(name) = c.RateBasis
                Next

                Dim existing = Await conn.QueryAsync(Of Models.ImportExistingEmployee)(
                    "SELECT RecordId, LTRIM(RTRIM(EmployeeNo)) AS EmployeeNo,
                            CAST(ISNULL(IsDeleted, 0) AS BIT) AS IsDeleted,
                            CAST(ISNULL(IsActive, 0) AS BIT) AS IsActive
                     FROM tblEmployee
                     WHERE EmployeeNo IS NOT NULL")
                ' Kapag may doble (hal. deleted + active), ang hindi deleted ang mananaig.
                For Each e In existing.OrderBy(Function(x) If(x.IsDeleted, 0, 1))
                    If String.IsNullOrWhiteSpace(e.EmployeeNo) Then Continue For
                    ref.Existing(e.EmployeeNo) = e
                Next

                Dim months = Await conn.ExecuteScalarAsync(Of Integer?)(
                    "SELECT TOP 1 ContractMonths FROM tblGeneralSettings ORDER BY GeneralSettingsId")
                ref.ContractMonths = If(months.HasValue AndAlso months.Value > 0, months.Value, 3)
            End Using

            Return ref
        End Function

        ' =============================================
        ' IMPORT (isang transaction)
        ' =============================================
        Public Async Function ImportAsync(rows As List(Of Models.EmployeeImportRow), user As String) As Task(Of Models.EmployeeImportResult)

            Dim result As New Models.EmployeeImportResult()
            Dim recordIds As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)

            Using conn = GetConnection()
                Using tran = conn.BeginTransaction()
                    Try
                        For Each row In rows
                            Select Case row.Status
                                Case Models.EmployeeImportRowStatus.New
                                    Dim id = Await InsertEmployeeAsync(conn, tran, row, user)
                                    recordIds(row.EmployeeNo) = id
                                    result.Inserted += 1

                                Case Models.EmployeeImportRowStatus.Update
                                    Await UpdateEmployeeAsync(conn, tran, row, user)
                                    recordIds(row.EmployeeNo) = row.ExistingRecordId
                                    result.Updated += 1

                                Case Models.EmployeeImportRowStatus.Skip
                                    result.Skipped += 1

                                Case Else
                                    Throw New InvalidOperationException($"Row {row.RowNo} still has errors. Nothing was imported.")
                            End Select
                        Next

                        ' Superior: pagkatapos ma-insert lahat, para pwedeng kasama rin sa file ang superior.
                        For Each row In rows.Where(Function(r) (r.Status = Models.EmployeeImportRowStatus.New OrElse
                                                                r.Status = Models.EmployeeImportRowStatus.Update) AndAlso
                                                               Not String.IsNullOrWhiteSpace(r.SuperiorEmployeeNo))
                            Dim supId As Integer
                            If Not recordIds.TryGetValue(row.SuperiorEmployeeNo, supId) Then
                                supId = Await conn.ExecuteScalarAsync(Of Integer)(
                                    "SELECT TOP 1 RecordId FROM tblEmployee
                                     WHERE LTRIM(RTRIM(EmployeeNo)) = @No AND ISNULL(IsDeleted, 0) = 0 AND IsActive = 1",
                                    New With {.No = row.SuperiorEmployeeNo.Trim()}, tran)
                            End If
                            If supId <= 0 Then
                                Throw New InvalidOperationException($"Row {row.RowNo}: Superior '{row.SuperiorEmployeeNo}' not found. Nothing was imported.")
                            End If
                            Await conn.ExecuteAsync(
                                "UPDATE tblEmployeeEmployment SET SuperiorRecordId = @SupId, UpdatedAt = GETDATE(), UpdatedBy = @User
                                 WHERE RecordId = @RecordId",
                                New With {.SupId = supId, .User = user, .RecordId = recordIds(row.EmployeeNo)}, tran)
                        Next

                        tran.Commit()
                    Catch
                        tran.Rollback()
                        Throw
                    End Try
                End Using
            End Using

            Return result
        End Function

        ' =============================================
        ' NEW EMPLOYEE (4 tables)
        ' =============================================
        Private Shared Async Function InsertEmployeeAsync(conn As SqlConnection, tran As SqlTransaction,
                                                          row As Models.EmployeeImportRow, user As String) As Task(Of Integer)
            Dim p = row.Personal
            p.IsActive = True
            p.CreatedBy = user

            Dim recordId = Await conn.ExecuteScalarAsync(Of Integer)(PersonalInsertSql, p, tran)
            If recordId <= 0 Then Throw New InvalidOperationException($"Row {row.RowNo}: insert failed.")

            Dim em = row.Employment
            em.RecordId = recordId
            em.CreatedBy = user
            Await conn.ExecuteAsync(EmploymentInsertSql, em, tran)

            Dim ea = row.Earnings
            ea.RecordId = recordId
            ea.CreatedBy = user
            Await conn.ExecuteAsync(EarningsInsertSql, ea, tran)
            ' D13: unang row ng rate history (effective Date Joined)
            Await GlobalShared.Database.RateHistoryStore.CorrectLatestAsync(conn, tran, recordId, GlobalShared.Models.RateHistorySource.Import, user)

            Dim st = row.Statutory
            st.RecordId = recordId
            st.CreatedBy = user
            Await conn.ExecuteAsync(StatutoryInsertSql, st, tran)

            Return recordId
        End Function

        ' =============================================
        ' UPDATE EXISTING
        ' Blangkong cell = hindi binabago. Sinusunod ang parehong locks ng Employee screen:
        '  - Employment: MergeForTabSave (Type/Date Joined/Position/... naka-lock kapag may laman na);
        '    ang Date Regularization / Contract End ay pinupunan lang kapag blangko pa.
        '  - Earnings: kapag may rate na, hindi binabago ang Pay Cycle, rates at Minimum Wage (Actions ang daan).
        ' =============================================
        Private Shared Async Function UpdateEmployeeAsync(conn As SqlConnection, tran As SqlTransaction,
                                                          row As Models.EmployeeImportRow, user As String) As Task
            Dim id = row.ExistingRecordId
            Dim f = row.FilledColumns
            Dim C As Func(Of String, Boolean) = Function(h) f.Contains(h)

            ' ---- Personal ----
            Dim cur = Await conn.QuerySingleOrDefaultAsync(Of Models.EmployeeModel)(
                "SELECT * FROM tblEmployee WITH (UPDLOCK, ROWLOCK) WHERE RecordId = @RecordId", New With {.RecordId = id}, tran)
            If cur Is Nothing Then Throw New InvalidOperationException($"Row {row.RowNo}: employee {row.EmployeeNo} no longer exists.")

            Dim n = row.Personal
            With cur
                If C(EmpCols.LastName) Then .LastName = n.LastName
                If C(EmpCols.FirstName) Then .FirstName = n.FirstName
                If C(EmpCols.MiddleName) Then .MiddleName = n.MiddleName
                If C(EmpCols.Suffix) Then .Suffix = n.Suffix
                If C(EmpCols.BirthDate) Then .BirthDate = n.BirthDate
                If C(EmpCols.BirthPlace) Then .BirthPlace = n.BirthPlace
                If C(EmpCols.Gender) Then .Gender = n.Gender
                If C(EmpCols.CivilStatus) Then .CivilStatus = n.CivilStatus
                If C(EmpCols.Religion) Then .Religion = n.Religion
                If C(EmpCols.Citizenship) Then .Citizenship = n.Citizenship
                If C(EmpCols.EmailAddress) Then .EmailAddress = n.EmailAddress
                If C(EmpCols.ContactNo) Then .ContactNo = n.ContactNo
                If C(EmpCols.MailAddress1) Then .MailAddress1 = n.MailAddress1
                If C(EmpCols.MailAddress2) Then .MailAddress2 = n.MailAddress2
                If C(EmpCols.MailZipCode) Then .MailZipCode = n.MailZipCode
                If C(EmpCols.PermAddress1) Then .PermanentAddress1 = n.PermanentAddress1
                If C(EmpCols.PermAddress2) Then .PermanentAddress2 = n.PermanentAddress2
                If C(EmpCols.PermZipCode) Then .PermanentZipCode = n.PermanentZipCode
                .UpdatedBy = user
            End With
            Await conn.ExecuteAsync(PersonalUpdateSql, cur, tran)

            ' ---- Employment ----
            Dim curEm = Await conn.QuerySingleOrDefaultAsync(Of Models.EmployeeEmploymentModel)(
                "SELECT * FROM tblEmployeeEmployment WITH (UPDLOCK, ROWLOCK) WHERE RecordId = @RecordId", New With {.RecordId = id}, tran)

            Dim inc As Models.EmployeeEmploymentModel =
                If(curEm Is Nothing, New Models.EmployeeEmploymentModel(), Models.EmployeeEmploymentLockRules.CloneEmployment(curEm))
            Dim e = row.Employment
            inc.RecordId = id
            inc.CreatedBy = user
            inc.UpdatedBy = user
            If C(EmpCols.EmploymentType) Then inc.EmployeeStatus = e.EmployeeStatus
            If C(EmpCols.WorkSchedule) Then inc.EmploymentType = e.EmploymentType
            If C(EmpCols.Branch) Then inc.BranchId = e.BranchId
            If C(EmpCols.Department) Then inc.DepartmentId = e.DepartmentId
            If C(EmpCols.Position) Then inc.PositionId = e.PositionId
            If C(EmpCols.Category) Then inc.CategoryId = e.CategoryId
            If C(EmpCols.JobClass) Then inc.JobClassId = e.JobClassId
            If C(EmpCols.LeaveGroup) Then inc.LeaveGroupId = e.LeaveGroupId
            If C(EmpCols.ScheduleGroup) Then inc.ScheduleGroupId = e.ScheduleGroupId
            If C(EmpCols.DateJoined) Then inc.DateJoined = e.DateJoined
            If C(EmpCols.TimekeepingControlNo) Then inc.TimekeepingControlNo = e.TimekeepingControlNo

            Dim merged = Models.EmployeeEmploymentLockRules.MergeForTabSave(curEm, inc, initialSetup:=False)

            ' Pinupunan lang kapag blangko pa (kasama ang auto Date Regularization ng Regular)
            If Not merged.DateRegularization.HasValue AndAlso e.DateRegularization.HasValue AndAlso
               Models.EmployeeMovementRules.IsRegularType(merged.EmployeeStatus) Then
                merged.DateRegularization = e.DateRegularization
            End If
            If Not merged.ContractEndDate.HasValue AndAlso Models.EmployeeMovementRules.IsContractualType(merged.EmployeeStatus) Then
                merged.ContractEndDate = e.ContractEndDate
            End If

            Await conn.ExecuteAsync(If(curEm Is Nothing, EmploymentInsertSql, EmploymentUpdateSql), merged, tran)

            If curEm IsNot Nothing Then
                Dim after = Await conn.QuerySingleOrDefaultAsync(Of Models.EmployeeEmploymentModel)(
                    "SELECT * FROM tblEmployeeEmployment WHERE RecordId = @RecordId", New With {.RecordId = id}, tran)
                For Each ch In Models.EmployeeEmploymentLockRules.DescribeChanges(curEm, after)
                    Await conn.ExecuteAsync(
                        "INSERT INTO tblEmployeeMovement
                            (RecordId, MovementType, EffectiveDate, FromValue, ToValue, Remarks, CreatedAt, CreatedBy)
                         VALUES (@RecordId, @MovementType, @EffectiveDate, @FromValue, @ToValue, @Remarks, GETDATE(), @CreatedBy)",
                        New With {
                            .RecordId = id,
                            .MovementType = Models.MovementTypes.DetailsChanged,
                            .EffectiveDate = Date.Today,
                            .FromValue = ch.FromText,
                            .ToValue = ch.ToText,
                            .Remarks = "Excel import",
                            .CreatedBy = user
                        }, tran)
                Next
            End If

            ' ---- Earnings ----
            Dim curEa = Await conn.QuerySingleOrDefaultAsync(Of Models.EmployeeEarningsModel)(
                "SELECT * FROM tblEmployeeEarnings WITH (UPDLOCK, ROWLOCK) WHERE RecordId = @RecordId", New With {.RecordId = id}, tran)
            Dim a = row.Earnings
            Dim ea As Models.EmployeeEarningsModel = If(curEa, New Models.EmployeeEarningsModel With {.RecordId = id, .PayrollFlag = True, .PayBy = "Bank"})
            ea.RecordId = id
            ea.CreatedBy = user
            ea.UpdatedBy = user

            Dim hasRate = curEa IsNot Nothing AndAlso
                          ((curEa.BasicSalary.HasValue AndAlso curEa.BasicSalary.Value > 0D) OrElse
                           (curEa.DailyRate.HasValue AndAlso curEa.DailyRate.Value > 0D))

            If Not hasRate AndAlso a.PayCycle IsNot Nothing Then
                ' Wala pang rate: initial setup pa, kaya tanggap ang buong rate set ng file
                ea.PayCycle = a.PayCycle
                ea.BasicSalary = a.BasicSalary
                ea.DailyRate = a.DailyRate
                ea.HourlyRate = a.HourlyRate
                ea.DaysInYear = a.DaysInYear
                ea.WorkHourPer = a.WorkHourPer
                If C(EmpCols.MinimumWage) OrElse C(EmpCols.TaxFlag) Then ea.MinimumWage = a.MinimumWage
            End If
            If C(EmpCols.IncludeInPayroll) Then ea.PayrollFlag = a.PayrollFlag
            If C(EmpCols.PayBy) Then ea.PayBy = a.PayBy
            If C(EmpCols.Bank) Then ea.BankId = a.BankId
            If C(EmpCols.BankAccountNo) Then ea.BankAccount = a.BankAccount

            Await conn.ExecuteAsync(If(curEa Is Nothing, EarningsInsertSql, EarningsUpdateSql), ea, tran)
            ' D13: rate history (unang rate, o pagtatama ng huling row)
            Await GlobalShared.Database.RateHistoryStore.CorrectLatestAsync(conn, tran, id, GlobalShared.Models.RateHistorySource.Import, user)

            ' ---- Statutory ----
            Dim curSt = Await conn.QuerySingleOrDefaultAsync(Of Models.EmployeeStatutoryModel)(
                "SELECT * FROM tblEmployeeStatutory WITH (UPDLOCK, ROWLOCK) WHERE RecordId = @RecordId", New With {.RecordId = id}, tran)
            Dim s = row.Statutory
            Dim st As Models.EmployeeStatutoryModel = If(curSt, New Models.EmployeeStatutoryModel With {.RecordId = id})
            st.RecordId = id
            st.CreatedBy = user
            st.UpdatedBy = user
            If C(EmpCols.TIN) Then st.TIN = s.TIN
            If C(EmpCols.SSSNo) Then st.SSSNo = s.SSSNo
            If C(EmpCols.PhilHealthNo) Then st.PhilHealthNo = s.PhilHealthNo
            If C(EmpCols.PagIbigNo) Then st.PagIBIGNo = s.PagIBIGNo
            If C(EmpCols.PagIbigVoluntary) Then st.PagIBIGVoluntary = s.PagIBIGVoluntary

            Await conn.ExecuteAsync(If(curSt Is Nothing, StatutoryInsertSql, StatutoryUpdateSql), st, tran)
        End Function

        ' =============================================
        ' SQL (kapareho ng EmployeeRepository, para iisa ang columns na sinusulat)
        ' =============================================
        Private Const PersonalInsertSql As String = "
            INSERT INTO tblEmployee (
                EmployeeNo, FirstName, MiddleName, LastName, Suffix,
                BirthDate, BirthPlace, Gender, CivilStatus,
                Religion, Citizenship, EmailAddress, ContactNo,
                MailAddress1, MailAddress2, MailZipCode,
                PermanentAddress1, PermanentAddress2, PermanentZipCode,
                IsActive, CreatedAt, CreatedBy
            ) VALUES (
                @EmployeeNo, @FirstName, @MiddleName, @LastName, @Suffix,
                @BirthDate, @BirthPlace, @Gender, @CivilStatus,
                @Religion, @Citizenship, @EmailAddress, @ContactNo,
                @MailAddress1, @MailAddress2, @MailZipCode,
                @PermanentAddress1, @PermanentAddress2, @PermanentZipCode,
                @IsActive, GETDATE(), @CreatedBy
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);"

        Private Const PersonalUpdateSql As String = "
            UPDATE tblEmployee SET
                FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, Suffix = @Suffix,
                BirthDate = @BirthDate, BirthPlace = @BirthPlace, Gender = @Gender, CivilStatus = @CivilStatus,
                Religion = @Religion, Citizenship = @Citizenship, EmailAddress = @EmailAddress, ContactNo = @ContactNo,
                MailAddress1 = @MailAddress1, MailAddress2 = @MailAddress2, MailZipCode = @MailZipCode,
                PermanentAddress1 = @PermanentAddress1, PermanentAddress2 = @PermanentAddress2, PermanentZipCode = @PermanentZipCode,
                UpdatedAt = GETDATE(), UpdatedBy = @UpdatedBy
            WHERE RecordId = @RecordId"

        Private Const EmploymentInsertSql As String = "
            INSERT INTO tblEmployeeEmployment (
                RecordId, EmployeeStatus, EmploymentType,
                BranchId, DepartmentId, PositionId,
                CategoryId, JobClassId, SuperiorRecordId,
                LeaveGroupId, HolidayGroupId, ScheduleGroupId,
                DateJoined, DateRegularization, ContractEndDate,
                TimekeepingControlNo, CreatedAt, CreatedBy
            ) VALUES (
                @RecordId, @EmployeeStatus, @EmploymentType,
                @BranchId, @DepartmentId, @PositionId,
                @CategoryId, @JobClassId, @SuperiorRecordId,
                @LeaveGroupId, @HolidayGroupId, @ScheduleGroupId,
                @DateJoined, @DateRegularization, @ContractEndDate,
                @TimekeepingControlNo, GETDATE(), @CreatedBy
            )"

        Private Const EmploymentUpdateSql As String = "
            UPDATE tblEmployeeEmployment SET
                EmployeeStatus = @EmployeeStatus, EmploymentType = @EmploymentType,
                BranchId = @BranchId, DepartmentId = @DepartmentId, PositionId = @PositionId,
                CategoryId = @CategoryId, JobClassId = @JobClassId,
                LeaveGroupId = @LeaveGroupId, ScheduleGroupId = @ScheduleGroupId,
                DateJoined = @DateJoined, DateRegularization = @DateRegularization, ContractEndDate = @ContractEndDate,
                TimekeepingControlNo = @TimekeepingControlNo,
                UpdatedAt = GETDATE(), UpdatedBy = @UpdatedBy
            WHERE RecordId = @RecordId"

        Private Const EarningsInsertSql As String = "
            INSERT INTO tblEmployeeEarnings (
                RecordId, BasicSalary, DailyRate, HourlyRate,
                DaysInYear, WorkHourPer, PayrollFlag, MinimumWage,
                PayCycle, PayBy, BankId, BankAccount,
                CreatedAt, CreatedBy
            ) VALUES (
                @RecordId, @BasicSalary, @DailyRate, @HourlyRate,
                @DaysInYear, @WorkHourPer, @PayrollFlag, @MinimumWage,
                @PayCycle, @PayBy, @BankId, @BankAccount,
                GETDATE(), @CreatedBy
            )"

        Private Const EarningsUpdateSql As String = "
            UPDATE tblEmployeeEarnings SET
                BasicSalary = @BasicSalary, DailyRate = @DailyRate, HourlyRate = @HourlyRate,
                DaysInYear = @DaysInYear, WorkHourPer = @WorkHourPer,
                PayrollFlag = @PayrollFlag, MinimumWage = @MinimumWage,
                PayCycle = @PayCycle, PayBy = @PayBy, BankId = @BankId, BankAccount = @BankAccount,
                UpdatedAt = GETDATE(), UpdatedBy = @UpdatedBy
            WHERE RecordId = @RecordId"

        Private Const StatutoryInsertSql As String = "
            INSERT INTO tblEmployeeStatutory (
                RecordId, TIN, SSSNo, PagIBIGNo,
                PagIBIGVoluntary, PhilHealthNo, FixTax,
                CreatedAt, CreatedBy
            ) VALUES (
                @RecordId, @TIN, @SSSNo, @PagIBIGNo,
                @PagIBIGVoluntary, @PhilHealthNo, @FixTax,
                GETDATE(), @CreatedBy
            )"

        Private Const StatutoryUpdateSql As String = "
            UPDATE tblEmployeeStatutory SET
                TIN = @TIN, SSSNo = @SSSNo, PagIBIGNo = @PagIBIGNo,
                PagIBIGVoluntary = @PagIBIGVoluntary, PhilHealthNo = @PhilHealthNo,
                UpdatedAt = GETDATE(), UpdatedBy = @UpdatedBy
            WHERE RecordId = @RecordId"

    End Class

End Namespace
