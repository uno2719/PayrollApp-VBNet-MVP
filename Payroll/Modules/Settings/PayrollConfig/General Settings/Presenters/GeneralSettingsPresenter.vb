' File: Modules/Settings/SysConfig/GeneralSettings/Presenters/GeneralSettingsPresenter.vb
Imports System.Linq
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollSettings.Data

Namespace GeneralSettings.Presenters
    Public Class GeneralSettingsPresenter

        Private ReadOnly _view As Views.IGeneralSettingsView
        Private ReadOnly _service As Services.IGeneralSettingsService

        ' Direktang repository ang tinatanggap para sa dropdown lookups -
        ' parehong pattern ng CompanyPresenter na tumatanggap ng
        ' IEmployeeRepository para sa Contact Person picker. Hindi na
        ' kailangan ng bagong Service layer para sa read-only na listahan.
        Private ReadOnly _compensationRepository As ICompensationRepository
        Private ReadOnly _flaggedEntryRepository As IPayrollFlaggedEntryRepository

        Private ReadOnly _userName As String

        Private _current As GeneralSettingsModel

        Public Sub New(
            view As Views.IGeneralSettingsView,
            service As Services.IGeneralSettingsService,
            compensationRepository As ICompensationRepository,
            flaggedEntryRepository As IPayrollFlaggedEntryRepository,
            userName As String)

            _view = view
            _service = service
            _compensationRepository = compensationRepository
            _flaggedEntryRepository = flaggedEntryRepository
            _userName = userName
        End Sub

        Public Async Function LoadAsync() As Task
            _current = Await _service.GetAsync()
            If _current Is Nothing Then
                ' Bagong install pa - mga default na nakalagay na sa model
                ' ang ipapakita, at Insert ang mangyayari sa unang Save.
                _current = New GeneralSettingsModel()
            End If

            ' I-bind muna ang dalawang code lists bago i-set ang mga Id -
            ' kailangan ito ng LookUpEdit para maipakita ang tamang
            ' selection (kapareho ng SetEmployeeList sa CompanyPresenter).
            ' D22: kasama ang naka-map na code kahit inactive na (para hindi mawala sa Save).
            Await LoadCodeListsAsync(MappedIds(_current))

            _view.BonusCeiling = _current.BonusCeiling
            _view.TotalDaysPerYear = _current.TotalDaysPerYear
            _view.WorkHourPerDay = _current.WorkHourPerDay
            _view.AmountPrecision = _current.AmountPrecision
            _view.PercentPrecision = _current.PercentPrecision
            _view.DailyRateMonthlyFactor = _current.DailyRateMonthlyFactor
            _view.ProbationMonths = _current.ProbationMonths
            _view.ContractMonths = _current.ContractMonths
            _view.FileStorageRoot = _current.FileStorageRoot

            _view.BasicSalaryCodePlusId = _current.BasicSalaryCodePlusId
            _view.BasicSalaryCodeMinusId = _current.BasicSalaryCodeMinusId
            _view.AbsentCodeId = _current.AbsentCodeId
            _view.LateInCodeId = _current.LateInCodeId
            _view.EarlyOutCodeId = _current.EarlyOutCodeId
            _view.LoanRefundCodeId = _current.LoanRefundCodeId
            _view.NightDiffCodeId = _current.NightDiffCodeId

            _view.SSSBasedOn = _current.SSSBasedOn
            _view.PhilHealthBasedOn = _current.PhilHealthBasedOn
        End Function

        Public Async Function SaveAsync() As Task
            _current.BonusCeiling = _view.BonusCeiling
            _current.TotalDaysPerYear = _view.TotalDaysPerYear
            _current.WorkHourPerDay = _view.WorkHourPerDay
            _current.AmountPrecision = _view.AmountPrecision
            _current.PercentPrecision = _view.PercentPrecision
            _current.DailyRateMonthlyFactor = _view.DailyRateMonthlyFactor
            _current.ProbationMonths = _view.ProbationMonths
            _current.ContractMonths = _view.ContractMonths
            _current.FileStorageRoot = If(String.IsNullOrWhiteSpace(_view.FileStorageRoot), Nothing, _view.FileStorageRoot.Trim())

            _current.BasicSalaryCodePlusId = _view.BasicSalaryCodePlusId
            _current.BasicSalaryCodeMinusId = _view.BasicSalaryCodeMinusId
            _current.AbsentCodeId = _view.AbsentCodeId
            _current.LateInCodeId = _view.LateInCodeId
            _current.EarlyOutCodeId = _view.EarlyOutCodeId
            _current.LoanRefundCodeId = _view.LoanRefundCodeId
            _current.NightDiffCodeId = _view.NightDiffCodeId

            _current.SSSBasedOn = _view.SSSBasedOn
            _current.PhilHealthBasedOn = _view.PhilHealthBasedOn

            ' D22: suriin ang Compensation na naka-map (Rate / Input unit) bago i-save.
            Dim mappingError = Await CheckCompensationMappingAsync(_current)
            If mappingError IsNot Nothing Then
                _view.ShowError(mappingError)
                Return
            End If

            Dim result = Await _service.SaveAsync(_current, _userName)

            If Not result.Success Then
                _view.ShowError(result.ErrorMessage)
                Return
            End If

            ' I-reload para makuha ang bagong GeneralSettingsId pagkatapos
            ' ng unang Insert - kung hindi, mag-i-Insert ulit ang susunod
            ' na Save at magkakaroon ng pangalawang row.
            _current = Await _service.GetAsync()
            _view.ShowMessage("General Settings saved.")
        End Function

        ''' <summary>
        ''' D22: Night Diff. Code = Hours/Minutes na Rate &lt; 1, o Amount; Basic Salary Code (+) = Rate 1.
        ''' Nothing = OK. Sariwang basa mula sa database (baka binago ang Compensation habang bukas ang screen).
        ''' </summary>
        Private Async Function CheckCompensationMappingAsync(item As GeneralSettingsModel) As Task(Of String)
            If Not item.NightDiffCodeId.HasValue AndAlso Not item.BasicSalaryCodePlusId.HasValue Then Return Nothing

            Dim all = Await _compensationRepository.GetAllAsync()

            If item.NightDiffCodeId.HasValue Then
                If item.BasicSalaryCodePlusId.HasValue AndAlso item.BasicSalaryCodePlusId.Value = item.NightDiffCodeId.Value Then
                    Return "Night Diff. Code cannot be the same code as Basic Salary Code (+)."
                End If
                Dim nd = all.FirstOrDefault(Function(c) c.Id = item.NightDiffCodeId.Value)
                Dim ndError = CompensationRateRules.NightDiffMappingError(nd)
                If ndError IsNot Nothing Then Return ndError
            End If

            If item.BasicSalaryCodePlusId.HasValue Then
                Dim basic = all.FirstOrDefault(Function(c) c.Id = item.BasicSalaryCodePlusId.Value)
                Dim basicError = CompensationRateRules.BasicCodeError(basic)
                If basicError IsNot Nothing Then Return basicError
            End If

            Return Nothing
        End Function

        ' Active codes lang ang ipinapakita sa dropdown - kung na-deactivate
        ' ang isang code, hindi na siya dapat mapili bilang bagong mapping.
        ' (Kung naka-save na siya dati, mananatili pa rin ang Id sa database;
        ' blangko lang ang ipapakita ng LookUpEdit.)
        ''' <summary>
        ''' D22: tinatawag kapag binuksan ULIT ang General Settings (naka-cache ang screen hanggang mag-logout).
        ''' Ang mga dropdown list lang ang nire-refresh; ang mga napili at ang ibang field (kahit hindi pa naka-save) ay naiiwan.
        ''' </summary>
        Public Async Function RefreshCodeListsAsync() As Task
            Dim selected As New GeneralSettingsModel With {
                .BasicSalaryCodePlusId = _view.BasicSalaryCodePlusId,
                .BasicSalaryCodeMinusId = _view.BasicSalaryCodeMinusId,
                .AbsentCodeId = _view.AbsentCodeId,
                .LateInCodeId = _view.LateInCodeId,
                .EarlyOutCodeId = _view.EarlyOutCodeId,
                .LoanRefundCodeId = _view.LoanRefundCodeId,
                .NightDiffCodeId = _view.NightDiffCodeId}

            Await LoadCodeListsAsync(MappedIds(selected))

            _view.BasicSalaryCodePlusId = selected.BasicSalaryCodePlusId
            _view.BasicSalaryCodeMinusId = selected.BasicSalaryCodeMinusId
            _view.AbsentCodeId = selected.AbsentCodeId
            _view.LateInCodeId = selected.LateInCodeId
            _view.EarlyOutCodeId = selected.EarlyOutCodeId
            _view.LoanRefundCodeId = selected.LoanRefundCodeId
            _view.NightDiffCodeId = selected.NightDiffCodeId
        End Function

        Private Shared Function MappedIds(item As GeneralSettingsModel) As HashSet(Of Integer)
            Dim ids As New HashSet(Of Integer)()
            If item Is Nothing Then Return ids
            For Each id In {item.BasicSalaryCodePlusId, item.BasicSalaryCodeMinusId, item.AbsentCodeId, item.LateInCodeId,
                            item.EarlyOutCodeId, item.LoanRefundCodeId, item.NightDiffCodeId}
                If id.HasValue Then ids.Add(id.Value)
            Next
            Return ids
        End Function

        ' Active codes lang, PLUS ang kasalukuyang naka-map kahit inactive na (may "(inactive)" sa Description),
        ' para hindi maging blangko ang dropdown at hindi mabura ang mapping sa susunod na Save.
        ' Paalala: magkaibang table ang Compensation at Deduction, kaya puwedeng magkapareho ang Id nila -
        ' walang problema iyon dahil hiwalay ang dalawang listahan.
        Private Async Function LoadCodeListsAsync(keepIds As HashSet(Of Integer)) As Task
            Dim compensations = Await _compensationRepository.GetAllAsync()
            _view.SetCompensationCodes(
                compensations _
                    .Where(Function(c) c.IsActive OrElse keepIds.Contains(c.Id)) _
                    .OrderBy(Function(c) c.Code) _
                    .Select(Function(c) New LookupModel With {
                        .Id = c.Id, .Code = c.Code, .Name = c.Description & If(c.IsActive, "", " (inactive)")}) _
                    .ToList())

            Dim deductions = Await _flaggedEntryRepository.GetAllAsync("tblDeduction")
            _view.SetDeductionCodes(
                deductions _
                    .Where(Function(d) d.IsActive OrElse keepIds.Contains(d.Id)) _
                    .OrderBy(Function(d) d.Code) _
                    .Select(Function(d) New LookupModel With {
                        .Id = d.Id, .Code = d.Code, .Name = d.Description & If(d.IsActive, "", " (inactive)")}) _
                    .ToList())
        End Function

    End Class
End Namespace