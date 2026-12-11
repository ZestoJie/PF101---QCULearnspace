Imports System.IO

Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Partial Public Class FacultyWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        LoadWelcomeBanner()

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

    Private Sub LoadWelcomeBanner()
        Dim imagePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assetski",
            "QCULS_BG.png")

        If Not File.Exists(imagePath) Then
            Return
        End If

        Try
            Dim image As New BitmapImage()
            image.BeginInit()
            image.CacheOption = BitmapCacheOption.OnLoad
            image.UriSource = New Uri(imagePath, UriKind.Absolute)
            image.EndInit()

            Dim brush As New ImageBrush(image)
            brush.Stretch = Stretch.UniformToFill
            WelcomeBanner.Background = brush
        Catch
            WelcomeBanner.Background =
                New SolidColorBrush(Color.FromRgb(&H8, &HD, &H48))
        End Try
    End Sub
End Class
