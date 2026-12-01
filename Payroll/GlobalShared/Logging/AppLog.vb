' ============================================================
' GlobalShared/Logging/AppLog.vb
' ============================================================
' Simpleng file logger (walang dagdag na NuGet). Isang file bawat araw:
'     %LOCALAPPDATA%\PayrollApp\Logs\payroll-YYYYMMDD.log
'
' Bakit %LOCALAPPDATA% at hindi C:\ProgramData\PayrollApp?
'   Ang ProgramData\PayrollApp ay naka-secure: Read LANG ang ordinaryong Users (para sa PIN/settings).
'   Kaya hindi makakagawa ng Logs folder doon ang normal na user. Ang %LOCALAPPDATA% ay laging writable.
'   Kung pati iyon ay pumalya, %TEMP%\PayrollApp\Logs ang gagamitin.
'
' Patakaran:
'   - HINDI ito naghahagis ng exception kailanman (logger na nagka-crash = mas malalang problema).
'   - Bawat Error ay may maikling "Ref" (hal. E-7K3Q9P) na ipinapakita sa user, para madaling hanapin sa log.
'   - Kusang binubura ang log files na mas luma sa RetentionDays (isang beses bawat takbo ng app).
'   - Walang password o connection string na isinusulat dito.
' ============================================================
Imports System.IO
Imports System.Text
Imports System.Threading

Namespace GlobalShared.Logging

    Public Enum LogLevel
        Info
        Warn
        [Error]
    End Enum

    ' Class (hindi Module) para HINDI kumalat ang mga pangalan (hal. Info, Compare) sa bawat file na nag-Imports.
    Public NotInheritable Class AppLog

        Private Sub New()
        End Sub
        Public Const RetentionDays As Integer = 30

        Private Shared ReadOnly _lock As New Object()
        Private Shared _folder As String
        Private Shared _cleanedUp As Integer = 0   ' 0 = hindi pa, 1 = tapos na (Interlocked)

        ''' <summary>Folder ng logs sa computer na ito (ginagawa kung wala pa).</summary>
        Public Shared ReadOnly Property LogFolder As String
            Get
                If _folder Is Nothing Then _folder = ResolveFolder()
                Return _folder
            End Get
        End Property

        ''' <summary>Path ng log file ngayong araw.</summary>
        Public Shared ReadOnly Property TodayFile As String
            Get
                Return Path.Combine(LogFolder, $"payroll-{DateTime.Now:yyyyMMdd}.log")
            End Get
        End Property

        Public Shared Sub Info(message As String, Optional context As String = Nothing)
            Write(LogLevel.Info, Nothing, context, message, Nothing)
        End Sub

        Public Shared Sub Warn(message As String, Optional context As String = Nothing)
            Write(LogLevel.Warn, Nothing, context, message, Nothing)
        End Sub

        ''' <summary>
        ''' Isinusulat ang buong exception (kasama ang inner exceptions at stack trace).
        ''' Ibinabalik ang Ref na puwedeng ipakita sa user.
        ''' </summary>
        Public Shared Function [Error](ex As Exception, Optional context As String = Nothing) As String
            Dim refId = NewRef()
            Write(LogLevel.Error, refId, context, If(ex?.Message, "(no message)"), ex)
            Return refId
        End Function

        ' ---------------------------------------------------------------- internals

        Private Shared Function NewRef() As String
            ' 6 na character, walang 0/O/1/I para hindi magkamali sa pagbasa sa telepono.
            Const chars As String = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ"
            Dim sb As New StringBuilder("E-")
            For i = 1 To 6
                sb.Append(chars(Random.Shared.Next(chars.Length)))
            Next
            Return sb.ToString()
        End Function

        Private Shared Sub Write(level As LogLevel, refId As String, context As String, message As String, ex As Exception)
            Try
                Dim sb As New StringBuilder()
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append(" | ")
                sb.Append(level.ToString().ToUpperInvariant().PadRight(5)).Append(" | ")
                If Not String.IsNullOrEmpty(refId) Then sb.Append(refId).Append(" | ")
                sb.Append("user=").Append(SafeUser()).Append(" | ")
                sb.Append("pc=").Append(Environment.MachineName).Append(" | ")
                sb.Append("v").Append(SafeVersion())
                If Not String.IsNullOrWhiteSpace(context) Then sb.Append(" | ").Append(context)
                sb.AppendLine()
                sb.Append("    ").AppendLine(message)
                If ex IsNot Nothing Then
                    ' ToString() = type + message + inner exceptions + stack trace
                    sb.AppendLine(Indent(ex.ToString()))
                End If

                SyncLock _lock
                    File.AppendAllText(TodayFile, sb.ToString(), Encoding.UTF8)
                End SyncLock

                CleanupOnce()
            Catch
                ' Huwag kailanman mag-crash dahil sa logging.
            End Try
        End Sub

        Private Shared Function Indent(text As String) As String
            Return "    " & text.Replace(Environment.NewLine, Environment.NewLine & "    ")
        End Function

        Private Shared Function SafeUser() As String
            Try
                Dim u = Global.Payroll.GlobalShared.Constants.AppSession.CurrentUser
                Return If(String.IsNullOrWhiteSpace(u), "(not logged in)", u)
            Catch
                Return "?"
            End Try
        End Function

        Private Shared Function SafeVersion() As String
            Try
                Return My.Application.Info.Version.ToString()
            Catch
                Return "?"
            End Try
        End Function

        Private Shared Function ResolveFolder() As String
            Dim candidates = {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PayrollApp", "Logs"),
                Path.Combine(Path.GetTempPath(), "PayrollApp", "Logs")
            }
            For Each c In candidates
                Try
                    Directory.CreateDirectory(c)
                    Return c
                Catch
                    ' subukan ang susunod
                End Try
            Next
            Return Path.GetTempPath()
        End Function

        Private Shared Sub CleanupOnce()
            If Interlocked.Exchange(_cleanedUp, 1) = 1 Then Return
            Try
                Dim limit = DateTime.Now.Date.AddDays(-RetentionDays)
                For Each f In Directory.GetFiles(LogFolder, "payroll-*.log")
                    Try
                        If File.GetLastWriteTime(f) < limit Then File.Delete(f)
                    Catch
                    End Try
                Next
            Catch
            End Try
        End Sub

    End Class
End Namespace
