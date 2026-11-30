' ============================================================
' GlobalShared/Helpers/AppDataPaths.vb
' ============================================================
' Kung saan naka-save ang settings ng app sa computer na ito.
'
'  MACHINE folder: C:\ProgramData\PayrollApp  (isa lang bawat PC, para sa LAHAT ng Windows user)
'   - Ginagawa at sine-secure LANG ng app na naka-"Run as administrator":
'       Administrators + SYSTEM = Full control, Users = Read lang.
'   - settingspin.json        : Read lang ang Users  -> elevated lang ang makakapagpalit ng PIN.
'   - connectionsettings.json : may dagdag na Modify para sa Users -> puwedeng i-update ng may PIN
'                               (Ctrl+Shift+Alt+S sa Login) kahit hindi elevated.
'
'  LEGACY folder: %APPDATA%\PayrollApp (dati, hiwalay bawat Windows user).
'   - Connection settings: binabasa pa rin KUNG wala pang nasa machine folder (para hindi masira ang
'     mga PC na naka-setup na). Ang PIN sa legacy folder ay HINDI na ginagamit.
' ============================================================
Imports System.IO
Imports System.Security.AccessControl
Imports System.Security.Principal

Namespace GlobalShared.Helpers

    Public Module AppDataPaths

        Public Const PinFileName As String = "settingspin.json"
        Public Const ConnectionFileName As String = "connectionsettings.json"

        Public ReadOnly Property MachineFolder As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PayrollApp")
            End Get
        End Property

        Public ReadOnly Property LegacyUserFolder As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PayrollApp")
            End Get
        End Property

        Public Function MachineFile(fileName As String) As String
            Return Path.Combine(MachineFolder, fileName)
        End Function

        Public Function LegacyFile(fileName As String) As String
            Return Path.Combine(LegacyUserFolder, fileName)
        End Function

        ''' <summary>True kapag naka-"Run as administrator" ang app (elevated sa UAC).</summary>
        Public Function IsElevated() As Boolean
            Try
                Using identity = WindowsIdentity.GetCurrent()
                    Return New WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)
                End Using
            Catch
                Return False
            End Try
        End Function

        ''' <summary>Ang mensaheng ipinapakita kapag kailangan ng administrator para mag-save.</summary>
        Public Function NeedsAdminMessage(what As String) As String
            Return $"Saving {what} on this computer needs administrator rights." & Environment.NewLine & Environment.NewLine &
                   "Ask your Database Administrator to open Command Prompt as Administrator and run:" & Environment.NewLine &
                   $"    ""{System.Windows.Forms.Application.ExecutablePath}"" --db-settings"
        End Function

        ''' <summary>
        ''' Gagawin (kung wala pa) at ise-secure ang machine folder. Tawagin LANG kapag elevated.
        ''' Kahit may folder na (hal. ginawa ng ordinaryong user), pinapalitan ang permissions para tama.
        ''' </summary>
        Public Sub EnsureSecuredMachineFolder()
            If Not IsElevated() Then
                Throw New UnauthorizedAccessException(NeedsAdminMessage("settings"))
            End If

            Dim dir = Directory.CreateDirectory(MachineFolder)

            Dim inherit = InheritanceFlags.ContainerInherit Or InheritanceFlags.ObjectInherit
            Dim sec As New DirectorySecurity()
            sec.SetAccessRuleProtection(True, False)   ' walang minana; ito lang ang permissions
            sec.AddAccessRule(New FileSystemAccessRule(New SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, Nothing),
                                                       FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow))
            sec.AddAccessRule(New FileSystemAccessRule(New SecurityIdentifier(WellKnownSidType.LocalSystemSid, Nothing),
                                                       FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow))
            sec.AddAccessRule(New FileSystemAccessRule(New SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, Nothing),
                                                       FileSystemRights.ReadAndExecute, inherit, PropagationFlags.None, AccessControlType.Allow))
            dir.SetAccessControl(sec)
        End Sub

        ''' <summary>Binibigyan ng Modify ang Users sa isang file sa machine folder (para sa connectionsettings.json).</summary>
        Public Sub GrantUsersModify(filePath As String)
            Dim fi As New FileInfo(filePath)
            If Not fi.Exists Then Return
            Dim sec = fi.GetAccessControl()
            sec.AddAccessRule(New FileSystemAccessRule(New SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, Nothing),
                                                       FileSystemRights.Modify, AccessControlType.Allow))
            fi.SetAccessControl(sec)
        End Sub

    End Module

End Namespace
