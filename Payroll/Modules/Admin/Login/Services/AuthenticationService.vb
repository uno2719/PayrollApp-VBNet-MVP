Imports Payroll.GlobalShared.Services
Imports Payroll.GlobalShared.Logging

Namespace Login.Services

    Public Class AuthenticationService
        Implements IAuthenticationService

        Private ReadOnly _userRepo As Data.IUserRepository
        Private Const MaxFailedAttempts As Integer = 5
        Private Const LockoutMinutes As Integer = 15

        Public Sub New(userRepo As Data.IUserRepository)
            _userRepo = userRepo
        End Sub

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa AuthenticateAsyncCore.
        Public Async Function AuthenticateAsync(username As String, password As String) As Task(Of AuthenticationResult) _
            Implements IAuthenticationService.AuthenticateAsync
            Dim r = Await AuthenticateAsyncCore(username, password)
            If r.Success Then
                Await AuditTrail.WriteAsync(AuditModule.Login, AuditAction.LoginOk, "User", username, "Logged in", userName:=username)
            Else
                Await AuditTrail.WriteAsync(AuditModule.Login, AuditAction.LoginFailed, "User", username, r.ErrorMessage, userName:=username)
            End If
            Return r
        End Function

        Private Async Function AuthenticateAsyncCore(username As String, password As String) As Task(Of AuthenticationResult)
            Dim user = Await _userRepo.GetByUsernameAsync(username)

            ' Generic na error message - HUWAG sasabihin kung username ba o password
            ' ang mali, para hindi malaman ng gustong mang-atake kung tama ba yung
            ' username na ginamit niya.
            Dim invalidCredentials = New AuthenticationResult With {
                .Success = False,
                .ErrorMessage = "Invalid username or password."
            }

            If user Is Nothing Then
                Return invalidCredentials
            End If

            If Not user.IsActive Then
                Return New AuthenticationResult With {
                    .Success = False,
                    .ErrorMessage = $"This account has been deactivated.{vbCrLf}Please contact your administrator."
                }
            End If

            If user.LockedUntil.HasValue AndAlso user.LockedUntil.Value > DateTime.Now Then
                Return New AuthenticationResult With {
                    .Success = False,
                    .ErrorMessage = $"Account is locked. Please try again after {user.LockedUntil.Value:hh:mm tt}."
                }
            End If

            Dim isPasswordValid = PasswordHasher.VerifyPassword(password, user.PasswordHash, user.PasswordSalt)

            If Not isPasswordValid Then
                Await _userRepo.IncrementFailedLoginAsync(user.RecordId)

                Dim updatedFailCount = user.FailedLoginCount + 1
                If updatedFailCount >= MaxFailedAttempts Then
                    Await _userRepo.LockAccountAsync(user.RecordId, DateTime.Now.AddMinutes(LockoutMinutes))
                    Return New AuthenticationResult With {
                        .Success = False,
                        .ErrorMessage = $"Too many failed attempts. Account locked for {LockoutMinutes} minutes."
                    }
                End If

                Return invalidCredentials
            End If

            Await _userRepo.UpdateLastLoginAsync(user.RecordId)

            Return New AuthenticationResult With {
                .Success = True,
                .User = user
            }

        End Function

        Public Async Function VerifyCurrentUserPasswordAsync(username As String, password As String) As Task(Of PasswordCheckResult) _
            Implements IAuthenticationService.VerifyCurrentUserPasswordAsync

            If String.IsNullOrEmpty(password) Then
                Return New PasswordCheckResult With {.Success = False, .ErrorMessage = "Please enter your password."}
            End If

            Dim user = Await _userRepo.GetByUsernameAsync(username)

            If user Is Nothing OrElse Not user.IsActive Then
                Return New PasswordCheckResult With {
                    .Success = False, .CloseDialog = True,
                    .ErrorMessage = "Your account could not be verified."
                }
            End If

            If user.LockedUntil.HasValue AndAlso user.LockedUntil.Value > DateTime.Now Then
                Return New PasswordCheckResult With {
                    .Success = False, .CloseDialog = True,
                    .ErrorMessage = $"Account is locked. Please try again after {user.LockedUntil.Value:hh:mm tt}."
                }
            End If

            If PasswordHasher.VerifyPassword(password, user.PasswordHash, user.PasswordSalt) Then
                Return New PasswordCheckResult With {.Success = True}
            End If

            Await _userRepo.IncrementFailedLoginAsync(user.RecordId)

            Dim failCount = user.FailedLoginCount + 1
            If failCount >= MaxFailedAttempts Then
                Await _userRepo.LockAccountAsync(user.RecordId, DateTime.Now.AddMinutes(LockoutMinutes))
                Return New PasswordCheckResult With {
                    .Success = False, .CloseDialog = True,
                    .ErrorMessage = $"Too many failed attempts. Account locked for {LockoutMinutes} minutes."
                }
            End If

            Return New PasswordCheckResult With {
                .Success = False,
                .ErrorMessage = $"Incorrect password. {MaxFailedAttempts - failCount} attempt(s) left before the account is locked."
            }
        End Function

        ' #5 Audit: wrapper lang - ang totoong logic ay nasa ChangePasswordAsyncCore.
        Public Async Function ChangePasswordAsync(username As String, currentPassword As String, newPassword As String) As Task(Of ChangePasswordResult) _
            Implements IAuthenticationService.ChangePasswordAsync
            Dim r = Await ChangePasswordAsyncCore(username, currentPassword, newPassword)
            If r.Success Then
                Await AuditTrail.WriteAsync(AuditModule.Users, AuditAction.Update, "User", username, "Changed own password", userName:=username)
            End If
            Return r
        End Function

        Private Async Function ChangePasswordAsyncCore(username As String, currentPassword As String, newPassword As String) As Task(Of ChangePasswordResult)
            Dim user = Await _userRepo.GetByUsernameAsync(username)

            If user Is Nothing Then
                Return New ChangePasswordResult With {
                    .success = False,
                    .ErrorMessage = "User not found."
                }
            End If

            Dim isCurrentPasswordValid = PasswordHasher.VerifyPassword(
                currentPassword, user.PasswordHash, user.PasswordSalt)

            If Not isCurrentPasswordValid Then
                Return New ChangePasswordResult With {
                    .success = False,
                    .ErrorMessage = "Current password is incorrect."
                }
            End If

            If String.IsNullOrWhiteSpace(newPassword) OrElse newPassword.Length < 8 Then
                Return New ChangePasswordResult With {
                    .success = False,
                    .ErrorMessage = "New password must be at least 8 characters."
                }
            End If

            Dim hashResult = PasswordHasher.HashPassword(newPassword)

            ' Muling gamit ang ResetPasswordAsync na ginawa na natin dati para
            ' sa recovery tool - parehong operasyon naman talaga ito
            ' (i-update ang hash+salt, i-unlock kung sakaling naka-lock).
            Dim success = Await _userRepo.ResetPasswordAsync(
                user.RecordId, hashResult.Hash, hashResult.Salt)

            If success Then
                Return New ChangePasswordResult With {.success = True}
            Else
                Return New ChangePasswordResult With {
                    .success = False,
                    .ErrorMessage = "Failed to update password. Please try again."
                }
            End If

        End Function

        ' Pass-through lang - walang business rule dito. Pero dumadaan
        ' pa rin tayo sa Service layer imbes na tawagin ng Presenter
        ' diretso ang Repository, para pare-pareho ang daan ng lahat
        ' at hindi ka na magtataka mamaya kung bakit iba ang isa.
        Public Async Function GetUserPermissionsAsync(userId As Integer) _
            As Task(Of List(Of Payroll.GlobalShared.Security.UserPermission)) _
            Implements IAuthenticationService.GetUserPermissionsAsync

            Return Await _userRepo.GetUserPermissionsAsync(userId)

        End Function

    End Class

End Namespace