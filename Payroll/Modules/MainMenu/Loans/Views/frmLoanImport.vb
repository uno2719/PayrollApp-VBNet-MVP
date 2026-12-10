' ============================================================
' Modules/MainMenu/Loans/Views/frmLoanImport.vb
' ============================================================
' D16: Loans > Import.
'  1. Browse -> basahin ang file -> i-validate -> PREVIEW (wala pang sine-save).
'  2. Taas: mapping ng Description -> Loan Code (may bilang at kabuuan kada uri ng loan).
'  3. Import: naka-enable lang kapag WALANG Error. Iisang transaction (lahat o wala).
' Walang sariling Presenter (kapareho ng frmEmployeeImport): ang LoanImportService ang gumagawa ng trabaho.
' ============================================================
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Controls
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Base
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.Loans.Models
Imports Payroll.Loans.Services

Public Class frmLoanImport

    Private ReadOnly _service As New LoanImportService()
    Private _reference As LoanImportReference
    Private _read As LoanImportReadResult
    Private _mappings As New List(Of LoanImportMapping)
    Private _isBusy As Boolean
    Private _isLoading As Boolean
    Private _boldFont As Font

    ''' <summary>Ilan ang na-import (para malaman ng ucLoans kung magre-refresh).</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ImportedCount As Integer

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub frmLoanImport_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _isLoading = True
        dtStart.DateTime = LoanImportRules.NextPayday(Date.Today)
        chkSkipExisting.Checked = False
        _isLoading = False

        With gridviewMapping
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ShowIndicator = False
            .OptionsDetail.EnableMasterViewMode = False
            .OptionsCustomization.AllowFilter = False
        End With

        With gridviewPreview
            .OptionsBehavior.Editable = False
            .OptionsView.ShowGroupPanel = False
            .OptionsView.ColumnAutoWidth = False
            .OptionsView.ShowAutoFilterRow = True
            .OptionsDetail.EnableMasterViewMode = False
            .OptionsSelection.EnableAppearanceFocusedCell = False
            .FocusRectStyle = DrawFocusRectStyle.RowFocus
            .RowHeight = 22
        End With
        BuildPreviewColumns()

        UpdateButtons()
    End Sub

    ' =============================================
    ' BROWSE / VALIDATE
    ' =============================================
    Private Async Sub btnBrowse_Click(sender As Object, e As EventArgs) Handles btnBrowse.Click
        Using dlg As New OpenFileDialog With {
            .Title = "Select the loan balances file",
            .Filter = "Excel Files (*.xlsx)|*.xlsx",
            .CheckFileExists = True}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            txtFile.Text = dlg.FileName
        End Using
        Await LoadAndValidateAsync()
    End Sub

    Private Async Sub btnValidate_Click(sender As Object, e As EventArgs) Handles btnValidate.Click
        Await LoadAndValidateAsync()
    End Sub

    ''' <summary>Binabasa ulit ang file (baka inayos na sa Excel) at ang database, saka i-validate.</summary>
    Private Async Function LoadAndValidateAsync() As Task
        If String.IsNullOrWhiteSpace(txtFile.Text) Then Return

        Dim problem As String = Nothing
        Dim filePath = txtFile.Text

        Try
            SetBusy(True)
            _reference = Await _service.GetReferenceAsync()
            _read = Await Task.Run(Function() _service.ReadFile(filePath))
        Catch ex As System.IO.IOException
            problem = "Can't open the file. Close it in Excel first, then try again." & Environment.NewLine & ex.Message
        Catch ex As Exception
            problem = ex.Message
        Finally
            SetBusy(False)
        End Try

        If problem IsNot Nothing Then
            _read = Nothing
            _mappings = New List(Of LoanImportMapping)
            gridMapping.DataSource = Nothing
            ValidateAndShow()
            XtraMessageBox.Show(Me, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        BindMappings()
        ValidateAndShow()
    End Function

    Private Sub Options_Changed(sender As Object, e As EventArgs) Handles dtStart.EditValueChanged, chkSkipExisting.CheckedChanged
        If _isLoading OrElse _isBusy Then Return
        ValidateAndShow()
    End Sub

    ' =============================================
    ' MAPPING (Description -> Loan Code)
    ' =============================================
    Private Sub BindMappings()
        ' Panatilihin ang mga napili na ng user kapag nag-"Validate again".
        Dim previous As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        For Each m In _mappings
            previous(m.Description) = m.LoanCode
        Next

        _mappings = LoanImportRules.BuildMappings(_read.Rows, _reference.LoanCodes, previous)

        gridMapping.DataSource = Nothing
        gridviewMapping.Columns.Clear()
        gridMapping.DataSource = _mappings
        gridviewMapping.PopulateColumns()

        Dim editor As New RepositoryItemLookUpEdit()
        With editor
            .DataSource = _reference.LoanCodes
            .ValueMember = "Code"
            .DisplayMember = "Code"
            .NullText = "-- choose --"
            .ShowFooter = False
            .Columns.Clear()
            .Columns.Add(New LookUpColumnInfo("Code", "Code", 90))
            .Columns.Add(New LookUpColumnInfo("Description", "Description", 220))
        End With
        gridMapping.RepositoryItems.Clear()
        gridMapping.RepositoryItems.Add(editor)

        FormatMapColumn("Description", "Description in Excel", 260, Nothing)
        FormatMapColumn("LoanCode", "Loan Code (click to change)", 170, Nothing)
        FormatMapColumn("Loans", "Loans", 60, "n0")
        FormatMapColumn("Balance", "Balance", 110, "n2")
        FormatMapColumn("Deduction", "Per payday", 110, "n2")

        Dim codeColumn = gridviewMapping.Columns("LoanCode")
        If codeColumn IsNot Nothing Then
            codeColumn.ColumnEdit = editor
            codeColumn.OptionsColumn.AllowEdit = True
        End If
    End Sub

    Private Sub FormatMapColumn(field As String, caption As String, width As Integer, numberFormat As String)
        Dim c = gridviewMapping.Columns(field)
        If c Is Nothing Then Return
        c.Caption = caption
        c.Width = width
        c.OptionsColumn.AllowEdit = False
        If numberFormat IsNot Nothing Then
            c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
            c.DisplayFormat.FormatString = numberFormat
        End If
    End Sub

    ' I-validate agad pagkapili sa dropdown (hindi na hihintaying umalis sa cell).
    Private Sub gridviewMapping_CellValueChanging(sender As Object, e As CellValueChangedEventArgs) Handles gridviewMapping.CellValueChanging
        If e.Column Is Nothing OrElse e.Column.FieldName <> "LoanCode" Then Return
        Dim m = TryCast(gridviewMapping.GetRow(e.RowHandle), LoanImportMapping)
        If m Is Nothing Then Return
        m.LoanCode = TryCast(e.Value, String)
        ValidateAndShow()
    End Sub

    Private Sub gridviewMapping_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridviewMapping.RowCellStyle
        If e.Column Is Nothing OrElse e.Column.FieldName <> "LoanCode" Then Return
        Dim m = TryCast(gridviewMapping.GetRow(e.RowHandle), LoanImportMapping)
        If m IsNot Nothing AndAlso String.IsNullOrWhiteSpace(m.LoanCode) Then e.Appearance.ForeColor = Color.Firebrick
    End Sub

    ' =============================================
    ' PREVIEW
    ' =============================================
    Private Function CurrentOptions() As LoanImportOptions
        Dim options As New LoanImportOptions With {
            .StartDate = dtStart.DateTime.Date,
            .SkipExisting = chkSkipExisting.Checked,
            .Today = Date.Today}
        For Each m In _mappings
            options.Mapping(m.Description) = m.LoanCode
        Next
        Return options
    End Function

    Private Sub ValidateAndShow()
        If _read Is Nothing OrElse _reference Is Nothing Then
            gridPreview.DataSource = Nothing
            lblSummary.Text = "Choose a file to see the preview."
            lblSummary.Appearance.ForeColor = Color.Empty
            UpdateButtons()
            Return
        End If

        If dtStart.EditValue Is Nothing Then
            lblSummary.Text = "Choose the first deduction date."
            lblSummary.Appearance.ForeColor = Color.Firebrick
            UpdateButtons()
            Return
        End If

        _service.Validate(_read.Rows, _reference, CurrentOptions())

        gridPreview.DataSource = Nothing
        gridPreview.DataSource = _read.Rows

        Dim all = LoanImportRules.Totals(_read.Rows)
        Dim errCount = CountOf(LoanImportStatus.Error)

        Dim line1 = $"In the file: {all.Loans} loans, {all.Employees} employees, balance {all.Balance:N2}, per payday {all.Deduction:N2}."
        If errCount = 0 Then
            Dim importing = LoanImportRules.Totals(_read.Rows.Where(Function(r) r.WillImport))
            line1 &= $"  To import: {importing.Loans} loans, {importing.Balance:N2} " &
                     $"({importing.ExactCount} exact, {importing.SmallerLastCount} with a smaller last deduction)."
        End If

        Dim line2 = $"{CountOf(LoanImportStatus.Ready)} ready, {CountOf(LoanImportStatus.Warning)} with warnings, " &
                    $"{CountOf(LoanImportStatus.Skip)} skipped, {errCount} with errors.  Sheet: {_read.SheetName}."
        If errCount > 0 Then
            Dim unmapped = _mappings.Where(Function(m) String.IsNullOrWhiteSpace(m.LoanCode)).Count()
            line2 &= If(unmapped > 0, $"  Choose a Loan Code for the {unmapped} red row(s) in the list above.",
                                      "  Nothing can be imported until the errors are fixed (see Messages).")
        End If
        If _read.IgnoredRows.Count > 0 Then line2 &= $"  Ignored row(s) without Employee No: {String.Join(", ", _read.IgnoredRows)}."

        lblSummary.Text = line1 & Environment.NewLine & line2
        lblSummary.Appearance.ForeColor = If(errCount > 0, Color.Firebrick, Color.Empty)
        lblSummary.Appearance.Options.UseForeColor = True

        UpdateButtons()
    End Sub

    Private Function CountOf(status As LoanImportStatus) As Integer
        Return _read.Rows.Where(Function(r) r.Status = status).Count()
    End Function

    ' Tahasang ginagawa ang mga column (hindi auto-generate): sa auto-generate nawala ang Status column sa isang PC.
    ' Nasa unahan ang Status at Messages para kita agad kung bakit may error.
    Private Sub BuildPreviewColumns()
        gridviewPreview.BeginUpdate()
        Try
            gridviewPreview.OptionsBehavior.AutoPopulateColumns = False
            gridviewPreview.Columns.Clear()
            AddColumn("RowNo", "Row", 45)
            AddColumn("StatusText", "Status", 70)
            AddColumn("EmployeeNo", "Employee No", 85)
            AddColumn("EmployeeName", "Name", 170)
            AddColumn("Description", "Description", 190)
            AddColumn("LoanCode", "Loan Code", 90)
            AddColumn("Messages", "Messages", 330)
            AddColumn("Balance", "Balance", 95, "n2")
            AddColumn("Deduction", "Per payday", 85, "n2")
            AddColumn("Term", "Term (Excel)", 80)
            AddColumn("Installments", "Installments", 75)
            AddColumn("LastAmount", "Last deduction", 90, "n2")
            AddColumn("Frequency", "Frequency", 110)
            AddColumn("FirstDate", "First date", 80, Nothing, AppConstants.DisplayDateFormat)
            AddColumn("LastDate", "Last date", 80, Nothing, AppConstants.DisplayDateFormat)
        Finally
            gridviewPreview.EndUpdate()
        End Try
    End Sub

    Private Sub AddColumn(field As String, caption As String, width As Integer,
                          Optional numberFormat As String = Nothing, Optional dateFormat As String = Nothing)
        Dim c = gridviewPreview.Columns.AddField(field)
        c.Caption = caption
        c.VisibleIndex = gridviewPreview.Columns.Count - 1
        c.Width = width
        If numberFormat IsNot Nothing Then
            c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
            c.DisplayFormat.FormatString = numberFormat
        ElseIf dateFormat IsNot Nothing Then
            c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime
            c.DisplayFormat.FormatString = dateFormat
        End If
    End Sub

    ''' <summary>Kulay ng Status: pula = Error, orange = Warning, abo = Skip, berde = Ready.</summary>
    Private Sub gridviewPreview_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridviewPreview.RowCellStyle
        If e.Column Is Nothing OrElse e.Column.FieldName <> "StatusText" Then Return
        Dim row = TryCast(gridviewPreview.GetRow(e.RowHandle), LoanImportRow)
        If row Is Nothing Then Return
        If _boldFont Is Nothing Then _boldFont = New Font(e.Appearance.Font, FontStyle.Bold)
        e.Appearance.Font = _boldFont
        Select Case row.Status
            Case LoanImportStatus.Error : e.Appearance.ForeColor = Color.Firebrick
            Case LoanImportStatus.Warning : e.Appearance.ForeColor = Color.DarkOrange
            Case LoanImportStatus.Skip : e.Appearance.ForeColor = Color.Gray
            Case Else : e.Appearance.ForeColor = Color.SeaGreen
        End Select
    End Sub

    ' =============================================
    ' IMPORT
    ' =============================================
    Private Async Sub btnImport_Click(sender As Object, e As EventArgs) Handles btnImport.Click
        If _read Is Nothing Then Return

        Dim totals = LoanImportRules.Totals(_read.Rows.Where(Function(r) r.WillImport))
        Dim warningCount = CountOf(LoanImportStatus.Warning)

        Dim msg = $"Import {totals.Loans} loans of {totals.Employees} employees?" & Environment.NewLine & Environment.NewLine &
                  $"Total balance:  {totals.Balance:N2}" & Environment.NewLine &
                  $"Total per payday:  {totals.Deduction:N2}" & Environment.NewLine &
                  $"First deduction:  on or after {dtStart.DateTime.ToString(AppConstants.DisplayDateFormat)}" & Environment.NewLine & Environment.NewLine
        If warningCount > 0 Then msg &= $"{warningCount} row(s) have warnings. Please check them first." & Environment.NewLine & Environment.NewLine
        msg &= "All loans are saved together. If one fails, nothing is saved."

        If XtraMessageBox.Show(Me, msg, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                               MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        Dim problem As String = Nothing
        Try
            SetBusy(True)
            ImportedCount = Await _service.ImportAsync(_read.Rows)
        Catch ex As Exception
            problem = ex.Message
        Finally
            SetBusy(False)
        End Try

        If problem IsNot Nothing Then
            XtraMessageBox.Show(Me, "Nothing was imported." & Environment.NewLine & Environment.NewLine & problem,
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        XtraMessageBox.Show(Me, $"Done: {ImportedCount} loans imported, total balance {totals.Balance:N2}.",
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
        DialogResult = DialogResult.OK
        Close()
    End Sub

    ' =============================================
    ' UI STATE
    ' =============================================
    Private Sub SetBusy(busy As Boolean)
        _isBusy = busy
        UseWaitCursor = busy
        btnBrowse.Enabled = Not busy
        dtStart.Enabled = Not busy
        chkSkipExisting.Enabled = Not busy
        gridMapping.Enabled = Not busy
        btnClose.Enabled = Not busy
        UpdateButtons()
    End Sub

    ' Habang nagse-save, huwag payagang isara ang window (X o Esc).
    Private Sub frmLoanImport_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If _isBusy Then e.Cancel = True
    End Sub

    Private Sub UpdateButtons()
        btnValidate.Enabled = Not _isBusy AndAlso Not String.IsNullOrWhiteSpace(txtFile.Text)
        btnImport.Enabled = Not _isBusy AndAlso _read IsNot Nothing AndAlso dtStart.EditValue IsNot Nothing AndAlso
                            CountOf(LoanImportStatus.Error) = 0 AndAlso
                            _read.Rows.Any(Function(r) r.WillImport) AndAlso
                            LoanImportService.CanImport()
    End Sub

End Class
