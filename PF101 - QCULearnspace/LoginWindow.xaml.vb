Imports System.Windows
Imports System.Windows.Controls

Partial Public Class LoginView
    Inherits UserControl

    Private _registerWindow As RegisterWindow
    Private ReadOnly _viewModel As LoginViewModel

    Public Sub New()
        InitializeComponent()
        _viewModel = New LoginViewModel(ApplicationServices.Current.Authentication,
                                        ApplicationServices.Current.Session,
                                        ApplicationServices.Current.Navigation)
        DataContext = _viewModel
        AddHandler _viewModel.RegisterRequested, AddressOf OpenRegistrationDialog
    End Sub

    Private Sub OpenRegistrationDialog(sender As Object, e As EventArgs)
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
