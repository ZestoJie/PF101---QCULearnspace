Imports System.Windows

Partial Public Class AnnouncementsWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        DataContext = New AnnouncementsViewModel()
    End Sub
End Class