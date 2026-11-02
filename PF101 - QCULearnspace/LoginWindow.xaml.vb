Imports System.Windows
Imports System.Windows.Controls

Partial Public Class LoginView
    Inherits UserControl

    Private _registerWindow As RegisterWindow

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub ForgotPassword_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.Navigate(New ForgotPasswordView())
    End Sub

    Private Sub LoginButton_Click(sender As Object, e As RoutedEventArgs)
        Dim email = EmailTextBox.Text.Trim()
        Dim password = PasswordBox.Password

        Dim result = Auth.Authenticate(email, password)
        If result.Success Then
            Session.CurrentUser = result.User
            Try
                If result.User.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
                    AppNavigator.Navigate(New AdminWindow())
                ElseIf result.User.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) Then
                    AppNavigator.Navigate(New FacultyWindow())
                Else
                    AppNavigator.Navigate(New MainWindow())
                End If
            Catch ex As Exception
                Dim detail = ex.ToString() & vbCrLf & If(ex.InnerException IsNot Nothing, "INNER: " & ex.InnerException.ToString(), "")
                IO.File.WriteAllText(IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "admin_error.log"), detail)
                MessageBox.Show(detail, "Portal Error", MessageBoxButton.OK, MessageBoxImage.Error)
                Session.CurrentUser = Nothing
                Return
            End Try
        Else
            MessageBox.Show(result.ErrorMessage, "Sign-in failed", MessageBoxButton.OK, MessageBoxImage.Warning)
        End If
    End Sub

    Private Sub RegisterButton_Click(sender As Object, e As RoutedEventArgs)
        If _registerWindow IsNot Nothing AndAlso _registerWindow.IsVisible Then
            _registerWindow.Activate()
            Return
        End If

        _registerWindow = New RegisterWindow()
        AddHandler _registerWindow.Closed, Sub() _registerWindow = Nothing
        Dim reg = _registerWindow
        Dim dlg = AppNavigator.ShowDialog(reg)
        If dlg.HasValue AndAlso dlg.Value Then
            ' Optionally prefill username after successful registration
            If Not String.IsNullOrEmpty(reg.RegisteredEmail) Then
                EmailTextBox.Text = reg.RegisteredEmail
                PasswordBox.Password = String.Empty
                MessageBox.Show("Registration successful. You can now login.", "Registered", MessageBoxButton.OK, MessageBoxImage.Information)
            End If
        End If
    End Sub

End Class
