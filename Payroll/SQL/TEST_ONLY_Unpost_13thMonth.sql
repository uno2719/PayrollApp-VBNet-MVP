/* TEST ONLY - ibinabalik sa Draft ang isang Posted na 13th month release. HUWAG gamitin kapag na-upload na sa bangko.
   Patakbuhin muna ang SELECT para makita ang ReleaseId, tapos palitan ang 0. */
SELECT ReleaseId, PayYear, Title, PayDate, Status FROM dbo.tbl13thMonthRelease ORDER BY ReleaseId DESC;

DECLARE @ReleaseId INT;
SET @ReleaseId = 0;      -- <== PALITAN
UPDATE dbo.tbl13thMonthRelease SET Status = 0, PostedBy = NULL, PostedDate = NULL WHERE ReleaseId = @ReleaseId AND Status = 1;
PRINT CAST(@@ROWCOUNT AS VARCHAR(5)) + ' release ang ibinalik sa Draft.';
