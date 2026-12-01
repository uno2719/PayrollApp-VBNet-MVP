Imports System.ComponentModel

Namespace AuditLog.Models

    ''' <summary>Isang row ng dbo.tblAuditLog (read-only sa app).</summary>
    Public Class AuditLogEntry
        <DisplayName("Id")>
        Public Property AuditId As Long
        <DisplayName("Date / Time")>
        Public Property EventTime As DateTime
        <DisplayName("User")>
        Public Property UserName As String
        <DisplayName("Computer")>
        Public Property MachineName As String
        <DisplayName("Module")>
        Public Property ModuleName As String
        <DisplayName("Action")>
        Public Property ActionName As String
        <DisplayName("Type")>
        Public Property EntityType As String
        <DisplayName("Record")>
        Public Property EntityKey As String
        <DisplayName("Summary")>
        Public Property Summary As String
        <Browsable(False)>
        Public Property Details As String
    End Class

    Public Class AuditLogFilter
        Public Property FromDate As Date
        Public Property ToDate As Date
        ''' <summary>Nothing / "" = lahat.</summary>
        Public Property ModuleName As String
        ''' <summary>Hinahanap sa User, Record, Summary at Details.</summary>
        Public Property Search As String
        Public Property MaxRows As Integer = 2000
    End Class

End Namespace
