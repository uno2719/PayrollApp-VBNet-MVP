' My Project/Application.vb
Imports Microsoft.VisualBasic.ApplicationServices
Imports DevExpress.LookAndFeel
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Contracts
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Services
Imports Payroll.GlobalShared.Logging

Namespace My
    Partial Friend Class MyApplication

        Private ReadOnly _themeSettingsService As IThemeSettingsService = New JsonThemeSettingsService()

        Protected Overrides Function OnInitialize(
            commandLineArgs As System.Collections.ObjectModel.ReadOnlyCollection(Of String)
        ) As Boolean

            ' 🔥 #7 GLOBAL ERROR HANDLER + LOG - pinakauna, para kahit ang startup ay may log.
            '   - UI thread: ang MyApplication_UnhandledException sa ibaba (Handles Me.UnhandledException).
            '     (Tandaan: hindi ito tumatakbo habang may debugger/F5 - ang Visual Studio ang humihinto sa error.)
            '   - Ibang thread: AppDomain.UnhandledException -> log lang (magsasara na talaga ang app dito).
            '   - Task na walang Await/Catch: TaskScheduler.UnobservedTaskException -> log lang, hindi na isasara ang app.
            AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf OnDomainUnhandledException
            AddHandler TaskScheduler.UnobservedTaskException, AddressOf OnUnobservedTaskException
            AppLog.Info($"App started. Version {Me.Info.Version} ({Runtime.InteropServices.RuntimeInformation.FrameworkDescription}). Args: {String.Join(" ", commandLineArgs)}")

            ' 🔥 GLOBAL DEFAULT FONT - dapat ito ang UNANG mangyari, bago pa
            ' ang skin registration at bago pa ang unang form. Isang lugar
            ' lang ito - awtomatikong susunod ang LAHAT ng DevExpress editors,
            ' grids, at labels sa buong app.
            ' Galing na sa Theme / Skin settings ang laki ng font at rounded corners
            ' (default 9pt kung wala pang naka-save). Kaya dito na natin nilo-load ang theme.
            Dim savedTheme = _themeSettingsService.Load()
            WindowsFormsSettings.DefaultFont = New Font("Segoe UI", savedTheme.FontSize)
            WindowsFormsSettings.DefaultMenuFont = New Font("Segoe UI", savedTheme.FontSize)
            WindowsFormsSettings.AllowRoundedWindowCorners =
                If(savedTheme.RoundedCorners, DevExpress.Utils.DefaultBoolean.True, DevExpress.Utils.DefaultBoolean.False)

            ' 🔥 REGISTER SKINS HERE
            DevExpress.UserSkins.BonusSkins.Register()
            DevExpress.Skins.SkinManager.EnableFormSkins()

            AppConfiguration.Initialize()

            ' 🔥 I-LOAD ang huling na-save na skin/palette, BAGO pa man
            ' lumabas ang frmLogin - dito pa lang, tama na agad ang itsura.
            '
            ' "WXI Compact" ay hindi literal na SkinName na kilala ng SetSkinStyle(String) -
            ' variant lang ito ng WXI, kaya may sarili itong enum overload. Kung hindi ito
            ' i-special-case dito, babalik lagi sa plain WXI ang app pagkatapos i-restart
            ' (ito mismo ang naging bug bago ito naayos).
            If String.Equals(savedTheme.SkinName, "WXI Compact", StringComparison.OrdinalIgnoreCase) Then
                UserLookAndFeel.Default.SetSkinStyle(DevExpress.LookAndFeel.SkinStyle.WXICompact)
            ElseIf String.IsNullOrEmpty(savedTheme.PaletteName) Then
                UserLookAndFeel.Default.SetSkinStyle(savedTheme.SkinName)
            Else
                UserLookAndFeel.Default.SetSkinStyle(savedTheme.SkinName, savedTheme.PaletteName)
            End If

            ' 🔥 I-LISTEN kada may magbago sa skin/palette (kahit galing sa
            ' built-in switcher mo sa MainForm) - awtomatikong ma-save
            AddHandler UserLookAndFeel.Default.StyleChanged, AddressOf OnThemeChanged

            ' 🔥 ONE-TIME SEED TOOL
            ' Para patakbuhin: Debug launch profile > Command line arguments,
            ' ilagay ang "--seed-admin", tapos i-run (F5). Pagkatapos, TANGGALIN
            ' ang argument na ito para hindi na tumakbo ulit sa susunod na F5.
            If commandLineArgs.Contains("--seed-admin") Then
                ' 👇 Palitan ng gusto mong username/password/EmployeeNo bago i-run
                Dim resultMessage = Login.Services.SeedTool.SeedAdminUserAsync(
                    "Uno", "pacsports", "620054").GetAwaiter().GetResult()

                MessageBox.Show(resultMessage, "Seed Admin User")
                Environment.Exit(0)
            End If

            ' 🔥 SET/RESET SETTINGS PIN
            ' Gamitin ito para i-set (o i-reset) ang PIN na kailangan para
            ' ma-access ang Application Settings mula sa Login screen.
            ' Walang DB dependency ito - gagana kahit sirang-sira ang
            ' connection settings mo.
            '
            '     Payroll.exe --set-settings-pin 2468
            '
            ' Kailangang "Run as administrator" ang Command Prompt. Naka-save na ito sa
            ' C:\ProgramData\PayrollApp (isa bawat PC, para sa lahat ng Windows user).
            If commandLineArgs.Contains("--set-settings-pin") Then
                Dim argIndex = commandLineArgs.IndexOf("--set-settings-pin")

                If argIndex >= 0 AndAlso argIndex + 1 < commandLineArgs.Count Then
                    Dim newPin = commandLineArgs(argIndex + 1)
                    Dim resultMessage = SettingsSecurity.Services.SettingsPinTool.SetSettingsPin(newPin)
                    MessageBox.Show(resultMessage, "Set Settings PIN")
                Else
                    MessageBox.Show(
                        "Invalid format. Usage: --set-settings-pin <PIN>",
                        "Set Settings PIN - Error")
                End If

                Environment.Exit(0)
            End If

            ' 🔥 DATABASE SETTINGS (Administrator) - para sa unang setup ng bagong PC, walang PIN na kailangan
            ' dahil "Run as administrator" na ang Command Prompt:
            '     Payroll.exe --db-settings
            If commandLineArgs.Contains("--db-settings") Then
                Dim problem = SettingsSecurity.Services.SettingsPinTool.PrepareDbSettingsCommand()
                If problem IsNot Nothing Then
                    MessageBox.Show(problem, "Database Settings - Error")
                Else
                    Global.Payroll.SettingsAccess.OpenDatabaseSettingsDialog(Nothing)
                End If

                Environment.Exit(0)
            End If

            ' 🔥 EMERGENCY RECOVERY TOOL - Reset Password
            ' Gamitin ito kung nawalan ng access ang isang account (nakalimutan
            ' ang password, o naka-lock) at walang ibang Admin na pwedeng
            ' mag-reset mula sa loob ng app mismo.
            '
            ' Paano patakbuhin (via actual command line, HINDI kailangang
            ' i-edit ang code - i-type lang ang tunay na username/password):
            '     Payroll.exe --reset-password admin BagongPassword123!
            '
            ' O kaya sa Debug launch profile > Command line arguments:
            '     --reset-password admin BagongPassword123!
            If commandLineArgs.Contains("--reset-password") Then
                Dim argIndex = commandLineArgs.IndexOf("--reset-password")

                If argIndex >= 0 AndAlso argIndex + 2 < commandLineArgs.Count Then
                    Dim targetUsername = commandLineArgs(argIndex + 1)
                    Dim newPassword = commandLineArgs(argIndex + 2)

                    Dim resultMessage = Login.Services.SeedTool.ResetAdminPasswordAsync(
                        targetUsername, newPassword).GetAwaiter().GetResult()

                    MessageBox.Show(resultMessage, "Reset Password")
                Else
                    MessageBox.Show(
                        "Invalid format. Usage: --reset-password <username> <new password>",
                        "Reset Password - Error")
                End If

                Environment.Exit(0)
            End If

            Return MyBase.OnInitialize(commandLineArgs)
        End Function

        ' ---------------------------------------------------------------- #7 Global error handlers

        ''' <summary>
        ''' Lahat ng exception sa UI thread na walang Catch (hal. button click, Async Sub na nag-error).
        ''' Ilo-log, ipapakita ang friendly na error screen, at HINDI isasara ang app.
        ''' </summary>
        Private Sub MyApplication_UnhandledException(sender As Object,
                                                     e As Microsoft.VisualBasic.ApplicationServices.UnhandledExceptionEventArgs) _
            Handles Me.UnhandledException
            e.ExitApplication = False
            ErrorReporter.Report(e.Exception, "Unhandled (UI thread)")
        End Sub

        Private Sub OnDomainUnhandledException(sender As Object, e As System.UnhandledExceptionEventArgs)
            Dim ex = TryCast(e.ExceptionObject, Exception)
            If ex Is Nothing Then ex = New Exception(If(e.ExceptionObject?.ToString(), "(unknown error object)"))
            ErrorReporter.LogOnly(ex, $"Unhandled (background thread). Terminating={e.IsTerminating}")
        End Sub

        Private Sub OnUnobservedTaskException(sender As Object, e As UnobservedTaskExceptionEventArgs)
            ErrorReporter.LogOnly(e.Exception, "Unobserved Task exception")
            e.SetObserved()
        End Sub

        Private Sub OnThemeChanged(sender As Object, e As EventArgs)
            ' LOAD-MODIFY-SAVE: skin/palette lang ang binabago dito. Kung bagong ThemeSettings
            ' ang isasave, mabubura ang FontSize, RoundedCorners at Favorites ng Theme screen.
            Dim currentSettings = _themeSettingsService.Load()

            ' UserLookAndFeel.Default.SkinName ay "WXI" pa rin kahit naka-Compact mode -
            ' ang CompactUIModeForced lang ang nagsasabi kung alin talaga sa dalawang WXI
            ' variant ang aktibo ngayon. Kaya dito natin ito hinuhuli bago mawala.
            If UserLookAndFeel.Default.CompactUIModeForced Then
                currentSettings.SkinName = "WXI Compact"
            Else
                currentSettings.SkinName = UserLookAndFeel.Default.SkinName
            End If
            currentSettings.PaletteName = UserLookAndFeel.Default.ActiveSvgPaletteName
            _themeSettingsService.Save(currentSettings)
        End Sub

        ' 🔥 LOGIN GATE - dito na natin gagamitin ang AppComposition
        ' para maayos na naka-wire ang Repository -> Service -> Presenter -> View
        Protected Overrides Sub OnCreateMainForm()
            Dim loggedIn As Boolean = False

            ' 🔥 FIRST-RUN / CONNECTION CHECK - bago ang Login, sinusubukan muna kung maaabot ang database.
            ' Kung hindi (o wala pang settings sa PC na ito), lalabas ang Connection Setup screen na may
            ' malinaw na paliwanag. Exit doon = sarado ang app.
            If Not Global.Payroll.ConnectionGate.EnsureConnected() Then
                Environment.Exit(0)
            End If

            ' 🔥 #9 SCHEMA VERSION CHECK - naabot na ang DB; tama na ba ang schema para sa version na ito ng app?
            If Not Global.Payroll.ConnectionGate.EnsureSchemaUpToDate() Then
                Environment.Exit(0)
            End If

            Do
                Using loginForm As frmLogin = AppComposition.BuildLoginForm()
                    If loginForm.ShowDialog() = DialogResult.OK Then
                        ' ✅ Successful login
                        Dim main As New frmMain()
                        Me.MainForm = main
                        main._logout = False
                        main.ShowDialog()  ' ← i-show ang frmMain, hintayin mag-close

                        ' Pag nag-close ang frmMain (logout) — loop ulit para mag-login
                        loggedIn = Not main._logout 'False
                    Else
                        ' ✅ User nag-cancel ng login — exit na
                        Environment.Exit(0)
                    End If
                End Using
            Loop While Not loggedIn
            Environment.Exit(0)
        End Sub

    End Class
End Namespace