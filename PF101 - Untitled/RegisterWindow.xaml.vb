Imports System.Windows

Partial Public Class RegisterWindow
    Inherits Window

    Public RegisteredUsername As String = String.Empty

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub RegisterButton_Click(sender As Object, e As RoutedEventArgs)
        Dim username = UsernameTextBox.Text.Trim()
        Dim password = PasswordBox.Password
        Dim confirm = ConfirmBox.Password

        If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrEmpty(password) Then
            MessageBox.Show("Username and password are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        If password <> confirm Then
            MessageBox.Show("Passwords do not match.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim msg As String = String.Empty
        Dim ok = Auth.CreateUser(username, password, "user", msg)
        If ok Then
            RegisteredUsername = username
            DialogResult = True
            Close()
        Else
            MessageBox.Show("Registration failed: " & msg, "Error", MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Sub

    Private Sub CancelButton_Click(sender As Object, e As RoutedEventArgs)
        DialogResult = False
        Close()
    End Sub

End Class
