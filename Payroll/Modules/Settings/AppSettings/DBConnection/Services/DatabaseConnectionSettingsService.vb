Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports Payroll.GlobalShared.Helpers

Namespace DBConnection.Services

    Public Class DatabaseConnectionSettingsService
        Implements IDatabaseConnectionSettingsService

        ' Nasa C:\ProgramData\PayrollApp (isa bawat PC). Kung wala pa roon, binabasa pa rin ang dating
        ' %APPDATA%\PayrollApp para hindi masira ang mga PC na naka-setup na (tingnan ang AppDataPaths).
        Private ReadOnly _machinePath As String
        Private ReadOnly _legacyPath As String

        Public Sub New()
            ' Huwag gumawa ng folder dito: ang elevated na proseso lang ang gumagawa at nagse-secure nito.
            _machinePath = AppDataPaths.MachineFile(AppDataPaths.ConnectionFileName)
            _legacyPath = AppDataPaths.LegacyFile(AppDataPaths.ConnectionFileName)
        End Sub

        ''' <summary>Ang binabasang file: machine file kung meron, kung wala ay ang lumang per-user file.</summary>
        Private ReadOnly Property ReadPath As String
            Get
                Return If(File.Exists(_machinePath), _machinePath, _legacyPath)
            End Get
        End Property

        ''' <summary>
        ''' (Elevated lang) Sinisiguradong may connectionsettings.json sa machine folder at puwede itong i-update
        ''' ng Users (para gumana ang PIN flow sa Login kahit hindi elevated). Kung wala pa, kinokopya ang lumang
        ''' per-user settings (kung meron), kung wala ay blangkong settings. True kapag may nakopyang lumang settings.
        ''' </summary>
        Public Function PrepareMachineFile() As Boolean
            AppDataPaths.EnsureSecuredMachineFolder()

            Dim migrated = False
            If Not File.Exists(_machinePath) Then
                If File.Exists(_legacyPath) Then
                    File.Copy(_legacyPath, _machinePath)
                    migrated = True
                Else
                    Dim emptyJson = JsonSerializer.Serialize(New Models.DatabaseConnectionSettings(),
                                                             New JsonSerializerOptions With {.WriteIndented = True})
                    File.WriteAllText(_machinePath, emptyJson)
                End If
            End If

            AppDataPaths.GrantUsersModify(_machinePath)
            Return migrated
        End Function

        Public Function Load() As Models.DatabaseConnectionSettings _
            Implements IDatabaseConnectionSettingsService.Load

            Try
                Dim filePath = ReadPath
                If Not File.Exists(filePath) Then
                    Return New Models.DatabaseConnectionSettings()
                End If

                Dim json = File.ReadAllText(filePath)
                Return If(JsonSerializer.Deserialize(Of Models.DatabaseConnectionSettings)(json), New Models.DatabaseConnectionSettings())
            Catch ex As Exception
                Return New Models.DatabaseConnectionSettings()
            End Try
        End Function

        Public Sub Save(settings As Models.DatabaseConnectionSettings, plainSqlPassword As String) _
            Implements IDatabaseConnectionSettingsService.Save

            ' Sa ngayon, SqlServerAuthentication lang ang aktibong ginagamit
            ' (WindowsAuthentication ay reserved pa lang) - pero panatilihin
            ' natin ang check na ito para future-proof, kapag na-activate na.
            If settings.AuthenticationType = Models.DbAuthenticationType.SqlServerAuthentication Then

                If Not String.IsNullOrEmpty(plainSqlPassword) Then
                    ' May binagong password - i-encrypt at gamitin ito.
                    settings.SqlPasswordEncrypted = EncryptString(plainSqlPassword)
                Else
                    ' Blangko ang password field - HINDI ito nangangahulugang
                    ' gustong i-clear ni user ang password, kundi dahil sinadya
                    ' natin itong huwag ipakita ulit (tingnan ang LoadSettings sa
                    ' Presenter). Panatilihin ang dati nang naka-save na encrypted
                    ' password, huwag i-wipe.
                    Dim existing = Load()
                    settings.SqlPasswordEncrypted = existing.SqlPasswordEncrypted
                End If

            Else
                settings.SqlPasswordEncrypted = String.Empty
            End If

            Dim options = New JsonSerializerOptions With {.WriteIndented = True}
            Dim json = JsonSerializer.Serialize(settings, options)

            ' Elevated: gagawin/ise-secure ang folder at file. Hindi elevated: puwede lang kung may machine file na
            ' na-setup ng administrator (may Modify ang Users doon). Hindi na sine-save sa %APPDATA%.
            If AppDataPaths.IsElevated() Then
                PrepareMachineFile()
            ElseIf Not File.Exists(_machinePath) Then
                Throw New UnauthorizedAccessException(AppDataPaths.NeedsAdminMessage("the database connection settings"))
            End If

            Try
                File.WriteAllText(_machinePath, json)
            Catch ex As UnauthorizedAccessException
                Throw New UnauthorizedAccessException(AppDataPaths.NeedsAdminMessage("the database connection settings"), ex)
            End Try

            ' #12: bagong settings -> linisin ang naka-cache na connection string ng app.
            Global.Payroll.GlobalShared.Database.AppConfiguration.InvalidateConnectionCache()

        End Sub

        Public Function GetDecryptedSqlPassword(settings As Models.DatabaseConnectionSettings) As String _
            Implements IDatabaseConnectionSettingsService.GetDecryptedSqlPassword

            If String.IsNullOrEmpty(settings.SqlPasswordEncrypted) Then
                Return String.Empty
            End If

            Return DecryptString(settings.SqlPasswordEncrypted)
        End Function

        Public Function BuildConnectionString(settings As Models.DatabaseConnectionSettings, plainPassword As String) As String _
            Implements IDatabaseConnectionSettingsService.BuildConnectionString

            Dim builder As New System.Data.SqlClient.SqlConnectionStringBuilder With {
                .DataSource = settings.ServerAddress,
                .InitialCatalog = settings.DatabaseName
            }

            If settings.AuthenticationType = Models.DbAuthenticationType.WindowsAuthentication Then
                ' Reserved path - hindi pa aktibong ginagamit/tine-test.
                builder.IntegratedSecurity = True
            Else
                builder.IntegratedSecurity = False
                builder.UserID = settings.SqlUsername
                builder.Password = plainPassword
            End If

            Return builder.ConnectionString

        End Function

        ' ===================================================
        ' DPAPI ENCRYPTION - naka-tali sa MISMONG COMPUTER na ito
        ' (LocalMachine scope, hindi CurrentUser) - kaya kahit sinong
        ' Windows user ang naka-login sa parehong computer, gagana pa
        ' rin ang pag-decrypt. Pero kung kokopyahin ang file papunta
        ' sa IBANG computer, HINDI na ito mabubuksan doon - dagdag
        ' proteksyon kung sakaling ma-leak/ma-copy ang config file.
        ' ===================================================

        Private Shared Function EncryptString(plainText As String) As String
            Dim plainBytes = Encoding.UTF8.GetBytes(plainText)
            Dim encryptedBytes = ProtectedData.Protect(
                plainBytes, Nothing, DataProtectionScope.LocalMachine)

            Return Convert.ToBase64String(encryptedBytes)
        End Function

        Private Shared Function DecryptString(encryptedText As String) As String
            Dim encryptedBytes = Convert.FromBase64String(encryptedText)
            Dim plainBytes = ProtectedData.Unprotect(
                encryptedBytes, Nothing, DataProtectionScope.LocalMachine)

            Return Encoding.UTF8.GetString(plainBytes)
        End Function

    End Class

End Namespace