/* =====================================================================
   2026-12-12_Loan_Import_Reset.sql   (D19.1 - pang-ulit ng Loan Import)
   ---------------------------------------------------------------------
   Binubura ang mga loan na galing sa Loans > Import (Remark = 'Imported remaining balance: ...')
   at ang schedule nila, para pwedeng i-import ULIT ang naitamang Excel.
   HINDI ginagalaw ang mga loan na in-encode nang mano-mano.

   PAANO GAMITIN (SSMS, naka-select ang Payroll database):
     1. Patakbuhin muna nang ganito (@DryRun = 1): ipapakita lang kung ano ang mabubura. Walang binabago.
     2. Kung tama ang bilang (hal. 118 loans / 63 employees / 3,330,732.54): gawing @DryRun = 0 at patakbuhin ulit.
     3. I-import ulit ang Excel sa Loans > Import, tapos patakbuhin ang 2026-12-12_Loan_Import_Check.sql.
     4. Kung may cutoff na nakalistang "RE-PROCESS": i-Process ulit iyon bago mag-Export/Post.

   PARA SA ILANG LOAN LANG: lagyan ang @EmployeeNo at/o @LoanCode. Tapos i-import lang ang mga row na iyon
   (Excel na iyon lang ang laman), dahil tatanggihan ng Import ang empleyadong may Active na loan na pareho ang code.

   HINDI ITUTULOY (walang mabubura) kapag kahit isang loan:
     - may bayad na (AmountPaid > 0 o IsPaid) - hal. na-Post na ang cutoff na kumaltas;
     - kasama sa Posted na cutoff;
     - hindi na Active (Completed / Offset / Cancelled) o naging "offset" ng ibang loan.
   Sa ganoong kaso: itama na lang sa Loans module (Edit / Change deduction / Offset), hindi reset.

   SQL Server 2008 R2. Pwedeng patakbuhin kahit ilang beses.
   ===================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @DryRun     BIT          = 1;      -- 1 = ipakita lang | 0 = BURAHIN talaga
DECLARE @EmployeeNo NVARCHAR(50) = NULL;   -- NULL = lahat ng empleyado
DECLARE @LoanCode   NVARCHAR(50) = NULL;   -- NULL = lahat ng loan code

IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database. I-select muna ang Payroll database.', 16, 1);
    RETURN;
END

IF OBJECT_ID('tempdb..#target') IS NOT NULL DROP TABLE #target;

SELECT  l.EmployeeLoanId, e.EmployeeNo, l.LoanCode, l.Status, l.OffsetByLoanId,
        l.PrincipalAmount, l.TotalAmortization
INTO    #target
FROM    dbo.tblEmployeeLoan l
        INNER JOIN dbo.tblEmployee e ON e.RecordId = l.EmployeeRecordId
WHERE   l.Remark LIKE N'Imported remaining balance:%'
  AND   (@EmployeeNo IS NULL OR e.EmployeeNo = @EmployeeNo)
  AND   (@LoanCode   IS NULL OR l.LoanCode   = @LoanCode);

/* 1. ANO ANG MABUBURA */
SELECT  COUNT(*)                   AS Loans,
        COUNT(DISTINCT EmployeeNo) AS Employees,
        ISNULL(SUM(PrincipalAmount), 0)   AS Balance,
        ISNULL(SUM(TotalAmortization), 0) AS PerPayday,
        (SELECT COUNT(*) FROM dbo.tblEmployeeLoanSchedule s
          WHERE s.EmployeeLoanId IN (SELECT EmployeeLoanId FROM #target)) AS ScheduleRows
FROM    #target;

IF NOT EXISTS (SELECT 1 FROM #target)
BEGIN
    PRINT 'Walang na-import na loan na tugma. Walang gagawin.';
    RETURN;
END

/* 2. MGA HARANG - dapat WALANG lumabas dito */
IF OBJECT_ID('tempdb..#blockers') IS NOT NULL DROP TABLE #blockers;
CREATE TABLE #blockers (EmployeeNo NVARCHAR(50), LoanCode NVARCHAR(50), Reason NVARCHAR(200));

INSERT INTO #blockers
SELECT DISTINCT t.EmployeeNo, t.LoanCode, N'May bayad na ang isang hulog (na-Post o Mark paid)'
FROM   #target t INNER JOIN dbo.tblEmployeeLoanSchedule s ON s.EmployeeLoanId = t.EmployeeLoanId
WHERE  s.IsPaid = 1 OR s.AmountPaid > 0;

INSERT INTO #blockers
SELECT DISTINCT t.EmployeeNo, t.LoanCode, N'Kasama sa Posted na cutoff: ' + ISNULL(c.CutoffLabel, CONVERT(NVARCHAR(10), c.CutoffID))
FROM   #target t
       INNER JOIN dbo.tblEmployeeLoanSchedule s ON s.EmployeeLoanId = t.EmployeeLoanId
       INNER JOIN dbo.tblPayrollResultLine rl ON rl.RefId = s.ScheduleId AND rl.Category = 'LOAN'
       INNER JOIN dbo.tblCutoff c ON c.CutoffID = rl.CutoffID
WHERE  c.Status = 2;

INSERT INTO #blockers
SELECT t.EmployeeNo, t.LoanCode, N'Hindi na Active ang loan: ' + t.Status
FROM   #target t
WHERE  t.Status <> 'Active';

INSERT INTO #blockers
SELECT t.EmployeeNo, t.LoanCode, N'May ibang loan na nag-offset dito'
FROM   #target t
WHERE  EXISTS (SELECT 1 FROM dbo.tblEmployeeLoan x WHERE x.OffsetByLoanId = t.EmployeeLoanId)
   OR  t.OffsetByLoanId IS NOT NULL;

SELECT EmployeeNo, LoanCode, Reason AS Harang FROM #blockers ORDER BY EmployeeNo, LoanCode;

/* 3. PROCESSED (hindi pa Posted) na cutoff na may kaltas ng mga loan na ito: kailangang i-Process ULIT pagkatapos.
      (Kung hindi, haharangin ng Post: "installment no longer exists".) */
SELECT DISTINCT c.CutoffID, c.CutoffLabel, c.CycleType, c.PayDate, 'RE-PROCESS pagkatapos ng reset' AS Gagawin
FROM   #target t
       INNER JOIN dbo.tblEmployeeLoanSchedule s ON s.EmployeeLoanId = t.EmployeeLoanId
       INNER JOIN dbo.tblPayrollResultLine rl ON rl.RefId = s.ScheduleId AND rl.Category = 'LOAN'
       INNER JOIN dbo.tblCutoff c ON c.CutoffID = rl.CutoffID
WHERE  c.Status = 1;

IF EXISTS (SELECT 1 FROM #blockers)
BEGIN
    RAISERROR('HINDI ITINULOY: may loan na may bayad na / Posted / hindi na Active. Tingnan ang listahang "Harang". Walang binura.', 16, 1);
    RETURN;
END

IF @DryRun = 1
BEGIN
    PRINT 'DRY RUN lang - walang binura. Kung tama ang bilang sa itaas, gawing @DryRun = 0 at patakbuhin ulit.';
    RETURN;
END

/* 4. BURAHIN (lahat o wala) */
BEGIN TRY
    BEGIN TRAN;

    DELETE s
    FROM   dbo.tblEmployeeLoanSchedule s
           INNER JOIN #target t ON t.EmployeeLoanId = s.EmployeeLoanId;
    PRINT 'Schedule rows na binura: ' + CONVERT(VARCHAR(20), @@ROWCOUNT);

    DELETE l
    FROM   dbo.tblEmployeeLoan l
           INNER JOIN #target t ON t.EmployeeLoanId = l.EmployeeLoanId;
    PRINT 'Loans na binura: ' + CONVERT(VARCHAR(20), @@ROWCOUNT);

    COMMIT TRAN;
    PRINT 'OK. Pwede nang i-import ulit sa Loans > Import.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    DECLARE @msg NVARCHAR(2048);
    SET @msg = N'NAG-ROLLBACK (walang nabura): ' + ERROR_MESSAGE();
    RAISERROR(@msg, 16, 1);
END CATCH;

/* 5. CHECK: dapat 0 na ang natitirang na-import (kapag lahat ang binura) */
SELECT COUNT(*) AS NatitirangImported
FROM   dbo.tblEmployeeLoan l
WHERE  l.Remark LIKE N'Imported remaining balance:%';
