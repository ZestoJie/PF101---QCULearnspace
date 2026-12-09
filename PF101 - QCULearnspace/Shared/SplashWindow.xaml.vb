Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports System.Windows.Media.Imaging

Partial Public Class SplashWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        LoadBackground()
        LoadLogo()
    End Sub

    Public Async Function PlayIntroAsync() As Task
        Await FadeToAsync(1, 850)
        Await Task.Delay(1500)
    End Function

    Public Function FadeOutAsync() As Task
        Return FadeToAsync(0, 850)
    End Function

    Private Async Function FadeToAsync(
        targetOpacity As Double,
        durationMilliseconds As Integer) As Task

        Dim completion As New TaskCompletionSource(Of Boolean)()

        Dim animation As New DoubleAnimation(
            Opacity,
            targetOpacity,
            TimeSpan.FromMilliseconds(durationMilliseconds))

        AddHandler animation.Completed,
            Sub(sender, args) completion.TrySetResult(True)

        BeginAnimation(Window.OpacityProperty, animation)
        Await completion.Task
    End Function

    Private Sub LoadBackground()
        Dim backgroundPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assetski",
            "QCULS_BG.png")

        If Not File.Exists(backgroundPath) Then
            Return
        End If

        Try
            Dim image As New BitmapImage()
            image.BeginInit()
            image.CacheOption = BitmapCacheOption.OnLoad
            image.UriSource = New Uri(backgroundPath, UriKind.Absolute)
            image.EndInit()

            Dim brush As New ImageBrush(image)
            brush.Stretch = Stretch.UniformToFill

            MainBorder.Background = brush
        Catch
            MainBorder.Background = New SolidColorBrush(
                Color.FromArgb(255, 8, 12, 74))
        End Try
    End Sub

    Private Sub LoadLogo()
        Dim logoPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assetski",
            "QcuLS_LOGO.png")

        If Not File.Exists(logoPath) Then
            Return
        End If

        Try
            Dim image As New BitmapImage()
            image.BeginInit()
            image.CacheOption = BitmapCacheOption.OnLoad
            image.UriSource = New Uri(logoPath, UriKind.Absolute)
            image.EndInit()

            LogoImage.Source = image
            LogoFallback.Visibility = Visibility.Collapsed
            LogoImage.Visibility = Visibility.Visible
        Catch
            LogoImage.Source = Nothing
            LogoFallback.Visibility = Visibility.Visible
            LogoImage.Visibility = Visibility.Collapsed
        End Try
    End Sub
End Class