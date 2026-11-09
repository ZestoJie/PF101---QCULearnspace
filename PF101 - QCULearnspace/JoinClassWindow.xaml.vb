Imports System.Windows

Partial Public Class JoinClassWindow
    Inherits Window

    Public ReadOnly Property ClassCode As String
        Get
            Return ClassCodeBox.Text.Trim()
        End Get
    End Property

    Private Sub Join_Click(sender As Object, e As RoutedEventArgs)
        If String.IsNullOrWhiteSpace(ClassCode) Then
            ValidationText.Text = "Enter a class invite code."
            Return
        End If

        DialogResult = True
    End Sub
End Class
