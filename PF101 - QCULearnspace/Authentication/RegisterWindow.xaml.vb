Imports System.Windows

Partial Public Class RegisterWindow
    Inherits Window

    Private ReadOnly _viewModel As RegisterViewModel

    Public ReadOnly Property RegisteredStudentId As String
        Get
            Return _viewModel.RegisteredStudentId
        End Get
    End Property

    Public Sub New()
        InitializeComponent()
        _viewModel = New RegisterViewModel(ApplicationServices.Current.Authentication)
        DataContext = _viewModel
        AddHandler _viewModel.CloseRequested, AddressOf CloseDialog
    End Sub

    Private Sub CloseDialog(sender As Object, e As EventArgs)
        DialogResult = _viewModel.DialogResult
        Close()
    End Sub
End Class
