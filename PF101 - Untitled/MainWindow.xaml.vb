Imports System.ComponentModel
Imports System.Windows

Class MainWindow
    Public Sub New()
        InitializeComponent()

        ' Prevent runtime-only initialization from running inside the XAML designer
        If DesignerProperties.GetIsInDesignMode(Me) Then
            Return
        End If

        ' No auto-launch on startup. Keep MainWindow as the application's main window.
    End Sub

    Private Sub OpenDbTest(sender As Object, e As RoutedEventArgs)
        Dim win = New DatabaseTesting()
        win.Owner = Me
        ' Hide this main menu while DatabaseTesting is open and show it again when the DB window closes
        AddHandler win.Closed, Sub(s, args) Me.Show()
        Me.Hide()
        win.Show()
    End Sub
End Class
