Imports System.Windows
Imports System.Windows.Controls

Partial Public Class LoginView
    Inherits UserControl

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
        Dim registrationWindow = RegisterWindow.ShowSingleInstance()
        If registrationWindow IsNot Nothing AndAlso registrationWindow.DialogResult = True Then
            If Not String.IsNullOrEmpty(registrationWindow.RegisteredStudentId) Then
                LoginCodeTextBox.Text = registrationWindow.RegisteredStudentId
                PasswordBox.Password = String.Empty
                MessageBox.Show("Registration successful. Sign in with your Student ID and password.", "Registered", MessageBoxButton.OK, MessageBoxImage.Information)
            End If
        End If
    End Sub

End Class
