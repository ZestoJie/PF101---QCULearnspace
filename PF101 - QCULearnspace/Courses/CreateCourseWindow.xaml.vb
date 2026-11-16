Imports MySql.Data.MySqlClient
Imports System.Windows

Partial Public Class CreateCourseWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New CreateCourseViewModel(ApplicationServices.Current.Database,
                                                   ApplicationServices.Current.Session)
        DataContext = viewModel
        AddHandler viewModel.CloseRequested, Sub(sender, args) Close()
    End Sub
End Class