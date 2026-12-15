' ============================================================
' Modules/Settings/AppSettings/Database Backup/Services/DatabaseBackupRules.vb
' ============================================================
' D21: mga patakaran na walang database at walang UI (kaya may unit tests sa Payroll.Tests/DatabaseBackupTests.vb).
'   - validation ng settings (folder, oras, retention)
'   - oras ng nightly job ("HH:mm" -> SQL Agent HHMMSS)
'   - pangalan ng SQL Agent job
'   - share path ng isang backup file (para makopya palabas)
'   - MOVE ng mga file sa restore (backup -> kasalukuyang files ng database)
' ============================================================
Imports Payroll.DatabaseBackup.Models

Namespace DatabaseBackup.Services

    Public NotInheritable Class DatabaseBackupRules

        Private Sub New()
        End Sub

        Public Const MaxRetentionDays As Integer = 3650

        ' ---------------------------------------------------------------- oras

        ''' <summary>Mga pagpipilian sa oras ng nightly backup: bawat 15 minuto, 00:00 hanggang 23:45.</summary>
        Public Shared Function NightlyTimeChoices() As List(Of String)
            Dim list As New List(Of String)
            For h As Integer = 0 To 23
                For m As Integer = 0 To 45 Step 15
                    list.Add($"{h:00}:{m:00}")
                Next
            Next
            Return list
        End Function

        ''' <summary>"1:5", "01:05", "13:30" -> "HH:mm". Nothing kapag mali.</summary>
        Public Shared Function NormalizeTime(text As String) As String
            If String.IsNullOrWhiteSpace(text) Then Return Nothing
            Dim parts = text.Trim().Split(":"c)
            If parts.Length <> 2 Then Return Nothing

            Dim h As Integer, m As Integer
            If Not Integer.TryParse(parts(0).Trim(), h) OrElse Not Integer.TryParse(parts(1).Trim(), m) Then Return Nothing
            If h < 0 OrElse h > 23 OrElse m < 0 OrElse m > 59 Then Return Nothing

            Return $"{h:00}:{m:00}"
        End Function

        ''' <summary>"01:15" -> 11500 (format ng msdb.dbo.sp_add_jobschedule @active_start_time = HHMMSS).</summary>
        Public Shared Function ToAgentTime(text As String) As Integer
            Dim t = NormalizeTime(text)
            If t Is Nothing Then Throw New ArgumentException($"Invalid time: {text}")
            Return CInt(t.Substring(0, 2)) * 10000 + CInt(t.Substring(3, 2)) * 100
        End Function

        ' ---------------------------------------------------------------- folder

        ''' <summary>Trim + laging may "\" sa dulo. Blangko -> "".</summary>
        Public Shared Function NormalizeFolder(path As String) As String
            If String.IsNullOrWhiteSpace(path) Then Return ""
            Dim p = path.Trim().Replace("/"c, "\"c)
            If Not p.EndsWith("\", StringComparison.Ordinal) Then p &= "\"
            Return p
        End Function

        ''' <summary>
        ''' Tinatanggap: drive path (D:\SQLBackup\PayrollApp\) o UNC (\\SERVER\Share\Folder\).
        ''' Bawal ang relative path at ang mga character na hindi puwede sa Windows path.
        ''' </summary>
        Public Shared Function IsValidFolderPath(path As String) As Boolean
            Dim p = NormalizeFolder(path)
            If p.Length < 3 OrElse p.Length > 380 Then Return False

            Dim invalid = New Char() {"<"c, ">"c, """"c, "|"c, "?"c, "*"c, "'"c}
            If p.IndexOfAny(invalid) >= 0 Then Return False

            Dim isDrive As Boolean = Char.IsLetter(p(0)) AndAlso p(1) = ":"c AndAlso p(2) = "\"c
            ' UNC: \\server\share\... (dapat may server AT share)
            Dim isUnc As Boolean = p.StartsWith("\\", StringComparison.Ordinal) AndAlso
                                   p.Substring(2).Split(New Char() {"\"c}, StringSplitOptions.RemoveEmptyEntries).Length >= 2
            If Not (isDrive OrElse isUnc) Then Return False

            ' Walang ":" maliban sa drive letter
            If p.IndexOf(":"c, If(isDrive, 2, 0)) >= 0 Then Return False
            Return True
        End Function

        ' ---------------------------------------------------------------- validation

        Public Shared Function Validate(s As BackupSettingsModel) As List(Of String)
            Dim errors As New List(Of String)
            If s Is Nothing Then
                errors.Add("No settings.")
                Return errors
            End If

            If String.IsNullOrWhiteSpace(s.BackupFolder) Then
                errors.Add("Backup folder is required (a folder on the SQL Server machine, e.g. D:\SQLBackup\PayrollApp\).")
            ElseIf Not IsValidFolderPath(s.BackupFolder) Then
                errors.Add("Backup folder must be a full path on the SQL Server (e.g. D:\SQLBackup\PayrollApp\) or a \\server\share path.")
            End If

            If Not String.IsNullOrWhiteSpace(s.ShareFolder) Then
                Dim share = NormalizeFolder(s.ShareFolder)
                If Not share.StartsWith("\\", StringComparison.Ordinal) OrElse Not IsValidFolderPath(share) Then
                    errors.Add("Share path must look like \\SERVER\ShareName\ (leave it blank if there is no share).")
                End If
            End If

            If NormalizeTime(s.NightlyTime) Is Nothing Then
                errors.Add("Nightly backup time must be HH:mm (24-hour), e.g. 01:15.")
            End If

            If s.RetentionDays < 0 OrElse s.RetentionDays > MaxRetentionDays Then
                errors.Add($"Keep backups (days) must be from 0 to {MaxRetentionDays} (0 = keep all).")
            End If

            Return errors
        End Function

        ' ---------------------------------------------------------------- SQL Agent job

        Public Shared Function JobName(databaseName As String) As String
            Return $"Payroll App - Nightly Backup ({databaseName})"
        End Function

        ''' <summary>True kapag iba na ang settings (on/off o oras) sa huling na-apply sa SQL Agent.</summary>
        Public Shared Function NeedsJobApply(s As BackupSettingsModel) As Boolean
            If s Is Nothing Then Return False
            If Not s.JobAppliedAt.HasValue Then Return s.NightlyEnabled
            If s.JobAppliedEnabled.GetValueOrDefault() <> s.NightlyEnabled Then Return True
            If Not s.NightlyEnabled Then Return False
            Return Not String.Equals(NormalizeTime(s.JobAppliedTime), NormalizeTime(s.NightlyTime), StringComparison.Ordinal)
        End Function

        Public Shared Function JobStatusText(s As BackupSettingsModel) As String
            If s Is Nothing Then Return ""
            Dim applied As String
            If Not s.JobAppliedAt.HasValue Then
                applied = "SQL Agent job: not applied yet."
            Else
                applied = $"SQL Agent job: {If(s.JobAppliedEnabled.GetValueOrDefault(), "ON at " & s.JobAppliedTime, "OFF")}" &
                          $"  (applied {s.JobAppliedAt.Value:MM/dd/yyyy HH:mm} by {s.JobAppliedBy})."
            End If
            If NeedsJobApply(s) Then applied &= "  Settings changed - click ""Apply schedule to SQL Agent""."
            Return applied
        End Function

        ' ---------------------------------------------------------------- share path

        ''' <summary>
        ''' Ang share path ng isang backup file: kapag nagsisimula ang filePath sa backupFolder, papalitan iyon
        ''' ng shareFolder. Nothing kapag walang share o hindi tugma ang folder.
        ''' </summary>
        Public Shared Function MapToShare(filePath As String, backupFolder As String, shareFolder As String) As String
            If String.IsNullOrWhiteSpace(filePath) OrElse String.IsNullOrWhiteSpace(shareFolder) Then Return Nothing
            Dim folder = NormalizeFolder(backupFolder)
            If folder = "" Then Return Nothing
            Dim f = filePath.Trim()
            If Not f.StartsWith(folder, StringComparison.OrdinalIgnoreCase) Then Return Nothing
            Return NormalizeFolder(shareFolder) & f.Substring(folder.Length)
        End Function

        ' ---------------------------------------------------------------- restore

        ''' <summary>[name] na ligtas sa T-SQL (para sa ALTER DATABASE na hindi tumatanggap ng variable).</summary>
        Public Shared Function QuoteName(name As String) As String
            Return "[" & If(name, "").Replace("]", "]]") & "]"
        End Function

        ''' <summary>
        ''' MOVE ng bawat file ng backup papunta sa KASALUKUYANG file ng database (para tama ang folder kahit
        ''' galing sa ibang server ang backup, hal. LOCAL -> SERVER).
        '''   1) parehong logical name -> ang physical path ng file na iyon
        '''   2) kung hindi: kung iisa lang ang data (o log) file sa magkabila -> iyon
        ''' Kapag hindi ma-map: Nothing + errorText.
        ''' </summary>
        Public Shared Function BuildMoves(backupFiles As List(Of DbFileEntry), currentFiles As List(Of DbFileEntry),
                                          ByRef errorText As String) As List(Of FileMove)
            errorText = ""
            If backupFiles Is Nothing OrElse backupFiles.Count = 0 Then
                errorText = "The backup file has no file list."
                Return Nothing
            End If
            If currentFiles Is Nothing OrElse currentFiles.Count = 0 Then
                errorText = "Could not read the current database files."
                Return Nothing
            End If

            Dim moves As New List(Of FileMove)
            Dim used As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each bf As DbFileEntry In backupFiles
                Dim kind = If(bf.FileType, "").Trim().ToUpperInvariant()
                If kind <> "D" AndAlso kind <> "L" Then
                    errorText = $"The backup has a '{bf.FileType}' file ({bf.LogicalName}). Only data and log files are supported - restore it in SSMS."
                    Return Nothing
                End If

                Dim target As DbFileEntry = currentFiles.FirstOrDefault(
                    Function(cf) String.Equals(cf.LogicalName, bf.LogicalName, StringComparison.OrdinalIgnoreCase) AndAlso
                                 String.Equals(cf.FileType, kind, StringComparison.OrdinalIgnoreCase))

                If target Is Nothing Then
                    Dim backupSameKind = backupFiles.Where(Function(x) String.Equals(x.FileType, kind, StringComparison.OrdinalIgnoreCase)).ToList()
                    Dim currentSameKind = currentFiles.Where(Function(y) String.Equals(y.FileType, kind, StringComparison.OrdinalIgnoreCase)).ToList()
                    If backupSameKind.Count = 1 AndAlso currentSameKind.Count = 1 Then target = currentSameKind(0)
                End If

                If target Is Nothing OrElse String.IsNullOrWhiteSpace(target.PhysicalName) Then
                    errorText = $"Cannot match the backup file '{bf.LogicalName}' to a file of the current database. Restore it in SSMS."
                    Return Nothing
                End If

                If Not used.Add(target.PhysicalName) Then
                    errorText = $"Two backup files would go to the same file ({target.PhysicalName}). Restore it in SSMS."
                    Return Nothing
                End If

                moves.Add(New FileMove With {.LogicalName = bf.LogicalName, .TargetPath = target.PhysicalName})
            Next

            Return moves
        End Function

        Public Shared Function RestoreConfirmText(info As BackupFileInfo, serverName As String, targetDatabase As String) As String
            Dim nl = Environment.NewLine
            Dim sb As New System.Text.StringBuilder()
            sb.Append($"RESTORE will REPLACE the whole database [{targetDatabase}] on {serverName}.").Append(nl).Append(nl)
            sb.Append($"Backup file:  {info.FilePath}").Append(nl)
            sb.Append($"Taken:        {If(info.BackupFinishDate.HasValue, info.BackupFinishDate.Value.ToString("MM/dd/yyyy HH:mm:ss"), "?")}").Append(nl)
            sb.Append($"From:         {info.DatabaseName} on {info.ServerName}").Append(nl).Append(nl)
            If Not String.Equals(info.DatabaseName, targetDatabase, StringComparison.OrdinalIgnoreCase) Then
                sb.Append($"NOTE: this backup is of a DIFFERENT database name ({info.DatabaseName}).").Append(nl).Append(nl)
            End If
            sb.Append("- Everything done after that time will be lost (a safety backup is taken first).").Append(nl)
            sb.Append("- All other PCs using Payroll will be disconnected. Ask them to close the app first.").Append(nl)
            sb.Append("- This app will restart when done.")
            Return sb.ToString()
        End Function

        ' ---------------------------------------------------------------- display

        Public Shared Function FormatSize(bytes As Long?) As String
            If Not bytes.HasValue OrElse bytes.Value < 0 Then Return ""
            Dim b As Double = bytes.Value
            If b < 1024 Then Return $"{b:0} B"
            If b < 1024 * 1024 Then Return $"{b / 1024:0.0} KB"
            If b < 1024.0 * 1024 * 1024 Then Return $"{b / (1024 * 1024):0.0} MB"
            Return $"{b / (1024.0 * 1024 * 1024):0.00} GB"
        End Function

    End Class

End Namespace
