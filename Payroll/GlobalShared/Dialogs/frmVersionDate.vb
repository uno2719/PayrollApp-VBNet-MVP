''' <summary>
''' #6 Delivery 9: maliit na dialog para sa Effective From ng table version
''' ("New version" at "Change date" sa Settings > Statutory at Income Tax Table).
''' Ang validation (hal. may version na sa petsang iyon) ay nasa Service/EffectiveTableRules - dito, petsa lang ang kinukuha.
''' </summary>
Public Class frmVersionDate

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property PromptText As String
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SelectedDate As Date

    ''' <summary>Ipakita ang dialog. Nothing kung Cancel.</summary>
    Public Shared Function Ask(owner As IWin32Window, title As String, message As String, defaultDate As Date) As Date?
        Using f As New frmVersionDate()
            f.Text = title
            f.PromptText = message
            f.SelectedDate = defaultDate.Date
            If f.ShowDialog(owner) = DialogResult.OK Then Return f.SelectedDate
            Return Nothing
        End Using
    End Function

    Private Sub frmVersionDate_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblMessage.Text = If(PromptText, "")
        dtEffectiveFrom.Properties.Mask.EditMask = "yyyy-MM-dd"
        dtEffectiveFrom.Properties.Mask.UseMaskAsDisplayFormat = True
        dtEffectiveFrom.Properties.MinValue = EffectiveTableRules.MinEffectiveFrom
        dtEffectiveFrom.Properties.MaxValue = EffectiveTableRules.MaxEffectiveFrom
        dtEffectiveFrom.DateTime = If(SelectedDate = Date.MinValue, Date.Today, SelectedDate)
        lblError.Text = String.Empty
        dtEffectiveFrom.Focus()
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        If dtEffectiveFrom.EditValue Is Nothing Then
            lblError.Text = "Enter the Effective From date."
            Return
        End If

        Dim d = dtEffectiveFrom.DateTime.Date
        Dim err = EffectiveTableRules.ValidateEffectiveFrom(d)
        If err IsNot Nothing Then
            lblError.Text = err
            Return
        End If

        SelectedDate = d
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class
