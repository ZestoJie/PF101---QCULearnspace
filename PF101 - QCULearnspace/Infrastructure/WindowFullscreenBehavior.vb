Imports System.Runtime.CompilerServices
Imports System.Windows
Imports System.Windows.Input

Public Module WindowFullscreenBehavior
    Private ReadOnly OriginalStates As New ConditionalWeakTable(Of Window, WindowStateSnapshot)()

    Public Sub Initialize()
        EventManager.RegisterClassHandler(GetType(Window), FrameworkElement.LoadedEvent, New RoutedEventHandler(AddressOf Window_Loaded))
    End Sub

    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        Dim window = TryCast(sender, Window)
        Dim existing As WindowStateSnapshot = Nothing
        If window Is Nothing OrElse OriginalStates.TryGetValue(window, existing) Then Return

        OriginalStates.Add(window, New WindowStateSnapshot With {
            .Style = window.WindowStyle,
            .ResizeMode = window.ResizeMode,
            .State = window.WindowState,
            .Width = window.Width,
            .Height = window.Height,
            .Left = window.Left,
            .Top = window.Top
        })

        AddHandler window.PreviewKeyDown, AddressOf Window_KeyDown
        window.WindowStyle = WindowStyle.None
        window.ResizeMode = ResizeMode.NoResize
        window.WindowState = WindowState.Maximized
    End Sub

    Private Sub Window_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Escape Then Return

        Dim window = TryCast(sender, Window)
        Dim original As WindowStateSnapshot = Nothing
        If window Is Nothing OrElse Not OriginalStates.TryGetValue(window, original) Then Return

        window.WindowState = WindowState.Normal
        window.WindowStyle = original.Style
        window.ResizeMode = original.ResizeMode
        window.Width = original.Width
        window.Height = original.Height
        window.Left = original.Left
        window.Top = original.Top
        window.WindowState = original.State
        OriginalStates.Remove(window)
        RemoveHandler window.PreviewKeyDown, AddressOf Window_KeyDown
    End Sub

    Private Class WindowStateSnapshot
        Public Property Style As WindowStyle
        Public Property ResizeMode As ResizeMode
        Public Property State As WindowState
        Public Property Width As Double
        Public Property Height As Double
        Public Property Left As Double
        Public Property Top As Double
    End Class
End Module
