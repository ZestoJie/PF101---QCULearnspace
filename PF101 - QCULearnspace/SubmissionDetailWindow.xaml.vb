Imports System.Windows

Partial Public Class SubmissionDetailWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        InitializeViewModel(0)
    End Sub

    Public Sub New(submissionId As Integer)
        InitializeComponent()
        InitializeViewModel(submissionId)
    End Sub

    Private Sub InitializeViewModel(submissionId As Integer)
        Dim viewModel As New SubmissionDetailViewModel(submissionId,
                                                       ApplicationServices.Current.Session,
                                                       ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.CloseRequested, Sub(sender, args) Close()
    End Sub
End Class