' File: Modules/Settings/SysConfig/GeneralSettings/Services/GeneralSettingsService.vb
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Logging

Namespace GeneralSettings.Services
    Public Class GeneralSettingsService
        Implements IGeneralSettingsService

        Private ReadOnly _repository As Data.IGeneralSettingsRepository

        ' Ang dalawang ito lang ang tinatanggap na value para sa SSS /
        ' PhilHealth basis - kapareho ng nasa ComboBoxEdit sa View. Dito
        ' din naka-sentro ang listahan para hindi mag-drift ang UI at
        ' ang validation (kung magdagdag ka ng bagong basis, dalawang
        ' lugar lang ang babaguhin: dito at sa ucGeneralSettings).
        Private Shared ReadOnly AllowedStatutoryBasis As String() = {
            "Progressive Earnings", "Fixed Basic"
        }

        Public Sub New(repository As Data.IGeneralSettingsRepository)
            _repository = repository
        End Sub

        Public Async Function GetAsync() As Task(Of GeneralSettingsModel) _
            Implements IGeneralSettingsService.GetAsync

            Return Await _repository.GetAsync()
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa SaveAsyncCore.
        Public Async Function SaveAsync(item As GeneralSettingsModel, userName As String) As Task(Of GeneralSettingsSaveResult) _
            Implements IGeneralSettingsService.SaveAsync
            Dim before = Await GetAsync()
            Dim r = Await SaveAsyncCore(item, userName)
            If r IsNot Nothing AndAlso r.Success Then
                Dim changed = AuditTrail.Changes(before, item)
                If changed.Count > 0 Then
                    Await AuditTrail.WriteAsync(AuditModule.Settings, AuditAction.Update, "General settings", "General",
                                                "General Settings: " & String.Join(", ", changed.Keys), changed, userName:=userName)
                End If
            End If
            Return r
        End Function

        Private Async Function SaveAsyncCore(item As GeneralSettingsModel, userName As String) As Task(Of GeneralSettingsSaveResult)

            ' --- Payroll Parameters ---
            If item.BonusCeiling < 0D Then
                Return Fail("Bonus Ceiling cannot be negative.")
            End If

            ' 365 o 366 ang karaniwan, pero may kompanyang gumagamit ng
            ' 313 / 261 (working days) bilang divisor - kaya maluwag ang
            ' range, basta hindi zero o imposible.
            If item.TotalDaysPerYear < 1 OrElse item.TotalDaysPerYear > 366 Then
                Return Fail("Total Days Per Year must be between 1 and 366.")
            End If

            If item.WorkHourPerDay <= 0D OrElse item.WorkHourPerDay > 24D Then
                Return Fail("Work Hour Per Day must be greater than 0 and not more than 24.")
            End If

            ' 30 ang default (katumbas ng isang buwan); may kompanyang 26 (6-day week) o 21.75, kaya
            ' maluwag ang range, basta hindi zero o lampas sa isang buwan.
            If item.DailyRateMonthlyFactor <= 0D OrElse item.DailyRateMonthlyFactor > 31D Then
                Return Fail("Daily Rate Monthly Factor must be greater than 0 and not more than 31.")
            End If

            If item.AmountPrecision < 0 OrElse item.AmountPrecision > 6 Then
                Return Fail("Amount Precision must be between 0 and 6.")
            End If

            If item.PercentPrecision < 0 OrElse item.PercentPrecision > 6 Then
                Return Fail("Percent Precision must be between 0 and 6.")
            End If

            ' --- Employment ---
            ' Maluwag ang range dahil nagbabago ang polisiya (dati 6, ngayon 5 buwan). Tandaan: sa pagkaalam ko,
            ' 6 na buwan ang karaniwang itinatakda ng Labor Code bilang pinakamahaba - kumpirmahin sa HR.
            If item.ProbationMonths < 1 OrElse item.ProbationMonths > 12 Then
                Return Fail("Probation Period must be between 1 and 12 months.")
            End If

            ' Default na haba ng kontrata ng Contractual (Contract End = Date Joined + buwan - 1 araw).
            If item.ContractMonths < 1 OrElse item.ContractMonths > 24 Then
                Return Fail("Contract Period must be between 1 and 24 months.")
            End If

            ' --- Files ---
            ' Hindi sinusuri dito kung maabot ang folder (iba-iba ang PC; may "Test" button sa screen). Ang tinitiyak lang:
            ' buong path (UNC o may drive letter). Ang bawat upload ay nagtsi-check ulit mula sa PC ng nag-a-upload.
            If Not String.IsNullOrWhiteSpace(item.FileStorageRoot) Then
                Dim root As String = item.FileStorageRoot.Trim()
                If root.Length > 400 Then Return Fail("Files Folder is too long (maximum 400 characters).")
                If Not System.IO.Path.IsPathRooted(root) Then
                    Return Fail("Files Folder must be a full path, such as \\server\share\PayrollFiles.")
                End If
            End If

            ' --- Code Mapping ---
            ' Basic Salary Code (+) lang ang required: wala kang maibabatay
            ' na earnings kung wala nito. Ang iba ay opsyonal - may mga
            ' kompanyang walang Early Out o Late policy, at pwedeng hindi
            ' pa na-set up ang Deduction codes sa unang Save.
            If Not item.BasicSalaryCodePlusId.HasValue Then
                Return Fail("Basic Salary Code (+) is required.")
            End If

            ' --- Statutory Basis ---
            If Not AllowedStatutoryBasis.Contains(item.SSSBasedOn) Then
                Return Fail("SSS Based on must be either 'Progressive Earnings' or 'Fixed Basic'.")
            End If

            If Not AllowedStatutoryBasis.Contains(item.PhilHealthBasedOn) Then
                Return Fail("PhilHealth Based on must be either 'Progressive Earnings' or 'Fixed Basic'.")
            End If

            ' GeneralSettingsId = 0 pag wala pang na-Insert kailanman
            ' (bagong install) - iisa lang ang row na ito magpakailanman,
            ' kaya first Save = Insert, lahat ng susunod = Update.
            If item.GeneralSettingsId = 0 Then
                Await _repository.InsertAsync(item, userName)
            Else
                Await _repository.UpdateAsync(item, userName)
            End If

            Return New GeneralSettingsSaveResult With {.Success = True}
        End Function

        Private Shared Function Fail(message As String) As GeneralSettingsSaveResult
            Return New GeneralSettingsSaveResult With {.Success = False, .ErrorMessage = message}
        End Function

    End Class
End Namespace