Imports System

Namespace SalonPOS.Models

    Public Enum UserRole
        ADMIN     ' مدير نظام (صلاحيات كاملة)
        MANAGER   ' مشرف
        CASHIER   ' كاشير / بائع
        EMPLOYEE  ' موظف / فني
    End Enum

    Public Class User
        Public Property Id As Integer
        Public Property Username As String
        Public Property PasswordHash As String
        Public Property DisplayName As String
        Public Property Role As UserRole
        Public Property IsActive As Boolean = True
        Public Property PermissionsJson As String = ""
        Public Property CreatedAt As DateTime = DateTime.Now

        ' Roles Arabic Display
        Public ReadOnly Property RoleArabic As String
            Get
                Select Case Role
                    Case UserRole.ADMIN
                        Return "مدير النظام"
                    Case UserRole.MANAGER
                        Return "مشرف عام"
                    Case UserRole.CASHIER
                        Return "كاشير / بائع"
                    Case UserRole.EMPLOYEE
                        Return "فني / موظف"
                    Case Else
                        Return "مستخدم"
                End Select
            End Get
        End Property

        Public Function HasPermission(permName As String) As Boolean
            If Role = UserRole.ADMIN Then Return True

            If permName = "Employees" Then
                Return HasPermission("ManageEmployees") OrElse HasPermission("Attendance") OrElse HasPermission("Payroll")
            End If

            If Not String.IsNullOrWhiteSpace(PermissionsJson) Then
                If PermissionsJson.Contains($"""{permName}"":true") OrElse PermissionsJson.Contains($"""{permName}"": true") Then
                    Return True
                End If
                If PermissionsJson.Contains($"""{permName}"":false") OrElse PermissionsJson.Contains($"""{permName}"": false") Then
                    Return False
                End If
            End If

            ' Default permissions per role when JSON is empty
            If Role = UserRole.MANAGER Then Return True
            If Role = UserRole.CASHIER Then
                Select Case permName
                    Case "POS", "Customers", "Expenses", "Shifts", "Attendance"
                        Return True
                    Case Else
                        Return False
                End Select
            End If
            Return permName = "POS"
        End Function
    End Class

End Namespace
