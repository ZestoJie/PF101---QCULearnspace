Imports System.Windows

Partial Public Class RegisterWindow
    Inherits Window

    Public RegisteredEmail As String = String.Empty

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub RegisterButton_Click(sender As Object, e As RoutedEventArgs)
        Dim fullName = FullNameTextBox.Text.Trim()
        Dim email = EmailTextBox.Text.Trim()
        Dim password = PasswordBox.Password
        Dim confirm = ConfirmBox.Password

        If String.IsNullOrWhiteSpace(fullName) OrElse String.IsNullOrWhiteSpace(email) OrElse String.IsNullOrEmpty(password) Then
            MessageBox.Show("Full name, email, and password are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        If Not email.Contains("@") Then
            MessageBox.Show("Enter a valid email address.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        If password <> confirm Then
            MessageBox.Show("Passwords do not match.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim msg As String = String.Empty
        Dim ok = Auth.CreateUser(fullName, email, password, msg)
        If ok Then
            RegisteredEmail = email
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
