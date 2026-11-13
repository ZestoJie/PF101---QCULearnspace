Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows
Imports System.Windows.Media.Animation
Imports System.Windows.Media.Imaging

Partial Public Class SplashWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        LoadLogo()
    End Sub

    Public Async Function PlayIntroAsync() As Task
        Await FadeToAsync(1, 850)
        Await Task.Delay(1500)
    End Function

    Public Function FadeOutAsync() As Task
        Return FadeToAsync(0, 850)
    End Function

    Private Async Function FadeToAsync(targetOpacity As Double, durationMilliseconds As Integer) As Task
        Dim completion As New TaskCompletionSource(Of Boolean)()
        Dim animation As New DoubleAnimation(Opacity, targetOpacity, TimeSpan.FromMilliseconds(durationMilliseconds))
        AddHandler animation.Completed, Sub(sender, args) completion.TrySetResult(True)
        BeginAnimation(Window.OpacityProperty, animation)
        Await completion.Task
    End Function

    Private Sub LoadLogo()
        Dim logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "SplashLogo.png")
        If Not File.Exists(logoPath) Then Return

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
        End Try
    End Sub
End Class
