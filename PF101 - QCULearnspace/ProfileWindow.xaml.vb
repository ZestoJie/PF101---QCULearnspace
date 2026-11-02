
Imports System.Windows

Partial Public Class ProfileWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()

        ' Sample faculty information
        ProfileName.Text = "Juan Dela Cruz"
        FullNameTextBox.Text = "Juan Dela Cruz"
        EmailTextBox.Text = "juan.delacruz@qcu.edu.ph"
        RoleTextBox.Text = "Faculty"
        PhoneTextBox.Text = "09XXXXXXXXX"

    End Sub

    Private Sub SaveProfile_Click(sender As Object, e As RoutedEventArgs)

        If String.IsNullOrWhiteSpace(FullNameTextBox.Text) OrElse
           String.IsNullOrWhiteSpace(EmailTextBox.Text) OrElse
           String.IsNullOrWhiteSpace(PhoneTextBox.Text) Then

            MessageBox.Show("Please complete all account information.")
            Return

        End If

        ProfileName.Text = FullNameTextBox.Text

        MessageBox.Show("Profile updated successfully!")

    End Sub

    Private Sub ChangePassword_Click(sender As Object, e As RoutedEventArgs)

        If CurrentPasswordBox.Password = "" OrElse
           NewPasswordBox.Password = "" OrElse
           ConfirmPasswordBox.Password = "" Then

            MessageBox.Show("Please complete all password fields.")
            Return

        End If

        If NewPasswordBox.Password <> ConfirmPasswordBox.Password Then

            MessageBox.Show("New passwords do not match.")
            Return

        End If

        If NewPasswordBox.Password.Length < 8 Then

            MessageBox.Show("Password must contain at least 8 characters.")
            Return

        End If

        MessageBox.Show("Password validation successful. Database connection is not yet implemented.")

        CurrentPasswordBox.Clear()
        NewPasswordBox.Clear()
        ConfirmPasswordBox.Clear()

    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.Logout(Me)
    End Sub

End Class
