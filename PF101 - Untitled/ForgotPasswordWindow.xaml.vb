Partial Public Class ForgotPasswordWindow

    Inherits Window

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub ResetPassword_Click(sender As Object, e As RoutedEventArgs)

        Dim email As String = txtEmail.Text.Trim()
        Dim newPassword As String = txtNewPassword.Password
        Dim confirmPassword As String = txtConfirmPassword.Password

        If String.IsNullOrWhiteSpace(email) OrElse
           String.IsNullOrWhiteSpace(newPassword) OrElse
           String.IsNullOrWhiteSpace(confirmPassword) Then

            MessageBox.Show("Please complete all fields.")
            Return
        End If

        If newPassword <> confirmPassword Then
            MessageBox.Show("Passwords do not match.")
            Return
        End If

        Dim message As String = ""

        If Auth.ResetPassword(email, newPassword, message) Then

            MessageBox.Show(message, "Success",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information)

            Dim login As New LoginWindow()
            login.Show()
            Me.Close()

        Else

            MessageBox.Show(message, "Password Reset Failed",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning)

        End If

    End Sub

    Private Sub BackToLogin_Click(sender As Object, e As RoutedEventArgs)

        Dim login As New LoginWindow()
        login.Show()
        Me.Close()

    End Sub

End Class