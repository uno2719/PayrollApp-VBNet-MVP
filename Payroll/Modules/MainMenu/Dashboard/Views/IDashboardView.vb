' ============================================================
' Modules/MainMenu/Dashboard/Views/IDashboardView.vb   (D19 Dashboard)
' ============================================================
Imports Payroll.Dashboard.Models

Namespace Dashboard.Views

    Public Interface IDashboardView
        Sub DisplaySnapshot(snapshot As DashboardSnapshot)
        Sub ShowLoadError(message As String)
        Sub SetBusy(isBusy As Boolean)
    End Interface

End Namespace
