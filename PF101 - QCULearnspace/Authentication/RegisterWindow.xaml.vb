Imports System.Windows

Partial Public Class RegisterWindow
    Inherits Window

    Private Shared _activeRegistrationWindow As RegisterWindow
    Private ReadOnly _viewModel As RegisterViewModel

    Public ReadOnly Property RegisteredStudentId As String
        Get
            Return _viewModel.RegisteredStudentId
        End Get
    End Property

    Private Sub New()
        InitializeComponent()
        _viewModel = New RegisterViewModel(ApplicationServices.Current.Authentication)
        DataContext = _viewModel
        AddHandler _viewModel.CloseRequested, AddressOf CloseDialog
    End Sub

    Public Shared Function ShowSingleInstance() As RegisterWindow
        Dim existingWindow = _activeRegistrationWindow
        If existingWindow Is Nothing AndAlso Application.Current IsNot Nothing Then
            For Each window As Window In Application.Current.Windows
                existingWindow = TryCast(window, RegisterWindow)
                If existingWindow IsNot Nothing Then Exit For
            Next
        End If

        If existingWindow IsNot Nothing AndAlso existingWindow.IsVisible Then
            If existingWindow.WindowState = WindowState.Minimized Then existingWindow.WindowState = WindowState.Normal
            existingWindow.Activate()
            Return Nothing
        End If

        Dim registrationWindow As New RegisterWindow()
        _activeRegistrationWindow = registrationWindow

        Try
            ApplicationServices.Current.Navigation.ShowDialog(registrationWindow)
            Return registrationWindow
        Finally
            If ReferenceEquals(_activeRegistrationWindow, registrationWindow) Then
                _activeRegistrationWindow = Nothing
            End If
        End Try
    End Function

    Private Sub CloseDialog(sender As Object, e As EventArgs)
        DialogResult = _viewModel.DialogResult
        Close()
    End Sub
End Class
