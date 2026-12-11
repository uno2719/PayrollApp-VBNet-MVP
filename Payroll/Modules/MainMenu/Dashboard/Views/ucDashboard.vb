' ============================================================
' Modules/MainMenu/Dashboard/Views/ucDashboard.vb   (D19 Dashboard)
' ============================================================
' Home screen pagka-login. READ-ONLY. Ang bawat tile/card ay lumalabas LANG kapag may access ang user
' (DashboardAccess); ang data ng section na walang access ay hindi kinukuha (DashboardService).
'
' Layout (ginagawa sa code dahil depende sa access ang bilang ng tile at card):
'   [Active employees] [Current cutoff] [Last payroll] [Loans]        <- tiles (hanggang 4)
'   [Needs attention        ] [Payroll cost (12 months)]             <- cards, 2 kada hilera
'   [Headcount by department] [Remittance per month    ]
' Click sa tile / item / bar = NavigateRequested (ang frmMain ang magbubukas ng module).
' ============================================================
Imports System.Globalization
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid
Imports DevExpress.XtraGrid.Columns
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.Dashboard.Models
Imports Payroll.Dashboard.Presenters
Imports Payroll.Dashboard.Views
Imports Payroll.GlobalShared.Models
Imports XC = DevExpress.XtraCharts

Public Class ucDashboard
    Implements IDashboardView
    Implements IAsyncLoadable

    ''' <summary>Hiniling ng user na buksan ang kaugnay na module. Ang frmMain ang tumutugon (at nagche-check ng access).</summary>
    Public Event NavigateRequested As Action(Of DashboardTarget)

    Private _presenter As DashboardPresenter

    Private Shared ReadOnly Peso As String = ChrW(&H20B1)
    Private Shared ReadOnly Dot As String = ChrW(&HB7)
    Private Shared ReadOnly Bullet As String = ChrW(&H25CF)

    Private Shared ReadOnly ColorBlue As Color = Color.FromArgb(30, 136, 229)
    Private Shared ReadOnly ColorGreen As Color = Color.FromArgb(46, 125, 50)
    Private Shared ReadOnly ColorOrange As Color = Color.FromArgb(230, 81, 0)
    Private Shared ReadOnly ColorRed As Color = Color.FromArgb(198, 40, 40)
    Private Shared ReadOnly ColorPurple As Color = Color.FromArgb(94, 53, 177)
    Private Shared ReadOnly ColorTeal As Color = Color.FromArgb(0, 137, 123)
    Private Shared ReadOnly ColorMuted As Color = Color.FromArgb(128, 128, 128)

    Private Const TileRowHeight As Integer = 158
    Private Const CardRowHeight As Integer = 330
    Private Const MessageRowHeight As Integer = 150
    Private Const MaxDepartmentsInChart As Integer = 12
    Private Const MinContentWidth As Integer = 860

    ''' <summary>Isang linya sa "Needs attention" grid.</summary>
    Private Class AttentionRow
        Public Property Item As DashboardAttentionItem
        Public Property Dot As String
        Public Property Area As String
        Public Property Text As String
        Public Property CountText As String
    End Class

    Public Sub New()
        InitializeComponent()

        Me.LookAndFeel.UseDefaultLookAndFeel = True
        Me.BackColor = Color.Empty
    End Sub

    Public Sub SetPresenter(presenter As DashboardPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Main > Dashboard"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Dashboard"
        End Get
    End Property

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return GlobalShared.Constants.ModuleCodes.Main_Dashboard
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        Await RefreshAsync()
    End Function

    ' =============================================
    ' REFRESH
    ' =============================================

    Public Async Function RefreshAsync() As Task
        ApplyGreeting()
        If _presenter Is Nothing Then Return
        Await _presenter.LoadAsync()
    End Function

    ''' <summary>Pagbalik sa Dashboard: i-refresh lang kapag mas luma na sa maxAge (para hindi laging nagre-query).</summary>
    Public Async Function RefreshIfOlderThanAsync(maxAge As TimeSpan) As Task
        If _presenter Is Nothing Then Return
        If DateTime.Now - _presenter.LastLoaded < maxAge Then
            ApplyGreeting()
            Return
        End If
        Await RefreshAsync()
    End Function

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshAsync()
    End Sub

    Private Sub ApplyGreeting()
        Dim hour = DateTime.Now.Hour
        Dim part = If(hour < 12, "Good morning", If(hour < 18, "Good afternoon", "Good evening"))
        Dim who = If(String.IsNullOrWhiteSpace(AppSession.DisplayName), AppSession.CurrentUser, AppSession.DisplayName)
        lblGreeting.Text = If(String.IsNullOrWhiteSpace(who), part, $"{part}, {who.Trim()}")
        lblSubtitle.Text = Date.Today.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture) &
                           If(AppSession.IsAdmin, $"  {Dot}  Admin: all sections", "")
    End Sub

    ' =============================================
    ' IDashboardView
    ' =============================================

    Public Sub SetBusy(isBusy As Boolean) Implements IDashboardView.SetBusy
        btnRefresh.Enabled = Not isBusy
        If isBusy Then lblUpdated.Text = "Loading..."
    End Sub

    Public Sub DisplaySnapshot(snapshot As DashboardSnapshot) Implements IDashboardView.DisplaySnapshot
        If snapshot Is Nothing Then Return
        lblUpdated.Text = $"Updated {snapshot.GeneratedAt.ToString("h:mm tt", CultureInfo.InvariantCulture)}"
        BuildLayout(snapshot)
    End Sub

    Public Sub ShowLoadError(message As String) Implements IDashboardView.ShowLoadError
        lblUpdated.Text = "Couldn't load the dashboard"
        Dim rows As New List(Of Tuple(Of Control, Integer)) From {
            Tuple.Create(Of Control, Integer)(MessageCard("Couldn't load the dashboard",
                                                          Html(message) & "<br><br>Check the database connection, then click Refresh."), MessageRowHeight)}
        ApplyRows(rows)
    End Sub

    ' =============================================
    ' LAYOUT
    ' =============================================

    Private Sub BuildLayout(snap As DashboardSnapshot)
        Dim rows As New List(Of Tuple(Of Control, Integer))()

        Dim tiles = BuildTiles(snap)
        If tiles.Count > 0 Then rows.Add(Tuple.Create(Of Control, Integer)(TileRow(tiles), TileRowHeight))

        Dim cards = BuildCards(snap)
        For i As Integer = 0 To cards.Count - 1 Step 2
            Dim rightCard As Control = If(i + 1 < cards.Count, cards(i + 1), Nothing)
            rows.Add(Tuple.Create(Of Control, Integer)(CardRow(cards(i), rightCard), CardRowHeight))
        Next

        If rows.Count = 0 Then
            rows.Add(Tuple.Create(Of Control, Integer)(MessageCard("Welcome!",
                "Your account has no dashboard items yet. Use the menu on the left to open your modules." &
                "<br>Ask the administrator if you need access to Employees, Payroll or Loans."), MessageRowHeight))
        End If

        ApplyRows(rows)
    End Sub

    Private Sub ApplyRows(rows As List(Of Tuple(Of Control, Integer)))
        scrollMain.SuspendLayout()
        tlpRoot.SuspendLayout()
        Try
            Dim old = tlpRoot.Controls.Cast(Of Control)().ToList()
            tlpRoot.Controls.Clear()
            For Each oldControl As Control In old
                oldControl.Dispose()
            Next

            tlpRoot.RowStyles.Clear()
            tlpRoot.RowCount = rows.Count
            Dim total = tlpRoot.Padding.Vertical
            For i As Integer = 0 To rows.Count - 1
                Dim ctl = rows(i).Item1
                Dim h = rows(i).Item2
                tlpRoot.RowStyles.Add(New RowStyle(SizeType.Absolute, h))
                ctl.Dock = DockStyle.Fill
                ctl.Margin = New Padding(0, 8, 0, 0)
                tlpRoot.Controls.Add(ctl, 0, i)
                total += h
            Next
            tlpRoot.Height = total
            ' Hindi laging binibilang ng AutoScroll ang naka-Dock na control, kaya sinasabi nang tahasan ang laki:
            ' patayong scroll kapag mas mataas sa screen, pahalang kapag mas makitid sa 860px (para hindi magsiksikan ang chart).
            scrollMain.AutoScrollMinSize = New Size(MinContentWidth, total)
        Finally
            tlpRoot.ResumeLayout(True)
            scrollMain.ResumeLayout(True)
        End Try
    End Sub

    Private Shared Function TileRow(tiles As List(Of DashboardTile)) As Control
        Dim tlp As New TableLayoutPanel With {.ColumnCount = tiles.Count, .RowCount = 1}
        tlp.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        For i As Integer = 0 To tiles.Count - 1
            tlp.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F / tiles.Count))
            tiles(i).Dock = DockStyle.Fill
            tiles(i).Margin = New Padding(If(i = 0, 0, 4), 0, If(i = tiles.Count - 1, 0, 4), 0)
            tlp.Controls.Add(tiles(i), i, 0)
        Next
        Return tlp
    End Function

    Private Shared Function CardRow(leftCard As Control, rightCard As Control) As Control
        Dim tlp As New TableLayoutPanel With {.RowCount = 1}
        tlp.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        leftCard.Dock = DockStyle.Fill
        If rightCard Is Nothing Then
            tlp.ColumnCount = 1
            tlp.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            leftCard.Margin = New Padding(0)
            tlp.Controls.Add(leftCard, 0, 0)
        Else
            tlp.ColumnCount = 2
            tlp.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 45.0F))
            tlp.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 55.0F))
            rightCard.Dock = DockStyle.Fill
            leftCard.Margin = New Padding(0, 0, 4, 0)
            rightCard.Margin = New Padding(4, 0, 0, 0)
            tlp.Controls.Add(leftCard, 0, 0)
            tlp.Controls.Add(rightCard, 1, 0)
        End If
        Return tlp
    End Function

    ' =============================================
    ' TILES
    ' =============================================

    Private Function BuildTiles(snap As DashboardSnapshot) As List(Of DashboardTile)
        Dim list As New List(Of DashboardTile)()
        Dim a = snap.Access
        If a.Employees Then list.Add(EmployeesTile(snap))
        If a.Payroll Then list.Add(CutoffTile(snap))
        If a.PayrollAmounts Then list.Add(PayrollTile(snap))
        If a.Loans Then list.Add(LoansTile(snap))
        Return list
    End Function

    Private Function NewTile(title As String, accent As Color, target As DashboardTarget, tip As String) As DashboardTile
        Dim tile As New DashboardTile With {.Title = title, .AccentColor = accent}
        If target IsNot Nothing AndAlso target.Kind <> DashboardTargetKind.None Then
            tile.Clickable = True
            tile.ToolTipText = tip
            AddHandler tile.TileClick, Sub(sender, args) RaiseNavigate(target)
        End If
        Return tile
    End Function

    Private Shared Sub ShowTileError(tile As DashboardTile, snap As DashboardSnapshot, section As String)
        tile.ValueText = "-"
        Dim msg As String = Nothing
        snap.Errors.TryGetValue(section, msg)
        tile.DetailHtml = $"<color={HtmlColor(ColorRed)}>Couldn't load.</color>" & If(String.IsNullOrWhiteSpace(msg), "", "<br>" & Html(msg))
        tile.AccentColor = ColorMuted
    End Sub

    Private Function EmployeesTile(snap As DashboardSnapshot) As DashboardTile
        Dim tile = NewTile("Active employees", ColorBlue, DashboardTarget.Open(DashboardTargetKind.Employees), "Open Employees")
        Dim t = snap.Employees
        If t Is Nothing Then
            ShowTileError(tile, snap, DashboardSections.Employees)
            Return tile
        End If

        tile.ValueText = t.ActiveCount.ToString("N0")
        Dim statusParts = t.ByStatus.Take(4).Select(Function(s) $"{Html(s.Name)} <b>{s.Count:N0}</b>")
        Dim extra = $"{t.ByDepartment.Count:N0} {If(t.ByDepartment.Count = 1, "department", "departments")}"
        If t.NewThisMonth > 0 Then extra &= $"  {Dot}  {t.NewThisMonth:N0} new this month"
        tile.DetailHtml = String.Join($"  {Dot}  ", statusParts) & "<br>" & extra
        Return tile
    End Function

    Private Function CutoffTile(snap As DashboardSnapshot) As DashboardTile
        Dim c = snap.Cutoffs
        Dim anyProcessed = c IsNot Nothing AndAlso c.Lines.Any(Function(l) l.Status = CutoffStatus.Processed)
        Dim target = DashboardTarget.Open(If(anyProcessed, DashboardTargetKind.PayrollOutput, DashboardTargetKind.PayrollInput))
        Dim tile = NewTile("Current cutoff", ColorGreen, target, "Open Payroll")
        If c Is Nothing Then
            ShowTileError(tile, snap, DashboardSections.Payroll)
            Return tile
        End If

        If c.Lines.Count = 0 Then
            tile.ValueText = "None open"
            tile.DetailHtml = "No Draft or Processed cutoff.<br>Generate cutoffs in Settings > Payroll Settings > Cutoff."
            tile.AccentColor = ColorMuted
            Return tile
        End If

        Dim soonest = c.Lines.OrderBy(Function(l) If(l.PayDate, Date.MaxValue)).First()
        tile.ValueText = If(soonest.PayDate.HasValue, $"Pay {soonest.PayDate.Value.ToString("MMM d", CultureInfo.InvariantCulture)}", soonest.Label)

        Dim parts As New List(Of String)()
        For Each line As DashboardCutoffLine In c.Lines.Take(3)
            parts.Add($"<color={HtmlColor(StateColor(line.State))}>{Bullet}</color> <b>{Html(line.Label)}</b> {Html(line.CycleType)} {Dot} {StatusText(line.Status)}" &
                      $"<br>     <color={HtmlColor(ColorMuted)}>{Html(line.DeadlineText)}</color>")
        Next
        tile.DetailHtml = String.Join("<br>", parts)
        tile.AccentColor = StateColor(WorstState(c.Lines))
        Return tile
    End Function

    Private Function PayrollTile(snap As DashboardSnapshot) As DashboardTile
        Dim p = snap.LastPayroll
        Dim target As DashboardTarget = Nothing
        If p IsNot Nothing AndAlso snap.Access.CanOpenRegister AndAlso p.CutoffIds.Count > 0 Then
            target = New DashboardTarget With {.Kind = DashboardTargetKind.PayrollRegister, .CutoffIds = p.CutoffIds}
        End If

        Dim title = If(p Is Nothing, "Last payroll", $"Last payroll {Dot} pay {p.PayDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}")
        Dim tile = NewTile(title, ColorPurple, target, "Open Payroll Register")

        If snap.Errors.ContainsKey(DashboardSections.PayrollAmounts) Then
            ShowTileError(tile, snap, DashboardSections.PayrollAmounts)
            Return tile
        End If
        If p Is Nothing Then
            tile.ValueText = "-"
            tile.DetailHtml = "No posted payroll yet."
            tile.AccentColor = ColorMuted
            Return tile
        End If

        tile.ValueText = Money(p.Gross)
        Dim change = ""
        If p.GrossChangePercent.HasValue Then
            Dim pct = p.GrossChangePercent.Value
            Dim sign = If(pct > 0D, "+", "")
            change = $"  {Dot}  <color={HtmlColor(ColorMuted)}>{sign}{pct:N1}% vs previous</color>"
        End If
        tile.DetailHtml = $"Gross pay {Dot} {p.Headcount:N0} employees{change}" &
                          $"<br>Net <b>{Money(p.Net)}</b>  {Dot}  Tax <b>{Money(p.Tax)}</b>" &
                          $"<br>EE share <b>{Money(p.EmployeeShare)}</b>  {Dot}  ER share <b>{Money(p.EmployerShare)}</b>"
        Return tile
    End Function

    Private Function LoansTile(snap As DashboardSnapshot) As DashboardTile
        Dim tile = NewTile("Loans", ColorTeal, DashboardTarget.Open(DashboardTargetKind.Loans), "Open Loans")
        Dim l = snap.Loans
        If l Is Nothing Then
            ShowTileError(tile, snap, DashboardSections.Loans)
            Return tile
        End If

        tile.ValueText = Money(l.Balance)
        Dim detail = $"Outstanding {Dot} <b>{l.ActiveLoans:N0}</b> active {If(l.ActiveLoans = 1, "loan", "loans")}, {l.Employees:N0} {If(l.Employees = 1, "employee", "employees")}" &
                     $"<br>Due next payday: <b>{Money(l.DueNext)}</b>"
        If Not String.IsNullOrWhiteSpace(l.DueNextText) Then
            detail &= $"<br><color={HtmlColor(ColorMuted)}>{Html(l.DueNextText)}</color>"
        End If
        tile.DetailHtml = detail
        Return tile
    End Function

    ' =============================================
    ' CARDS
    ' =============================================

    Private Function BuildCards(snap As DashboardSnapshot) As List(Of Control)
        Dim cards As New List(Of Control)()
        Dim a = snap.Access
        If a.Employees OrElse a.Payroll OrElse a.Loans OrElse snap.Attention.Count > 0 Then cards.Add(AttentionCard(snap))
        If a.PayrollAmounts Then cards.Add(CostCard(snap))
        If a.Employees AndAlso snap.Employees IsNot Nothing Then cards.Add(HeadcountCard(snap))
        If a.PayrollAmounts Then cards.Add(RemittanceCard(snap))
        Return cards
    End Function

    Private Shared Function MessageCard(title As String, html As String) As DashboardCard
        Dim card As New DashboardCard With {.Title = title}
        Dim lbl As New LabelControl With {
            .AllowHtmlString = True,
            .AutoSizeMode = LabelAutoSizeMode.None,
            .Dock = DockStyle.Fill,
            .UseMnemonic = False,
            .Text = html,
            .Padding = New Padding(6)
        }
        lbl.Appearance.Font = New Font("Segoe UI", 9.0F)
        lbl.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top
        lbl.Appearance.Options.UseFont = True
        lbl.Appearance.Options.UseTextOptions = True
        card.Body.Controls.Add(lbl)
        Return card
    End Function

    ''' <summary>Kapalit ng chart kapag walang data o pumalya ang section.</summary>
    Private Shared Sub ShowEmpty(card As DashboardCard, html As String)
        Dim lbl As New LabelControl With {
            .AllowHtmlString = True,
            .AutoSizeMode = LabelAutoSizeMode.None,
            .Dock = DockStyle.Fill,
            .UseMnemonic = False,
            .Text = html
        }
        lbl.Appearance.ForeColor = ColorMuted
        lbl.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
        lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center
        lbl.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        lbl.Appearance.Options.UseForeColor = True
        lbl.Appearance.Options.UseTextOptions = True
        card.Body.Controls.Add(lbl)
    End Sub

    ' ---------- Needs attention ----------

    Private Function AttentionCard(snap As DashboardSnapshot) As DashboardCard
        Dim card As New DashboardCard With {.Title = "Needs attention", .Note = "Click an item to open it"}

        Dim rows = snap.Attention.Select(Function(item) New AttentionRow With {
            .Item = item,
            .Dot = If(item.Severity = DashboardSeverity.Info, CStr(ChrW(&H2713)), Bullet),
            .Area = item.Area,
            .Text = item.Text,
            .CountText = item.CountText}).ToList()

        Dim grid As New GridControl With {.Dock = DockStyle.Fill}
        Dim view As New GridView(grid)
        grid.MainView = view

        Dim memo As New RepositoryItemMemoEdit With {.WordWrap = True}
        grid.RepositoryItems.Add(memo)

        AddColumn(view, NameOf(AttentionRow.Dot), "", 24, True)
        AddColumn(view, NameOf(AttentionRow.Area), "Area", 78, True)
        Dim colText = AddColumn(view, NameOf(AttentionRow.Text), "Item", 200, False)
        colText.ColumnEdit = memo
        Dim colCount = AddColumn(view, NameOf(AttentionRow.CountText), "Count", 56, True)
        colCount.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far
        colCount.AppearanceCell.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        colCount.AppearanceCell.Options.UseTextOptions = True
        colCount.AppearanceCell.Options.UseFont = True

        With view
            .OptionsBehavior.Editable = False
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ShowIndicator = False
            .OptionsView.ShowColumnHeaders = False
            .OptionsView.RowAutoHeight = True
            .OptionsView.ColumnAutoWidth = True
            .OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False
            .OptionsSelection.EnableAppearanceFocusedCell = False
            .OptionsSelection.EnableAppearanceFocusedRow = False
            .OptionsCustomization.AllowSort = False
            .OptionsCustomization.AllowFilter = False
            .OptionsCustomization.AllowColumnMoving = False
            .FocusRectStyle = DrawFocusRectStyle.None
        End With

        grid.DataSource = rows
        AddHandler view.RowCellStyle, AddressOf AttentionView_RowCellStyle
        AddHandler view.RowClick, AddressOf AttentionView_RowClick
        AddHandler view.MouseMove, AddressOf AttentionView_MouseMove

        card.Body.Controls.Add(grid)
        Return card
    End Function

    Private Shared Function AddColumn(view As GridView, fieldName As String, caption As String, width As Integer, fixedWidth As Boolean) As GridColumn
        Dim col = view.Columns.AddField(fieldName)
        col.Caption = caption
        col.Width = width
        col.OptionsColumn.FixedWidth = fixedWidth
        col.OptionsColumn.AllowEdit = False
        col.Visible = True
        col.VisibleIndex = view.VisibleColumns.Count
        Return col
    End Function

    Private Sub AttentionView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs)
        Dim view = DirectCast(sender, GridView)
        Dim row = TryCast(view.GetRow(e.RowHandle), AttentionRow)
        If row Is Nothing Then Return
        If e.Column.FieldName = NameOf(AttentionRow.Dot) Then
            e.Appearance.ForeColor = SeverityColor(row.Item.Severity)
            e.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
        ElseIf e.Column.FieldName = NameOf(AttentionRow.Area) Then
            e.Appearance.ForeColor = ColorMuted
        End If
    End Sub

    Private Sub AttentionView_RowClick(sender As Object, e As RowClickEventArgs)
        Dim view = DirectCast(sender, GridView)
        Dim row = TryCast(view.GetRow(e.RowHandle), AttentionRow)
        If row Is Nothing OrElse row.Item.Target Is Nothing Then Return
        If row.Item.Target.Kind = DashboardTargetKind.None Then Return
        RaiseNavigate(row.Item.Target)
    End Sub

    Private Sub AttentionView_MouseMove(sender As Object, e As MouseEventArgs)
        Dim view = DirectCast(sender, GridView)
        Dim hit = view.CalcHitInfo(e.Location)
        Dim clickable = False
        If hit.InRow Then
            Dim row = TryCast(view.GetRow(hit.RowHandle), AttentionRow)
            clickable = row IsNot Nothing AndAlso row.Item.Target IsNot Nothing AndAlso row.Item.Target.Kind <> DashboardTargetKind.None
        End If
        view.GridControl.Cursor = If(clickable, Cursors.Hand, Cursors.Default)
    End Sub

    ' ---------- Payroll cost ----------

    Private Function CostCard(snap As DashboardSnapshot) As DashboardCard
        Dim card As New DashboardCard With {.Title = "Payroll cost (last 12 months)", .Note = "Posted payrolls by pay month. 13th month not included."}
        If snap.Errors.ContainsKey(DashboardSections.PayrollAmounts) Then
            ShowEmpty(card, "Couldn't load the payroll amounts.")
            Return card
        End If
        If snap.PayrollCost.Count = 0 Then
            ShowEmpty(card, "No posted payroll yet.<br>This chart fills up after the first cutoff is Posted.")
            Return card
        End If

        Dim chart = NewChart()
        Dim sGross = NewSeries("Gross", XC.ViewType.Bar)
        Dim sNet = NewSeries("Net", XC.ViewType.Bar)
        Dim sEr = NewSeries("Employer share", XC.ViewType.Line)

        For Each p As DashboardCostPoint In snap.PayrollCost
            Dim target As DashboardTarget = Nothing
            If snap.Access.CanOpenRegister AndAlso p.CutoffIds.Count > 0 Then
                target = New DashboardTarget With {.Kind = DashboardTargetKind.PayrollRegister, .CutoffIds = p.CutoffIds}
            End If
            AddPoint(sGross, p.Label, p.Gross, target)
            AddPoint(sNet, p.Label, p.Net, target)
            AddPoint(sEr, p.Label, p.EmployerShare, target)
        Next

        chart.Series.AddRange(New XC.Series() {sGross, sNet, sEr})
        FormatAxes(chart, rotated:=False)
        card.Body.Controls.Add(chart)
        Return card
    End Function

    ' ---------- Headcount ----------

    Private Function HeadcountCard(snap As DashboardSnapshot) As DashboardCard
        Dim card As New DashboardCard With {.Title = "Headcount by department", .Note = "Active employees. Click a bar to list them."}
        Dim depts = snap.Employees.ByDepartment
        If depts.Count = 0 Then
            ShowEmpty(card, "No active employees.")
            Return card
        End If

        ' Pinakamarami ang nasa itaas: ang unang point ay nasa ibaba ng rotated chart, kaya baligtad ang pagdagdag.
        Dim shown = depts.Take(MaxDepartmentsInChart).ToList()
        If depts.Count > MaxDepartmentsInChart Then
            Dim rest = depts.Skip(MaxDepartmentsInChart).ToList()
            shown.Add(New DashboardCountItem With {
                .Name = "Others",
                .Count = rest.Sum(Function(d) d.Count),
                .RecordIds = rest.SelectMany(Function(d) d.RecordIds).ToList()})
        End If

        Dim chart = NewChart()
        chart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False
        Dim s = NewSeries("Employees", XC.ViewType.Bar)
        s.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True
        s.Label.TextPattern = "{V:N0}"
        s.CrosshairLabelPattern = "{A}: {V:N0}"

        For i As Integer = shown.Count - 1 To 0 Step -1
            Dim item = shown(i)
            Dim target As New DashboardTarget With {
                .Kind = DashboardTargetKind.Employees,
                .RecordIds = item.RecordIds,
                .Caption = $"Department: {item.Name} ({item.Count})"}
            AddPoint(s, item.Name, item.Count, target)
        Next

        chart.Series.Add(s)
        FormatAxes(chart, rotated:=True)
        card.Body.Controls.Add(chart)
        Return card
    End Function

    ' ---------- Remittance ----------

    Private Function RemittanceCard(snap As DashboardSnapshot) As DashboardCard
        Dim card As New DashboardCard With {.Title = "Remittance per month", .Note = "SSS (EE+ER+ECC), PhilHealth, Pag-IBIG, W/Tax (with 13th month)"}
        If snap.Errors.ContainsKey(DashboardSections.PayrollAmounts) Then
            ShowEmpty(card, "Couldn't load the payroll amounts.")
            Return card
        End If
        If snap.Remittance.Count = 0 Then
            ShowEmpty(card, "No posted payroll yet.")
            Return card
        End If

        Dim target As DashboardTarget = If(snap.Access.CanOpenRemittance, DashboardTarget.Open(DashboardTargetKind.RemittanceSummary), Nothing)
        Dim chart = NewChart()
        Dim sSss = NewSeries("SSS", XC.ViewType.StackedBar)
        Dim sPh = NewSeries("PhilHealth", XC.ViewType.StackedBar)
        Dim sHdmf = NewSeries("Pag-IBIG", XC.ViewType.StackedBar)
        Dim sTax = NewSeries("W/Tax", XC.ViewType.StackedBar)

        For Each p As DashboardRemittancePoint In snap.Remittance
            AddPoint(sSss, p.Label, p.Sss, target)
            AddPoint(sPh, p.Label, p.PhilHealth, target)
            AddPoint(sHdmf, p.Label, p.PagIbig, target)
            AddPoint(sTax, p.Label, p.Tax, target)
        Next

        chart.Series.AddRange(New XC.Series() {sSss, sPh, sHdmf, sTax})
        FormatAxes(chart, rotated:=False)
        card.Body.Controls.Add(chart)
        Return card
    End Function

    ' =============================================
    ' CHART HELPERS (XtraCharts)
    ' =============================================

    Private Function NewChart() As XC.ChartControl
        Dim chart As New XC.ChartControl With {.Dock = DockStyle.Fill}
        chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False
        chart.RuntimeHitTesting = True
        chart.CrosshairEnabled = DevExpress.Utils.DefaultBoolean.True
        chart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True
        chart.Legend.AlignmentHorizontal = XC.LegendAlignmentHorizontal.Center
        chart.Legend.AlignmentVertical = XC.LegendAlignmentVertical.BottomOutside
        chart.Legend.Direction = XC.LegendDirection.LeftToRight
        AddHandler chart.MouseClick, AddressOf Chart_MouseClick
        AddHandler chart.MouseMove, AddressOf Chart_MouseMove
        Return chart
    End Function

    Private Shared Function NewSeries(name As String, viewType As XC.ViewType) As XC.Series
        Dim s As New XC.Series(name, viewType)
        s.ArgumentScaleType = XC.ScaleType.Qualitative
        s.ValueScaleType = XC.ScaleType.Numerical
        s.CrosshairLabelPattern = "{S}: " & Peso & "{V:N2}"
        Return s
    End Function

    Private Shared Sub AddPoint(series As XC.Series, argument As String, value As Decimal, target As DashboardTarget)
        Dim point As New XC.SeriesPoint(argument, New Double() {CDbl(value)})
        point.Tag = target
        series.Points.Add(point)
    End Sub

    ''' <summary>Ang Diagram ay nagagawa lang pagkatapos maidagdag ang unang series, kaya pagkatapos ng AddRange ito tinatawag.</summary>
    Private Shared Sub FormatAxes(chart As XC.ChartControl, rotated As Boolean)
        Dim diagram = TryCast(chart.Diagram, XC.XYDiagram)
        If diagram Is Nothing Then Return
        diagram.Rotated = rotated
        diagram.AxisY.Label.TextPattern = "{V:#,##0}"
        diagram.AxisY.GridLines.Visible = True
        diagram.AxisX.Label.ResolveOverlappingOptions.AllowHide = True
    End Sub

    Private Sub Chart_MouseClick(sender As Object, e As MouseEventArgs)
        Dim chart = DirectCast(sender, XC.ChartControl)
        Dim hit = chart.CalcHitInfo(e.Location)
        If hit Is Nothing OrElse hit.SeriesPoint Is Nothing Then Return
        Dim target = TryCast(hit.SeriesPoint.Tag, DashboardTarget)
        If target Is Nothing OrElse target.Kind = DashboardTargetKind.None Then Return
        RaiseNavigate(target)
    End Sub

    Private Sub Chart_MouseMove(sender As Object, e As MouseEventArgs)
        Dim chart = DirectCast(sender, XC.ChartControl)
        Dim hit = chart.CalcHitInfo(e.Location)
        Dim clickable = hit IsNot Nothing AndAlso hit.SeriesPoint IsNot Nothing AndAlso TypeOf hit.SeriesPoint.Tag Is DashboardTarget
        chart.Cursor = If(clickable, Cursors.Hand, Cursors.Default)
    End Sub

    ' =============================================
    ' SMALL HELPERS
    ' =============================================

    Private Sub RaiseNavigate(target As DashboardTarget)
        If target Is Nothing OrElse target.Kind = DashboardTargetKind.None Then Return
        RaiseEvent NavigateRequested(target)
    End Sub

    Private Shared Function Money(value As Decimal) As String
        Return Peso & value.ToString("N2", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Para hindi mabasa bilang tag ng DevExpress HTML ang "&lt;" sa pangalan / mensahe.</summary>
    Private Shared Function Html(text As String) As String
        Return If(text, "").Replace("<", ChrW(&H2039)).Replace(">", ChrW(&H203A))
    End Function

    ''' <summary>Format ng kulay sa DevExpress HTML: &lt;color=R,G,B&gt;.</summary>
    Private Shared Function HtmlColor(c As Color) As String
        Return $"{c.R},{c.G},{c.B}"
    End Function

    Private Shared Function StatusText(status As CutoffStatus) As String
        Select Case status
            Case CutoffStatus.Processed : Return "Processed, not Posted"
            Case CutoffStatus.Draft : Return "Draft"
            Case Else : Return status.ToString()
        End Select
    End Function

    Private Shared Function StateColor(state As CutoffDeadlineState) As Color
        Select Case state
            Case CutoffDeadlineState.Overdue, CutoffDeadlineState.DueToday : Return ColorRed
            Case CutoffDeadlineState.Soon : Return ColorOrange
            Case CutoffDeadlineState.OnTrack : Return ColorGreen
            Case Else : Return ColorMuted
        End Select
    End Function

    Private Shared Function WorstState(lines As IEnumerable(Of DashboardCutoffLine)) As CutoffDeadlineState
        Dim rank = Function(st As CutoffDeadlineState) As Integer
                       Select Case st
                           Case CutoffDeadlineState.Overdue : Return 4
                           Case CutoffDeadlineState.DueToday : Return 3
                           Case CutoffDeadlineState.Soon : Return 2
                           Case CutoffDeadlineState.OnTrack : Return 1
                           Case Else : Return 0
                       End Select
                   End Function
        Return lines.OrderByDescending(Function(l) rank(l.State)).Select(Function(l) l.State).FirstOrDefault()
    End Function

    Private Shared Function SeverityColor(severity As DashboardSeverity) As Color
        Select Case severity
            Case DashboardSeverity.Critical : Return ColorRed
            Case DashboardSeverity.Warning : Return ColorOrange
            Case Else : Return ColorGreen
        End Select
    End Function

End Class
