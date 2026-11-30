Imports Microsoft.Extensions.Configuration
Imports Payroll.DBConnection.Services

Namespace GlobalShared.Database
    Public Module AppConfiguration
        Private _config As IConfiguration

        ' ---------------------------------------------------------------- #12 Connection string cache
        ' Dati: BAWAT DB call (DbConnectionFactory.CreateConnection) ay nagbabasa ng file sa ProgramData
        ' at nagde-decrypt (DPAPI) ng password. Ngayon: isang beses lang, tapos naka-cache sa memory.
        ' Kailan nililinis ang cache (InvalidateConnectionCache):
        '   - pagkatapos mag-Save sa Database Settings (DatabaseConnectionSettingsService.Save)
        '   - sa simula ng bawat DbStartupCheck.Run (Retry sa Connection Setup), kasi baka binago ng
        '     administrator ang settings sa labas ng app (hal. "Payroll.exe --db-settings")
        ' Hindi kina-cache ang blangko (Not configured) at ang error - para laging subukan ulit.
        Private _cachedConnectionString As String
        Private ReadOnly _cacheLock As New Object()

        Public ReadOnly Property ConnectionString As String
            Get
                Dim cached = Threading.Volatile.Read(_cachedConnectionString)
                If cached IsNot Nothing Then Return cached

                SyncLock _cacheLock
                    If _cachedConnectionString Is Nothing Then
                        Dim built = BuildConnectionStringFromSettings()   ' puwedeng mag-throw (hal. DPAPI) -> hindi naka-cache
                        If String.IsNullOrWhiteSpace(built) Then Return String.Empty
                        Threading.Volatile.Write(_cachedConnectionString, built)
                    End If
                    Return _cachedConnectionString
                End SyncLock
            End Get
        End Property

        ''' <summary>Linisin ang naka-cache na connection string; babasahin ulit ang settings sa susunod na gamit.</summary>
        Public Sub InvalidateConnectionCache()
            SyncLock _cacheLock
                Threading.Volatile.Write(_cachedConnectionString, Nothing)
            End SyncLock
        End Sub

        Private Function BuildConnectionStringFromSettings() As String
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
        End Function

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
