Imports System.Windows
Imports System.Windows.Controls

Partial Public Class MainWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New MainViewModel(ApplicationServices.Current.Database,
                                           ApplicationServices.Current.Session,
                                           ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.RegisterRequested, AddressOf ShowRegistrationDialog
    End Sub

    Private Sub ShowRegistrationDialog(sender As Object, e As EventArgs)
        Dim registrationWindow = RegisterWindow.ShowSingleInstance()
        If registrationWindow IsNot Nothing AndAlso registrationWindow.DialogResult = True Then
            MessageBox.Show("Registration successful. You can now sign in.",
                            "Account created",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information)
        End If
    End Sub
End Class