' ============================================================
' Modules/MainMenu/Employee/Views/frmEmployeeImport.vb
' ============================================================
' Employee > Import (bulk) mula sa Excel.
'  1. Browse -> basahin ang file -> i-validate -> PREVIEW (walang sine-save pa).
'  2. Bawat row: New / Update / Skip / Error, kasama ang mensahe kung bakit.
'  3. Import: naka-enable lang kapag WALANG Error. Lahat ay sine-save sa iisang transaction.
' Walang Presenter (kapareho ng frmEmployeeHistory): diretso sa EmployeeImportService.
' ============================================================
Imports DevExpress.XtraEditors
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Helpers

Public Class frmEmployeeImport

    Private ReadOnly _service As New Employee.Services.EmployeeImportService()
    Private _reference As Employee.Models.EmployeeImportReferenceData
    Private _read As Employee.Services.EmployeeImportReadResult
    Private _isBusy As Boolean
    Private _isLoading As Boolean
    Private _boldFont As Font

    ''' <summary>Ilan ang na-import (para malaman ng ucEmployees kung magre-refresh).</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ImportedCount As Integer

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Async Sub frmEmployeeImport_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _isLoading = True
        rgMode.EditValue = CInt(Employee.Models.EmployeeImportMode.SkipExisting)
        spnRegMonths.EditValue = 6D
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

        btnValidate.Enabled = False
        Await LoadReferenceAsync()
    End Sub

    Private Async Function LoadReferenceAsync() As Task
        Try
            SetBusy(True)
            _reference = Await _service.GetReferenceDataAsync()
        Catch ex As Exception
            XtraMessageBox.Show(Me, "Can't load Settings data: " & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            SetBusy(False)
        End Try
    End Function

    ' =============================================
    ' OPTIONS
    ' =============================================
    Private Function CurrentOptions() As Employee.Models.EmployeeImportOptions
        Dim months As Integer = 6
        If spnRegMonths.EditValue IsNot Nothing Then months = CInt(Convert.ToDecimal(spnRegMonths.EditValue))
        Dim mode = If(rgMode.EditValue IsNot Nothing AndAlso CInt(rgMode.EditValue) = 1,
                      Employee.Models.EmployeeImportMode.UpdateExisting,
                      Employee.Models.EmployeeImportMode.SkipExisting)
        Return New Employee.Models.EmployeeImportOptions With {.Mode = mode, .RegularizationMonths = months}
    End Function

    Private Sub Options_Changed(sender As Object, e As EventArgs) Handles rgMode.EditValueChanged, spnRegMonths.EditValueChanged
        If _isLoading OrElse _isBusy OrElse _read Is Nothing OrElse _reference Is Nothing Then Return
        ValidateAndShow()
    End Sub

    ' =============================================
    ' BROWSE / VALIDATE
    ' =============================================
    Private Async Sub btnBrowse_Click(sender As Object, e As EventArgs) Handles btnBrowse.Click
        Dim path = ExcelHelper.PromptOpenExcelFile("Select the Employee Import file")
        If String.IsNullOrWhiteSpace(path) Then Return
        txtFile.Text = path
        Await ReadValidateAsync()
    End Sub

    ''' <summary>Binabasa ulit ang file (baka inayos na sa Excel) at ang Settings data, saka i-validate.</summary>
    Private Async Sub btnValidate_Click(sender As Object, e As EventArgs) Handles btnValidate.Click
        Await LoadReferenceAsync()
        Await ReadValidateAsync()
    End Sub

    Private Async Function ReadValidateAsync() As Task
        If String.IsNullOrWhiteSpace(txtFile.Text) Then Return
        If _reference Is Nothing Then Await LoadReferenceAsync()
        If _reference Is Nothing Then Return

        Try
            SetBusy(True)
            Dim filePath = txtFile.Text
            _read = Await Task.Run(Function() _service.ReadFile(filePath))
        Catch ex As IO.IOException
            _read = Nothing
            XtraMessageBox.Show(Me, "Can't open the file. Close it in Excel first, then try again." & Environment.NewLine & ex.Message,
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Catch ex As Exception
            _read = Nothing
            XtraMessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Finally
            SetBusy(False)
        End Try

        ValidateAndShow()
    End Function

    Private Sub ValidateAndShow()
        If _read Is Nothing Then
            gridPreview.DataSource = Nothing
            lblSummary.Text = "Choose a file to see the preview."
            UpdateButtons()
            Return
        End If

        _service.Validate(_read.Rows, _reference, CurrentOptions())

        gridPreview.DataSource = Nothing
        gridPreview.DataSource = _read.Rows
        FormatColumns()

        Dim newCount = _read.Rows.Where(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.New).Count()
        Dim updCount = _read.Rows.Where(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.Update).Count()
        Dim skipCount = _read.Rows.Where(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.Skip).Count()
        Dim errCount = _read.Rows.Where(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.Error).Count()

        Dim summary = $"{_read.Rows.Count} rows:  {newCount} new,  {updCount} update,  {skipCount} skip,  {errCount} with errors."
        If errCount > 0 Then summary &= "  Fix the errors in Excel, save, then click 'Validate again'."
        If _read.UnknownHeaders.Count > 0 Then summary &= $"  Unknown columns (not imported): {String.Join(", ", _read.UnknownHeaders)}."
        lblSummary.Text = summary
        lblSummary.Appearance.ForeColor = If(errCount > 0, Color.Firebrick, Color.Empty)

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
            ShowColumn("RowNo", "Row", 50, idx) : idx += 1
            ShowColumn("StatusText", "Status", 70, idx) : idx += 1
            ShowColumn("EmployeeNo", "Employee No", 95, idx) : idx += 1
            ShowColumn("FullName", "Name", 210, idx) : idx += 1
            ShowColumn("EmploymentTypeText", "Employment Type", 110, idx) : idx += 1
            ShowColumn("PayCycleText", "Pay Cycle", 85, idx) : idx += 1
            ShowColumn("DateJoined", "Date Joined", 90, idx, "MM/dd/yyyy") : idx += 1
            ShowColumn("DateRegularization", "Date Regularization", 120, idx, "MM/dd/yyyy") : idx += 1
            ShowColumn("Messages", "Messages", 600, idx) : idx += 1
        Finally
            v.EndUpdate()
        End Try
    End Sub

    Private Sub ShowColumn(field As String, caption As String, width As Integer, index As Integer, Optional dateFormat As String = Nothing)
        Dim c = gridviewPreview.Columns(field)
        If c Is Nothing Then Return
        c.Caption = caption
        c.Visible = True
        c.VisibleIndex = index
        c.Width = width
        If dateFormat IsNot Nothing Then
            c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
            c.DisplayFormat.FormatString = dateFormat
        End If
    End Sub

    ''' <summary>Kulay ng Status: pula = Error, abo = Skip, asul = Update, berde = New.</summary>
    Private Sub gridviewPreview_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridviewPreview.RowCellStyle
        If e.Column Is Nothing OrElse e.Column.FieldName <> "StatusText" Then Return
        Dim row = TryCast(gridviewPreview.GetRow(e.RowHandle), Employee.Models.EmployeeImportRow)
        If row Is Nothing Then Return
        If _boldFont Is Nothing Then _boldFont = New Font(e.Appearance.Font, FontStyle.Bold)
        e.Appearance.Font = _boldFont
        Select Case row.Status
            Case Employee.Models.EmployeeImportRowStatus.Error : e.Appearance.ForeColor = Color.Firebrick
            Case Employee.Models.EmployeeImportRowStatus.Skip : e.Appearance.ForeColor = Color.Gray
            Case Employee.Models.EmployeeImportRowStatus.Update : e.Appearance.ForeColor = Color.RoyalBlue
            Case Else : e.Appearance.ForeColor = Color.SeaGreen
        End Select
    End Sub

    ' =============================================
    ' TEMPLATE
    ' =============================================
    Private Async Sub btnTemplate_Click(sender As Object, e As EventArgs) Handles btnTemplate.Click
        Dim path = ExcelHelper.PromptSaveExcelFile("Employee_Import_Template.xlsx", "Save Employee Import template")
        If String.IsNullOrWhiteSpace(path) Then Return
        Try
            SetBusy(True)
            If _reference Is Nothing Then _reference = Await _service.GetReferenceDataAsync()
            Dim ref = _reference
            Await Task.Run(Sub() _service.WriteTemplate(path, ref))
            XtraMessageBox.Show(Me, "Template saved:" & Environment.NewLine & path & Environment.NewLine & Environment.NewLine &
                                "The dropdowns for Branch, Department, Position, Bank, etc. use your current Settings.",
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            XtraMessageBox.Show(Me, "Can't save the template: " & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            SetBusy(False)
        End Try
    End Sub

    ' =============================================
    ' IMPORT
    ' =============================================
    Private Async Sub btnImport_Click(sender As Object, e As EventArgs) Handles btnImport.Click
        If _read Is Nothing Then Return

        Dim newCount = _read.Rows.Where(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.New).Count()
        Dim updCount = _read.Rows.Where(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.Update).Count()

        Dim msg = $"Import {newCount} new employee(s)" &
                  If(updCount > 0, $" and update {updCount} existing employee(s)", "") & "?" & Environment.NewLine & Environment.NewLine &
                  "All rows are saved together. If one fails, nothing is saved."
        If XtraMessageBox.Show(Me, msg, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                               MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        Try
            SetBusy(True)
            Dim result = Await _service.ImportAsync(_read.Rows)
            ImportedCount = result.Inserted + result.Updated
            SetBusy(False)

            XtraMessageBox.Show(Me, $"Done: {result.Inserted} added, {result.Updated} updated, {result.Skipped} skipped.",
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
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
        btnTemplate.Enabled = Not busy
        rgMode.Enabled = Not busy
        spnRegMonths.Enabled = Not busy
        UpdateButtons()
    End Sub

    Private Sub UpdateButtons()
        Dim hasRows = _read IsNot Nothing AndAlso _read.Rows.Count > 0
        Dim hasErrors = hasRows AndAlso _read.Rows.Any(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.Error)
        Dim hasWork = hasRows AndAlso _read.Rows.Any(Function(r) r.Status = Employee.Models.EmployeeImportRowStatus.New OrElse
                                                                 r.Status = Employee.Models.EmployeeImportRowStatus.Update)
        btnValidate.Enabled = Not _isBusy AndAlso Not String.IsNullOrWhiteSpace(txtFile.Text)
        btnImport.Enabled = Not _isBusy AndAlso hasWork AndAlso Not hasErrors AndAlso
                            Employee.Services.EmployeeImportService.CanImport()
    End Sub

End Class
