' File: Modules/MainMenu/Employee/Services/EmployeeImportService.vb
' Employee > Import: basahin ang file -> i-validate (preview) -> i-save lahat sa isang transaction.

Namespace Employee.Services

    Public Class EmployeeImportService

        Private ReadOnly _repo As New Data.EmployeeImportRepository()

        ''' <summary>
        ''' Kailangan ng Edit sa Employee Profile AT sa Employee Salary (may Basic Salary/Daily Rate ang import).
        ''' </summary>
        Public Shared Function CanImport() As Boolean
            Return GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees) AndAlso
                   GlobalShared.Security.PermissionService.CanEdit(GlobalShared.Constants.ModuleCodes.Main_Employees_Salary)
        End Function

        Public Function GetReferenceDataAsync() As Task(Of Models.EmployeeImportReferenceData)
            Return _repo.GetReferenceDataAsync()
        End Function

        Public Function ReadFile(filePath As String) As EmployeeImportReadResult
            Return EmployeeImportExcel.Read(filePath)
        End Function

        Public Sub Validate(rows As List(Of Models.EmployeeImportRow),
                            reference As Models.EmployeeImportReferenceData,
                            options As Models.EmployeeImportOptions)
            EmployeeImportValidator.ValidateAll(rows, reference, options, Date.Today)
        End Sub

        Public Async Function ImportAsync(rows As List(Of Models.EmployeeImportRow)) As Task(Of Models.EmployeeImportResult)

            If Not CanImport() Then
                Throw New UnauthorizedAccessException("You need Edit access to Employee Profile and Employee Salary to import employees.")
            End If
            If rows Is Nothing OrElse rows.Count = 0 Then Throw New InvalidOperationException("Nothing to import.")

            Dim bad = rows.Where(Function(r) r.Status = Models.EmployeeImportRowStatus.Error).ToList()
            If bad.Count > 0 Then
                Throw New InvalidOperationException($"{bad.Count} row(s) still have errors. Fix the file and Validate again.")
            End If
            If Not rows.Any(Function(r) r.Status = Models.EmployeeImportRowStatus.New OrElse r.Status = Models.EmployeeImportRowStatus.Update) Then
                Throw New InvalidOperationException("Nothing to import (all rows are skipped).")
            End If

            Return Await _repo.ImportAsync(rows, GlobalShared.Constants.AppSession.CurrentUser)
        End Function

        Public Sub WriteTemplate(filePath As String, reference As Models.EmployeeImportReferenceData)
            EmployeeImportExcel.WriteTemplate(filePath, reference)
        End Sub

    End Class

End Namespace
