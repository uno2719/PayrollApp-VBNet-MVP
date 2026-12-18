' ============================================================
' Modules/MainMenu/Leave/Views/frmLeaveAdjust.vb
' ============================================================
' D23 (Leave L1): manual na adjustment (+ dagdag / - bawas na araw) sa ledger.
' Gamit: pagtatama, o pag-encode ng nagamit nang leave bago magkaroon ng Leave filing (L2).
' Kailangan ng Remarks (dahilan / reference ng Leave Form). Ang validation ay LeaveCreditRules.ValidateAdjustment
' (pareho sa Service) - dito para hindi mawala ang na-type kapag may mali.
' ============================================================
Imports System.ComponentModel
Imports DevExpress.XtraEditors
Imports Payroll.GlobalShared.Helpers
Imports Payroll.GlobalShared.Models

Public Class frmLeaveAdjust

    Private ReadOnly _employees As List(Of LeaveEmployeeItem)
    Private ReadOnly _types As List(Of LeaveLookupItem)
    Private ReadOnly _year As Integer
    Private ReadOnly _recordId As Integer?
    Private ReadOnly _leaveTypeId As Integer?

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property Request As LeaveAdjustRequest

    Public Sub New(employees As List(Of LeaveEmployeeItem), leaveTypes As List(Of LeaveLookupItem),
                   year As Integer, recordId As Integer?, leaveTypeId As Integer?)
        InitializeComponent()
        _employees = If(employees, New List(Of LeaveEmployeeItem))
        _types = If(leaveTypes, New List(Of LeaveLookupItem))
        _year = year
        _recordId = recordId
        _leaveTypeId = leaveTypeId
    End Sub

    Private Sub frmLeaveAdjust_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblYearValue.Text = _year.ToString()

        With lueEmployee.Properties
            .DataSource = _employees
            .ValueMember = "RecordId"
            .DisplayMember = "Display"
            .NullText = "(select employee)"
            .ShowHeader = False
            .SearchMode = DevExpress.XtraEditors.Controls.SearchMode.AutoFilter
            .Columns.Clear()
            .Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo("Display", "Employee"))
            .Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo("EmployeeStatus", "Status", 70))
        End With

        With lueLeaveType.Properties
            .DataSource = _types
            .ValueMember = "Id"
            .DisplayMember = "Display"
            .NullText = "(select leave type)"
            .ShowHeader = False
            .Columns.Clear()
            .Columns.Add(New DevExpress.XtraEditors.Controls.LookUpColumnInfo("Display", "Leave Type"))
        End With

        If _recordId.HasValue Then lueEmployee.EditValue = _recordId.Value
        If _leaveTypeId.HasValue Then lueLeaveType.EditValue = _leaveTypeId.Value
        dtTxnDate.EditValue = If(Date.Today.Year = _year, Date.Today, New Date(_year, 12, 31))
        spnDays.Value = 0D
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim r As New LeaveAdjustRequest With {
            .RecordId = If(lueEmployee.EditValue Is Nothing, 0, CInt(lueEmployee.EditValue)),
            .LeaveTypeId = If(lueLeaveType.EditValue Is Nothing, 0, CInt(lueLeaveType.EditValue)),
            .LeaveYear = _year,
            .TxnDate = If(dtTxnDate.EditValue Is Nothing, Date.MinValue, CDate(dtTxnDate.EditValue).Date),
            .Days = spnDays.Value,
            .Remarks = If(memoRemarks.Text, "").Trim()}

        Dim err = LeaveCreditRules.ValidateAdjustment(r)
        If err IsNot Nothing Then
            XtraMessageBox.Show(Me, err, "Leave Adjustment", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        _Request = r
        DialogResult = DialogResult.OK
        Close()
    End Sub

End Class
