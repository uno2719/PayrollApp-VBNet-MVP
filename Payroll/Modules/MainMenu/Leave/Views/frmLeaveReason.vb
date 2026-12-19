' ============================================================
' Modules/MainMenu/Leave/Views/frmLeaveReason.vb
' ============================================================
' D24 (Leave L2): maliit na dialog para sa reason ng Reject / Cancel / Form Received.
' Kapag Form Received: may "Approved by (on the form)" din (optional - hal. initials ng pumirma).
' Ang validation ay LeaveApplicationRules.ValidateReason (pareho sa Service).
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Helpers

Public Class frmLeaveReason

    Private ReadOnly _askApprovedBy As Boolean

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property ReasonText As String

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property ApprovedByText As String

    Public Sub New(title As String, prompt As String, initialReason As String, askApprovedBy As Boolean, initialApprovedBy As String)
        InitializeComponent()
        Text = title
        lblPrompt.Text = prompt
        memoReason.Text = If(initialReason, "")
        _askApprovedBy = askApprovedBy
        txtApprovedBy.Text = If(initialApprovedBy, "")
        lblApprovedBy.Visible = askApprovedBy
        txtApprovedBy.Visible = askApprovedBy
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim reason = If(memoReason.Text, "").Trim()
        Dim err = LeaveApplicationRules.ValidateReason(reason, "action")
        If err IsNot Nothing Then
            XtraMessageBox.Show(Me, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            memoReason.Focus()
            Return
        End If

        _ReasonText = reason
        Dim by = If(txtApprovedBy.Text, "").Trim()
        _ApprovedByText = If(_askApprovedBy AndAlso by.Length > 0, by, Nothing)
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class
