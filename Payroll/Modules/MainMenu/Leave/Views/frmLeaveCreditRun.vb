' ============================================================
' Modules/MainMenu/Leave/Views/frmLeaveCreditRun.vb
' ============================================================
' D23 (Leave L1): Year Credit - PREVIEW muna bago mag-post.
'   - Year + As-of date -> Preview (galing sa LeaveService.BuildCreditPreviewAsync, naipasa bilang delegate).
'   - "Post" = OK lang ng dialog. Ang Presenter/Service ang bubuo ULIT ng preview at magpo-post
'     (para bagong data ang gamit, hindi ang nasa screen).
'   - Ligtas ulitin sa buong taon: ang may credit na ay "Already credited". Patakbuhin ulit kapag may
'     bagong na-regular -> ang bagong regular lang ang papasok (prorated).
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraEditors
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models

Public Class frmLeaveCreditRun

    Private ReadOnly _previewFunc As Func(Of Integer, Date, Task(Of List(Of LeaveCreditPreviewRow)))
    Private ReadOnly _initialYear As Integer
    Private _rows As New List(Of LeaveCreditPreviewRow)
    Private _isBusy As Boolean
    Private _suppressYearEvent As Boolean = True

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property SelectedYear As Integer
        Get
            Return CInt(spnYear.Value)
        End Get
    End Property

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property SelectedAsOf As Date
        Get
            Return If(dtAsOf.EditValue Is Nothing, Date.Today, CDate(dtAsOf.EditValue)).Date
        End Get
    End Property

    Public Sub New(year As Integer, previewFunc As Func(Of Integer, Date, Task(Of List(Of LeaveCreditPreviewRow))))
        InitializeComponent()
        _initialYear = year
        _previewFunc = previewFunc
    End Sub

    Private Async Sub frmLeaveCreditRun_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        SetupGrid()
        _suppressYearEvent = True
        spnYear.Value = _initialYear
        dtAsOf.EditValue = DefaultAsOf(_initialYear)
        _suppressYearEvent = False
        Await LoadPreviewAsync()
    End Sub

    ''' <summary>Ngayong taon: ngayong araw. Nakaraang taon: Dec 31. Susunod na taon (hal. Dec run para sa Jan 1): Jan 1.</summary>
    Private Shared Function DefaultAsOf(year As Integer) As Date
        If year = Date.Today.Year Then Return Date.Today
        If year < Date.Today.Year Then Return New Date(year, 12, 31)
        Return New Date(year, 1, 1)
    End Function

    Private Sub SetupGrid()
        With gridviewPreview
            .OptionsBehavior.Editable = False
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ShowAutoFilterRow = True
            .OptionsView.ColumnAutoWidth = False
            .OptionsSelection.EnableAppearanceFocusedCell = False
            .FocusRectStyle = DrawFocusRectStyle.RowFocus
            .Columns.Clear()
        End With
        AddCol("Action", "Action", 100)
        AddCol("EmployeeNo", "Employee No", 85)
        AddCol("EmployeeName", "Employee Name", 190)
        AddCol("EmployeeStatus", "Status", 85)
        AddCol("LeaveTypeCode", "Leave", 50)
        AddCol("EntryType", "Entry", 70)
        Dim d = AddCol("Days", "Days", 60)
        d.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
        d.DisplayFormat.FormatString = "#,##0.##"
        Dim t = AddCol("TxnDate", "Date", 80)
        t.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
        t.DisplayFormat.FormatString = "MM/dd/yyyy"
        AddCol("Yos", "YOS", 50)
        AddCol("BasisNote", "Basis", 220)
        AddCol("Reason", "Reason", 260)
    End Sub

    Private Function AddCol(field As String, caption As String, width As Integer) As DevExpress.XtraGrid.Columns.GridColumn
        Dim c = gridviewPreview.Columns.AddVisible(field, caption)
        c.Width = width
        Return c
    End Function

    Private Async Function LoadPreviewAsync() As Task
        If _isBusy OrElse _previewFunc Is Nothing Then Return
        _isBusy = True
        UseWaitCursor = True
        btnPost.Enabled = False
        btnPreview.Enabled = False
        Try
            If SelectedAsOf.Year > SelectedYear Then
                lblSummary.Text = $"The as-of date must be on or before Dec 31, {SelectedYear}."
                _rows = New List(Of LeaveCreditPreviewRow)
            Else
                _rows = Await _previewFunc(SelectedYear, SelectedAsOf)
                lblSummary.Text = BuildSummary()
            End If
        Catch ex As Exception
            _rows = New List(Of LeaveCreditPreviewRow)
            lblSummary.Text = "Could not build the preview: " & ex.Message
        Finally
            ApplyFilter()
            btnPost.Enabled = _rows.Any(Function(r) r.Action = LeaveCreditAction.Post)
            btnPreview.Enabled = True
            UseWaitCursor = False
            _isBusy = False
        End Try
    End Function

    Private Function BuildSummary() As String
        Dim post = _rows.Where(Function(r) r.Action = LeaveCreditAction.Post).ToList()
        Dim already = _rows.Where(Function(r) r.Action = LeaveCreditAction.AlreadyCredited).Select(Function(r) r.RecordId).Distinct().Count()
        Dim skipped = _rows.Where(Function(r) r.Action = LeaveCreditAction.Skip).Select(Function(r) r.RecordId).Distinct().Count()
        Dim byType = String.Join(", ", post.GroupBy(Function(r) r.LeaveTypeCode).OrderBy(Function(g) g.Key).
                                        Select(Function(g) $"{g.Key} {g.Sum(Function(r) r.Days):#,##0.##} days"))
        Return $"To post: {post.Select(Function(r) r.RecordId).Distinct().Count()} employee(s), {post.Count} line(s)" &
               If(byType.Length > 0, $" ({byType})", "") &
               $"   |   Already credited: {already}   |   Skipped: {skipped}"
    End Function

    Private Sub ApplyFilter()
        gridconPreview.DataSource = If(chkShowAll.Checked, _rows,
                                       _rows.Where(Function(r) r.Action = LeaveCreditAction.Post).ToList())
    End Sub

    Private Async Sub btnPreview_Click(sender As Object, e As EventArgs) Handles btnPreview.Click
        Await LoadPreviewAsync()
    End Sub

    Private Async Sub spnYear_EditValueChanged(sender As Object, e As EventArgs) Handles spnYear.EditValueChanged
        If _suppressYearEvent OrElse _previewFunc Is Nothing Then Return
        dtAsOf.EditValue = DefaultAsOf(SelectedYear)
        Await LoadPreviewAsync()
    End Sub

    Private Sub chkShowAll_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowAll.CheckedChanged
        ApplyFilter()
    End Sub

    Private Sub btnPost_Click(sender As Object, e As EventArgs) Handles btnPost.Click
        Dim post = _rows.Where(Function(r) r.Action = LeaveCreditAction.Post).ToList()
        If post.Count = 0 Then Return
        Dim msg = $"Post the {SelectedYear} leave credits (as of {SelectedAsOf:MM/dd/yyyy})?" & Environment.NewLine & Environment.NewLine &
                  lblSummary.Text.Replace("   |   ", Environment.NewLine)
        If XtraMessageBox.Show(Me, msg, "Post Year Credit", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                               MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class
