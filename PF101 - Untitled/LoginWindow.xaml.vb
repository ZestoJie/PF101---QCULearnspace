Imports System.Windows

Partial Public Class LoginWindow
    Inherits Window

    Private _registerWindow As RegisterWindow

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub LoginButton_Click(sender As Object, e As RoutedEventArgs)
        Dim username = UsernameTextBox.Text.Trim()
        Dim password = PasswordBox.Password

        Dim result = Auth.Authenticate(username, password)
        If result.Item1 Then
            Session.CurrentUser = New Session.UserInfo With {.Username = username, .Role = result.Item2}
            DialogResult = True
            Close()
        Else
            MessageBox.Show("Invalid username or password.", "Login failed", MessageBoxButton.OK, MessageBoxImage.Warning)
        End If
    End Sub

    Private Sub RegisterButton_Click(sender As Object, e As RoutedEventArgs)
        If _registerWindow IsNot Nothing AndAlso _registerWindow.IsVisible Then
            _registerWindow.Activate()
            Return
        End If

        _registerWindow = New RegisterWindow With {.Owner = Me}
        AddHandler _registerWindow.Closed, Sub() _registerWindow = Nothing
        Dim reg = _registerWindow
        Dim dlg = reg.ShowDialog()
        If dlg.HasValue AndAlso dlg.Value Then
            ' Optionally prefill username after successful registration
            If Not String.IsNullOrEmpty(reg.RegisteredUsername) Then
                UsernameTextBox.Text = reg.RegisteredUsername
                PasswordBox.Password = String.Empty
                MessageBox.Show("Registration successful. You can now login.", "Registered", MessageBoxButton.OK, MessageBoxImage.Information)
            End If
        End If
    End Sub

End Class
