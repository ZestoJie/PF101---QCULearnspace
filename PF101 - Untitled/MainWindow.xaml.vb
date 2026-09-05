Imports System.ComponentModel
Imports System.Windows

Partial Public Class MainWindow
    Inherits Window

    Private _loginWindow As LoginWindow
    Private _registerWindow As RegisterWindow
    Private _databaseTestingWindow As DatabaseTesting

    Public Sub New()
        InitializeComponent()
        UpdateUIState()
    End Sub

    Private Sub UpdateUIState()
        If Session.CurrentUser Is Nothing Then
            UserStatusText.Text = "Not logged in"
            LoginButton.Visibility = Visibility.Visible
            RegisterButton.Visibility = Visibility.Visible
            LogoutButton.Visibility = Visibility.Collapsed
            OpenDbTest_btn.IsEnabled = False
        Else
            UserStatusText.Text = Session.CurrentUser.Username & " (" & Session.CurrentUser.Role & ")"
            LoginButton.Visibility = Visibility.Collapsed
            RegisterButton.Visibility = Visibility.Collapsed
            LogoutButton.Visibility = Visibility.Visible
            OpenDbTest_btn.IsEnabled = True
        End If
    End Sub

    Private Sub LoginButton_Click(sender As Object, e As RoutedEventArgs)
        If _loginWindow IsNot Nothing AndAlso _loginWindow.IsVisible Then
            _loginWindow.Activate()
            Return
        End If

        _loginWindow = New LoginWindow With {.Owner = Me}
        AddHandler _loginWindow.Closed, Sub() _loginWindow = Nothing
        Dim dlg = _loginWindow.ShowDialog()
        If dlg.HasValue AndAlso dlg.Value Then
            UpdateUIState()
        End If
    End Sub

    Private Sub RegisterButton_Click(sender As Object, e As RoutedEventArgs)
        If _registerWindow IsNot Nothing AndAlso _registerWindow.IsVisible Then
            _registerWindow.Activate()
            Return
        End If

        _registerWindow = New RegisterWindow With {.Owner = Me}
        AddHandler _registerWindow.Closed, Sub() _registerWindow = Nothing
        Dim dlg = _registerWindow.ShowDialog()
        If dlg.HasValue AndAlso dlg.Value Then
            MessageBox.Show("Registration successful. Please login.", "Registered", MessageBoxButton.OK, MessageBoxImage.Information)
        End If
    End Sub

    Private Sub LogoutButton_Click(sender As Object, e As RoutedEventArgs)
        Session.CurrentUser = Nothing
        UpdateUIState()
    End Sub

    Private Sub OpenDbTest(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing Then
            MessageBox.Show("Please login first.", "Authentication required", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        If _databaseTestingWindow IsNot Nothing AndAlso _databaseTestingWindow.IsVisible Then
            _databaseTestingWindow.Activate()
            Return
        End If

        _databaseTestingWindow = New DatabaseTesting With {.Owner = Me}
        AddHandler _databaseTestingWindow.Closed, Sub() _databaseTestingWindow = Nothing
        _databaseTestingWindow.Show()
    End Sub
End Class