/* =====================================================================
   2026-12-12  Dashboard  (Delivery 19, v1.20.0)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pareho). Idempotent: pwedeng ulitin. SQL Server 2008 R2.

     1. Module 'main_Dashboard_Payroll' ("Dashboard - Payroll amounts")
        = pahintulot na makita ang MGA HALAGA sa Dashboard: huling payroll (gross/net/tax/EE/ER),
          Payroll cost chart at Remittance chart. Admin: laging may access.
        Ang ibang bahagi ng Dashboard ay sumusunod sa access na meron na:
          Employees tile/chart/items  -> main_Employees
          MWE flag vs rate check      -> main_Employees_Salary (kasama ang main_Employees)
          Current cutoff / Processed  -> main_Payroll   (walang halaga)
          Loans tile / overdue        -> main_Loan

   WALANG bagong table o column. HINDI ito kailangan para mag-start ang app (hindi nagbago ang
   RequiredSchemaScript): kapag hindi pa na-run, Admin lang ang makakakita ng mga halaga.
   Pagkatapos: ibigay ang "Dashboard - Payroll amounts" (View) sa Accounting sa Admin > Users Account.
   ===================================================================== */
SET NOCOUNT ON;
GO

DECLARE @db SYSNAME;
SET @db = DB_NAME();
IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database (%s). I-select muna ang Payroll database sa SSMS, tapos patakbuhin ulit.', 16, 1, @db);
    SET NOEXEC ON;
END
GO

/* 1) Permission: "Dashboard - Payroll amounts". Kinokopya ang GroupName/SortOrder ng 'main_Dashboard'. */
IF OBJECT_ID('dbo.tblModules', 'U') IS NULL
    PRINT 'SKIPPED: walang tblModules sa database na ito.'
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.tblModules WHERE ModuleCode = 'main_Dashboard_Payroll')
BEGIN
    DECLARE @GroupName NVARCHAR(200), @SortOrder INT;

    SELECT TOP 1 @GroupName = GroupName, @SortOrder = SortOrder
    FROM dbo.tblModules
    WHERE ModuleCode = 'main_Dashboard';

    INSERT INTO dbo.tblModules (ModuleCode, ModuleName, GroupName, SortOrder, IsActive, CreatedAt, CreatedBy)
    VALUES ('main_Dashboard_Payroll', 'Dashboard - Payroll amounts', ISNULL(@GroupName, 'Main Menu'),
            ISNULL(@SortOrder, 0) + 1, 1, GETDATE(), 'D19');

    PRINT 'OK: idinagdag ang module na main_Dashboard_Payroll.';
END
ELSE PRINT 'OK: nandoon na ang module na main_Dashboard_Payroll.';
GO

/* 2) Itala sa tblSchemaVersion (para makita sa GoLive_Preflight). HINDI ito kailangan ng app sa startup. */
IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NOT NULL
BEGIN
    EXEC (N'IF NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N''2026-12-12_Dashboard'')
              INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
              VALUES (N''2026-12-12_Dashboard'', N''D19 Dashboard: main_Dashboard_Payroll permission'');');
END
PRINT 'OK: 2026-12-12_Dashboard';
GO

SET NOEXEC OFF;
GO

/* ---------------------------------------------------------------------
   OPSYONAL (naka-comment): ibigay ang "Dashboard - Payroll amounts" (View lang) sa LAHAT ng user
   na may View na sa Reports > Payroll Register (reports_Payroll). Alisin ang comment kung ito ang gusto mo;
   kung hindi, itakda ito nang isa-isa sa Admin > Users Account.

   INSERT INTO dbo.tblUserModuleAccess (UserId, ModuleId, CanView, CanEdit, CreatedAt, CreatedBy)
   SELECT a.UserId, d.RecordId, 1, 0, GETDATE(), 'D19'
   FROM dbo.tblUserModuleAccess a
        INNER JOIN dbo.tblModules r ON r.RecordId = a.ModuleId AND r.ModuleCode = 'reports_Payroll'
        CROSS JOIN (SELECT RecordId FROM dbo.tblModules WHERE ModuleCode = 'main_Dashboard_Payroll') d
   WHERE a.CanView = 1
     AND NOT EXISTS (SELECT 1 FROM dbo.tblUserModuleAccess x WHERE x.UserId = a.UserId AND x.ModuleId = d.RecordId);
   --------------------------------------------------------------------- */

/* CHECK: dapat may isang row */
SELECT ModuleCode, ModuleName, GroupName, SortOrder, IsActive
FROM dbo.tblModules
WHERE ModuleCode IN ('main_Dashboard', 'main_Dashboard_Payroll');
GO
