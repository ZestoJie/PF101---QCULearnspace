
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class FacultyWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()

        Dim viewModel As New FacultyViewModel(
            ApplicationServices.Current.Database,
            ApplicationServices.Current.Session,
            ApplicationServices.Current.Navigation)

        DataContext = viewModel

        If Not viewModel.HasAccess Then
            MessageBox.Show(
                viewModel.ErrorMessage,
                "Access denied",
                MessageBoxButton.OK,
                MessageBoxImage.Warning)

            ApplicationServices.Current.Navigation.NavigateToLogin()
        End If
    End Sub
End Class
