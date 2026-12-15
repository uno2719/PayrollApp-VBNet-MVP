' ============================================================
' GlobalShared/Constants/ModuleCodes.vb
' ============================================================
' ANG SUSI NG BUONG MODULE ACCESS SYSTEM.
'
' Ang ModuleCode ay EXACTLY kapareho ng Tag ng AccordionElement
' sa frmMain.Designer.vb (hal. aceEmployees.Tag = "main_Employees").
'
' BAKIT GANITO?
'   May tatlong bagay na kailangang mag-usap:
'     1. tblModules.ModuleCode      (database)
'     2. AccordionElement.Tag       (sidebar navigation)
'     3. ucBase.ModuleCode          (yung view mismo)
'
'   Kung iisang string lang ang gamit ng tatlo, hindi na kailangan
'   ng mapping table, switch statement, o kahit anong translation
'   layer. Isang string comparison lang - "main_Employees" = "main_Employees".
'
'   Kaya dito, ang tblModules.ModuleCode ay dapat literal na
'   "main_Employees", HINDI "EMPLOYEE" o "EMP01". Tingnan mo yung
'   SQL seed script (01_tblModules_Seed.sql).
'
' BAKIT CONSTANTS AT HINDI PURO MAGIC STRINGS?
'   Para pag nagkamali ka ng spelling, compile error agad imbes na
'   tahimik na "No Access" sa runtime na mahirap i-debug.
' ============================================================
Namespace GlobalShared.Constants

    Public Module ModuleCodes

        ' --- MAIN MENU ---
        Public Const Main_Dashboard As String = "main_Dashboard"
        ' D19 Sub-permission: mga HALAGA sa Dashboard (huling payroll, payroll cost, remittance). View lang ang ginagamit.
        ' Admin laging may access. Ang Dashboard mismo ay laging bukas; ang ibang section ay sumusunod sa
        ' main_Employees / main_Employees_Salary / main_Payroll / main_Loan. Nire-register ng SQL/2026-12-12_Dashboard.sql.
        Public Const Main_Dashboard_Payroll As String = "main_Dashboard_Payroll"
        Public Const Main_Employees As String = "main_Employees"
        ' Sub-permission: Employee header Actions (Set inactive, at mga susunod pang action). Admin laging may access;
        ' ang HR ay bibigyan ng Can Edit dito sa Users Account (tingnan ang sql/Phase1_EmployeeActions_Permission.sql).
        Public Const Main_Employees_Actions As String = "main_Employees_Actions"
        ' Sub-permission: Employee 201 Files (tab) at Employee Photo. View = makikita ang tab; Can Edit = upload, delete
        ' (may password), at palitan/alisin ang photo. Admin laging may access; ang HR ay bibigyan sa Users Account.
        ' Ang module ay nire-register ng SQL/2026-11-11_Employee_Phase3_Files.sql.
        Public Const Main_Employees_Documents As String = "main_Employees_Documents"
        ' Sub-permission: Salary adjustment (Employee > Actions). View = makikita ang halaga ng sahod sa History;
        ' Can Edit = makakapag-adjust ng sahod. Admin laging may access. Nire-register ng SQL/2026-11-13_Employee_EndOfContract_Salary.sql.
        Public Const Main_Employees_Salary As String = "main_Employees_Salary"
        Public Const Main_Payroll As String = "main_Payroll"
        Public Const Main_Loan As String = "main_Loan"
        Public Const Main_Leave As String = "main_Leave"

        ' --- ADMINISTRATION ---
        Public Const Admin_UsersAccount As String = "admin_UsersAccount"
        Public Const Admin_Modules As String = "admin_Modules"
        ' #5 Audit Log (read-only). Admin lang - sinasadyang walang row sa tblModules.
        Public Const Admin_AuditLog As String = "admin_AuditLog"

        ' --- SETTINGS > PAYROLL SETUP ---
        Public Const Settings_General As String = "settings_General"
        Public Const Settings_Company As String = "settings_Company"
        Public Const Settings_MasterData As String = "settings_MasterData"
        Public Const Settings_CutOff As String = "settings_CutOff"
        Public Const Settings_Leave As String = "settings_Leave"
        Public Const Settings_Holidays As String = "settings_Holidays"
        Public Const Settings_TaxTable As String = "settings_TaxTable"
        Public Const Settings_Statutory As String = "settings_Statutory"
        Public Const Settings_Payroll As String = "settings_Payroll"

        ' --- SETTINGS > APPLICATION SETTINGS ---
        Public Const Settings_DatabaseSettings As String = "settings_DatabaseSettings"
        Public Const Settings_Email As String = "settings_Email"
        Public Const Settings_Themes As String = "settings_Themes"
        ' D21 Database Backup / Restore. Admin lang - sinasadyang walang row sa tblModules (gaya ng admin_AuditLog).
        Public Const Settings_DatabaseBackup As String = "settings_DatabaseBackup"

        ' --- REPORTS ---
        Public Const Reports_HR As String = "reports_HR"
        Public Const Reports_Payslip As String = "reports_Payslip"
        Public Const Reports_Payroll As String = "reports_Payroll"
        Public Const Reports_Statutory As String = "reports_Statutory"
        Public Const Reports_Loans As String = "reports_Loans"
        Public Const Reports_Alphalist As String = "reports_Alphalist"
        ' D14: Reports > 13th Month Pay
        Public Const Reports_13thMonth As String = "reports_13thMonth"

        ' ========================================================
        ' ALWAYS-ALLOWED
        ' ========================================================
        ' Ang Dashboard ay default landing page (_nav.SetDefault sa
        ' frmMain_Load). Kung ito ay maha-hide/ma-block, mapipilitan
        ' tayong mag-fallback logic - mas magulo. Mas simple na
        ' i-declare na lang na LAGING bukas ito sa lahat ng user.
        '
        ' Ganoon din ang "logout" - hindi naman talaga module yun,
        ' isa lang siyang action na naka-tag sa accordion.
        ' ========================================================
        Public ReadOnly AlwaysAllowed As String() = {
            Main_Dashboard,
            "logout"
        }

        Public Function IsAlwaysAllowed(moduleCode As String) As Boolean
            If String.IsNullOrWhiteSpace(moduleCode) Then Return False

            Return AlwaysAllowed.Any(
                Function(c) String.Equals(c, moduleCode, StringComparison.OrdinalIgnoreCase))
        End Function

    End Module

End Namespace