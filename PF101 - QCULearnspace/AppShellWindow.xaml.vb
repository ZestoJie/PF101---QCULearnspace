Imports System.Windows
Imports System.Windows.Controls

Partial Public Class AppShellWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
    End Sub

    Public Sub NavigateTo(view As UserControl)
        ScreenHost.Content = view
    End Sub
End Class
