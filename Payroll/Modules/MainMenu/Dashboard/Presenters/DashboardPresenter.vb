' ============================================================
' Modules/MainMenu/Dashboard/Presenters/DashboardPresenter.vb   (D19 Dashboard)
' ============================================================
Imports Payroll.Dashboard.Models
Imports Payroll.Dashboard.Services
Imports Payroll.Dashboard.Views
Imports Payroll.GlobalShared.Security

Namespace Dashboard.Presenters

    Public Class DashboardPresenter

        Private ReadOnly _view As IDashboardView
        Private ReadOnly _service As IDashboardService
        Private _version As Integer = 0
        Private _lastLoaded As DateTime = DateTime.MinValue

        Public Sub New(view As IDashboardView, service As IDashboardService)
            _view = view
            _service = service
        End Sub

        ''' <summary>Kailan huling na-load (para sa "refresh kapag luma na" pagbalik sa Dashboard).</summary>
        Public ReadOnly Property LastLoaded As DateTime
            Get
                Return _lastLoaded
            End Get
        End Property

        Public Async Function LoadAsync() As Task
            Dim myVersion = Threading.Interlocked.Increment(_version)
            ' Binabasa ULIT ang permission tuwing load (hindi naka-cache sa view).
            Dim access = DashboardAccess.FromPermissions(Function(code) PermissionService.CanView(code))

            _view.SetBusy(True)
            Try
                Dim snap = Await _service.LoadAsync(access, Date.Today)
                If myVersion <> _version Then Return
                _lastLoaded = DateTime.Now
                _view.DisplaySnapshot(snap)
            Catch ex As Exception
                If myVersion <> _version Then Return
                Dim refId = Global.Payroll.GlobalShared.Logging.AppLog.Error(ex, "Dashboard: loading")
                _view.ShowLoadError($"{ex.Message} (Ref {refId})")
            Finally
                If myVersion = _version Then _view.SetBusy(False)
            End Try
        End Function

    End Class

End Namespace
