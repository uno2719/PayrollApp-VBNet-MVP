' ============================================================
' Payroll.Tests/AuditTrailTests.vb - #5 AuditTrail.Changes (alin ang binago, at ano ang hindi isinusulat)
' ============================================================
Imports Payroll.GlobalShared.Logging
Imports Xunit

Public Class AuditTrailTests

    Public Class Sample
        Public Property BasicSalary As Decimal?
        Public Property PayCycle As String
        Public Property BankAccount As String
        Public Property TIN As String
        Public Property PasswordHash As String
        Public Property UpdatedBy As String
        Public Property Tags As List(Of String)       ' hindi simple type -> hindi kasama
    End Class

    <Fact>
    Public Sub Changes_OnlyChangedSimpleFields()
        Dim before As New Sample With {.BasicSalary = 20000D, .PayCycle = "SemiMonthly", .UpdatedBy = "a"}
        Dim after As New Sample With {.BasicSalary = 22000D, .PayCycle = "SemiMonthly", .UpdatedBy = "b",
                                      .Tags = New List(Of String) From {"x"}}
        Dim c = AuditTrail.Changes(before, after)
        Assert.Equal(1, c.Count)
        Assert.True(c.ContainsKey("BasicSalary"))
    End Sub

    <Fact>
    Public Sub Changes_DecimalScaleAndBlankTextAreNotChanges()
        Dim before As New Sample With {.BasicSalary = 20000D, .PayCycle = Nothing}
        Dim after As New Sample With {.BasicSalary = 20000.0D, .PayCycle = ""}
        Assert.Equal(0, AuditTrail.Changes(before, after).Count)
    End Sub

    <Fact>
    Public Sub Changes_MasksAccountAndIds_SkipsPasswords()
        Dim before As New Sample With {.BankAccount = "001234567890", .TIN = "123-456-789", .PasswordHash = "old"}
        Dim after As New Sample With {.BankAccount = "009876543210", .TIN = "987-654-321", .PasswordHash = "new"}
        Dim c = AuditTrail.Changes(before, after)
        Assert.False(c.ContainsKey("PasswordHash"))
        Dim json = System.Text.Json.JsonSerializer.Serialize(c)
        Assert.DoesNotContain("001234567890", json)
        Assert.DoesNotContain("009876543210", json)
        Assert.Contains("********3210", json)
        Assert.Contains("*******-321", json)
    End Sub

    <Fact>
    Public Sub Changes_NewRecord_ListsFilledFields()
        Dim after As New Sample With {.BasicSalary = 15000D, .PayCycle = "Monthly"}
        Dim c = AuditTrail.Changes(Nothing, after)
        Assert.Equal(2, c.Count)
    End Sub

End Class
