Imports System.IO
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Partial Public Class LoginView
    Inherits UserControl

    Private ReadOnly _viewModel As LoginViewModel

    Public Sub New()
        InitializeComponent()
        LoadBrandImages()

        _viewModel = New LoginViewModel(
            ApplicationServices.Current.Authentication,
            ApplicationServices.Current.Session,
            ApplicationServices.Current.Navigation)

        DataContext = _viewModel
        AddHandler _viewModel.RegisterRequested, AddressOf OpenRegistrationDialog
    End Sub

    Private Sub LoadBrandImages()
        Dim assetsFolder = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assetski")

        Dim backgroundPath = Path.Combine(assetsFolder, "QCULS_BG.png")
        Dim logoPath = Path.Combine(assetsFolder, "QcuLS_LOGO.png")

        Try
            If File.Exists(backgroundPath) Then
                Dim backgroundImage As New BitmapImage()
                backgroundImage.BeginInit()
                backgroundImage.CacheOption = BitmapCacheOption.OnLoad
                backgroundImage.UriSource = New Uri(backgroundPath, UriKind.Absolute)
                backgroundImage.EndInit()

                Dim backgroundBrush As New ImageBrush(backgroundImage)
                backgroundBrush.Stretch = Stretch.UniformToFill
                BrandPanel.Background = backgroundBrush
            End If

            If File.Exists(logoPath) Then
                Dim logoImage As New BitmapImage()
                logoImage.BeginInit()
                logoImage.CacheOption = BitmapCacheOption.OnLoad
                logoImage.UriSource = New Uri(logoPath, UriKind.Absolute)
                logoImage.EndInit()

                LoginLogo.Source = logoImage
                LoginLogo.Visibility = Visibility.Visible
                LogoFallback.Visibility = Visibility.Collapsed
            End If
        Catch

        End Try
    End Sub

    Private Sub OpenRegistrationDialog(sender As Object, e As EventArgs)
        Dim registrationWindow = RegisterWindow.ShowSingleInstance()

        If registrationWindow IsNot Nothing AndAlso
           registrationWindow.DialogResult = True AndAlso
           Not String.IsNullOrEmpty(registrationWindow.RegisteredStudentId) Then

            LoginCodeTextBox.Text = registrationWindow.RegisteredStudentId
            PasswordBox.Password = String.Empty

            MessageBox.Show(
                "Registration successful. Sign in with your Student ID and password.",
                "Registered",
                MessageBoxButton.OK,
                MessageBoxImage.Information)
        End If
    End Sub
End Class
