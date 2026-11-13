Imports System.Windows

Partial Public Class ProfileWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New ProfileViewModel(ApplicationServices.Current.Database,
                                              ApplicationServices.Current.Authentication,
                                              ApplicationServices.Current.Session,
                                              ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.CloseRequested, Sub(sender, args) Close()
    End Sub
End Class
