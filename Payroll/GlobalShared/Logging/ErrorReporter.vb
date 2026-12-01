' ============================================================
' GlobalShared/Logging/ErrorReporter.vb
' ============================================================
' Iisang lugar para sa mga error na ipinapakita sa user:
'
'   Report(ex)          -> HINDI inaasahang exception: log (may Ref) + friendly error screen
'   ShowErrorText(msg)  -> ang lumang "Error" message box (ginagamit ng ucBase.ShowError,
'                          MessageHelper.ShowError(String), at Employee sub-views)
'
' CONNECTION GATE (Delivery 7.1):
'   Kapag nawala ang network/SQL Server, sabay-sabay nagla-load ang maraming screen/tab, at BAWAT isa
'   ay may sariling Catch -> ShowError(ex.Message). Resulta: sunod-sunod na "Error" box na pare-pareho.
'   Ngayon: kapag mukhang connection problem ang error (exception o text), ISANG friendly na screen
'   lang ang lalabas. Ang mga kasunod sa loob ng ConnectionQuietSeconds ay naka-log lang (hindi na
'   ipinapakita). Paglipas noon, kung problema pa rin, lalabas ulit (isang beses ulit).
'
' Hindi ito para sa validation ("Please select a Cutoff first") - normal pa rin ang mga iyon.
' ============================================================
Imports System.Text
Imports System.Threading
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Database
Imports Payroll.GlobalShared.Dialogs

Namespace GlobalShared.Logging

    ' Class (hindi Module) para HINDI kumalat ang mga pangalan (hal. Info, Compare) sa bawat file na nag-Imports.
    Public NotInheritable Class ErrorReporter

        Private Sub New()
        End Sub
        ''' <summary>Ilang segundo bago ulit ipakita ang "can't reach the database" screen.</summary>
        Public Const ConnectionQuietSeconds As Integer = 30

        ' 1 = may nakabukas nang error screen (para hindi magpatong-patong)
        Private Shared _showing As Integer = 0
        Private Shared _lastConnectionNotice As DateTime = DateTime.MinValue

        ' Mga bahagi ng mensahe ng SqlClient na ibig sabihin ay hindi maabot ang server/database.
        ' (Hindi kasama ang query timeout - maaaring mabagal lang ang query, hindi patay ang network.)
        Private Shared ReadOnly ConnectionMessageMarkers As String() = {
            "error occurred while establishing a connection to SQL Server",
            "network-related or instance-specific error",
            "server was not found or was not accessible",
            "Could not open a connection to SQL Server",
            "transport-level error has occurred",
            "connection was successfully established with the server, but then an error occurred",
            "forcibly closed by the remote host",
            "semaphore timeout period has expired",
            "The wait operation timed out",
            "prior to obtaining a connection from the pool",
            "The connection is broken and recovery is not possible",
            "Login failed for user",
            "Cannot open database"
        }

        ' ---------------------------------------------------------------- exceptions

        ''' <summary>Log + ipakita. Ibinabalik ang Ref.</summary>
        Public Shared Function Report(ex As Exception, Optional context As String = Nothing) As String
            Dim refId = AppLog.Error(ex, context)
            If DbStartupCheck.IsConnectionProblem(ex) Then
                ShowConnectionNotice(DbStartupCheck.FriendlyReason(Innermost(ex)), refId, BuildDetails(ex.ToString(), refId, context))
            Else
                ShowDialogOnce("Something went wrong",
                               "An unexpected error happened, so your last action may not have been completed." & Environment.NewLine &
                               "Please try again. If it keeps happening, click 'Copy details' and send it to the developer.",
                               refId, BuildDetails(ex.ToString(), refId, context))
            End If
            Return refId
        End Function

        ''' <summary>Log lang, walang ipapakita (hal. background thread). Ibinabalik ang Ref.</summary>
        Public Shared Function LogOnly(ex As Exception, Optional context As String = Nothing) As String
            Return AppLog.Error(ex, context)
        End Function

        ' ---------------------------------------------------------------- text messages (lumang ShowError)

        ''' <summary>
        ''' Kapalit ng XtraMessageBox.Show(msg, "Error", ...). Kapag connection problem ang laman ng mensahe,
        ''' dadaan sa connection gate (isang friendly screen lang, hindi sunod-sunod).
        ''' </summary>
        Public Shared Sub ShowErrorText(msg As String)
            If LooksLikeConnectionMessage(msg) Then
                Dim refId = AppLog.Error(New Exception(msg), "Connection problem (from an error message)")
                ShowConnectionNotice(ShortReason(msg), refId, BuildDetails(msg, refId, Nothing))
                Return
            End If

            XtraMessageBox.Show(msg, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Sub

        Public Shared Function LooksLikeConnectionMessage(msg As String) As Boolean
            If String.IsNullOrEmpty(msg) Then Return False
            For Each marker In ConnectionMessageMarkers
                If msg.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0 Then Return True
            Next
            Return False
        End Function

        ' ---------------------------------------------------------------- internals

        Private Shared Sub ShowConnectionNotice(reason As String, refId As String, details As String)
            ' Tahimik (log lang) kung kakapakita lang, o may nakabukas pa.
            If (DateTime.Now - _lastConnectionNotice).TotalSeconds < ConnectionQuietSeconds Then Return
            _lastConnectionNotice = DateTime.Now

            ShowDialogOnce("Can't reach the Payroll database",
                           reason & Environment.NewLine & Environment.NewLine &
                           "What you were doing may not have been saved or loaded. Check the network/VPN (or ask if the server is on), then try again." &
                           Environment.NewLine &
                           $"Other screens may hit the same problem - this message won't repeat for {ConnectionQuietSeconds} seconds (they are still written to the log).",
                           refId, details)

            ' Bilangin ang tahimik na oras mula sa pagsara ng screen, hindi mula sa pagbukas.
            _lastConnectionNotice = DateTime.Now
        End Sub

        Private Shared Sub ShowDialogOnce(title As String, summary As String, refId As String, details As String)
            If Interlocked.Exchange(_showing, 1) = 1 Then Return
            Try
                Try
                    Using f As New frmErrorReport(title, summary, refId, details)
                        f.ShowDialog()
                    End Using
                Catch
                    ' Kung pati ang DevExpress form ay pumalya, plain MessageBox na lang.
                    MessageBox.Show(summary & Environment.NewLine & Environment.NewLine & $"Reference: {refId}",
                                    "PACSPORTS Payroll - " & title, MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            Catch
                ' wala nang magagawa - naka-log na
            Finally
                Interlocked.Exchange(_showing, 0)
            End Try
        End Sub

        ''' <summary>Maikling paliwanag mula sa text ng SqlClient error.</summary>
        Private Shared Function ShortReason(msg As String) As String
            If msg.IndexOf("Login failed", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return "The SQL login failed (wrong SQL username or password, or the login is disabled)."
            End If
            If msg.IndexOf("Cannot open database", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return "The database name was not found on the server, or this SQL login has no access to it."
            End If
            Return "The database server could not be reached (network, VPN, firewall, or the server is off)."
        End Function

        ''' <summary>Ang pinakaloob na SqlException (kung meron), kasi doon ang may Number.</summary>
        Private Shared Function Innermost(ex As Exception) As Exception
            Dim e = ex
            While e IsNot Nothing
                If TypeOf e Is System.Data.SqlClient.SqlException Then Return e
                e = e.InnerException
            End While
            Return ex
        End Function

        Private Shared Function BuildDetails(errorText As String, refId As String, context As String) As String
            Dim sb As New StringBuilder()
            sb.AppendLine($"Reference:    {refId}")
            sb.AppendLine($"Time:         {DateTime.Now:yyyy-MM-dd HH:mm:ss}")
            sb.AppendLine($"User:         {Global.Payroll.GlobalShared.Constants.AppSession.CurrentUser}")
            sb.AppendLine($"Computer:     {Environment.MachineName}")
            Try
                sb.AppendLine($"App version:  {My.Application.Info.Version}")
                Dim db = AppConfiguration.Describe()
                sb.AppendLine($"Server / DB:  {db.Server} / {db.Database}")
            Catch
            End Try
            If Not String.IsNullOrWhiteSpace(context) Then sb.AppendLine($"Where:        {context}")
            sb.AppendLine($"Log file:     {AppLog.TodayFile}")
            sb.AppendLine()
            sb.AppendLine(errorText)
            Return sb.ToString()
        End Function

    End Class
End Namespace
