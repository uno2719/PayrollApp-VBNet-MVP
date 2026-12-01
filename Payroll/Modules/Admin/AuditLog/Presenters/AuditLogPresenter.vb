Imports Payroll.AuditLog.Data
Imports Payroll.AuditLog.Models

Namespace AuditLog.Presenters

    Public Interface IAuditLogView
        Function GetFilter() As AuditLogFilter
        Sub DisplayModules(modules As List(Of String))
        Sub DisplayEntries(entries As List(Of AuditLogEntry), reachedLimit As Boolean)
        Sub ShowError(message As String)
    End Interface

    ''' <summary>Read-only na listahan ng Audit Log (Administration > Audit Log).</summary>
    Public Class AuditLogPresenter

        Private ReadOnly _view As IAuditLogView
        Private ReadOnly _repo As IAuditLogRepository

        Public Sub New(view As IAuditLogView, repo As IAuditLogRepository)
            _view = view
            _repo = repo
        End Sub

        Public Async Function LoadAsync() As Task
            _view.DisplayModules(Await _repo.GetModuleNamesAsync())
            Await SearchAsync()
        End Function

        Public Async Function SearchAsync() As Task
            Dim f = _view.GetFilter()
            If f.ToDate < f.FromDate Then
                _view.ShowError("The 'To' date can't be earlier than the 'From' date.")
                Return
            End If
            Dim rows = Await _repo.SearchAsync(f)
            _view.DisplayEntries(rows, rows.Count >= f.MaxRows)
        End Function

        ''' <summary>Mas madaling basahin na Details (naka-indent na JSON kung JSON).</summary>
        Public Shared Function FormatDetails(details As String) As String
            If String.IsNullOrWhiteSpace(details) Then Return ""
            Dim t = details.Trim()
            If Not (t.StartsWith("{") OrElse t.StartsWith("[")) Then Return details
            Try
                Using doc = System.Text.Json.JsonDocument.Parse(t)
                    Return System.Text.Json.JsonSerializer.Serialize(doc.RootElement,
                        New System.Text.Json.JsonSerializerOptions With {
                            .WriteIndented = True,
                            .Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping})
                End Using
            Catch
                Return details
            End Try
        End Function

    End Class

End Namespace
