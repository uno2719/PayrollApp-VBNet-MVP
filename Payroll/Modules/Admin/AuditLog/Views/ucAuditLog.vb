' ============================================================
' Modules/Admin/AuditLog/Views/ucAuditLog.vb
' ============================================================
' #5 Administration > Audit Log: READ-ONLY na listahan ng dbo.tblAuditLog.
'   - Filter: petsa (From/To), Module, at Search (user / record / summary / details)
'   - Pinakabago muna; hanggang 2000 rows bawat paghahanap
'   - Sa ibaba: ang Details (luma -> bagong halaga) ng napiling row
' Walang Edit/Delete - sinasadya. (May DENY UPDATE/DELETE din sa SQL para sa payroll_app.)
' ============================================================
Imports DevExpress.XtraGrid.Columns
Imports Payroll.AuditLog.Models
Imports Payroll.AuditLog.Presenters

Public Class ucAuditLog
    Implements IAuditLogView
    Implements IAsyncLoadable

    Private Const AllModules As String = "(All)"
    Private _presenter As AuditLogPresenter
    Private _loading As Boolean

    Public Sub SetPresenter(presenter As AuditLogPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return GlobalShared.Constants.ModuleCodes.Admin_AuditLog
        End Get
    End Property

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Administration > Audit Log"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Audit Log"
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        _loading = True
        dteFrom.DateTime = Date.Today.AddDays(-30)
        dteTo.DateTime = Date.Today
        _loading = False
        Try
            Await _presenter.LoadAsync()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
    End Function

    ' ---------------------------------------------------------------- IAuditLogView

    Public Function GetFilter() As AuditLogFilter Implements IAuditLogView.GetFilter
        Dim moduleName = If(cboModule.EditValue, "").ToString()
        Return New AuditLogFilter With {
            .FromDate = dteFrom.DateTime.Date,
            .ToDate = dteTo.DateTime.Date,
            .ModuleName = If(moduleName = AllModules, Nothing, moduleName),
            .Search = txtSearch.Text
        }
    End Function

    Public Sub DisplayModules(modules As List(Of String)) Implements IAuditLogView.DisplayModules
        _loading = True
        cboModule.Properties.Items.Clear()
        cboModule.Properties.Items.Add(AllModules)
        For Each m In modules
            cboModule.Properties.Items.Add(m)
        Next
        cboModule.EditValue = AllModules
        _loading = False
    End Sub

    Public Sub DisplayEntries(entries As List(Of AuditLogEntry), reachedLimit As Boolean) Implements IAuditLogView.DisplayEntries
        gridLog.DataSource = entries
        If gvLog.Columns.Count = 0 OrElse gvLog.Columns.ColumnByFieldName(NameOf(AuditLogEntry.EventTime)) Is Nothing Then
            gvLog.PopulateColumns()
        End If
        Dim colTime = gvLog.Columns.ColumnByFieldName(NameOf(AuditLogEntry.EventTime))
        If colTime IsNot Nothing Then
            colTime.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
            colTime.DisplayFormat.FormatString = "yyyy-MM-dd HH:mm:ss"
        End If
        Dim colId = gvLog.Columns.ColumnByFieldName(NameOf(AuditLogEntry.AuditId))
        If colId IsNot Nothing Then colId.Visible = False
        Dim colDetails = gvLog.Columns.ColumnByFieldName(NameOf(AuditLogEntry.Details))
        If colDetails IsNot Nothing Then colDetails.Visible = False
        gvLog.BestFitColumns()

        lblCount.Text = $"{entries.Count:N0} row(s)" & If(reachedLimit, "  (limit reached - narrow the dates or search)", "")
        ShowDetails()
    End Sub

    Private Sub IAuditLogView_ShowError(message As String) Implements IAuditLogView.ShowError
        ShowError(message)
    End Sub

    ' ---------------------------------------------------------------- events

    Private Async Sub btnSearch_Click(sender As Object, e As EventArgs) Handles btnSearch.Click
        Await SearchAsync()
    End Sub

    Private Async Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            Await SearchAsync()
        End If
    End Sub

    Private Async Sub cboModule_EditValueChanged(sender As Object, e As EventArgs) Handles cboModule.EditValueChanged
        If _loading Then Return
        Await SearchAsync()
    End Sub

    Private Async Function SearchAsync() As Task
        If _presenter Is Nothing Then Return
        UseWaitCursor = True
        btnSearch.Enabled = False
        Try
            Await _presenter.SearchAsync()
        Catch ex As Exception
            ShowError(ex.Message)
        Finally
            btnSearch.Enabled = True
            UseWaitCursor = False
        End Try
    End Function

    Private Sub gvLog_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) Handles gvLog.FocusedRowChanged
        ShowDetails()
    End Sub

    Private Sub ShowDetails()
        Dim row = TryCast(gvLog.GetFocusedRow(), AuditLogEntry)
        If row Is Nothing Then
            memoDetails.Text = ""
            Return
        End If
        memoDetails.Text = $"{row.EventTime:yyyy-MM-dd HH:mm:ss}  {row.UserName} @ {row.MachineName}" & Environment.NewLine &
                           $"{row.ModuleName} / {row.ActionName} / {row.EntityType}: {row.EntityKey}" & Environment.NewLine &
                           row.Summary & Environment.NewLine & Environment.NewLine &
                           AuditLogPresenter.FormatDetails(row.Details)
    End Sub

End Class
