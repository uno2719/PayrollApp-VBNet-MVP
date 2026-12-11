' ============================================================
' Modules/MainMenu/Dashboard/Views/DashboardControls.vb   (D19 Dashboard)
' ============================================================
' Dalawang maliit na control na ginagawa sa code (walang Designer), kapareho ng GlobalShared/Controls/StatusChip:
'   DashboardTile - isang KPI tile (kulay na guhit sa kaliwa, title, malaking value, detalye). Clickable kapag may target.
'   DashboardCard - lalagyan ng chart / listahan na may header.
' Naka-root namespace (kapareho ng ibang UserControl/Control ng project).
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraEditors

Public Class DashboardTile
    Inherits PanelControl

    ''' <summary>Na-click ang tile (kahit saang bahagi nito). Tumutunog lang kapag Clickable = True.</summary>
    Public Event TileClick As EventHandler

    Private ReadOnly _accent As New Panel()
    Private ReadOnly _content As New PanelControl()
    Private ReadOnly _lblTitle As New LabelControl()
    Private ReadOnly _lblValue As New LabelControl()
    Private ReadOnly _lblDetail As New LabelControl()
    Private _clickable As Boolean

    Public Sub New()
        Padding = New Padding(0)

        _accent.Dock = DockStyle.Left
        _accent.Width = 5
        _accent.BackColor = Color.SteelBlue

        _content.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        _content.Dock = DockStyle.Fill
        _content.Padding = New Padding(12, 10, 10, 8)

        _lblTitle.AutoSizeMode = LabelAutoSizeMode.Vertical
        _lblTitle.Dock = DockStyle.Top
        _lblTitle.UseMnemonic = False
        _lblTitle.Appearance.Font = New Font("Segoe UI", 8.25F, FontStyle.Bold)
        _lblTitle.Appearance.ForeColor = Color.Gray
        _lblTitle.Appearance.Options.UseFont = True
        _lblTitle.Appearance.Options.UseForeColor = True

        _lblValue.AutoSizeMode = LabelAutoSizeMode.Vertical
        _lblValue.Dock = DockStyle.Top
        _lblValue.UseMnemonic = False
        _lblValue.Padding = New Padding(0, 2, 0, 4)
        _lblValue.Appearance.Font = New Font("Segoe UI", 17.25F, FontStyle.Bold)
        _lblValue.Appearance.Options.UseFont = True

        _lblDetail.AutoSizeMode = LabelAutoSizeMode.None
        _lblDetail.Dock = DockStyle.Fill
        _lblDetail.UseMnemonic = False
        _lblDetail.AllowHtmlString = True
        _lblDetail.Appearance.Font = New Font("Segoe UI", 8.75F)
        _lblDetail.Appearance.Options.UseFont = True
        _lblDetail.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
        _lblDetail.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top
        _lblDetail.Appearance.Options.UseTextOptions = True

        ' Dock order: ang huling idinagdag ang unang dina-dock (nasa pinakataas).
        _content.Controls.Add(_lblDetail)
        _content.Controls.Add(_lblValue)
        _content.Controls.Add(_lblTitle)
        Controls.Add(_content)
        Controls.Add(_accent)

        For Each c As Control In New Control() {Me, _accent, _content, _lblTitle, _lblValue, _lblDetail}
            AddHandler c.Click, AddressOf AnyPart_Click
        Next
    End Sub

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Title As String
        Get
            Return _lblTitle.Text
        End Get
        Set(value As String)
            _lblTitle.Text = If(value, "").ToUpperInvariant()
        End Set
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property ValueText As String
        Get
            Return _lblValue.Text
        End Get
        Set(value As String)
            _lblValue.Text = value
        End Set
    End Property

    ''' <summary>Maaaring may HTML tags ng DevExpress (&lt;b&gt;, &lt;color=#RRGGBB&gt;, &lt;br&gt;).</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property DetailHtml As String
        Get
            Return _lblDetail.Text
        End Get
        Set(value As String)
            _lblDetail.Text = value
        End Set
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property AccentColor As Color
        Get
            Return _accent.BackColor
        End Get
        Set(value As Color)
            _accent.BackColor = value
        End Set
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Clickable As Boolean
        Get
            Return _clickable
        End Get
        Set(value As Boolean)
            _clickable = value
            Dim cur = If(value, Cursors.Hand, Cursors.Default)
            For Each c As Control In New Control() {Me, _accent, _content, _lblTitle, _lblValue, _lblDetail}
                c.Cursor = cur
            Next
        End Set
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property ToolTipText As String
        Get
            Return _lblValue.ToolTip
        End Get
        Set(value As String)
            _lblTitle.ToolTip = value
            _lblValue.ToolTip = value
            _lblDetail.ToolTip = value
        End Set
    End Property

    Private Sub AnyPart_Click(sender As Object, e As EventArgs)
        If _clickable Then RaiseEvent TileClick(Me, EventArgs.Empty)
    End Sub

End Class


Public Class DashboardCard
    Inherits PanelControl

    Private ReadOnly _header As New PanelControl()
    Private ReadOnly _lblTitle As New LabelControl()
    Private ReadOnly _lblNote As New LabelControl()
    Private ReadOnly _body As New PanelControl()

    Public Sub New()
        Padding = New Padding(1)

        _header.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        _header.Dock = DockStyle.Top
        _header.Height = 30
        _header.Padding = New Padding(10, 6, 10, 0)

        _lblTitle.Dock = DockStyle.Left
        _lblTitle.UseMnemonic = False
        _lblTitle.Appearance.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold)
        _lblTitle.Appearance.Options.UseFont = True

        _lblNote.Dock = DockStyle.Fill
        _lblNote.UseMnemonic = False
        _lblNote.AutoSizeMode = LabelAutoSizeMode.None
        _lblNote.Appearance.Font = New Font("Segoe UI", 8.25F)
        _lblNote.Appearance.ForeColor = Color.Gray
        _lblNote.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far
        _lblNote.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center
        _lblNote.Appearance.Options.UseFont = True
        _lblNote.Appearance.Options.UseForeColor = True
        _lblNote.Appearance.Options.UseTextOptions = True

        _header.Controls.Add(_lblNote)
        _header.Controls.Add(_lblTitle)

        _body.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        _body.Dock = DockStyle.Fill
        _body.Padding = New Padding(6)

        Controls.Add(_body)
        Controls.Add(_header)
    End Sub

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Title As String
        Get
            Return _lblTitle.Text
        End Get
        Set(value As String)
            _lblTitle.Text = value
        End Set
    End Property

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Note As String
        Get
            Return _lblNote.Text
        End Get
        Set(value As String)
            _lblNote.Text = value
        End Set
    End Property

    ''' <summary>Dito ilalagay ang laman (chart / grid / label), naka-Dock Fill.</summary>
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property Body As PanelControl
        Get
            Return _body
        End Get
    End Property

End Class
