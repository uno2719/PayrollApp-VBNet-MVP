' ============================================================
' Modules/MainMenu/Payroll/Views/frmPayrollInputImport.vb
' ============================================================
' Payroll Input Entry > Excel > Import (para sa napiling cutoff).
'  1. Browse -> basahin ang file -> i-validate -> PREVIEW (wala pang sine-save).
'  2. Bawat employee: Update / No change / Error, kasama ang mensahe. Naka-highlight ang nagbabagong cells.
'  3. Import: naka-enable lang kapag WALANG Error at may babaguhin. Isang transaction (lahat o wala).
' Tinatanggap din ang lumang uploader (Latest_Transaction_Uploader .xlsm) basta pareho ang codes.
' Walang sariling Presenter (kapareho ng frmEmployeeImport): ang PayrollInputImportService ang gumagawa ng trabaho.
' ============================================================
Imports System.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.PayrollProcessing.Models
Imports Payroll.PayrollProcessing.Services

Public Class frmPayrollInputImport

    Private ReadOnly _context As PayrollInputImportContext
    Private _file As PayrollInputImportFile
    Private _preview As PayrollInputImportPreview
    Private _isBusy As Boolean
    Private _isLoading As Boolean
    Private _boldFont As Font

    Public Sub New(context As PayrollInputImportContext)
        InitializeComponent()
        _context = context
    End Sub

    Private Sub frmPayrollInputImport_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _isLoading = True
        lblCutoff.Text = $"Cutoff:  {_context.Cutoff.DisplayLabel}"
        chkOnlyNonBlank.Checked = False
        chkZeroSkipsFix.Checked = False
        _isLoading = False

        With gridviewPreview
            .OptionsBehavior.Editable = False
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ColumnAutoWidth = False
            .OptionsView.ShowAutoFilterRow = True
            .OptionsSelection.EnableAppearanceFocusedCell = False
            .FocusRectStyle = DrawFocusRectStyle.RowFocus
            .RowHeight = 22
        End With
        UpdateButtons()
    End Sub

    Private Function CurrentOptions() As PayrollInputImportOptions
        Return New PayrollInputImportOptions With {
            .OnlyNonBlank = chkOnlyNonBlank.Checked,
            .ZeroSkipsFix = chkZeroSkipsFix.Checked
        }
    End Function

    Private Async Sub Options_Changed(sender As Object, e As EventArgs) Handles chkOnlyNonBlank.CheckedChanged, chkZeroSkipsFix.CheckedChanged
        If _isLoading OrElse _isBusy OrElse _file Is Nothing Then Return
        Await BuildPreviewAsync()
    End Sub

    ' =============================================
    ' BROWSE / VALIDATE
    ' =============================================
    Private Async Sub btnBrowse_Click(sender As Object, e As EventArgs) Handles btnBrowse.Click
        Using dlg As New OpenFileDialog With {
            .Title = "Select the Payroll Input file",
            .Filter = "Excel Files (*.xlsx;*.xlsm)|*.xlsx;*.xlsm",
            .CheckFileExists = True
        }
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            txtFile.Text = dlg.FileName
        End Using
        Await ReadAndPreviewAsync()
    End Sub

    ''' <summary>Binabasa ulit ang file (baka inayos na sa Excel), saka i-validate.</summary>
    Private Async Sub btnValidate_Click(sender As Object, e As EventArgs) Handles btnValidate.Click
        Await ReadAndPreviewAsync()
    End Sub

    Private Async Function ReadAndPreviewAsync() As Task
        If String.IsNullOrWhiteSpace(txtFile.Text) Then Return

        Try
            SetBusy(True)
            Dim filePath = txtFile.Text
            Dim known = _context.KnownCodes
            _file = Await Task.Run(Function() _context.Service.ReadFile(filePath, known))
        Catch ex As IO.IOException
            _file = Nothing
            XtraMessageBox.Show(Me, "Can't open the file. Close it in Excel first, then try again." & Environment.NewLine & ex.Message,
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Catch ex As Exception
            _file = Nothing
            XtraMessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Finally
            SetBusy(False)
        End Try

        Await BuildPreviewAsync()
    End Function

    Private Async Function BuildPreviewAsync() As Task
        If _file Is Nothing Then
            _preview = Nothing
            ShowPreview()
            Return
        End If

        Try
            SetBusy(True)
            _preview = Await _context.Service.BuildPreviewAsync(_context.Cutoff, _context.Columns, _context.BasicCode, _file, CurrentOptions())
        Catch ex As Exception
            _preview = Nothing
            XtraMessageBox.Show(Me, "Can't validate the file: " & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            SetBusy(False)
        End Try

        ShowPreview()
    End Function

    ' =============================================
    ' PREVIEW
    ' =============================================
    Private Sub ShowPreview()
        gridPreview.DataSource = Nothing
        gridviewPreview.Columns.Clear()

        If _preview Is Nothing Then
            lblSummary.Text = "Choose a file to see the preview."
            lblSummary.Appearance.ForeColor = Color.Empty
            memoNotes.Text = ""
            UpdateButtons()
            Return
        End If

        Dim table As New DataTable()
        table.Columns.Add("RecordId", GetType(Integer))
        table.Columns.Add("RowNo", GetType(Integer))
        table.Columns.Add("StatusText", GetType(String))
        table.Columns.Add("EmployeeNo", GetType(String))
        table.Columns.Add("EmployeeName", GetType(String))
        For Each c In _preview.MatchedColumns
            table.Columns.Add(c.ColumnName, GetType(Decimal))
        Next
        table.Columns.Add("Messages", GetType(String))

        For Each r In _preview.Rows
            Dim dr = table.NewRow()
            dr("RecordId") = If(r.RecordId.HasValue, CObj(r.RecordId.Value), DBNull.Value)
            dr("RowNo") = r.RowNo
            dr("StatusText") = r.StatusText
            dr("EmployeeNo") = r.EmployeeNo
            dr("EmployeeName") = r.EmployeeName
            For Each c In _preview.MatchedColumns
                Dim v As Decimal? = Nothing
                r.Values.TryGetValue(c.ColumnName, v)
                dr(c.ColumnName) = If(v.HasValue, CObj(v.Value), DBNull.Value)
            Next
            dr("Messages") = r.MessagesText
            table.Rows.Add(dr)
        Next

        gridPreview.DataSource = table
        FormatColumns()

        Dim summary As String
        If Not String.IsNullOrEmpty(_preview.BlockingError) Then
            summary = "Can't import: " & _preview.BlockingError
        Else
            summary = $"{_preview.Rows.Count} employee row(s):  {_preview.UpdateCount} with changes,  " &
                      $"{_preview.Rows.Count - _preview.UpdateCount - _preview.ErrorCount} no change,  {_preview.ErrorCount} with errors." &
                      $"  {_preview.ChangedCells.Count} cell(s) will change."
            If _preview.ErrorCount > 0 Then summary &= "  Fix the errors in Excel, save, then click 'Validate again'."
        End If
        lblSummary.Text = summary
        lblSummary.Appearance.ForeColor = If(_preview.ErrorCount > 0 OrElse Not String.IsNullOrEmpty(_preview.BlockingError), Color.Firebrick, Color.Empty)

        Dim notes As New List(Of String)(_preview.Notes)
        If _preview.NotInFileCount > 0 Then
            notes.Add($"{_preview.NotInFileCount} employee(s) of this cutoff are not in the file. Their inputs are not changed.")
        End If
        notes.Add(If(chkOnlyNonBlank.Checked,
                     "Blank or 0 cells keep the current input.",
                     "Blank or 0 cells clear the current input of that code (columns not in the file are not changed)."))
        memoNotes.Text = String.Join(Environment.NewLine, notes.Select(Function(n) "• " & n))

        UpdateButtons()
    End Sub

    Private Sub FormatColumns()
        Dim v = gridviewPreview
        v.BeginUpdate()
        Try
            For Each c As DevExpress.XtraGrid.Columns.GridColumn In v.Columns
                c.Visible = False
            Next
            Dim idx = 0
            ShowColumn("RowNo", "Row", 45, idx) : idx += 1
            ShowColumn("StatusText", "Status", 75, idx) : idx += 1
            ShowColumn("EmployeeNo", "Employee No", 90, idx) : idx += 1
            ShowColumn("EmployeeName", "Name", 190, idx) : idx += 1
            For Each c In _preview.MatchedColumns
                ShowColumn(c.ColumnName, c.Caption, 95, idx, numeric:=True) : idx += 1
            Next
            ShowColumn("Messages", "Messages", 500, idx) : idx += 1
        Finally
            v.EndUpdate()
        End Try
    End Sub

    Private Sub ShowColumn(field As String, caption As String, width As Integer, index As Integer, Optional numeric As Boolean = False)
        Dim c = gridviewPreview.Columns(field)
        If c Is Nothing Then Return
        c.Caption = caption
        c.Visible = True
        c.VisibleIndex = index
        c.Width = width
        If numeric Then
            c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
            c.DisplayFormat.FormatString = "N2"
        End If
    End Sub

    ''' <summary>Status: pula = Error, asul = Update, abo = No change. Dilaw ang cell na magbabago.</summary>
    Private Sub gridviewPreview_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridviewPreview.RowCellStyle
        If e.Column Is Nothing OrElse e.RowHandle < 0 OrElse _preview Is Nothing Then Return

        If e.Column.FieldName = "StatusText" Then
            If _boldFont Is Nothing Then _boldFont = New Font(e.Appearance.Font, FontStyle.Bold)
            e.Appearance.Font = _boldFont
            Select Case Convert.ToString(gridviewPreview.GetRowCellValue(e.RowHandle, "StatusText"))
                Case "Error" : e.Appearance.ForeColor = Color.Firebrick
                Case "Update" : e.Appearance.ForeColor = Color.RoyalBlue
                Case Else : e.Appearance.ForeColor = Color.Gray
            End Select
            Return
        End If

        Dim recordId = gridviewPreview.GetRowCellValue(e.RowHandle, "RecordId")
        If recordId Is Nothing OrElse recordId Is DBNull.Value Then Return
        If _preview.ChangedCells.Contains(PayrollInputSheet.HintKey(CInt(recordId), e.Column.FieldName)) Then
            e.Appearance.BackColor = Color.FromArgb(255, 242, 204)
            e.Appearance.ForeColor = Color.Black
        End If
    End Sub

    ' =============================================
    ' IMPORT
    ' =============================================
    Private Async Sub btnImport_Click(sender As Object, e As EventArgs) Handles btnImport.Click
        If _preview Is Nothing OrElse Not _preview.CanImport Then Return

        Dim msg = $"Import into {_context.Cutoff.DisplayLabel}?" & Environment.NewLine & Environment.NewLine &
                  $"{_preview.UpdateCount} employee(s), {_preview.ChangedCells.Count} cell(s) will change." & Environment.NewLine &
                  "Everything is saved together. If one fails, nothing is saved."
        If XtraMessageBox.Show(Me, msg, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                               MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        Try
            SetBusy(True)
            Await _context.Service.ApplyAsync(_context.Cutoff.CutoffID, _preview, _context.UserName)
            SetBusy(False)
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            SetBusy(False)
            XtraMessageBox.Show(Me, "Nothing was imported." & Environment.NewLine & Environment.NewLine & ex.Message,
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =============================================
    ' UI STATE
    ' =============================================
    Private Sub SetBusy(busy As Boolean)
        _isBusy = busy
        UseWaitCursor = busy
        btnBrowse.Enabled = Not busy
        chkOnlyNonBlank.Enabled = Not busy
        chkZeroSkipsFix.Enabled = Not busy
        UpdateButtons()
    End Sub

    Private Sub UpdateButtons()
        btnValidate.Enabled = Not _isBusy AndAlso Not String.IsNullOrWhiteSpace(txtFile.Text)
        btnImport.Enabled = Not _isBusy AndAlso _preview IsNot Nothing AndAlso _preview.CanImport
    End Sub

End Class
