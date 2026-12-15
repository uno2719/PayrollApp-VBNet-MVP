' ============================================================
' Modules/Settings/AppSettings/Database Backup/Views/frmSqlAdminLogin.vb
' ============================================================
' D21 "super admin": hinihingi ang SQL sysadmin login (hal. sa) SA ORAS ng Restore / Apply schedule.
' HINDI sine-save kahit saan (walang settings, walang log ng password). Sinusubukan muna (Tester) bago isara.
' ============================================================
Imports Payroll.DatabaseBackup.Models

Public Class frmSqlAdminLogin

    Private ReadOnly _purpose As String
    Private ReadOnly _serverText As String

    ''' <summary>Sinusubukan ang login: Nothing = OK, text = ang mali (mananatiling bukas ang dialog).</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Tester As Func(Of SqlAdminLogin, Task(Of String))

    ''' <summary>Ang login na tinanggap (kapag DialogResult = OK).</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property AcceptedLogin As SqlAdminLogin
        Get
            Return _login
        End Get
    End Property

    Private _login As SqlAdminLogin

    Public Sub New(purpose As String, serverText As String)
        InitializeComponent()
        _purpose = purpose
        _serverText = serverText
    End Sub

    Private Sub frmSqlAdminLogin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblPurpose.Text = _purpose
        lblServer.Text = "Server: " & _serverText
        txtUser.Text = "sa"
        lblError.Text = String.Empty
        ApplyAuthMode()
        txtPassword.Select()
    End Sub

    Private Sub chkWindowsAuth_CheckedChanged(sender As Object, e As EventArgs) Handles chkWindowsAuth.CheckedChanged
        ApplyAuthMode()
    End Sub

    Private Sub ApplyAuthMode()
        Dim sqlAuth As Boolean = Not chkWindowsAuth.Checked
        txtUser.Enabled = sqlAuth
        txtPassword.Enabled = sqlAuth
    End Sub

    Private Async Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim candidate As New SqlAdminLogin With {
            .UseWindowsAuth = chkWindowsAuth.Checked,
            .UserName = txtUser.Text.Trim(),
            .Password = txtPassword.Text
        }

        If Not candidate.UseWindowsAuth AndAlso candidate.UserName = "" Then
            lblError.Text = "Enter the SQL login name."
            Return
        End If

        SetEnabled(False)
        lblError.Text = "Checking..."

        Dim problem As String = Nothing
        Try
            If Tester IsNot Nothing Then problem = Await Tester(candidate)
        Catch ex As Exception
            problem = ex.Message
        End Try

        If problem IsNot Nothing Then
            candidate.Clear()
            lblError.Text = problem
            SetEnabled(True)
            txtPassword.SelectAll()
            txtPassword.Select()
            Return
        End If

        _login = candidate
        txtPassword.Text = String.Empty
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub SetEnabled(enabled As Boolean)
        btnOk.Enabled = enabled
        btnCancel.Enabled = enabled
        chkWindowsAuth.Enabled = enabled
        If enabled Then
            ApplyAuthMode()
        Else
            txtUser.Enabled = False
            txtPassword.Enabled = False
        End If
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        txtPassword.Text = String.Empty
        MyBase.OnFormClosed(e)
    End Sub

End Class
