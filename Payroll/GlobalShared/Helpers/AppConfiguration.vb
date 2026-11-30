Imports Microsoft.Extensions.Configuration
Imports Payroll.DBConnection.Services

Namespace GlobalShared.Database
    Public Module AppConfiguration
        Private _config As IConfiguration

        Public ReadOnly Property ConnectionString As String
            Get
                ' 1. Unahing tignan kung may LOCAL settings na naka-set sa computer na ito
                '    (C:\ProgramData\PayrollApp, via Database Settings / PIN sa Login screen).
                '    Dito papasok ang mga pagbabago kapag nagbago ang IP/server
                '    (hal. dahil sa FortiGate) - hindi na kailangang i-rebuild ang app.
                Dim settingsService As New DatabaseConnectionSettingsService()
                Dim localSettings = settingsService.Load()

                If Not String.IsNullOrWhiteSpace(localSettings.ServerAddress) Then
                    Dim plainPassword = settingsService.GetDecryptedSqlPassword(localSettings)
                    Return settingsService.BuildConnectionString(localSettings, plainPassword)
                End If

                ' 2. Developer fallback lang: appsettings.json sa tabi ng exe (Debug build lang ito kinokopya,
                '    at hindi na ito kasama sa repo). Sa installed na app, walang ganitong file, kaya
                '    "Not configured" -> lalabas ang Connection Setup screen.
                Return If(_config?.GetConnectionString("PayrollDB"), String.Empty)
            End Get
        End Property

        ''' <summary>
        ''' Server / Database na gagamitin, at kung saan ito galing - para sa Connection Setup screen at sa
        ''' tooltip sa Login. Walang password at hindi nagde-decrypt.
        ''' </summary>
        Public Function Describe() As (Server As String, Database As String, Source As String)
            Try
                Dim localSettings = New DatabaseConnectionSettingsService().Load()
                If Not String.IsNullOrWhiteSpace(localSettings.ServerAddress) Then
                    Return (localSettings.ServerAddress, localSettings.DatabaseName, "This computer's Database Settings")
                End If

                Dim fallback = _config?.GetConnectionString("PayrollDB")
                If Not String.IsNullOrWhiteSpace(fallback) Then
                    Dim b As New System.Data.SqlClient.SqlConnectionStringBuilder(fallback)
                    Return (b.DataSource, b.InitialCatalog, "appsettings.json (developer)")
                End If
            Catch
                ' tuloy lang - "Not configured"
            End Try

            Return ("(not set)", "(not set)", "Not configured")
        End Function

        Public Sub Initialize()
            ' optional:=True - hindi na required ang appsettings.json (hindi na ito ini-install sa users).
            _config = New ConfigurationBuilder() _
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory) _
            .AddJsonFile("appsettings.json", optional:=True) _
            .Build()
        End Sub
    End Module

End Namespace
