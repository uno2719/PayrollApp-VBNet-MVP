' ============================================================
' GlobalShared/Database/SchemaVersionCheck.vb
' ============================================================
' Pagkatapos maabot ang database (ConnectionGate), sinusuri kung "bago" na ang schema para sa
' version na ito ng app: dapat may row sa dbo.tblSchemaVersion para sa AppConstants.RequiredSchemaScript.
'
' Bakit: kapag na-install ang bagong app pero nakalimutang patakbuhin ang SQL script, random na
' "Invalid column name ..." ang lalabas sa gitna ng trabaho. Mas mabuting malaman agad bago mag-login.
'
' Hindi ito nagla-lock out: may "Continue anyway" (naka-log), para hindi ka ma-stuck sa emergency.
' ============================================================
Imports System.Data.SqlClient

Namespace GlobalShared.Database

    Public Class SchemaCheckResult
        Public Property IsOk As Boolean
        Public Property TableMissing As Boolean
        Public Property RequiredScript As String = ""
        Public Property ErrorMessage As String = ""
    End Class

    Public Module SchemaVersionCheck

        Public Function Run(Optional timeoutSeconds As Integer = 6) As SchemaCheckResult
            Dim result As New SchemaCheckResult With {.RequiredScript = AppConstants.RequiredSchemaScript}

            Try
                Using conn As New SqlConnection(AppConfiguration.ConnectionString)
                    conn.Open()

                    ' Hiwalay na query: kapag wala pa ang table, magka-"Invalid object name" ang SELECT sa table mismo.
                    Using cmd = conn.CreateCommand()
                        cmd.CommandTimeout = timeoutSeconds
                        cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.tblSchemaVersion', N'U') IS NULL THEN 0 ELSE 1 END"
                        If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then
                            result.TableMissing = True
                            result.IsOk = False
                            Return result
                        End If
                    End Using

                    Using cmd = conn.CreateCommand()
                        cmd.CommandTimeout = timeoutSeconds
                        cmd.CommandText = "SELECT COUNT(1) FROM dbo.tblSchemaVersion WHERE ScriptName = @name"
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value = result.RequiredScript
                        result.IsOk = Convert.ToInt32(cmd.ExecuteScalar()) > 0
                    End Using
                End Using
            Catch ex As Exception
                ' Hindi dapat harangan ang Login dahil lang pumalya ang check mismo (hal. walang SELECT permission).
                result.IsOk = True
                result.ErrorMessage = ex.Message
                Global.Payroll.GlobalShared.Logging.AppLog.Warn("Schema version check failed: " & ex.Message, "SchemaVersionCheck")
            End Try

            Return result
        End Function

        Public Function BuildMessage(r As SchemaCheckResult) As String
            Dim info = AppConfiguration.Describe()
            Return "The Payroll database is OLDER than this version of the app." & Environment.NewLine & Environment.NewLine &
                   $"Server / Database: {info.Server} / {info.Database}" & Environment.NewLine &
                   If(r.TableMissing,
                      "Missing: table dbo.tblSchemaVersion",
                      $"Missing script: {r.RequiredScript}") & Environment.NewLine & Environment.NewLine &
                   "Ask the Database Administrator to run the new SQL script(s) that came with this update " &
                   $"(up to {r.RequiredScript}.sql)." & Environment.NewLine & Environment.NewLine &
                   "Continuing may cause errors on some screens. Continue anyway?"
        End Function

    End Module

End Namespace
