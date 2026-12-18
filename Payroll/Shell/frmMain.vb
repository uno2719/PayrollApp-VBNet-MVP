Imports DevExpress.Utils.Animation
Imports DevExpress.XtraBars.FluentDesignSystem
Imports DevExpress.XtraBars.Navigation
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Base
Imports Payroll.GlobalShared.Database
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models
Imports Payroll.GlobalShared.Security

Public Class frmMain
    ' Dictionary para i-cache ang mga modules (para hindi na i-New ulit pag binalikan)
    Private ReadOnly _modules As New Dictionary(Of String, GlobalShared.Base.ucBase)
    Private _nav As NavigationService
    Public _logout As Boolean = False

    Public Sub New()
        InitializeComponent()

        Me.LookAndFeel.UseDefaultLookAndFeel = True
        Me.BackColor = Color.Empty

    End Sub


    ''' <summary>
    ''' Generic method to load and show UserControls in the container
    ''' </summary>
    Private Sub ShowModule(Of T As {GlobalShared.Base.ucBase, New})(moduleName As String)
        Dim targetModule As GlobalShared.Base.ucBase = Nothing

        If Not _modules.TryGetValue(moduleName, targetModule) Then
            targetModule = New T()

            Dim ctrl = DirectCast(targetModule, Control)
            ctrl.Dock = DockStyle.Fill

            fluentMainContainer.Controls.Add(ctrl)
            _modules.Add(moduleName, targetModule)
        End If

        ' 🔥 ANIMATION
        tmMain.StartTransition(fluentMainContainer)

        For Each ctrl As Control In fluentMainContainer.Controls
            ctrl.Visible = False
        Next

        Dim activeCtrl = DirectCast(targetModule, Control)
        activeCtrl.Visible = True
        activeCtrl.BringToFront()

        tmMain.EndTransition()

        Me.Text = $"PPI Payroll - {moduleName}"
    End Sub



    ' ========================================================
    ' NAVIGATION VISIBILITY
    ' ========================================================
    ' Nililibot ang BUONG accordion tree at itinatago ang mga
    ' elementong walang View access si user.
    '
    ' BAKIT RECURSIVE?
    '   Ang AccordionControl ay puno (tree), hindi listahan.
    '   May Elements sa ilalim ng Elements (Settings > Payroll
    '   Setup > General). Kung For Each lang sa top level, ang
    '   mga anak ay hindi mahahawakan.
    '
    ' BAKIT HIDE AT HINDI DISABLE?
    '   Ang naka-disable na menu ay nagsasabi pa rin kay user na
    '   "may ganito pala" - pinapakita mo ang mapa ng sistema sa
    '   taong hindi dapat makakita. Ang naka-hide ay parang wala
    '   talaga. (Exception: ang Administration header ay naka-
    '   .Enabled = AppSession.IsAdmin na dati pa - hinayaan ko
    '   na lang dahil tama naman siya.)
    '
    ' BAKIT KAILANGAN ITONG BOTTOM-UP?
    '   Kapag lahat ng anak ay naka-hide, dapat matago na rin ang
    '   magulang - kung hindi, may nakasabit na "Payroll Setup"
    '   na walang laman kapag pinindot.
    ' ========================================================
    Private Sub ApplyModuleAccessToNavigation()

        ' Ang Admin ay laging buo ang makikita - walang kailangang gawin.
        If AppSession.IsAdmin Then Return

        For Each element As AccordionControlElement In AccordionControl1.Elements
            ApplyAccessToElement(element)
        Next

    End Sub

    ' Ibinabalik: True kung dapat MANATILING VISIBLE ang element na ito.
    Private Function ApplyAccessToElement(element As AccordionControlElement) As Boolean

        If element Is Nothing Then Return False

        ' ---- MAY ANAK? (group / header) ----
        If element.Elements IsNot Nothing AndAlso element.Elements.Count > 0 Then

            Dim anyChildVisible As Boolean = False

            For Each child As AccordionControlElement In element.Elements
                ' Sinasadyang hindi ako gumamit ng OrElse dito.
                ' Kailangang MATAWAG ang ApplyAccessToElement sa
                ' LAHAT ng anak - kung OrElse, titigil siya sa unang
                ' True at hindi na matatago ang mga natitira.
                Dim childVisible = ApplyAccessToElement(child)
                anyChildVisible = anyChildVisible Or childVisible
            Next

            element.Visible = anyChildVisible
            Return anyChildVisible

        End If

        ' ---- WALANG ANAK (leaf / aktwal na module) ----
        Dim tag = element.Tag?.ToString()

        ' Walang Tag = hindi module, hindi natin hinuhusgahan.
        ' Hayaan mong nakikita para hindi ka mag-alala kung bakit
        ' may nawawalang item na hindi mo naman pala sinecure.
        If String.IsNullOrWhiteSpace(tag) Then
            element.Visible = True
            Return True
        End If

        Dim allowed = PermissionService.CanView(tag)
        element.Visible = allowed

        Return allowed

    End Function




    ' Event Handler para sa AccordionControl Click
    Private Async Sub accordionControl1_ElementClick(sender As Object, e As ElementClickEventArgs) Handles AccordionControl1.ElementClick
        ' Siguraduhin na ang "Tag" property ng Accordion Element sa Designer ay may value
        If e.Element.Tag Is Nothing Then Return

        ' ============ MODULE ACCESS GUARD ============

        ' Group header (may anak) - hindi ito module, expand/collapse
        ' lang ang ginagawa nito. Huwag guardahan, tumuloy na lang.
        If e.Element.Elements IsNot Nothing AndAlso e.Element.Elements.Count > 0 Then
            Return
        End If

        Dim moduleTag = e.Element.Tag.ToString()

        If Not PermissionService.CanView(moduleTag) Then
            XtraMessageBox.Show(
                "You do not have access to this module." & Environment.NewLine &
                "Please contact your system administrator.",
                "Access Denied",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return
        End If
        ' =============================================

        Await Task.Delay(50)
        Select Case e.Element.Tag.ToString()
            Case "main_Dashboard"
                _nav.NavigateTo(Of ucDashboard)(Function() CreateDashboardView())
                ' D19: pagbalik sa Dashboard, kunin ulit ang numbers kapag mahigit 2 minuto na ang huling load.
                Dim dash = _nav.TryGetView(Of ucDashboard)()
                If dash IsNot Nothing Then Await dash.RefreshIfOlderThanAsync(TimeSpan.FromMinutes(2))

            Case "main_Employees"
                _nav.NavigateTo(Of ucEmployees)(Function() CreateEmployeesView())

            Case "main_Payroll"
                _nav.NavigateTo(Of ucPayroll)(Function() CreatePayrollView())

            Case "main_Loan"
                _nav.NavigateTo(Of ucLoans)(Function() AppComposition.BuildLoansView())

            Case "main_Leave"             ' D23: Leave (L1)
                _nav.NavigateTo(Of ucLeave)(Function() AppComposition.BuildLeaveView())

            Case "admin_UsersAccount"
                _nav.NavigateTo(Of ucUsers)(Function() AppComposition.BuildUsersView())

            Case "admin_Modules"
                _nav.NavigateTo(Of ucModuleManagement)(Function() AppComposition.BuildModuleManagementView())

            Case "admin_AuditLog"
                ' #5: Admin lang (walang row sa tblModules, kaya hindi ito maibibigay sa ordinaryong user)
                _nav.NavigateTo(Of ucAuditLog)(Function() AppComposition.BuildAuditLogView())

            Case "settings_MasterData"
                _nav.NavigateTo(Of ucSettingsLookups)(Function() AppComposition.BuildSettingsLookupsView())

            Case "settings_Company"
                _nav.NavigateTo(Of ucCompanyProfileShell)(Function() AppComposition.BuildCompanyProfileView())

            Case "settings_Statutory"
                _nav.NavigateTo(Of ucStatutorySettingsShell)(Function() AppComposition.BuildStatutorySettingsView())

            Case "settings_Payroll"
                _nav.NavigateTo(Of ucPayrollSettings)(Function() AppComposition.BuildPayrollSettingsView())

            Case "settings_TaxTable"
                _nav.NavigateTo(Of ucIncomeTaxTableShell)(Function() AppComposition.BuildIncomeTaxTableView())

            Case "settings_Leave"
                _nav.NavigateTo(Of ucLeaveSettingsShell)(Function() AppComposition.BuildLeaveSettingsView())

            Case "settings_DatabaseSettings"
                OpenDatabaseSettings()

            Case "settings_General"
                _nav.NavigateTo(Of ucGeneralSettings)(Function() AppComposition.BuildGeneralSettingsView())

            Case "settings_Email"
                _nav.NavigateTo(Of ucEmailSettings)(Function() AppComposition.BuildEmailSettingsView())

            Case "reports_Payslip"
                _nav.NavigateTo(Of ucPayslip)(Function() AppComposition.BuildPayslipView())

            Case "reports_Payroll"
                _nav.NavigateTo(Of ucPayrollRegister)(Function() AppComposition.BuildPayrollRegisterView())

            Case "reports_Statutory"
                _nav.NavigateTo(Of ucRemittanceSummary)(Function() AppComposition.BuildRemittanceSummaryView())

            Case "reports_Alphalist"      ' D15: Withholding Tax (ang Year to date ang magiging batayan ng alphalist)
                _nav.NavigateTo(Of ucWithholdingTax)(Function() AppComposition.BuildWithholdingTaxView())

            Case "reports_13thMonth"      ' D14: 13th Month Pay
                _nav.NavigateTo(Of ucThirteenthMonthPay)(Function() AppComposition.BuildThirteenthMonthPayView())

            Case "settings_Themes"
                _nav.NavigateTo(Of ucThemeSettings)(Function() AppComposition.BuildThemeSettingsView())

            Case "settings_DatabaseBackup"   ' D21: Admin lang (walang row sa tblModules, gaya ng admin_AuditLog)
                _nav.NavigateTo(Of ucDatabaseBackup)(Function() AppComposition.BuildDatabaseBackupView())

            Case "logout"
                PerformLogout()

        End Select

        btnBack.Enabled = _nav.IsNavigationChanged
        btnForward.Enabled = False

        ' Baka nagbago ang status ng mga cutoff sa Payroll Settings / Payroll sa nakaraang module.
        Await RefreshCutoffIndicatorAsync()
    End Sub

    ' =============================================
    ' DATABASE SETTINGS - permission-based na ngayon, kapareho ng
    ' ibang modules (settings_DatabaseSettings). Admin: laging pasado
    ' (built-in na sa PermissionService.CanView). Ordinary user:
    ' kailangang bigyan muna ng access via Users Account / Module
    ' Management, gaya ng ibang Settings sub-area.
    '
    ' Ang Settings PIN (frmLogin secret gesture) ay hiwalay pa rin -
    ' recovery path 'yon para sa sitwasyong SIRA ang DB connection
    ' bago pa man makapag-login, kaya hindi puwedeng permission-based
    ' dahil di pa naka-load ang PermissionService sa puntong 'yon.
    ' =============================================
    Private Sub OpenDatabaseSettings()

        If Not AuthorizationService.CanAccess(ModuleCodes.Settings_DatabaseSettings) Then
            XtraMessageBox.Show(
                "You do not have access to this module." & Environment.NewLine &
                "Please contact your system administrator.",
                "Access Denied",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return
        End If

        ShowDatabaseSettingsDialog()

    End Sub

    Private Sub ShowDatabaseSettingsDialog()
        Dim settingsView = AppComposition.BuildDatabaseConnectionSettingsView()
        Dim targetChanged As Boolean
        Using dlg As New frmDatabaseConnectionSettingsDialog(settingsView)
            dlg.ShowDialog()
            targetChanged = dlg.TargetChanged
        End Using

        ' Ginagamit na ng app ang bagong Server/Database sa susunod na connection (binabasa ang settings file
        ' sa bawat connection), pero ang mga screen na bukas na at ang permission cache ay galing pa sa dati.
        If targetChanged Then
            Dim answer = XtraMessageBox.Show(
                "You changed the database that the app connects to." & Environment.NewLine & Environment.NewLine &
                "Log out now so the app starts fresh on the new database?" & Environment.NewLine &
                "If you choose No, screens that are already open may still show data from the old database.",
                "Database changed",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question)

            If answer = DialogResult.Yes Then PerformLogout(askConfirm:=False)
        End If
    End Sub


    ' =============================================
    ' PROFILE DROPDOWN
    ' =============================================

    Private Sub lblCurrentUserDisplayedName_Click(sender As Object, e As EventArgs) _
        Handles lblCurrentUserDisplayedName.Click

        ShowProfileMenu()
    End Sub

    Private Sub PictureEdit1_Click(sender As Object, e As EventArgs) Handles PictureEdit1.Click
        ShowProfileMenu()
    End Sub

    Private Sub ShowProfileMenu()
        Dim menu As New frmProfileMenu()

        Dim screenPoint = pnlHeaderMain.PointToScreen(
            New Point(pnlHeaderMain.Width, pnlHeaderMain.Height))

        menu.Location = New Point(screenPoint.X - menu.Width - 10, screenPoint.Y)

        AddHandler menu.ChangePasswordRequested, AddressOf OnChangePasswordRequested
        AddHandler menu.LogoutRequested, AddressOf OnLogoutRequested

        menu.Show(Me)
    End Sub

    Private Sub OnChangePasswordRequested()
        Dim changePasswordForm = AppComposition.BuildChangePasswordForm()
        changePasswordForm.ShowDialog(Me)
    End Sub

    ' =============================================
    ' D19: DASHBOARD - click sa tile / item / chart
    ' =============================================
    Private Function CreateDashboardView() As ucDashboard
        Dim view = AppComposition.BuildDashboardView()
        AddHandler view.NavigateRequested, AddressOf OnDashboardNavigate
        Return view
    End Function

    ' Laging tsine-check ULIT ang access dito (hindi lang sa Dashboard), para kahit anong daan ay iisa ang patakaran.
    Private Async Sub OnDashboardNavigate(target As Dashboard.Models.DashboardTarget)
        If target Is Nothing Then Return

        Try
            Select Case target.Kind
                Case Dashboard.Models.DashboardTargetKind.Employees
                    If Not EnsureAccess(ModuleCodes.Main_Employees, "Employees") Then Return
                    _nav.NavigateTo(Of ucEmployees)(Function() CreateEmployeesView())
                    AfterNavigate()
                    Dim emp = _nav.TryGetView(Of ucEmployees)()
                    If emp IsNot Nothing Then Await emp.ShowDashboardListAsync(target.RecordIds, target.Caption)

                Case Dashboard.Models.DashboardTargetKind.PayrollInput, Dashboard.Models.DashboardTargetKind.PayrollOutput
                    If Not EnsureAccess(ModuleCodes.Main_Payroll, "Payroll") Then Return
                    _nav.NavigateTo(Of ucPayroll)(Function() CreatePayrollView())
                    AfterNavigate()
                    Dim pay = _nav.TryGetView(Of ucPayroll)()
                    If pay IsNot Nothing Then pay.ShowTab(showOutput:=(target.Kind = Dashboard.Models.DashboardTargetKind.PayrollOutput))

                Case Dashboard.Models.DashboardTargetKind.Loans
                    If Not EnsureAccess(ModuleCodes.Main_Loan, "Loans") Then Return
                    _nav.NavigateTo(Of ucLoans)(Function() AppComposition.BuildLoansView())
                    AfterNavigate()
                    If target.RecordIds.Count = 1 Then
                        Dim loans = _nav.TryGetView(Of ucLoans)()
                        If loans IsNot Nothing Then Await loans.FocusEmployeeAsync(target.RecordIds(0))
                    End If

                Case Dashboard.Models.DashboardTargetKind.PayrollRegister
                    ' Ang OnOpenReportsRequested na ang nagche-check ng access (reports_Payroll).
                    OnOpenReportsRequested(target.CutoffIds)

                Case Dashboard.Models.DashboardTargetKind.RemittanceSummary
                    If Not EnsureAccess(ModuleCodes.Reports_Statutory, "the Remittance Summary") Then Return
                    _nav.NavigateTo(Of ucRemittanceSummary)(Function() AppComposition.BuildRemittanceSummaryView())
                    AfterNavigate()
            End Select

            Await RefreshCutoffIndicatorAsync()
        Catch ex As Exception
            XtraMessageBox.Show(Me, ex.Message, "Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Function EnsureAccess(moduleCode As String, moduleName As String) As Boolean
        If PermissionService.CanView(moduleCode) Then Return True
        XtraMessageBox.Show(Me,
            $"You do not have access to {moduleName}." & Environment.NewLine &
            "Please contact your system administrator.",
            "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Return False
    End Function

    Private Sub AfterNavigate()
        btnBack.Enabled = _nav.IsNavigationChanged
        btnForward.Enabled = False
    End Sub

    ' Ang Employees view + koneksyon para sa "Open in Loans module" ng Loans popup (frmEmployeeLoansQuickView).
    Private Function CreateEmployeesView() As ucEmployees
        Dim view = AppComposition.BuildEmployeeView()
        AddHandler view.OpenLoansRequested, AddressOf OnOpenLoansRequested
        Return view
    End Function

    ' Payroll: ikinakabit ang "Payslips" button ng Output tab sa Reports > Payslip.
    Private Function CreatePayrollView() As ucPayroll
        Dim view = AppComposition.BuildPayrollView()
        view.OutputView.OpenPayslipAction = AddressOf OnOpenPayslipRequested
        view.OutputView.OpenReportsAction = AddressOf OnOpenReportsRequested
        Return view
    End Function

    Private Async Sub OnOpenPayslipRequested(cutoffIds As List(Of Integer))
        If Not PermissionService.CanView(GlobalShared.Constants.ModuleCodes.Reports_Payslip) Then
            XtraMessageBox.Show("You do not have access to the Payslip module." & Environment.NewLine &
                                "Please contact your system administrator.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Try
            _nav.NavigateTo(Of ucPayslip)(Function() AppComposition.BuildPayslipView())
            btnBack.Enabled = _nav.IsNavigationChanged
            btnForward.Enabled = False

            Dim payslip = _nav.TryGetView(Of ucPayslip)()
            If payslip IsNot Nothing Then Await payslip.FocusCutoffAsync(cutoffIds)
        Catch ex As Exception
            XtraMessageBox.Show(ex.Message, "Payslip", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    ' D12: "Reports" button ng Output tab -> Reports > Payroll Register (piliin ang cutoff / pay date).
    Private Async Sub OnOpenReportsRequested(cutoffIds As List(Of Integer))
        If Not PermissionService.CanView(GlobalShared.Constants.ModuleCodes.Reports_Payroll) Then
            XtraMessageBox.Show("You do not have access to the Payroll Register." & Environment.NewLine &
                                "Please contact your system administrator.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Try
            _nav.NavigateTo(Of ucPayrollRegister)(Function() AppComposition.BuildPayrollRegisterView())
            btnBack.Enabled = _nav.IsNavigationChanged
            btnForward.Enabled = False

            Dim register = _nav.TryGetView(Of ucPayrollRegister)()
            If register IsNot Nothing Then Await register.FocusCutoffAsync(cutoffIds)
        Catch ex As Exception
            XtraMessageBox.Show(ex.Message, "Payroll Register", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Async Sub OnOpenLoansRequested(employeeRecordId As Integer, loanStatusFilter As String)
        If Not PermissionService.CanView(GlobalShared.Constants.ModuleCodes.Main_Loan) Then Return

        Try
            _nav.NavigateTo(Of ucLoans)(Function() AppComposition.BuildLoansView())
            AfterNavigate()

            ' D21 fix: hinihintay na ng FocusEmployeeAsync ang unang load ng Loans screen (tingnan ang ucBase).
            Dim loans = _nav.TryGetView(Of ucLoans)()
            If loans IsNot Nothing Then Await loans.FocusEmployeeAsync(employeeRecordId, loanStatusFilter)
        Catch ex As Exception
            XtraMessageBox.Show(Me, ex.Message, "Loans", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub OnLogoutRequested()
        PerformLogout()
    End Sub

    ' Iisa na lang ang lugar ng logout logic - tinatawag ito ng parehong
    ' Accordion sidebar AT ng bagong Profile dropdown, walang duplicate na code.
    Private Sub PerformLogout(Optional askConfirm As Boolean = True)
        If askConfirm Then
            Dim confirm = XtraMessageBox.Show(
                                            "Are you sure you want to logout?",
                                            "Logout",
                                            MessageBoxButtons.YesNo,
                                            MessageBoxIcon.Question)

            If confirm <> DialogResult.Yes Then Return
        End If

        ' ✅ I-clear ang AppSession
        AppSession.CurrentUser = String.Empty
        AppSession.CurrentUserRecordID = 0
        AppSession.IsAdmin = False
        AppSession.EmployeeNo = String.Empty

        ' ✅ I-clear din ang permission cache - kung hindi, madadala
        ' ng susunod na mag-lolog-in ang permission ng nauna, dahil
        ' buhay pa rin ang process at Shared ang cache.
        PermissionService.Clear()

        _logout = True

        ' ✅ I-close ang current frmMain
        Me.Close()
    End Sub


    Private Sub frmMain_Load(sender As Object, e As EventArgs) Handles Me.Load

        ApplyVersionLabel()
        ApplyCurrentUserLabel()
        ApplyHostLabel()

        ' I-set ang cursor para malinaw kay user na pwede itong i-click
        lblCurrentUserDisplayedName.Cursor = Cursors.Hand
        PictureEdit1.Cursor = Cursors.Hand

        _logout = False

        _nav = New NavigationService(
                                    fluentMainContainer,
                                    tmMain,
                                    Sub(text) lblBreadcrumb.Text = text,
                                    Sub(title) lblPageTitle.Text = title.ToUpper
                                    )
        ' 👉 default page (D19: may Presenter na ang Dashboard, kaya factory na)
        _nav.SetDefault(Of ucDashboard)(Function() CreateDashboardView())
        AccordionControl1.OptionsMinimizing.State = DevExpress.XtraBars.Navigation.AccordionControlState.Normal

        ' =============================================
        ' MODULE ACCESS - itago ang mga bawal
        ' =============================================
        ApplyModuleAccessToNavigation()

        ' =============================================
        ' ADMINISTRATION ACCESS
        ' =============================================
        aceHeaderAdministration.Visible = AppSession.IsAdmin

        ' "Next cutoff to process": unang kuha ngayon, at ulit kada 10 minuto (para mag-update kapag lumipas ang
        ' hatinggabi at nakabukas pa ang app) at pagkatapos ng bawat pagpalit ng module.
        AddHandler _indicatorTimer.Tick, Async Sub() Await RefreshCutoffIndicatorAsync()
        AddHandler Me.FormClosed, Sub() _indicatorTimer.Stop()
        AddHandler pnlCutoffIndicator.Click, AddressOf OpenPayrollFromIndicator
        _indicatorTimer.Start()
        Dim firstRefresh = RefreshCutoffIndicatorAsync()

    End Sub

    ' ========================================================
    ' NEXT CUTOFF TO PROCESS - indicator sa header
    ' ========================================================
    ' Isang linya bawat pay cycle: ang pinakamaagang Draft na cutoff na nagsimula na (CutoffRules.NextToProcess),
    ' at kung gaano kalapit ang pay date nito. Berde = malayo pa, kahel = 3 araw o mas kaunti, pula = ngayon o lampas na.
    ' ========================================================
    Private ReadOnly _indicatorTimer As New System.Windows.Forms.Timer With {.Interval = 600000}
    Private _indicatorBusy As Boolean = False

    Private Const IndicatorLineHeight As Integer = 18
    Private Const MaxIndicatorLines As Integer = 3     ' hanggang 3 linya lang ang kasya sa header

    Private Async Function RefreshCutoffIndicatorAsync() As Task
        If _indicatorBusy Then Return
        _indicatorBusy = True

        Try
            ' Walang saysay ang indicator sa user na hindi makakapasok sa Payroll.
            If Not PermissionService.CanView("main_Payroll") Then
                pnlCutoffIndicator.Visible = False
                Return
            End If

            Dim cutoffs = Await AppComposition.GetCutoffsForIndicatorAsync()
            Dim items = CutoffRules.BuildIndicator(cutoffs, Date.Today)

            Dim lines As New List(Of Tuple(Of String, System.Drawing.Color))()
            If items.Count = 0 Then
                lines.Add(Tuple.Create("No cutoff waiting to be processed", System.Drawing.Color.DimGray))
            Else
                For Each item In items.Take(MaxIndicatorLines)
                    lines.Add(Tuple.Create(IndicatorText(item), IndicatorColor(item.State)))
                Next
            End If

            ShowIndicatorLines(lines)
            pnlCutoffIndicator.Visible = True

        Catch
            ' Pang-ayos lang ang indicator; hindi dapat makasagabal sa paggamit ng app kung may problema sa database.
            pnlCutoffIndicator.Visible = False
        Finally
            _indicatorBusy = False
        End Try
    End Function

    ' Plain text lang (walang HTML): hal. "(bilog) SemiMonthly  S2 Oct 2026  -  pay Oct 31 (in 14 days)".
    ' Ang ChrW(&H25CF) ang bilog; ginamit ang ChrW para hindi madepende sa encoding ng source file.
    Private Shared Function IndicatorText(item As CutoffIndicatorItem) As String
        Return $"{ChrW(&H25CF)} {item.CycleType}  {item.Label}  -  {item.Text}"
    End Function

    Private Shared Function IndicatorColor(state As CutoffDeadlineState) As System.Drawing.Color
        Select Case state
            Case CutoffDeadlineState.Overdue, CutoffDeadlineState.DueToday
                Return System.Drawing.Color.FromArgb(183, 28, 28)
            Case CutoffDeadlineState.Soon
                Return System.Drawing.Color.FromArgb(230, 81, 0)
            Case CutoffDeadlineState.OnTrack
                Return System.Drawing.Color.FromArgb(27, 94, 32)
            Case Else
                Return System.Drawing.Color.DimGray
        End Select
    End Function

    ' Isang label bawat linya, na may sariling kulay. (Hindi gumana nang maayos ang HTML sa iisang label.)
    Private Sub ShowIndicatorLines(lines As List(Of Tuple(Of String, System.Drawing.Color)))
        pnlCutoffIndicator.SuspendLayout()

        For Each old In pnlCutoffIndicator.Controls.Cast(Of Control)().ToList()
            pnlCutoffIndicator.Controls.Remove(old)
            old.Dispose()
        Next

        ' Para nasa gitna (patayo) ng header ang mga linya.
        Dim topPad = Math.Max(0, (pnlHeaderMain.Height - lines.Count * IndicatorLineHeight) \ 2)
        pnlCutoffIndicator.Padding = New Padding(0, topPad, 0, 0)

        ' Dock = Top: ang huling idinagdag ang nasa pinakataas, kaya baligtad ang pagdagdag.
        For i = lines.Count - 1 To 0 Step -1
            Dim line As New DevExpress.XtraEditors.LabelControl() With {
                .AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None,
                .Dock = DockStyle.Top,
                .Height = IndicatorLineHeight,
                .Cursor = Cursors.Hand,
                .UseMnemonic = False,
                .Text = lines(i).Item1
            }
            line.Appearance.Font = New System.Drawing.Font("Segoe UI", 9.0F)
            line.Appearance.ForeColor = lines(i).Item2
            line.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far
            line.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center
            line.ToolTip = "Next cutoff to process. Click to open Payroll."
            AddHandler line.Click, AddressOf OpenPayrollFromIndicator
            pnlCutoffIndicator.Controls.Add(line)
        Next

        pnlCutoffIndicator.ResumeLayout()
    End Sub

    Private Sub OpenPayrollFromIndicator(sender As Object, e As EventArgs)
        If Not PermissionService.CanView("main_Payroll") Then Return

        _nav.NavigateTo(Of ucPayroll)(Function() CreatePayrollView())
        btnBack.Enabled = _nav.IsNavigationChanged
        btnForward.Enabled = False
    End Sub

    ' Kinukuha sa assembly info ng project ang bersyon - hindi na kailangang
    ' i-update nang manual kada bagong release/build.
    Private Sub ApplyVersionLabel()
        Dim version = My.Application.Info.Version
        lblVersion.Text = $"v{version.Major}.{version.Minor}.{version.Build}"
    End Sub

    ' Ipinapakita ang pangalan ng currently logged-in user + role level,
    ' galing sa AppSession na na-populate ng LoginPresenter pagkatapos
    ' ng successful na login.
    Private Sub ApplyCurrentUserLabel()
        Dim roleLabel = If(AppSession.IsAdmin, "Admin", "Employee")
        lblCurrentUserDisplayedName.Text = $"{AppSession.DisplayName} ({roleLabel})"
    End Sub

    ' Kinukuha diretso mula sa connection string ang server name kung saan
    ' naka-connect ang system - hindi na kailangang mag-hardcode.
    Private Sub ApplyHostLabel()
        Using conn = DbConnectionFactory.CreateConnection()
            lblHost.Text = conn.DataSource
        End Using
    End Sub

    Private Async Sub btnBack_Click(sender As Object, e As EventArgs) Handles btnBack.Click
        Await Task.Delay(50)
        _nav.GoBack()
        btnForward.Enabled = True
        btnBack.Enabled = _nav.CanGoBack()
    End Sub

    Private Async Sub btnForward_Click(sender As Object, e As EventArgs) Handles btnForward.Click
        Await Task.Delay(50)
        _nav.GoForward()
        btnBack.Enabled = True
        btnForward.Enabled = _nav.CanGoForward()
    End Sub

    Private Sub frmMain_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing

        If Not _logout Then
            If XtraMessageBox.Show(
            "Are you sure you want to exit the Payroll System?" & Environment.NewLine & Environment.NewLine &
            "Any unsaved changes will be lost.",
            "Exit Confirmation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) = DialogResult.No Then

                e.Cancel = True

            End If
        End If

    End Sub


End Class