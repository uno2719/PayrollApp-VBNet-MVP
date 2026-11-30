' ============================================================
' GlobalShared/Database/DbStartupCheck.vb
' ============================================================
' Mabilis na check bago ang Login: maaabot ba ang Payroll database gamit ang settings ng computer na ito?
' Kung hindi, may malinaw na dahilan (para sa Connection Setup screen) - hindi "unexpected error".
' ============================================================
Imports System.Data.SqlClient

Namespace GlobalShared.Database

    Public Enum DbCheckStatus
        Ok
        NotConfigured
        CannotConnect
    End Enum

    Public Class DbCheckResult
        Public Property Status As DbCheckStatus
        Public Property Server As String = ""
        Public Property Database As String = ""
        Public Property Source As String = ""
        ''' <summary>Maikling paliwanag para sa user.</summary>
        Public Property Reason As String = ""
        ''' <summary>Ang totoong error (para sa "Copy details").</summary>
        Public Property TechnicalMessage As String = ""

        Public ReadOnly Property IsOk As Boolean
            Get
                Return Status = DbCheckStatus.Ok
            End Get
        End Property
    End Class

    Public Module DbStartupCheck

        Public Function Run(Optional timeoutSeconds As Integer = 6) As DbCheckResult
            ' #12: laging basahin ulit ang settings dito (baka binago sa labas ng app bago mag-Retry).
            AppConfiguration.InvalidateConnectionCache()

            Dim info = AppConfiguration.Describe()
            Dim result As New DbCheckResult With {.Server = info.Server, .Database = info.Database, .Source = info.Source}

            Dim cs As String
            Try
                cs = AppConfiguration.ConnectionString
            Catch ex As Exception
                ' Hal. DPAPI: kinopya ang settings file galing sa ibang computer.
                result.Status = DbCheckStatus.CannotConnect
                result.Reason = "The saved database settings can't be read on this computer (they may have been copied from another PC). Please set them again."
                result.TechnicalMessage = ex.Message
                Return result
            End Try

            If String.IsNullOrWhiteSpace(cs) Then
                result.Status = DbCheckStatus.NotConfigured
                result.Reason = "No database connection has been set up on this computer yet."
                Return result
            End If

            Try
                Dim builder As New SqlConnectionStringBuilder(cs) With {.ConnectTimeout = timeoutSeconds}
                Using conn As New SqlConnection(builder.ConnectionString)
                    conn.Open()
                    Using cmd = conn.CreateCommand()
                        ' Payroll DB ba talaga ito? (may tblEmployee)
                        cmd.CommandText = "SELECT CASE WHEN OBJECT_ID('dbo.tblEmployee') IS NOT NULL THEN 1 ELSE 0 END"
                        cmd.CommandTimeout = timeoutSeconds
                        Dim isPayroll = Convert.ToInt32(cmd.ExecuteScalar()) = 1
                        If Not isPayroll Then
                            result.Status = DbCheckStatus.CannotConnect
                            result.Reason = "Connected to the server, but this database doesn't look like the Payroll database (or this login can't see its tables)."
                            Return result
                        End If
                    End Using
                End Using
                result.Status = DbCheckStatus.Ok
            Catch ex As Exception
                result.Status = DbCheckStatus.CannotConnect
                result.Reason = FriendlyReason(ex)
                result.TechnicalMessage = ex.Message
            End Try

            Return result
        End Function

        ''' <summary>True kapag DB connection problem ang exception (hindi bug sa code).</summary>
        Public Function IsConnectionProblem(ex As Exception) As Boolean
            Dim e = ex
            While e IsNot Nothing
                If TypeOf e Is SqlException Then Return True
                If TypeOf e Is InvalidOperationException AndAlso
                   e.Message.IndexOf("ConnectionString", StringComparison.OrdinalIgnoreCase) >= 0 Then Return True
                If TypeOf e Is System.Security.Cryptography.CryptographicException Then Return True
                e = e.InnerException
            End While
            Return False
        End Function

        Public Function FriendlyReason(ex As Exception) As String
            Dim sqlEx = TryCast(ex, SqlException)
            If sqlEx Is Nothing Then Return ex.Message

            Select Case sqlEx.Number
                Case 18456
                    Return "The SQL login failed (wrong SQL username or password, or the login is disabled)."
                Case 4060
                    Return "The database name was not found on the server, or this SQL login has no access to it."
                Case -2
                    Return "Timed out while connecting. The server may be busy, off, or blocked by the network/firewall."
                Case 53, 2, 40, -1, 26, 10060, 10061, 11001
                    Return "The server could not be reached. Check the server address, that the server is on, and that this computer is on the office network/VPN."
                Case Else
                    Return sqlEx.Message
            End Select
        End Function

    End Module

End Namespace
