/* =====================================================================
   2026-12-10  Reports > Withholding Tax  (Delivery 15)
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER (pagkatapos ng 2026-12-07_RetroPay.sql). Idempotent, SQL Server 2008 R2.
   Modules lang (walang bagong table):
     * 'reports_Alphalist' -> "Withholding Tax" (Reports > Withholding Tax). Ginamit ang dating Alphalist na puwesto;
       ang "Year to date" ng report na ito ang magiging batayan ng alphalist sa hinaharap.
   Pagkatapos: Admin > Users Account - bigyan ng access ang Accounting sa "Withholding Tax".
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

DECLARE @GroupName NVARCHAR(100), @SortOrder INT;
SELECT TOP 1 @GroupName = GroupName, @SortOrder = SortOrder
FROM dbo.tblModules
WHERE ModuleCode IN ('reports_Statutory', 'reports_Payslip')
ORDER BY CASE ModuleCode WHEN 'reports_Statutory' THEN 0 ELSE 1 END;

IF NOT EXISTS (SELECT 1 FROM dbo.tblModules WHERE ModuleCode = 'reports_Alphalist')
BEGIN
    INSERT INTO dbo.tblModules (ModuleCode, ModuleName, Description, GroupName, SortOrder, IsActive, CreatedAt, CreatedBy)
    VALUES ('reports_Alphalist', 'Withholding Tax', 'Reports > Withholding Tax on Compensation (1601-C / Year to date)',
            ISNULL(@GroupName, 'Reports'), ISNULL(@SortOrder, 0) + 1, 1, GETDATE(), 'D15');
    PRINT 'OK: idinagdag ang module na reports_Alphalist (Withholding Tax).';
END
ELSE
BEGIN
    UPDATE dbo.tblModules
    SET ModuleName = 'Withholding Tax',
        Description = 'Reports > Withholding Tax on Compensation (1601-C / Year to date)',
        IsActive = 1
    WHERE ModuleCode = 'reports_Alphalist';
    PRINT 'OK: reports_Alphalist -> "Withholding Tax".';
END
GO

IF OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.tblSchemaVersion WHERE ScriptName = N'2026-12-10_Reports_WithholdingTax')
    INSERT INTO dbo.tblSchemaVersion (ScriptName, Note)
    VALUES (N'2026-12-10_Reports_WithholdingTax', N'Delivery 15: Reports > Withholding Tax (modules only)');
PRINT 'OK: 2026-12-10_Reports_WithholdingTax';
GO

SET NOEXEC OFF;
GO
