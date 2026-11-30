' ============================================================
' GlobalShared/Dialogs/frmErrorReport.vb
' ============================================================
' Friendly na error screen (galing sa ErrorReporter): hindi inaasahang error, o hindi maabot ang database.
'   - Maikling paliwanag + Ref (hal. E-7K3Q9P) na nasa log file din
'   - Copy details      -> kopya ng buong detalye (para ipadala sa developer)
'   - Open log folder   -> bubuksan ang %LOCALAPPDATA%\PayrollApp\Logs
'   - Close             -> tuloy lang ang app
' Huwag gamitin ito para sa validation messages - MessageHelper.ShowWarning ang para doon.
' ============================================================
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Logging

Namespace GlobalShared.Dialogs

    Public Class frmErrorReport

        Private ReadOnly _details As String

        Public Sub New(title As String, summary As String, refId As String, details As String)
            InitializeComponent()
            lblTitle.Text = title
            lblSummary.Text = summary
            lblRef.Text = $"Reference: {refId}    (saved in the log file)"
            _details = details
            memoDetails.Text = details
        End Sub

        Private Sub btnCopy_Click(sender As Object, e As EventArgs) Handles btnCopy.Click
            Try
                Clipboard.SetText(_details)
                XtraMessageBox.Show(Me, "Details copied. You can paste them in a message to the developer.",
                                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                XtraMessageBox.Show(Me, "Could not copy: " & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        Private Sub btnOpenLogs_Click(sender As Object, e As EventArgs) Handles btnOpenLogs.Click
            Try
                Process.Start(New ProcessStartInfo With {.FileName = AppLog.LogFolder, .UseShellExecute = True})
            Catch ex As Exception
                XtraMessageBox.Show(Me, "Could not open the folder: " & ex.Message & Environment.NewLine & AppLog.LogFolder,
                                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

    End Class

End Namespace
