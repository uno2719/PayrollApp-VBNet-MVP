' File: GlobalShared/Helpers/EffectiveVersionState.vb
' ============================================================
' #6 Delivery 9 - estado ng "version dropdown" sa maintenance screens (Statutory at Income Tax Table).
' PURE LOGIC (walang database, walang UI) para iisa ang patakaran ng 8 tabs at para ma-unit test.
'
'   * Load(rows)     - lahat ng row ng table (lahat ng version). Pinapanatili ang napiling version kung mayroon pa.
'                      Default na pinipili: ang "current" (umiiral ngayong araw), kung wala ang pinakabago.
'   * Pending        - bagong version ng WALANG LAMANG table: wala pa sa database hanggang sa unang Save ng bracket.
'   * RowsOfSelected - ang ipinapakita sa grid (isang version lang).
' ============================================================
Imports Payroll.GlobalShared.Models

Namespace GlobalShared.Helpers

    Public NotInheritable Class EffectiveVersionState(Of T As IEffectiveDated)

        Private _all As New List(Of T)()
        Private _selected As Date?
        Private _pending As Date?
        Private _today As Date = Date.Today

        ''' <summary>Lahat ng row (lahat ng version) mula sa huling Load.</summary>
        Public ReadOnly Property AllRows As List(Of T)
            Get
                Return _all
            End Get
        End Property

        ''' <summary>Mga naka-save na version (pinakabago muna) - hindi kasama ang pending.</summary>
        Public ReadOnly Property SavedVersions As List(Of Date)
            Get
                Return EffectiveTableRules.Versions(_all)
            End Get
        End Property

        Public ReadOnly Property Selected As Date?
            Get
                Return _selected
            End Get
        End Property

        Public ReadOnly Property IsSelectedPending As Boolean
            Get
                Return _pending.HasValue AndAlso _selected.HasValue AndAlso _pending.Value = _selected.Value
            End Get
        End Property

        Public ReadOnly Property HasAnyVersion As Boolean
            Get
                Return _all.Count > 0 OrElse _pending.HasValue
            End Get
        End Property

        ''' <summary>Mga row ng napiling version (para sa grid). Walang laman kung pending o walang napili.</summary>
        Public ReadOnly Property RowsOfSelected As List(Of T)
            Get
                If Not _selected.HasValue Then Return New List(Of T)()
                Return EffectiveTableRules.RowsOfVersion(_all, _selected.Value)
            End Get
        End Property

        ''' <summary>Mga item ng dropdown (pinakabago muna), kasama ang pending kung mayroon.</summary>
        Public ReadOnly Property Items As List(Of EffectiveVersionItem)
            Get
                Dim list = EffectiveTableRules.BuildVersionItems(_all, _today)
                If _pending.HasValue AndAlso Not list.Any(Function(i) i.EffectiveFrom = _pending.Value) Then
                    Dim p As New EffectiveVersionItem With {.EffectiveFrom = _pending.Value, .IsPending = True,
                                                            .IsFuture = _pending.Value > _today.Date}
                    p.Label = EffectiveTableRules.VersionLabel(p)
                    list.Add(p)
                    list = list.OrderByDescending(Function(i) i.EffectiveFrom).ToList()
                End If
                Return list
            End Get
        End Property

        Public ReadOnly Property SelectedItem As EffectiveVersionItem
            Get
                If Not _selected.HasValue Then Return Nothing
                Return Items.FirstOrDefault(Function(i) i.EffectiveFrom = _selected.Value)
            End Get
        End Property

        Public Sub Load(rows As IEnumerable(Of T), today As Date)
            _all = If(rows Is Nothing, New List(Of T)(), rows.ToList())
            _today = today.Date

            Dim saved = SavedVersions
            ' Ang pending ay naging totoong version na (na-save ang unang bracket) - hindi na pending.
            If _pending.HasValue AndAlso saved.Contains(_pending.Value) Then _pending = Nothing

            If _selected.HasValue AndAlso (saved.Contains(_selected.Value) OrElse IsSelectedPending) Then Return

            Dim current = EffectiveTableRules.VersionFor(_all, _today)
            If current.HasValue Then
                _selected = current
            ElseIf saved.Count > 0 Then
                _selected = saved(0)       ' puro future version pa lang - ang pinakabago
            ElseIf _pending.HasValue Then
                _selected = _pending
            Else
                _selected = Nothing
            End If
        End Sub

        ''' <summary>Pumili ng version. False kung hindi ito umiiral (naka-save o pending).</summary>
        Public Function [Select](version As Date) As Boolean
            Dim d = version.Date
            If SavedVersions.Contains(d) OrElse (_pending.HasValue AndAlso _pending.Value = d) Then
                _selected = d
                Return True
            End If
            Return False
        End Function

        ''' <summary>Bagong walang lamang version (para sa unang version ng table). Nothing kung OK, kung hindi ang error.</summary>
        Public Function StartPending(version As Date) As String
            Dim err = EffectiveTableRules.ValidateNewVersionDate(SavedVersions, version)
            If err IsNot Nothing Then Return err
            _pending = version.Date
            _selected = _pending
            Return Nothing
        End Function

        ''' <summary>Pinapalitan ang petsa ng pending version (wala pang naka-save kaya walang database na gagalawin).</summary>
        Public Function ChangePending(version As Date) As String
            If Not IsSelectedPending Then Return "The selected version is already saved."
            Return StartPending(version)
        End Function

        ''' <summary>Ibinabagsak ang pending version (hal. Refresh na walang na-save).</summary>
        Public Sub ClearPending()
            If IsSelectedPending Then _selected = Nothing
            _pending = Nothing
            Load(_all, _today)
        End Sub

        ''' <summary>Mungkahing petsa ng bagong version: Enero 1 ng susunod na taon; kung may ganoon na, ang susunod na libreng araw.</summary>
        Public Function SuggestNewVersionDate() As Date
            Dim taken = SavedVersions
            Dim d = New Date(_today.Year + 1, 1, 1)
            While taken.Contains(d)
                d = d.AddDays(1)
            End While
            Return d
        End Function

    End Class

End Namespace
