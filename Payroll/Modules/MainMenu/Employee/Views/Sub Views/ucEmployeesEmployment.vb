Imports Payroll.Employee.Presenters

Public Class ucEmployeesEmployment
    Inherits DevExpress.XtraEditors.XtraUserControl
    Implements Employee.Views.IEmployeesEmploymentView

    Private _presenter As Employee.Presenters.EmployeesEmploymentPresenter
    Private _selectedRecordId As Integer = 0

    ' Lumang halaga na wala sa listahan ng combo (hal. "Active" sa Employee Status) - pansamantalang
    ' idinadagdag para maipakita at hindi mabura ng Save. Tingnan ang SetComboValue.
    Private _legacyStatusItem As String
    Private _legacyTypeItem As String

    Public Sub New()
        InitializeComponent()
    End Sub

    Public Sub SetPresenter(presenter As Employee.Presenters.EmployeesEmploymentPresenter)
        _presenter = presenter
        AddHandler _presenter.OnSaveCompleted, AddressOf RelayOnSaveCompleted
    End Sub

    Private Sub RelayOnSaveCompleted(sender As Object, e As EventArgs)
        RaiseEvent OnSaveCompleted(Me, EventArgs.Empty)
    End Sub


    ' --- Tawagin mula sa ucEmployees ---
    Public Sub LoadEmployee(recordId As Integer)
        _selectedRecordId = recordId
        _presenter.LoadEmployee(recordId)
    End Sub

    Public Sub RaiseNew(recordId As Integer)
        _selectedRecordId = recordId
        Me.RecordId = recordId
        RaiseEvent OnNew(Me, EventArgs.Empty)
    End Sub

    Public Sub RaiseSave()
        RaiseEvent OnSave(Me, EventArgs.Empty)
    End Sub

    ' =============================================
    ' LOCKS
    ' =============================================
    ' A. LAGING naka-lock (Actions lang ang sumusulat): Date Regularization, Date Last Promoted, at ang mga petsa ng pag-alis.
    ' B. Naka-lock KAPAG MAY LAMAN NA: Employment Type, Date Joined, Position, Category, Job Class, Branch, Department.
    '    Bukas habang gumagawa pa ng bagong empleyado (initial setup) o kapag blangko pa (lumang record).
    ' C. Bukas: Work Schedule, Superior, Leave Group, Schedule Group, Control No. (may "Details changed" sa History).
    ' Ang tunay na harang ay nasa repository (EmployeeEmploymentLockRules); ito ay para makita agad ng user.
    Private _editEnabled As Boolean = False
    Private _initialSetup As Boolean = False
    Private Const ActionHint As String = "Locked. Use Actions > {0} (it is recorded in History). Wrong entry? An administrator can use Actions > Correct record."

    Public Sub SetEditMode(enabled As Boolean, Optional initialSetup As Boolean = False)
        _editEnabled = enabled
        _initialSetup = enabled AndAlso initialSetup
        ApplyLocks()
    End Sub

    Public ReadOnly Property IsInitialSetup As Boolean _
        Implements Employee.Views.IEmployeesEmploymentView.IsInitialSetup
        Get
            Return _initialSetup
        End Get
    End Property

    Public Sub RefreshLocks() Implements Employee.Views.IEmployeesEmploymentView.RefreshLocks
        ApplyLocks()
    End Sub

    Private Sub ApplyLocks()
        ' C. Bukas kapag nasa edit mode
        cboEmploymentType.Properties.ReadOnly = Not _editEnabled
        sleLeaveGroup.Properties.ReadOnly = Not _editEnabled
        sleScheduleGroup.Properties.ReadOnly = Not _editEnabled
        sleSuperior.Properties.ReadOnly = Not _editEnabled
        txtControlNo.Properties.ReadOnly = Not _editEnabled

        ' B. Naka-lock kapag may laman na
        LockWhenFilled(cboEmployeeStatus, Employee.Models.EmployeeMovementRules.IsKnownEmploymentType(cboEmployeeStatus.Text), "Regularize or Rehire")
        LockWhenFilled(dtpDateJoined, DateJoined.HasValue, "Rehire")
        LockWhenFilled(slePosition, PositionId.HasValue, "Promote")
        LockWhenFilled(sleCategoryCode, CategoryId.HasValue, "Promote")
        LockWhenFilled(sleJobClass, JobClassId.HasValue, "Promote")
        LockWhenFilled(sleBranch, BranchId.HasValue, "Transfer")
        LockWhenFilled(sleDepartment, DepartmentId.HasValue, "Transfer")

        ' A. Laging naka-lock
        AlwaysLocked(dtpDateRegularization, "Regularize")
        AlwaysLocked(dtpDateLastPromoted, "Promote")
        AlwaysLocked(dtpDateResigned, "Resign")
        AlwaysLocked(dtpDateRetired, "Retire")
        AlwaysLocked(dtpDateTerminated, "Terminate")
        AlwaysLocked(dtpDateEndOfContract, "End of Contract")
    End Sub

    Private Sub LockWhenFilled(edit As DevExpress.XtraEditors.BaseEdit, filled As Boolean, actionName As String)
        Dim locked As Boolean = _editEnabled AndAlso Not _initialSetup AndAlso filled
        edit.Properties.ReadOnly = (Not _editEnabled) OrElse locked
        edit.ToolTip = If(locked, String.Format(ActionHint, actionName), String.Empty)
    End Sub

    Private Sub AlwaysLocked(edit As DevExpress.XtraEditors.BaseEdit, actionName As String)
        edit.Properties.ReadOnly = True
        edit.ToolTip = If(_editEnabled, String.Format(ActionHint, actionName), String.Empty)
    End Sub

    ' =============================================
    ' INTERFACE PROPERTIES
    ' =============================================
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property RecordId As Integer _
        Implements Employee.Views.IEmployeesEmploymentView.RecordId

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property EmployeeStatus As String _
        Implements Employee.Views.IEmployeesEmploymentView.EmployeeStatus
        Get
            Return cboEmployeeStatus.Text
        End Get
        Set(value As String)
            SetComboValue(cboEmployeeStatus, _legacyStatusItem, value)
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property EmploymentType As String _
    Implements Employee.Views.IEmployeesEmploymentView.EmploymentType
        Get
            Return cboEmploymentType.Text
        End Get
        Set(value As String)
            SetComboValue(cboEmploymentType, _legacyTypeItem, value)
        End Set
    End Property

    ''' <summary>
    ''' Inilalagay ang value sa combo. Kung wala ito sa listahan (lumang data, hal. "Active" sa Employee Status),
    ''' pansamantala itong idinadagdag para (1) maipakita at (2) hindi mapalitan ng blangko kapag nag-Save
    ''' ang Employment tab. Inaalis ito pagpalit ng record.
    ''' </summary>
    Private Shared Sub SetComboValue(combo As DevExpress.XtraEditors.ComboBoxEdit,
                                     ByRef legacyItem As String,
                                     value As String)

        If legacyItem IsNot Nothing Then
            combo.Properties.Items.Remove(legacyItem)
            legacyItem = Nothing
        End If

        Dim text = If(value, String.Empty)
        If text.Trim().Length = 0 Then
            combo.Text = String.Empty
            Return
        End If

        ' Hanapin sa listahan (hindi case-sensitive) para tamang spelling ng item ang magamit.
        For Each item In combo.Properties.Items
            If String.Equals(item?.ToString(), text, StringComparison.OrdinalIgnoreCase) Then
                combo.Text = item.ToString()
                Return
            End If
        Next

        combo.Properties.Items.Add(text)
        legacyItem = text
        combo.Text = text
    End Sub

    ' ✅ BranchId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property BranchId As Integer? _
     Implements Employee.Views.IEmployeesEmploymentView.BranchId
        Get
            If sleBranch.EditValue Is Nothing OrElse
                sleBranch.EditValue Is DBNull.Value Then Return Nothing

            Return CType(sleBranch.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleBranch.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DepartmentId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DepartmentId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.DepartmentId
        Get
            If sleDepartment.EditValue Is Nothing OrElse
           sleDepartment.EditValue Is DBNull.Value Then Return Nothing
            Return CType(sleDepartment.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleDepartment.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ PositionId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property PositionId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.PositionId
        Get
            If slePosition.EditValue Is Nothing OrElse
           slePosition.EditValue Is DBNull.Value Then Return Nothing
            Return CType(slePosition.EditValue, Integer)
        End Get
        Set(value As Integer?)
            slePosition.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ CategoryId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property CategoryId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.CategoryId
        Get
            If sleCategoryCode.EditValue Is Nothing OrElse
           sleCategoryCode.EditValue Is DBNull.Value Then Return Nothing
            Return CType(sleCategoryCode.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleCategoryCode.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ JobClassId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property JobClassId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.JobClassId
        Get
            If sleJobClass.EditValue Is Nothing OrElse
           sleJobClass.EditValue Is DBNull.Value Then Return Nothing
            Return CType(sleJobClass.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleJobClass.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ SuperiorRecordId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SuperiorRecordId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.SuperiorRecordId
        Get
            If sleSuperior.EditValue Is Nothing OrElse
           sleSuperior.EditValue Is DBNull.Value Then Return Nothing
            Return CType(sleSuperior.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleSuperior.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ LeaveGroupId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property LeaveGroupId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.LeaveGroupId
        Get
            If sleLeaveGroup.EditValue Is Nothing OrElse
           sleLeaveGroup.EditValue Is DBNull.Value Then Return Nothing
            Return CType(sleLeaveGroup.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleLeaveGroup.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ ScheduleGroupId
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ScheduleGroupId As Integer? _
    Implements Employee.Views.IEmployeesEmploymentView.ScheduleGroupId
        Get
            If sleScheduleGroup.EditValue Is Nothing OrElse
           sleScheduleGroup.EditValue Is DBNull.Value Then Return Nothing
            Return CType(sleScheduleGroup.EditValue, Integer)
        End Get
        Set(value As Integer?)
            sleScheduleGroup.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateJoined
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateJoined As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateJoined
        Get
            If dtpDateJoined.EditValue Is Nothing OrElse
           dtpDateJoined.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateJoined.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateJoined.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateRegularization
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateRegularization As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateRegularization
        Get
            If dtpDateRegularization.EditValue Is Nothing OrElse
           dtpDateRegularization.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateRegularization.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateRegularization.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateLastPromoted
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateLastPromoted As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateLastPromoted
        Get
            If dtpDateLastPromoted.EditValue Is Nothing OrElse
           dtpDateLastPromoted.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateLastPromoted.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateLastPromoted.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateResigned
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateResigned As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateResigned
        Get
            If dtpDateResigned.EditValue Is Nothing OrElse
           dtpDateResigned.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateResigned.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateResigned.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateRetired
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateRetired As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateRetired
        Get
            If dtpDateRetired.EditValue Is Nothing OrElse
           dtpDateRetired.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateRetired.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateRetired.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateEndOfContract
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateEndOfContract As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateEndOfContract
        Get
            If dtpDateEndOfContract.EditValue Is Nothing OrElse
           dtpDateEndOfContract.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateEndOfContract.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateEndOfContract.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    ' ✅ DateTerminated
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateTerminated As Date? _
    Implements Employee.Views.IEmployeesEmploymentView.DateTerminated
        Get
            If dtpDateTerminated.EditValue Is Nothing OrElse
           dtpDateTerminated.EditValue Is DBNull.Value Then Return Nothing
            Return CType(dtpDateTerminated.EditValue, Date)
        End Get
        Set(value As Date?)
            dtpDateTerminated.EditValue = If(value.HasValue, CObj(value.Value), Nothing)
        End Set
    End Property

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property TimekeepingControlNo As String _
        Implements Employee.Views.IEmployeesEmploymentView.TimekeepingControlNo
        Get
            Return txtControlNo.Text
        End Get
        Set(value As String)
            txtControlNo.Text = value
        End Set
    End Property

    ' =============================================
    ' LOOKUP LOADERS — i-populate ang dropdowns
    ' =============================================
    Public Sub LoadBranches(
        data As List(Of GlobalShared.Models.LookupModel)) _
        Implements Employee.Views.IEmployeesEmploymentView.LoadBranches

        With sleBranch.Properties
            .DataSource = Nothing
            .DisplayMember = "Name"
            .ValueMember = "Id"
            .DataSource = data
        End With

        sleBranch.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))

    End Sub

    Public Sub LoadDepartments(data As List(Of GlobalShared.Models.LookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadDepartments
        sleDepartment.Properties.DataSource = data
        sleDepartment.Properties.ValueMember = "Id"
        sleDepartment.Properties.DisplayMember = "Name"
        sleDepartment.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))
    End Sub

    Public Sub LoadPositions(data As List(Of GlobalShared.Models.LookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadPositions
        slePosition.Properties.DataSource = data
        slePosition.Properties.ValueMember = "Id"
        slePosition.Properties.DisplayMember = "Name"
        slePosition.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))
    End Sub

    Public Sub LoadCategories(data As List(Of GlobalShared.Models.LookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadCategories
        sleCategoryCode.Properties.DataSource = data
        sleCategoryCode.Properties.ValueMember = "Id"
        sleCategoryCode.Properties.DisplayMember = "Name"
        sleCategoryCode.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))
    End Sub

    Public Sub LoadJobClasses(data As List(Of GlobalShared.Models.LookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadJobClasses
        sleJobClass.Properties.DataSource = data
        sleJobClass.Properties.ValueMember = "Id"
        sleJobClass.Properties.DisplayMember = "Name"
        sleJobClass.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))
    End Sub

    Public Sub LoadLeaveGroups(data As List(Of GlobalShared.Models.LookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadLeaveGroups
        sleLeaveGroup.Properties.DataSource = data
        sleLeaveGroup.Properties.ValueMember = "Id"
        sleLeaveGroup.Properties.DisplayMember = "Name"
        sleLeaveGroup.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))
    End Sub

    Public Sub LoadScheduleGroups(data As List(Of GlobalShared.Models.LookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadScheduleGroups
        sleScheduleGroup.Properties.DataSource = data
        sleScheduleGroup.Properties.ValueMember = "Id"
        sleScheduleGroup.Properties.DisplayMember = "Name"
        sleScheduleGroup.ConfigureLookupColumns(("Code", "Code"), ("Name", "Name"))
    End Sub

    Public Sub LoadSuperiors(data As List(Of GlobalShared.Models.EmployeeLookupModel)) _
    Implements Employee.Views.IEmployeesEmploymentView.LoadSuperiors

        sleSuperior.Properties.DataSource = data
        sleSuperior.Properties.ValueMember = "RecordId"
        sleSuperior.Properties.DisplayMember = "DisplayText"
        sleSuperior.ConfigureLookupColumns(
        ("EmployeeNo", "Employee No."),
        ("FullName", "Full Name"))

    End Sub

    Public Sub ClearFields() Implements Employee.Views.IEmployeesEmploymentView.ClearFields
        SetComboValue(cboEmployeeStatus, _legacyStatusItem, String.Empty)
        SetComboValue(cboEmploymentType, _legacyTypeItem, String.Empty)
        sleBranch.EditValue = Nothing
        sleDepartment.EditValue = Nothing
        slePosition.EditValue = Nothing
        sleCategoryCode.EditValue = Nothing
        sleJobClass.EditValue = Nothing
        sleLeaveGroup.EditValue = Nothing
        sleSuperior.EditValue = Nothing
        sleScheduleGroup.EditValue = Nothing
        dtpDateJoined.EditValue = Nothing
        dtpDateRegularization.EditValue = Nothing
        dtpDateLastPromoted.EditValue = Nothing
        dtpDateResigned.EditValue = Nothing
        dtpDateRetired.EditValue = Nothing
        dtpDateTerminated.EditValue = Nothing
        dtpDateEndOfContract.EditValue = Nothing
        txtControlNo.Text = String.Empty
    End Sub

    ' =============================================
    ' IBaseView
    ' =============================================
    Public Sub ShowLoading() Implements IBaseView.ShowLoading
        lcEmployment.Enabled = False
    End Sub

    Public Sub HideLoading() Implements IBaseView.HideLoading
        lcEmployment.Enabled = True
    End Sub

    Public Sub ShowError(msg As String) Implements IBaseView.ShowError
        Global.Payroll.GlobalShared.Logging.ErrorReporter.ShowErrorText(msg)
    End Sub

    Public Sub ShowMessage(msg As String) Implements IBaseView.ShowMessage
        DevExpress.XtraEditors.XtraMessageBox.Show(msg, "Information",
            MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    ' =============================================
    ' EVENTS
    ' =============================================
    Public Event OnSave As EventHandler _
        Implements Employee.Views.IEmployeesEmploymentView.OnSave
    Public Event OnNew As EventHandler _
        Implements Employee.Views.IEmployeesEmploymentView.OnNew
    Public Event OnSaveCompleted As EventHandler _
        Implements Employee.Views.IEmployeesEmploymentView.OnSaveCompleted

End Class