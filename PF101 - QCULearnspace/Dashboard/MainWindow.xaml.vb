Imports System.Windows
Imports System.Windows.Controls

Partial Public Class MainWindow
    Inherits UserControl

    Private _registrationWindow As RegisterWindow

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New MainViewModel(ApplicationServices.Current.Database,
                                           ApplicationServices.Current.Session,
                                           ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.RegisterRequested, AddressOf ShowRegistrationDialog
    End Sub

    Private Sub ShowRegistrationDialog(sender As Object, e As EventArgs)
        If _registrationWindow IsNot Nothing AndAlso _registrationWindow.IsVisible Then
            _registrationWindow.Activate()
            Return
        End If

        _registrationWindow = New RegisterWindow()
        AddHandler _registrationWindow.Closed, Sub() _registrationWindow = Nothing

        If ApplicationServices.Current.Navigation.ShowDialog(_registrationWindow) = True Then
            MessageBox.Show("Registration successful. You can now sign in.",
                            "Account created",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information)
        End If
    End Sub
End Class