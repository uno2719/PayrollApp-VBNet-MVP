Imports DevExpress.Data
Imports DevExpress.XtraGrid
Imports DevExpress.XtraGrid.Views.Grid
Imports Payroll.GlobalShared.Constants
Imports Payroll.GlobalShared.Models
Imports Payroll.PayrollReports.Presenters
Imports Payroll.PayrollReports.Services
Imports Payroll.PayrollReports.Views

''' <summary>
''' Reports > Payroll Register (D12). Pumili ng cutoff (o pay date), makikita agad ang register sa grid
''' (may subtotal kada grupo), at i-export sa Excel (Register + Summary + Detail sheets).
''' Para sa parallel run: kasama ang Processed (hindi pa Posted) - may "DRAFT" na marka.
''' </summary>
Public Class ucPayrollRegister
    Implements IPayrollRegisterView
    Implements IAsyncLoadable

    Private _presenter As PayrollRegisterPresenter
    Private _cutoffs As New List(Of CutoffModel)()
    Private _groups As New List(Of PayDateGroupModel)()
    Private _groupMode As Boolean = False
    Private _settingGroup As Boolean = False
    Private _loadingCutoffs As Boolean = False
    Private _initializing As Boolean = True
    Private _busy As Boolean = False
    Private _table As RegisterTable
    ' FieldName ng grid -> RegisterColumn (para sa kulay ng header at format)
    Private _boldFont As Font
    Private ReadOnly _fieldColumns As New Dictionary(Of String, RegisterColumn)(StringComparer.Ordinal)

    Private Const FieldNo As String = "No"
    Private Const FieldEmpNo As String = "EmployeeNo"
    Private Const FieldName As String = "EmployeeName"
    Private Const FieldDept As String = "Department"
    Private Const FieldPosition As String = "Position"
    Private Const FieldCycle As String = "PayCycle"
    Private Const FieldMwe As String = "Mwe"
    Private Const FieldCutoff As String = "Cutoff"
    Private Const FieldGroup As String = "GroupText"
    Private Const FieldCheck As String = "Check"
    Private Const FieldWarn As String = "Warnings"

    Public Sub New()
        InitializeComponent()

        cboGroupBy.Properties.Items.Clear()
        ' Ang ayos ay tugma sa RegisterGroupBy (0-5).
        cboGroupBy.Properties.Items.AddRange(New Object() {"None", "Department", "Branch", "Pay Cycle", "Cutoff", "Taxable / MWE"})
        cboGroupBy.SelectedIndex = 1          ' Default: Department
        _initializing = False
        AddHandler Me.Disposed, Sub() _boldFont?.Dispose()
    End Sub

    Public Sub SetPresenter(presenter As PayrollRegisterPresenter)
        _presenter = presenter
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return "Reports > Payroll Register"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Payroll Register"
        End Get
    End Property

    Public Overrides ReadOnly Property ModuleCode As String
        Get
            Return ModuleCodes.Reports_Payroll
        End Get
    End Property

    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        Await _presenter.LoadAsync()
    End Function

    ''' <summary>Tinatawag ng Shell mula sa Payroll > Output > Reports: i-reload at piliin ang cutoff (o pay date kung marami).</summary>
    Public Async Function FocusCutoffAsync(cutoffIds As List(Of Integer)) As Task
        SetGroupByPayDate(cutoffIds IsNot Nothing AndAlso cutoffIds.Count > 1)
        Await _presenter.LoadAsync(cutoffIds)
    End Function

#Region "IPayrollRegisterView"

    Public Sub DisplayCutoffs(cutoffs As List(Of CutoffModel), selectCutoffIds As List(Of Integer)) Implements IPayrollRegisterView.DisplayCutoffs
        Dim previous As Object = If(_groupMode, Nothing, cboCutoff.EditValue)
        _groupMode = False
        _cutoffs = If(cutoffs, New List(Of CutoffModel)())
        _groups = New List(Of PayDateGroupModel)()

        Dim pick As Object = Nothing
        Dim wanted = If(selectCutoffIds, New List(Of Integer)())
        Dim hit = _cutoffs.FirstOrDefault(Function(c) wanted.Contains(c.CutoffID))
        If hit IsNot Nothing Then
            pick = hit.CutoffID
        ElseIf previous IsNot Nothing AndAlso previous IsNot DBNull.Value AndAlso _cutoffs.Any(Function(c) c.CutoffID = CInt(previous)) Then
            pick = previous
        ElseIf _cutoffs.Count > 0 Then
            pick = _cutoffs(0).CutoffID
        End If

        lblCutoff.Text = "Cutoff:"
        BindCombo(_cutoffs, NameOf(CutoffModel.DisplayLabel), NameOf(CutoffModel.CutoffID), "Cutoff", pick, includeStatus:=True)
    End Sub

    Public Sub DisplayPayDates(groups As List(Of PayDateGroupModel), selectCutoffIds As List(Of Integer)) Implements IPayrollRegisterView.DisplayPayDates
        Dim previous As Object = If(_groupMode, cboCutoff.EditValue, Nothing)
        _groupMode = True
        _groups = If(groups, New List(Of PayDateGroupModel)())
        _cutoffs = New List(Of CutoffModel)()

        Dim pick As Object = Nothing
        Dim wanted = If(selectCutoffIds, New List(Of Integer)())
        Dim hit = _groups.FirstOrDefault(Function(g) g.Cutoffs.Any(Function(c) wanted.Contains(c.CutoffID)))
        If hit IsNot Nothing Then
            pick = hit.GroupKey
        ElseIf previous IsNot Nothing AndAlso previous IsNot DBNull.Value AndAlso _groups.Any(Function(g) g.GroupKey = CStr(previous)) Then
            pick = previous
        ElseIf _groups.Count > 0 Then
            pick = _groups(0).GroupKey
        End If

        lblCutoff.Text = "Pay date:"
        BindCombo(_groups, NameOf(PayDateGroupModel.DisplayLabel), NameOf(PayDateGroupModel.GroupKey), "Pay date", pick, includeStatus:=False)
    End Sub

    Private Sub BindCombo(source As Object, displayMember As String, valueMember As String, caption As String,
                          pick As Object, includeStatus As Boolean)
        _loadingCutoffs = True
        Try
            cboCutoff.EditValue = Nothing
            cboCutoff.Properties.DataSource = source
            cboCutoff.Properties.DisplayMember = displayMember
            cboCutoff.Properties.ValueMember = valueMember
            cboCutoff.Properties.Columns.Clear()
            cboCutoff.Properties.Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo(displayMember, caption))
            If includeStatus Then
                cboCutoff.Properties.Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo(NameOf(CutoffModel.Status), "Status"))
            End If
            cboCutoff.EditValue = pick
        Finally
            _loadingCutoffs = False
        End Try

        Dim ignore = RebuildAsync()
    End Sub

    Public Function IsGroupByPayDate() As Boolean Implements IPayrollRegisterView.IsGroupByPayDate
        Return chkGroupByPayDate.Checked
    End Function

    Public Sub SetGroupByPayDate(value As Boolean) Implements IPayrollRegisterView.SetGroupByPayDate
        _settingGroup = True
        Try
            chkGroupByPayDate.Checked = value
        Finally
            _settingGroup = False
        End Try
    End Sub

    Public Function GetSelectedCutoffs() As List(Of CutoffModel) Implements IPayrollRegisterView.GetSelectedCutoffs
        Dim value = cboCutoff.EditValue
        If value Is Nothing OrElse value Is DBNull.Value Then Return New List(Of CutoffModel)()

        If _groupMode Then
            Dim key = CStr(value)
            Dim grp = _groups.FirstOrDefault(Function(g) g.GroupKey = key)
            Return If(grp Is Nothing, New List(Of CutoffModel)(), grp.Cutoffs.ToList())
        End If

        Dim id = CInt(value)
        Return _cutoffs.Where(Function(c) c.CutoffID = id).ToList()
    End Function

    Public Function GetOptions() As RegisterOptions Implements IPayrollRegisterView.GetOptions
        Return New RegisterOptions With {
            .GroupBy = CType(Math.Max(0, cboGroupBy.SelectedIndex), RegisterGroupBy),
            .ShowQuantities = chkShowQty.Checked,
            .ShowEmployerShare = chkShowEmployer.Checked,
            .IncludeAllowance = chkIncludeAllowance.Checked}
    End Function

    Public Sub DisplayRegister(table As RegisterTable) Implements IPayrollRegisterView.DisplayRegister
        _table = table
        BindGrid(table)
        UpdateState()
    End Sub

    Public Sub SetBusy(isBusy As Boolean) Implements IPayrollRegisterView.SetBusy
        If isBusy = _busy Then Return
        _busy = isBusy
        If isBusy Then
            ShowLoading()
        Else
            HideLoading()
        End If
        UpdateState()
    End Sub

    Public Function AskSaveFile(defaultFileName As String) As String Implements IPayrollRegisterView.AskSaveFile
        Using dlg As New SaveFileDialog With {
            .Title = "Save Payroll Register (Excel)",
            .Filter = "Excel workbook (*.xlsx)|*.xlsx",
            .FileName = defaultFileName,
            .DefaultExt = "xlsx",
            .AddExtension = True,
            .OverwritePrompt = True
        }
            ' Explicit owner = ang main form (hindi ang loading overlay na nasa ibang thread)
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    ''' <summary>D15: Save dialog ng PDF (owner = main form).</summary>
    Public Function AskSavePdf(defaultFileName As String) As String Implements IPayrollRegisterView.AskSavePdf
        Using dlg As New SaveFileDialog With {
            .Title = "Save as PDF",
            .Filter = "PDF file (*.pdf)|*.pdf",
            .FileName = defaultFileName,
            .DefaultExt = "pdf",
            .AddExtension = True,
            .OverwritePrompt = True
        }
            Return If(dlg.ShowDialog(FindForm()) = DialogResult.OK, dlg.FileName, Nothing)
        End Using
    End Function

    ''' <summary>D15: PDF ng grid (UI thread, walang loading overlay).</summary>
    Public Sub ExportGridPdf(path As String, companyName As String, title As String, subtitle As String) _
        Implements IPayrollRegisterView.ExportGridPdf
        Dim previous = Cursor.Current
        Cursor.Current = Cursors.WaitCursor
        Try
            GlobalShared.Helpers.GridPdfExport.Export(gridControl, path, companyName, title, subtitle)
        Finally
            Cursor.Current = previous
        End Try
    End Sub

    Public Function AskConfirm(message As String, title As String) As Boolean Implements IPayrollRegisterView.AskConfirm
        Return DevExpress.XtraEditors.XtraMessageBox.Show(FindForm(), message, title, MessageBoxButtons.YesNo,
                                                          MessageBoxIcon.Question, MessageBoxDefaultButton.Button1) = DialogResult.Yes
    End Function

    Public Sub OpenFile(path As String) Implements IPayrollRegisterView.OpenFile
        Try
            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
        Catch ex As Exception
            ShowError("Could not open the file:" & Environment.NewLine & ex.Message)
        End Try
    End Sub

    ' Pinalitan ang pangalan para hindi sumalungat sa ShowMessage/ShowError ng ucBase (parehong pattern ng ibang view)
    Public Sub DisplayInfo(message As String) Implements IPayrollRegisterView.ShowMessage
        ShowMessage(message)
    End Sub

    Public Sub DisplayValidationError(message As String) Implements IPayrollRegisterView.ShowError
        ShowError(message)
    End Sub

#End Region

#Region "Grid"

    ' Dynamic ang columns (depende sa mga code na may laman sa cutoff), kaya DataTable ang binabind.
    Private Sub BindGrid(t As RegisterTable)
        gridView.BeginUpdate()
        Try
            gridControl.DataSource = Nothing
            gridView.Columns.Clear()
            gridView.GroupSummary.Clear()
            _fieldColumns.Clear()
            If t Is Nothing Then Return

            Dim dt As New DataTable()
            dt.Columns.Add(FieldNo, GetType(Integer))
            dt.Columns.Add(FieldEmpNo, GetType(String))
            dt.Columns.Add(FieldName, GetType(String))
            dt.Columns.Add(FieldDept, GetType(String))
            dt.Columns.Add(FieldPosition, GetType(String))
            dt.Columns.Add(FieldCycle, GetType(String))
            dt.Columns.Add(FieldMwe, GetType(String))
            dt.Columns.Add(FieldCutoff, GetType(String))
            dt.Columns.Add(FieldGroup, GetType(String))
            For i = 0 To t.Columns.Count - 1
                Dim f = "A" & i.ToString()
                _fieldColumns(f) = t.Columns(i)
                dt.Columns.Add(f, GetType(Decimal))
            Next
            dt.Columns.Add(FieldCheck, GetType(String))
            dt.Columns.Add(FieldWarn, GetType(String))

            For Each r In t.Rows
                Dim dr = dt.NewRow()
                dr(FieldNo) = r.No
                dr(FieldEmpNo) = r.EmployeeNo
                dr(FieldName) = r.EmployeeName
                dr(FieldDept) = r.DepartmentName
                dr(FieldPosition) = r.PositionName
                dr(FieldCycle) = r.PayCycle
                dr(FieldMwe) = If(r.IsMinimumWage, "MWE", "")
                dr(FieldCutoff) = r.CutoffLabel
                dr(FieldGroup) = r.GroupText
                For i = 0 To t.Columns.Count - 1
                    dr("A" & i.ToString()) = r.GetValue(t.Columns(i).Key)
                Next
                dr(FieldCheck) = If(r.CheckText, "")
                dr(FieldWarn) = If(r.WarningText, "").Replace(vbCrLf, " | ").Replace(vbLf, " | ")
                dt.Rows.Add(dr)
            Next

            gridControl.DataSource = dt
            gridView.PopulateColumns()

            Dim multiCutoff = t.Cutoffs.Count > 1
            SetupText(FieldNo, "No.", 0, 40)
            SetupText(FieldEmpNo, "Employee ID", 1, 80)
            SetupText(FieldName, "Name", 2, 190)
            SetupText(FieldDept, "Department", 3, 110)
            SetupText(FieldPosition, "Position", 4, 110)
            SetupText(FieldCycle, "Pay Cycle", 5, 80)
            SetupText(FieldMwe, "MWE", 6, 45)
            gridView.Columns(FieldMwe).ToolTip = "Minimum Wage Earner (tax-exempt) in this cutoff"
            SetupText(FieldCutoff, "Cutoff", 7, 90)
            gridView.Columns(FieldCutoff).Visible = multiCutoff
            gridView.Columns(FieldNo).Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
            gridView.Columns(FieldEmpNo).Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
            gridView.Columns(FieldName).Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left

            Dim idx = 8
            For i = 0 To t.Columns.Count - 1
                Dim f = "A" & i.ToString()
                Dim rc = t.Columns(i)
                Dim col = gridView.Columns(f)
                col.Caption = rc.Caption
                col.VisibleIndex = idx
                idx += 1
                col.Width = If(rc.IsQuantity, 70, 95)
                col.OptionsColumn.AllowEdit = False
                col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                col.DisplayFormat.FormatString = If(rc.IsQuantity, "#,##0.00##;-#,##0.00##;-", "#,##0.00;-#,##0.00;-")
                col.AppearanceHeader.BackColor = SectionColor(rc.Section)
                col.AppearanceHeader.Options.UseBackColor = True
                col.AppearanceHeader.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap
                If rc.Section = RegisterSection.Total Then
                    col.AppearanceHeader.Font = New Font(col.AppearanceHeader.Font, FontStyle.Bold)
                    col.AppearanceHeader.Options.UseFont = True
                End If
                Dim sumFormat = If(rc.IsQuantity, "{0:#,##0.00##}", "{0:#,##0.00}")
                col.Summary.Clear()
                col.Summary.Add(SummaryItemType.Sum, f, sumFormat)
                Dim gs As New GridGroupSummaryItem(SummaryItemType.Sum, f, col, sumFormat)
                gridView.GroupSummary.Add(gs)
            Next

            SetupText(FieldCheck, "Check", idx, 220)
            gridView.Columns(FieldCheck).Visible = t.MismatchCount > 0
            SetupText(FieldWarn, "Warnings", idx + 1, 260)
            gridView.Columns(FieldWarn).Visible = t.Rows.Any(Function(r) Not String.IsNullOrWhiteSpace(r.WarningText))

            Dim grpCol = gridView.Columns(FieldGroup)
            grpCol.Caption = If(String.IsNullOrEmpty(t.GroupCaption), "Group", t.GroupCaption)
            grpCol.OptionsColumn.AllowEdit = False
            If t.Options.GroupBy <> RegisterGroupBy.None Then
                grpCol.GroupIndex = 0
                grpCol.SortMode = DevExpress.XtraGrid.ColumnSortMode.Value
                gridView.Columns(FieldName).Summary.Clear()
                gridView.GroupSummary.Add(New GridGroupSummaryItem(SummaryItemType.Count, FieldName, Nothing, "({0} employees)"))
                gridView.ExpandAllGroups()
            Else
                grpCol.Visible = False
            End If

            gridView.Columns(FieldName).Summary.Add(SummaryItemType.Count, FieldName, "TOTAL: {0} row(s)")
            gridView.OptionsView.ShowFooter = True
            gridView.OptionsView.GroupFooterShowMode = GroupFooterShowMode.VisibleAlways
            gridView.ColumnPanelRowHeight = 44
        Finally
            gridView.EndUpdate()
        End Try
    End Sub

    Private Sub SetupText(field As String, caption As String, index As Integer, width As Integer)
        Dim col = gridView.Columns(field)
        If col Is Nothing Then Return
        col.Caption = caption
        col.VisibleIndex = index
        col.Width = width
        col.OptionsColumn.AllowEdit = False
    End Sub

    Private Shared Function SectionColor(section As RegisterSection) As Color
        Select Case section
            Case RegisterSection.Earning : Return Color.FromArgb(226, 239, 218)
            Case RegisterSection.Statutory : Return Color.FromArgb(221, 235, 247)
            Case RegisterSection.Loan, RegisterSection.Deduction : Return Color.FromArgb(252, 228, 214)
            Case RegisterSection.Employer : Return Color.FromArgb(237, 231, 246)
            Case Else : Return Color.FromArgb(217, 217, 217)
        End Select
    End Function

    ' Pula ang row na hindi tugma ang linya at header; bold ang Net Pay.
    Private Sub gridView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles gridView.RowCellStyle
        If e.RowHandle < 0 Then Return
        Dim check = TryCast(gridView.GetRowCellValue(e.RowHandle, FieldCheck), String)
        If Not String.IsNullOrEmpty(check) Then
            e.Appearance.BackColor = Color.FromArgb(255, 199, 206)
        End If
        Dim rc As RegisterColumn = Nothing
        If e.Column IsNot Nothing AndAlso _fieldColumns.TryGetValue(e.Column.FieldName, rc) AndAlso rc.Key = PayrollRegisterBuilder.KeyNet Then
            If _boldFont Is Nothing Then _boldFont = New Font(e.Appearance.Font, FontStyle.Bold)
            e.Appearance.Font = _boldFont
        End If
    End Sub

#End Region

#Region "Events"

    Private Async Sub cboCutoff_EditValueChanged(sender As Object, e As EventArgs) Handles cboCutoff.EditValueChanged
        If _loadingCutoffs Then Return
        Await RebuildAsync()
    End Sub

    Private Async Sub chkGroupByPayDate_CheckedChanged(sender As Object, e As EventArgs) Handles chkGroupByPayDate.CheckedChanged
        If _settingGroup OrElse _presenter Is Nothing Then Return
        Dim keep = GetSelectedCutoffs().Select(Function(c) c.CutoffID).ToList()
        Await RunAsync(Function() _presenter.LoadAsync(keep))
    End Sub

    Private Async Sub Options_Changed(sender As Object, e As EventArgs) _
        Handles cboGroupBy.SelectedIndexChanged, chkShowQty.CheckedChanged, chkShowEmployer.CheckedChanged,
                chkIncludeAllowance.CheckedChanged
        If _initializing OrElse _presenter Is Nothing Then Return
        Await RebuildAsync()
    End Sub

    Private Async Function RebuildAsync() As Task
        If _presenter Is Nothing Then Return
        Await RunAsync(Function() _presenter.BuildAsync())
    End Function

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RunAsync(Function() _presenter.LoadAsync())
    End Sub

    Private Async Sub btnExportExcel_Click(sender As Object, e As EventArgs) Handles btnExportExcel.Click
        Await RunAsync(Function() _presenter.ExportAsync())
    End Sub

    Private Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        Try
            _presenter.ExportPdf()
        Catch ex As Exception
            ShowError(ex.Message)
        End Try
        UpdateState()
    End Sub

    ' Huling sandigan: walang exception na makakalusot sa Async Sub.
    Private Async Function RunAsync(action As Func(Of Task)) As Task
        Try
            Await action()
        Catch ex As Exception
            SetBusy(False)
            ShowError(ex.Message)
        End Try
        UpdateState()
    End Function

#End Region

    Private Sub UpdateState()
        Dim cutoffs = GetSelectedCutoffs()
        Dim hasRows = _table IsNot Nothing AndAlso _table.Rows.Count > 0
        btnExportExcel.Enabled = hasRows AndAlso Not _busy
        btnExportPdf.Enabled = hasRows AndAlso Not _busy
        btnRefresh.Enabled = Not _busy
        chkGroupByPayDate.Enabled = Not _busy

        If cutoffs.Count = 0 Then
            lblStatus.Text = String.Empty
        ElseIf cutoffs.All(Function(c) c.Status = CutoffStatus.Posted) Then
            lblStatus.Text = If(cutoffs.Count = 1, "POSTED", $"ALL {cutoffs.Count} CUTOFFS POSTED")
            lblStatus.Appearance.ForeColor = Color.SeaGreen
        Else
            Dim notPosted = cutoffs.Where(Function(c) c.Status <> CutoffStatus.Posted).Count()
            lblStatus.Text = If(cutoffs.Count = 1, cutoffs(0).Status.ToString().ToUpperInvariant(), $"{notPosted} of {cutoffs.Count} not Posted") &
                             " - register is a DRAFT"
            lblStatus.Appearance.ForeColor = Color.DarkOrange
        End If

        If Not hasRows Then
            lblSummary.Text = If(cutoffs.Count = 0, String.Empty, "No employees.")
            lblSummary.Appearance.ForeColor = Color.Empty
        Else
            Dim t = _table
            lblSummary.Text = $"{t.Rows.Count} row(s)   Gross {t.Total(PayrollRegisterBuilder.KeyGross):N2}   " &
                              $"Deductions {t.Total(PayrollRegisterBuilder.KeyTotalDeduction):N2}   Net {t.Total(PayrollRegisterBuilder.KeyNet):N2}" &
                              If(t.Options.IncludeAllowance, "", $"   |   Allowance excluded: {t.ExcludedAllowance:N2}") &
                              If(t.MismatchCount > 0, $"   |   {t.MismatchCount} row(s) do not match - re-process", "")
            lblSummary.Appearance.ForeColor = If(t.MismatchCount > 0, Color.Firebrick, Color.Empty)
        End If
    End Sub

End Class
