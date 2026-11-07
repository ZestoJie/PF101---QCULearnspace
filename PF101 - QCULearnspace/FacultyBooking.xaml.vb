Imports System.Windows

Partial Public Class FacultyBookingWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New FacultyBookingViewModel(ApplicationServices.Current.Database,
                                                     ApplicationServices.Current.Session,
                                                     ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.CloseRequested, Sub(sender, args) Close()
    End Sub
End Class
