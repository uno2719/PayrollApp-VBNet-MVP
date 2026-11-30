/* =====================================================================
   2026-11-30  Employee Bulk Import + optional Email Address
   ---------------------------------------------------------------------
   Patakbuhin sa LOCAL at sa SERVER database (pareho).
   Idempotent: pwedeng patakbuhin ulit nang walang sira.

   Ang ginagawa:
     1. tblEmployee.EmailAddress -> payagan ang NULL (optional na ang email).
        Kapag NULL na ito, walang ginagalaw.
     2. Report lang (walang binabago): mga doble na Employee No, para
        malaman bago mag-import (ang import ay tumitingin sa Employee No).
   ===================================================================== */
SET NOCOUNT ON;

/* ---------- 1. EmailAddress -> NULL allowed ---------- */
IF EXISTS (
    SELECT 1
    FROM sys.columns c
    WHERE c.object_id = OBJECT_ID(N'dbo.tblEmployee')
      AND c.name = N'EmailAddress'
      AND c.is_nullable = 0
)
BEGIN
    DECLARE @type NVARCHAR(128), @len SMALLINT, @sql NVARCHAR(400);

    SELECT @type = t.name, @len = c.max_length
    FROM sys.columns c
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID(N'dbo.tblEmployee') AND c.name = N'EmailAddress';

    -- Ang haba: nvarchar/nchar ay naka-bytes sa max_length (hatiin sa 2); -1 = MAX
    SET @sql = N'ALTER TABLE dbo.tblEmployee ALTER COLUMN EmailAddress ' + @type +
               CASE
                   WHEN @type IN (N'varchar', N'nvarchar', N'char', N'nchar') THEN
                       N'(' + CASE WHEN @len = -1 THEN N'MAX'
                                   WHEN @type IN (N'nvarchar', N'nchar') THEN CAST(@len / 2 AS NVARCHAR(10))
                                   ELSE CAST(@len AS NVARCHAR(10)) END + N')'
                   ELSE N''
               END + N' NULL;';

    PRINT 'Running: ' + @sql;
    EXEC sp_executesql @sql;
    PRINT 'tblEmployee.EmailAddress now allows NULL.';
END
ELSE
    PRINT 'tblEmployee.EmailAddress already allows NULL - nothing to do.';

/* Ang mga blangkong email ('' o puro space) ay gawing NULL para pare-pareho */
UPDATE dbo.tblEmployee
SET EmailAddress = NULL
WHERE EmailAddress IS NOT NULL AND LTRIM(RTRIM(EmailAddress)) = '';
PRINT CAST(@@ROWCOUNT AS VARCHAR(10)) + ' blank email(s) set to NULL.';

/* ---------- 2. Report: doble na Employee No (walang binabago) ---------- */
IF EXISTS (
    SELECT LTRIM(RTRIM(EmployeeNo))
    FROM dbo.tblEmployee
    WHERE EmployeeNo IS NOT NULL
    GROUP BY LTRIM(RTRIM(EmployeeNo))
    HAVING COUNT(*) > 1
)
BEGIN
    PRINT 'WARNING: may doble na Employee No (tingnan ang result set).';
    SELECT LTRIM(RTRIM(EmployeeNo)) AS EmployeeNo, COUNT(*) AS Records,
           SUM(CASE WHEN ISNULL(IsDeleted, 0) = 1 THEN 1 ELSE 0 END) AS DeletedRecords
    FROM dbo.tblEmployee
    WHERE EmployeeNo IS NOT NULL
    GROUP BY LTRIM(RTRIM(EmployeeNo))
    HAVING COUNT(*) > 1;
END
ELSE
    PRINT 'No duplicate Employee No found.';
