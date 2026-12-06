Imports System

Namespace SalonPOS.Models

    Public Class ExpenseCategory
        Public Property Id As Integer
        Public Property Name As String = ""
        Public Property DisplayOrder As Integer = 1
        Public Property IsActive As Boolean = True
        Public Property CreatedAt As DateTime = DateTime.Now
    End Class

End Namespace
