Namespace GlobalShared.Constants
    Public Module AppConstants
        Public Const TAX_RATE As Decimal = 0.12D
        Public Const SYSTEM_NAME As String = "Pacsports Payroll"

        ' Iisang display format ng petsa sa grids at date pickers. Display lang ito -
        ' real na Date ang naka-save sa database. Kapag may "Date Format" setting na
        ' sa hinaharap, dito (at sa iisang lugar lang) babasahin ang value.
        Public Const DisplayDateFormat As String = "MM/dd/yyyy"

        ' Ang PINAKABAGONG SQL script na kailangan ng version na ito ng app (row sa dbo.tblSchemaVersion).
        ' Sinusuri sa startup (SchemaVersionCheck). Kapag may bagong script sa isang delivery na KAILANGAN
        ' ng bagong code, palitan ito ng pangalan ng script na iyon (walang ".sql").
        Public Const RequiredSchemaScript As String = "2026-12-03_EffectiveDated_Tables"


    End Module
End Namespace

