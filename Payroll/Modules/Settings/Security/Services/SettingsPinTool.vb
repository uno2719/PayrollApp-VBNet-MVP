Imports Payroll.GlobalShared.Helpers

Namespace SettingsSecurity.Services

    ' Command-line tool lang ito - hindi kailangan ng DB connection dito,
    ' kaya gagana ito kahit sirang-sira ang connection settings mo.
    '
    ' Kailangang naka-"Run as administrator" ang Command Prompt (para hindi ma-reset ng
    ' ordinaryong user ang PIN). Ginagawa rin nito ang C:\ProgramData\PayrollApp at inihahanda
    ' ang connectionsettings.json (inililipat ang lumang settings sa %APPDATA% kung meron).
    Public Module SettingsPinTool

        Public Function SetSettingsPin(newPin As String) As String

            If String.IsNullOrWhiteSpace(newPin) OrElse newPin.Length < 4 Then
                Return "The PIN must be at least 4 characters."
            End If

            If Not AppDataPaths.IsElevated() Then
                Return "Administrator rights are required to set the Settings PIN." & Environment.NewLine & Environment.NewLine &
                       "Close this, open Command Prompt with 'Run as administrator', then run the same command again."
            End If

            Try
                Dim pinService As New SettingsPinService()
                pinService.SetPin(newPin)

                Dim connectionService As New DBConnection.Services.DatabaseConnectionSettingsService()
                Dim migrated = connectionService.PrepareMachineFile()

                Return "Successfully set the Application Settings PIN for this computer." & Environment.NewLine & Environment.NewLine &
                       If(migrated, "The existing database connection settings of this Windows user were copied for all users of this computer." & Environment.NewLine & Environment.NewLine, "") &
                       "Next: open the app. If it can't connect, click 'Database Settings (Admin)' and enter the PIN."
            Catch ex As Exception
                Return "Could not set the PIN: " & ex.Message
            End Try

        End Function

        ''' <summary>
        ''' Payroll.exe --db-settings : bubuksan ang Database Settings nang walang PIN (elevated na kasi).
        ''' Ibinabalik ang mensahe kapag hindi puwede; Nothing kapag puwede nang buksan.
        ''' </summary>
        Public Function PrepareDbSettingsCommand() As String
            If Not AppDataPaths.IsElevated() Then
                Return "Administrator rights are required." & Environment.NewLine & Environment.NewLine &
                       "Open Command Prompt with 'Run as administrator', then run the same command again."
            End If
            Try
                AppDataPaths.EnsureSecuredMachineFolder()
                Dim connectionService As New DBConnection.Services.DatabaseConnectionSettingsService()
                connectionService.PrepareMachineFile()
                Return Nothing
            Catch ex As Exception
                Return "Could not prepare the settings folder: " & ex.Message
            End Try
        End Function

    End Module

End Namespace
