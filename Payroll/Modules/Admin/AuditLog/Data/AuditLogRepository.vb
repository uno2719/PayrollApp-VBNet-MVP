Imports Dapper
Imports Payroll.AuditLog.Models
Imports Payroll.GlobalShared.Base

Namespace AuditLog.Data

    Public Interface IAuditLogRepository
        Function SearchAsync(filter As AuditLogFilter) As Task(Of List(Of AuditLogEntry))
        Function GetModuleNamesAsync() As Task(Of List(Of String))
    End Interface

    Public Class AuditLogRepository
        Inherits BaseRepository(Of AuditLogEntry)
        Implements IAuditLogRepository

        ' ToDate ay kasama ang buong araw (< ToDate + 1 araw).
        Private Const SearchSql As String =
            "SELECT TOP (@MaxRows) AuditId, EventTime, UserName, MachineName, ModuleName, ActionName,
                    EntityType, EntityKey, Summary, Details
             FROM dbo.tblAuditLog
             WHERE EventTime >= @FromDate AND EventTime < DATEADD(DAY, 1, @ToDate)
               AND (@ModuleName IS NULL OR ModuleName = @ModuleName)
               AND (@Search IS NULL
                    OR UserName LIKE @Search OR EntityKey LIKE @Search
                    OR Summary LIKE @Search OR Details LIKE @Search)
             ORDER BY EventTime DESC, AuditId DESC"

        Public Async Function SearchAsync(filter As AuditLogFilter) As Task(Of List(Of AuditLogEntry)) _
            Implements IAuditLogRepository.SearchAsync

            Dim search As String = Nothing
            If Not String.IsNullOrWhiteSpace(filter.Search) Then
                ' Escape ng LIKE wildcards para literal ang hinahanap
                search = "%" & filter.Search.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") & "%"
            End If

            Using conn = GetConnection()
                Dim rows = Await conn.QueryAsync(Of AuditLogEntry)(SearchSql, New With {
                    .MaxRows = filter.MaxRows,
                    .FromDate = filter.FromDate.Date,
                    .ToDate = filter.ToDate.Date,
                    .ModuleName = If(String.IsNullOrWhiteSpace(filter.ModuleName), Nothing, filter.ModuleName),
                    .Search = search
                })
                Return rows.ToList()
            End Using
        End Function

        Public Async Function GetModuleNamesAsync() As Task(Of List(Of String)) _
            Implements IAuditLogRepository.GetModuleNamesAsync

            Using conn = GetConnection()
                Dim rows = Await conn.QueryAsync(Of String)(
                    "SELECT DISTINCT ModuleName FROM dbo.tblAuditLog WHERE ModuleName IS NOT NULL ORDER BY ModuleName")
                Return rows.ToList()
            End Using
        End Function

    End Class

End Namespace
