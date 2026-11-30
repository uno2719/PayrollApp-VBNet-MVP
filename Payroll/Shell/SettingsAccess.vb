' ============================================================
' Shell/SettingsAccess.vb
' ============================================================
' Iisang daan papunta sa Database Settings bago mag-login:
'  - PIN-gated (Ctrl+Shift+Alt+S / 5x click sa version sa Login, at ang button sa Connection Setup screen).
'  - Hindi self-service ang PIN: kapag wala pa, ipinapakita lang ang command na dapat patakbuhin ng
'    administrator sa "Run as administrator" na Command Prompt.
' At ang startup check (ConnectionGate): bago ang Login, sinusubukan muna kung maaabot ang database.
' ============================================================
Imports DevExpress.XtraEditors
Imports DevExpress.XtraSplashScreen
Imports Payroll.GlobalShared.Database
Imports Payroll.SettingsSecurity.Services

Public Module SettingsAccess

    Public ReadOnly Property SetPinCommand As String
        Get
            Return $"""{System.Windows.Forms.Application.ExecutablePath}"" --set-settings-pin <PIN>"
        End Get
    End Property

    ''' <summary>PIN prompt -> Database Settings. True kapag nabuksan ang Database Settings.</summary>
    Public Function OpenDatabaseSettingsWithPin(owner As IWin32Window) As Boolean
        Dim pinService As New SettingsPinService()

        If Not pinService.HasPin() Then
            ShowNoPinHelp(owner)
            Return False
        End If

        Using pinPrompt As New frmSettingsPinPrompt()
            If pinPrompt.ShowDialog(owner) <> DialogResult.OK Then Return False

            If Not pinService.VerifyPin(pinPrompt.EnteredPin) Then
                XtraMessageBox.Show(owner, "Incorrect PIN.", "Application Settings",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If
        End Using

        OpenDatabaseSettingsDialog(owner)
        Return True
    End Function

    ''' <summary>Diretso sa Database Settings (PIN-verified na, o elevated --db-settings).</summary>
    Public Sub OpenDatabaseSettingsDialog(owner As IWin32Window)
        Dim settingsView = AppComposition.BuildDatabaseConnectionSettingsView(allowEdit:=True)
        Using dlg As New frmDatabaseConnectionSettingsDialog(settingsView)
            If owner Is Nothing Then
                dlg.StartPosition = FormStartPosition.CenterScreen
                dlg.ShowDialog()
            Else
                dlg.ShowDialog(owner)
            End If
        End Using
    End Sub

    Private Sub ShowNoPinHelp(owner As IWin32Window)
        Dim cmd = SetPinCommand
        Try
            Clipboard.SetText(cmd)
        Catch
            ' hindi mahalaga kung hindi nakopya
        End Try

        XtraMessageBox.Show(owner,
            "No Settings PIN has been set on this computer yet." & Environment.NewLine & Environment.NewLine &
            "The Database Administrator must open Command Prompt with 'Run as administrator' and run:" & Environment.NewLine & Environment.NewLine &
            "    " & cmd & Environment.NewLine & Environment.NewLine &
            "(This command was copied to the clipboard. Replace <PIN> with the PIN.)",
            "Application Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

End Module

Public Module ConnectionGate

    ''' <summary>Check na may "Connecting to database..." na wait form.</summary>
    Public Function RunCheckWithWaitForm() As DbCheckResult
        Dim shown = False
        Try
            SplashScreenManager.ShowDefaultWaitForm("Please wait", "Connecting to the database...")
            shown = True
        Catch
            ' kung hindi lumabas ang wait form, tuloy pa rin ang check
        End Try

        Try
            Return DbStartupCheck.Run()
        Finally
            If shown Then
                Try
                    SplashScreenManager.CloseDefaultWaitForm()
                Catch
                End Try
            End If
        End Try
    End Function

    ''' <summary>
    ''' Bago ang Login. True = puwede nang mag-login. False = pinili ng user ang Exit.
    ''' </summary>
    Public Function EnsureConnected() As Boolean
        Dim result = RunCheckWithWaitForm()
        If result.IsOk Then Return True

        Using f As New frmConnectionSetup(result, fromLogin:=False)
            Return f.ShowDialog() = DialogResult.OK
        End Using
    End Function

    ''' <summary>
    ''' #9: Pagkatapos maabot ang DB - tama na ba ang schema para sa version na ito ng app?
    ''' True = tuloy sa Login. False = pinili ng user na huwag ituloy.
    ''' </summary>
    Public Function EnsureSchemaUpToDate() As Boolean
        Dim r = SchemaVersionCheck.Run()
        If r.IsOk Then Return True

        Dim answer = XtraMessageBox.Show(SchemaVersionCheck.BuildMessage(r), "PACSPORTS Payroll - Database update needed",
                                         MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
        If answer = DialogResult.Yes Then
            Global.Payroll.GlobalShared.Logging.AppLog.Warn(
                $"User continued with an outdated database (missing {r.RequiredScript}, tableMissing={r.TableMissing}).", "SchemaVersionCheck")
            Return True
        End If
        Return False
    End Function

    ''' <summary>Galing sa Login kapag DB error ang nangyari habang nagla-login.</summary>
    Public Sub ShowFromLogin(owner As IWin32Window)
        Dim result = RunCheckWithWaitForm()
        If result.IsOk Then
            XtraMessageBox.Show(owner, "The database can be reached now. Please try logging in again.",
                                "Database connection", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Using f As New frmConnectionSetup(result, fromLogin:=True)
            f.ShowDialog(owner)
        End Using
    End Sub

End Module
