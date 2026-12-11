Imports System.Windows
Imports System.IO
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Partial Public Class RegisterWindow
    Inherits Window

    Private Shared _activeRegistrationWindow As RegisterWindow
    Private ReadOnly _viewModel As RegisterViewModel

    Public ReadOnly Property RegisteredStudentId As String
        Get
            Return _viewModel.RegisteredStudentId
        End Get
    End Property

    Private Sub New()
        InitializeComponent()
        LoadBrandImages()
        _viewModel = New RegisterViewModel(ApplicationServices.Current.Authentication)
        DataContext = _viewModel
        AddHandler _viewModel.CloseRequested, AddressOf CloseDialog
    End Sub

    Private Sub LoadBrandImages()
        Dim assetsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assetski")
        Dim backgroundPath = Path.Combine(assetsFolder, "QCULS_BG.png")
        Dim logoPath = Path.Combine(assetsFolder, "QcuLS_LOGO.png")

        Try
            If File.Exists(backgroundPath) Then
                Dim backgroundImage As New BitmapImage()
                backgroundImage.BeginInit()
                backgroundImage.CacheOption = BitmapCacheOption.OnLoad
                backgroundImage.UriSource = New Uri(backgroundPath, UriKind.Absolute)
                backgroundImage.EndInit()
                Dim backgroundBrush As New ImageBrush(backgroundImage) With {.Stretch = Stretch.UniformToFill}
                BrandPanel.Background = backgroundBrush
            End If

            If File.Exists(logoPath) Then
                Dim logoImage As New BitmapImage()
                logoImage.BeginInit()
                logoImage.CacheOption = BitmapCacheOption.OnLoad
                logoImage.UriSource = New Uri(logoPath, UriKind.Absolute)
                logoImage.EndInit()
                RegisterLogo.Source = logoImage
                RegisterLogo.Visibility = Visibility.Visible
                LogoFallback.Visibility = Visibility.Collapsed
            End If
        Catch
        End Try
    End Sub

    Public Shared Function ShowSingleInstance() As RegisterWindow
        Dim existingWindow = _activeRegistrationWindow
        If existingWindow Is Nothing AndAlso Application.Current IsNot Nothing Then
            For Each window As Window In Application.Current.Windows
                existingWindow = TryCast(window, RegisterWindow)
                If existingWindow IsNot Nothing Then Exit For
            Next
        End If

        If existingWindow IsNot Nothing AndAlso existingWindow.IsVisible Then
            If existingWindow.WindowState = WindowState.Minimized Then existingWindow.WindowState = WindowState.Normal
            existingWindow.Activate()
            Return Nothing
        End If

        Dim registrationWindow As New RegisterWindow()
        _activeRegistrationWindow = registrationWindow

        Try
            ApplicationServices.Current.Navigation.ShowDialog(registrationWindow)
            Return registrationWindow
        Finally
            If ReferenceEquals(_activeRegistrationWindow, registrationWindow) Then
                _activeRegistrationWindow = Nothing
            End If
        End Try
    End Function

    Private Sub CloseDialog(sender As Object, e As EventArgs)
        DialogResult = _viewModel.DialogResult
        Close()
    End Sub
End Class
