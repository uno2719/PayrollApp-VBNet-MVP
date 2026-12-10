/* ============================================================
   2026-12-12_Loan_Import_Check.sql   (D16)
   ------------------------------------------------------------
   BASA LANG - walang binabago, pwedeng patakbuhin kahit ilang beses. Walang bagong table o column ang D16.
   Patakbuhin PAGKATAPOS ng Loan Import, sa database kung saan ka nag-import (LOCAL o SERVER).
   ============================================================ */
SET NOCOUNT ON;

/* 1. CONTROL TOTALS ng na-import - ikumpara sa preview at sa Excel */
SELECT  COUNT(*)                           AS Loans,
        COUNT(DISTINCT l.EmployeeRecordId) AS Employees,
        SUM(l.PrincipalAmount)             AS Balance,
        SUM(l.TotalAmortization)           AS PerPayday
FROM    dbo.tblEmployeeLoan l
WHERE   l.Remark LIKE N'Imported remaining balance:%';

/* 2. Kada Loan Code */
SELECT  l.LoanCode, COUNT(*) AS Loans, SUM(l.PrincipalAmount) AS Balance, SUM(l.TotalAmortization) AS PerPayday
FROM    dbo.tblEmployeeLoan l
WHERE   l.Remark LIKE N'Imported remaining balance:%'
GROUP BY l.LoanCode
ORDER BY l.LoanCode;

/* 3. Kada payday: magkano ang dapat makaltas (unang 4) */
SELECT TOP 4 s.ScheduledDate, COUNT(*) AS Installments, SUM(s.AmountDue) AS AmountDue
FROM    dbo.tblEmployeeLoanSchedule s
        INNER JOIN dbo.tblEmployeeLoan l ON l.EmployeeLoanId = s.EmployeeLoanId
WHERE   l.Remark LIKE N'Imported remaining balance:%'
GROUP BY s.ScheduledDate
ORDER BY s.ScheduledDate;

/* 4. Dapat WALANG lumabas: kabuuan ng hulog na hindi tugma sa balanse */
SELECT  l.EmployeeLoanId, l.LoanCode, l.TotalLoanAmount, SUM(s.AmountDue) AS ScheduleTotal
FROM    dbo.tblEmployeeLoan l
        LEFT JOIN dbo.tblEmployeeLoanSchedule s ON s.EmployeeLoanId = l.EmployeeLoanId
WHERE   l.Remark LIKE N'Imported remaining balance:%'
GROUP BY l.EmployeeLoanId, l.LoanCode, l.TotalLoanAmount
HAVING  ISNULL(SUM(s.AmountDue), 0) <> l.TotalLoanAmount;

/* 5. LUMANG loan na tinamaan ng bug (Based on Amort na hindi sinunod ang hulog). Hindi sila ginalaw ng D16.
      Kung may lumabas at wala pang bayad: Loans > Edit > Update lang para ma-regenerate. */
SELECT  l.EmployeeLoanId, e.EmployeeNo, l.LoanCode, l.Status, l.TotalAmortization AS DapatNaHulog, s.AmountDue AS UnangHulog
FROM    dbo.tblEmployeeLoan l
        INNER JOIN dbo.tblEmployee e ON e.RecordId = l.EmployeeRecordId
        INNER JOIN dbo.tblEmployeeLoanSchedule s ON s.EmployeeLoanId = l.EmployeeLoanId AND s.InstallmentNo = 1
WHERE   l.AmortizationMethod = 'Based on Amort'
  AND   l.InterestMethod = 'Straight Line'
  AND   l.Status = 'Active'
  AND   NOT (l.Frequency = 'Every Cycle' AND l.AmortBasis = 'Per Month')
  AND   l.TotalAmortization < l.TotalLoanAmount
  AND   s.AmountDue <> l.TotalAmortization;
