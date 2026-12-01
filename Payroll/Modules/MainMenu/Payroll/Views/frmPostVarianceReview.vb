' ============================================================
' Modules/MainMenu/Payroll/Views/frmPostVarianceReview.vb
' ============================================================
' #3 Variance check bago mag-Post. Lumalabas lang kapag may na-flag (PayrollVarianceRules):
'   - Buod: Total Net bago -> ngayon, bawat cutoff
'   - Grid: mga employee na malaki ang pagbabago, bago, o nawala
'   - "Continue to Post" ay naka-disable hangga't hindi naka-check ang "I reviewed these employees"
' Babala lang ito - hindi hinaharang ang Post. Ang pag-check ay itinatala sa Audit Log.
' ============================================================
Imports DevExpress.XtraGrid.Columns
Imports Payroll.GlobalShared.Models

Namespace PayrollProcessing.Views

    Public Class frmPostVarianceReview

        Public Sub New(reports As List(Of PayrollVarianceReport), summary As String)
            InitializeComponent()
            memoSummary.Text = summary
            gridItems.DataSource = reports.SelectMany(Function(r) r.Items).ToList()
        End Sub

        Private Sub frmPostVarianceReview_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            gvItems.PopulateColumns()
            For Each col As GridColumn In gvItems.Columns
                Select Case col.FieldName
                    Case NameOf(PayrollVarianceItem.PreviousNet), NameOf(PayrollVarianceItem.CurrentNet), NameOf(PayrollVarianceItem.Change)
                        col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                        col.DisplayFormat.FormatString = "N2"
                    Case NameOf(PayrollVarianceItem.ChangePercent)
                        col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                        col.DisplayFormat.FormatString = "+0.00'%';-0.00'%'"
                End Select
            Next
            If gvItems.Columns.Count > 0 Then gvItems.BestFitColumns()
            btnContinue.Enabled = False
        End Sub

        Private Sub chkReviewed_CheckedChanged(sender As Object, e As EventArgs) Handles chkReviewed.CheckedChanged
            btnContinue.Enabled = chkReviewed.Checked
        End Sub

        Private Sub btnContinue_Click(sender As Object, e As EventArgs) Handles btnContinue.Click
            If Not chkReviewed.Checked Then Return
            DialogResult = DialogResult.OK
            Close()
        End Sub

        Private Sub btnCopy_Click(sender As Object, e As EventArgs) Handles btnCopy.Click
            Try
                gvItems.OptionsClipboard.CopyColumnHeaders = DevExpress.Utils.DefaultBoolean.True
                gvItems.SelectAll()
                gvItems.CopyToClipboard()
            Catch ex As Exception
                DevExpress.XtraEditors.XtraMessageBox.Show(Me, "Could not copy: " & ex.Message, Text,
                                                           MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

    End Class

End Namespace
