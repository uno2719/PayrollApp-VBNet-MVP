Imports DevExpress.XtraEditors

Namespace GlobalShared.Helpers
    Public Module MessageHelper
        Public Sub ShowInfo(msg As String)
            XtraMessageBox.Show(msg, "Information", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Sub

        Public Sub ShowWarning(msg As String)
            XtraMessageBox.Show(msg, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Sub

        Public Sub ShowError(msg As String)
            ' 7.1: dumadaan sa connection gate (isang screen lang kapag nawala ang DB, hindi sunod-sunod)
            Global.Payroll.GlobalShared.Logging.ErrorReporter.ShowErrorText(msg)
        End Sub

        ''' <summary>
        ''' Para sa HINDI inaasahang error sa loob ng Catch: ilo-log (may Ref) at ipapakita ang friendly error screen.
        ''' Para sa validation/expected na mensahe, gamitin pa rin ang ShowError(String) o ShowWarning.
        ''' </summary>
        Public Sub ShowError(ex As Exception, Optional context As String = Nothing)
            Global.Payroll.GlobalShared.Logging.ErrorReporter.Report(ex, context)
        End Sub
    End Module
End Namespace
