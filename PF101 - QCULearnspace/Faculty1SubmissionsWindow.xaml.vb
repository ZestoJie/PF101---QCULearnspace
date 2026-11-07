Imports System
Imports System.Windows

Partial Class SubmissionsWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New SubmissionsViewModel(ApplicationServices.Current.Session,
                                                  ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.CloseRequested, Sub(sender, args) Close()
    End Sub
End Class