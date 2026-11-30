' ============================================================
' Shell/frmConnectionSetup.vb
' ============================================================
' Lumalabas BAGO ang Login kapag hindi maabot ang Payroll database (o wala pang settings sa PC).
' Malinaw na paliwanag + mga detalye na puwedeng i-copy at ipadala sa Database Administrator.
'   Retry                     -> subukan ulit (OK = tuloy sa Login)
'   Copy details              -> kopya ng PC name, Windows user, server, database, error
'   Database Settings (Admin) -> PIN -> Database Settings -> kusang Retry pagkasara
'   Exit / Back to Login
' ============================================================
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Database

Public Class frmConnectionSetup

    Private _result As DbCheckResult
    Private ReadOnly _fromLogin As Boolean

    Public Sub New(result As DbCheckResult, fromLogin As Boolean)
        InitializeComponent()
        _result = result
        _fromLogin = fromLogin
    End Sub

    Private Sub frmConnectionSetup_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        btnExit.Text = If(_fromLogin, "Back to Login", "Exit")
        btnRetry.Text = If(_fromLogin, "Test again", "Retry")
        ShowResult()
    End Sub

    Private Sub ShowResult()
        If _result.Status = DbCheckStatus.NotConfigured Then
            lblTitle.Text = "This computer is not connected to the Payroll database yet"
        Else
            lblTitle.Text = "Can't connect to the Payroll database"
        End If

        lblReason.Text = _result.Reason & Environment.NewLine & Environment.NewLine &
                         "Please contact your Database Administrator. You can click 'Copy details' and send the details to them."

        memoDetails.Text = BuildDetails()
    End Sub

    Private Function BuildDetails() As String
        Dim lines As New List(Of String) From {
            $"Computer:      {Environment.MachineName}",
            $"Windows user:  {Environment.UserDomainName}\{Environment.UserName}",
            $"Server:        {_result.Server}",
            $"Database:      {_result.Database}",
            $"Settings from: {_result.Source}",
            $"Problem:       {_result.Reason}"
        }
        If Not String.IsNullOrWhiteSpace(_result.TechnicalMessage) Then lines.Add($"Error:         {_result.TechnicalMessage}")
        lines.Add($"App version:   {My.Application.Info.Version}")
        lines.Add($"Checked:       {DateTime.Now:yyyy-MM-dd HH:mm:ss}")
        Return String.Join(Environment.NewLine, lines)
    End Function

    Private Sub btnRetry_Click(sender As Object, e As EventArgs) Handles btnRetry.Click
        Retry()
    End Sub

    Private Sub Retry()
        UseWaitCursor = True
        Try
            _result = ConnectionGate.RunCheckWithWaitForm()
        Finally
            UseWaitCursor = False
        End Try

        If _result.IsOk Then
            If _fromLogin Then
                XtraMessageBox.Show(Me, "Connected. Please try logging in again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
            DialogResult = DialogResult.OK
            Close()
            Return
        End If

        ShowResult()
    End Sub

    Private Sub btnCopy_Click(sender As Object, e As EventArgs) Handles btnCopy.Click
        Try
            Clipboard.SetText(memoDetails.Text)
            XtraMessageBox.Show(Me, "Details copied. You can paste them in a message to your Database Administrator.",
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            XtraMessageBox.Show(Me, "Could not copy: " & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub btnDbSettings_Click(sender As Object, e As EventArgs) Handles btnDbSettings.Click
        If SettingsAccess.OpenDatabaseSettingsWithPin(Me) Then
            Retry()
        End If
    End Sub

    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

End Class
