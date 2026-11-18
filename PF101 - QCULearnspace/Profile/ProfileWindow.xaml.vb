Imports System.Windows

Partial Public Class ProfileWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New ProfileViewModel(ApplicationServices.Current.Database,
                                              ApplicationServices.Current.Authentication,
                                              ApplicationServices.Current.Session,
                                              ApplicationServices.Current.Navigation)
        DataContext = viewModel
    End Sub
End Class
