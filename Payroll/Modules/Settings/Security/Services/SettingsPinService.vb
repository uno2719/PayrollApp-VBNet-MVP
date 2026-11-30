Imports System.IO
Imports System.Text.Json
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Services

Namespace SettingsSecurity.Services

    ' Naka-hash (hindi encrypted/reversible) ang PIN dito - kailangan lang
    ' natin i-VERIFY kung tugma, hindi natin kailangang "ibalik" ang plain
    ' PIN kahit kailan. Parehong PBKDF2 approach gaya ng password ng users.
    '
    ' Nasa C:\ProgramData\PayrollApp\settingspin.json (isa bawat PC, tingnan ang AppDataPaths).
    ' Read lang ito ng ordinaryong Windows user, kaya ang app na naka-"Run as administrator"
    ' lang ang makakapag-set o makakapagpalit ng PIN. Hindi na binabasa ang lumang PIN sa %APPDATA%.
    Public Class SettingsPinService
        Implements ISettingsPinService

        Private ReadOnly _filePath As String

        Public Sub New()
            ' Huwag gumawa ng folder dito: ang elevated SetPin lang ang gumagawa at nagse-secure nito.
            _filePath = AppDataPaths.MachineFile(AppDataPaths.PinFileName)
        End Sub

        Public Function HasPin() As Boolean Implements ISettingsPinService.HasPin
            Return LoadPin().IsSet
        End Function

        Public Function VerifyPin(enteredPin As String) As Boolean Implements ISettingsPinService.VerifyPin
            Dim stored = LoadPin()
            If Not stored.IsSet Then Return False

            Return PasswordHasher.VerifyPassword(enteredPin, stored.PinHash, stored.PinSalt)
        End Function

        ''' <summary>Elevated lang (Run as administrator). Kung hindi, UnauthorizedAccessException.</summary>
        Public Sub SetPin(newPin As String) Implements ISettingsPinService.SetPin
            AppDataPaths.EnsureSecuredMachineFolder()

            Dim hashResult = PasswordHasher.HashPassword(newPin)

            Dim pin As New Models.SettingsPin With {
                .PinHash = hashResult.Hash,
                .PinSalt = hashResult.Salt,
                .IsSet = True
            }

            Dim options = New JsonSerializerOptions With {.WriteIndented = True}
            Dim json = JsonSerializer.Serialize(pin, options)

            File.WriteAllText(_filePath, json)
        End Sub

        Private Function LoadPin() As Models.SettingsPin
            Try
                If Not File.Exists(_filePath) Then
                    Return New Models.SettingsPin()
                End If

                Dim json = File.ReadAllText(_filePath)
                Return If(JsonSerializer.Deserialize(Of Models.SettingsPin)(json), New Models.SettingsPin())
            Catch ex As Exception
                Return New Models.SettingsPin()
            End Try
        End Function

    End Class

End Namespace
