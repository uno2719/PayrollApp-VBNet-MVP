Imports Payroll.GlobalShared.Base

Public Class ucPayroll
    Inherits GlobalShared.Base.ucBase
    Implements IAsyncLoadable, IRefreshOnShow

    Private ReadOnly _inputEntryView As ucPayrollInputEntry
    Private ReadOnly _outputView As ucPayrollOutput

    Public Sub New(inputEntryView As ucPayrollInputEntry, outputView As ucPayrollOutput)
        InitializeComponent()

        _inputEntryView = inputEntryView
        _outputView = outputView

        _inputEntryView.Dock = DockStyle.Fill
        TabNavigationPage1.Controls.Add(_inputEntryView)

        _outputView.Dock = DockStyle.Fill
        TabNavigationPage2.Controls.Add(_outputView)
    End Sub

    ''' <summary>Para maikabit ng Shell ang Payslips/Reports buttons ng Output tab (OpenPayslipAction / OpenReportsAction).</summary>
    Public ReadOnly Property OutputView As ucPayrollOutput
        Get
            Return _outputView
        End Get
    End Property

    ''' <summary>D19: buksan ang Input (False) o Output (True) tab, hal. galing sa Dashboard.</summary>
    Public Sub ShowTab(showOutput As Boolean)
        Dim page = If(showOutput, TabNavigationPage2, TabNavigationPage1)
        If TabPane1.SelectedPage IsNot page Then TabPane1.SelectedPage = page
    End Sub

    Public Overrides ReadOnly Property Breadcrumb As String
        Get
            Return $"Main > Payroll > {TabPane1.SelectedPage.Caption}"
        End Get
    End Property

    Public Overrides ReadOnly Property PageTitle As String
        Get
            Return "Payroll"
        End Get
    End Property

    ' Input tab loads up front (it's the default-selected page); Output is lazy —
    ' same EnsureLoadedAsync pattern as ucPayrollSettings' 6 Settings tabs.
    Public Overrides Async Function LoadFormAsync() As Task Implements IAsyncLoadable.LoadFormAsync
        Await _inputEntryView.EnsureLoadedAsync()
    End Function

    ' D22: binuksan ULIT ang Payroll (hal. galing sa Payroll Settings) - i-refresh ang nakikitang tab.
    Public Async Function RefreshOnShowAsync() As Task Implements IRefreshOnShow.RefreshOnShowAsync
        If TabPane1.SelectedPage Is TabNavigationPage2 Then
            _outputView.ResetLoadState()
            Await _outputView.EnsureLoadedAsync()
        Else
            Await _inputEntryView.RefreshOnShowAsync()
        End If
    End Function

    Private Async Sub TabPane1_SelectedPageChanged(sender As Object, e As EventArgs) Handles TabPane1.SelectedPageChanged
        RaiseBreadcrumbChanged()

        ' Tumatakbo na ang event na ito habang ginagawa pa ang InitializeComponent (default page), bago pa maitakda ang mga view.
        If _inputEntryView Is Nothing OrElse _outputView Is Nothing Then Return

        If TabPane1.SelectedPage Is TabNavigationPage2 Then
            ' Laging i-reload ang Output pagbukas ng tab: baka kaka-Process lang sa Input tab.
            _outputView.ResetLoadState()
            Await _outputView.EnsureLoadedAsync()
        ElseIf TabPane1.SelectedPage Is TabNavigationPage1 Then
            ' Pagbalik sa Input: i-refresh lang ang listahan ng cutoff (hindi na lalabas ang Posted/Closed). Hindi ginagalaw ang grid.
            Await _inputEntryView.RefreshCutoffsAsync()
        End If
    End Sub

End Class