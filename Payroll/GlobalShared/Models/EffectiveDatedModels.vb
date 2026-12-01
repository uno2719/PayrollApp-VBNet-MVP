' File: GlobalShared/Models/EffectiveDatedModels.vb
' #6 Delivery 9: effective-dated statutory at tax tables.
Namespace GlobalShared.Models

    ''' <summary>
    ''' Row ng table na may "version" ayon sa petsa (SSS/PhilHealth/Pag-IBIG brackets at ang 5 income tax tables).
    ''' Lahat ng row na may parehong EffectiveFrom ay iisang version ng table.
    ''' </summary>
    Public Interface IEffectiveDated
        Property EffectiveFrom As Date
        Property IsActive As Boolean
    End Interface

    ''' <summary>Isang version ng table para sa dropdown ng maintenance screen ("2025-01-01  (current)").</summary>
    Public Class EffectiveVersionItem
        Public Property EffectiveFrom As Date
        Public Property RowCount As Integer
        Public Property ActiveCount As Integer
        Public Property IsCurrent As Boolean
        Public Property IsFuture As Boolean

        ''' <summary>Hindi pa naka-save sa database (unang version ng walang lamang table, hinihintay ang unang Save).</summary>
        Public Property IsPending As Boolean

        Public Property Label As String

        ' Ito ang ipinapakita ng DevExpress ComboBoxEdit kapag object ang item.
        Public Overrides Function ToString() As String
            Return Label
        End Function
    End Class

End Namespace
