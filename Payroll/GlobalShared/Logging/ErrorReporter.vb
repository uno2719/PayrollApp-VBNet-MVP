' ============================================================
' GlobalShared/Logging/ErrorReporter.vb
' ============================================================
' Iisang lugar para sa HINDI inaasahang error:
'     1. isinusulat sa log (AppLog.Error -> may Ref)
'     2. ipinapakita ang frmErrorReport (friendly na paliwanag + Ref + Copy details + Open log folder)
'
' Ginagamit ng:
'   - global handler sa My Project/Application.vb (lahat ng hindi nahuling exception sa UI thread)
'   - MessageHelper.ShowError(ex)  (para sa mga Catch na gustong mag-log + magpakita)
'   - ucBase (kapag pumalya ang pag-load ng screen)
'
' Hindi ito para sa validation ("Please select a Cutoff first") - ShowWarning/ShowError(String) pa rin iyon.
' ============================================================
Imports System.Text
Imports System.Threading
Imports Payroll.GlobalShared.Database
Imports Payroll.GlobalShared.Dialogs

Namespace GlobalShared.Logging

    Public Module ErrorReporter

        ' 1 = may nakabukas nang error dialog (para hindi magpatong-patong kapag sunod-sunod ang error)
        Private _showing As Integer = 0

        ''' <summary>Log + ipakita. Ibinabalik ang Ref.</summary>
        Public Function Report(ex As Exception, Optional context As String = Nothing) As String
            Dim refId = AppLog.Error(ex, context)
            ShowDialog(ex, refId, context)
            Return refId
        End Function

        ''' <summary>Log lang, walang ipapakita (hal. background thread). Ibinabalik ang Ref.</summary>
        Public Function LogOnly(ex As Exception, Optional context As String = Nothing) As String
            Return AppLog.Error(ex, context)
        End Function

        Private Sub ShowDialog(ex As Exception, refId As String, context As String)
            ' Kapag may nakabukas na, log lang (naka-log na sa taas).
            If Interlocked.Exchange(_showing, 1) = 1 Then Return
            Try
                Dim summary = FriendlySummary(ex)
                Dim details = BuildDetails(ex, refId, context)

                Try
                    Using f As New frmErrorReport(summary, refId, details)
                        f.ShowDialog()
                    End Using
                Catch
                    ' Kung pati ang DevExpress form ay pumalya, plain MessageBox na lang.
                    MessageBox.Show(summary & Environment.NewLine & Environment.NewLine & $"Reference: {refId}",
                                    "PACSPORTS Payroll - Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            Catch
                ' wala nang magagawa - naka-log na
            Finally
                Interlocked.Exchange(_showing, 0)
            End Try
        End Sub

        Private Function FriendlySummary(ex As Exception) As String
            If DbStartupCheck.IsConnectionProblem(ex) Then
                Return "There was a problem talking to the database: " & DbStartupCheck.FriendlyReason(Innermost(ex)) &
                       Environment.NewLine & "Your last action may not have been completed. Please check your connection and try again."
            End If

            Return "An unexpected error happened, so your last action may not have been completed." & Environment.NewLine &
                   "Please try again. If it keeps happening, click 'Copy details' and send it to the developer."
        End Function

        ''' <summary>Ang pinakaloob na SqlException (kung meron), kasi doon ang may Number.</summary>
        Private Function Innermost(ex As Exception) As Exception
            Dim e = ex
            While e IsNot Nothing
                If TypeOf e Is System.Data.SqlClient.SqlException Then Return e
                e = e.InnerException
            End While
            Return ex
        End Function

        Private Function BuildDetails(ex As Exception, refId As String, context As String) As String
            Dim sb As New StringBuilder()
            sb.AppendLine($"Reference:    {refId}")
            sb.AppendLine($"Time:         {DateTime.Now:yyyy-MM-dd HH:mm:ss}")
            sb.AppendLine($"User:         {Global.Payroll.GlobalShared.Constants.AppSession.CurrentUser}")
            sb.AppendLine($"Computer:     {Environment.MachineName}")
            Try
                sb.AppendLine($"App version:  {My.Application.Info.Version}")
            Catch
            End Try
            If Not String.IsNullOrWhiteSpace(context) Then sb.AppendLine($"Where:        {context}")
            sb.AppendLine($"Log file:     {AppLog.TodayFile}")
            sb.AppendLine()
            sb.AppendLine(ex.ToString())
            Return sb.ToString()
        End Function

    End Module

End Namespace
