Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input

Partial Public Class CoursesWindow
    Inherits UserControl

    Private ReadOnly _viewModel As CoursesViewModel

    Public Sub New()
        InitializeComponent()
        _viewModel = New CoursesViewModel(ApplicationServices.Current.Database,
                                          ApplicationServices.Current.Session,
                                          ApplicationServices.Current.Navigation)
        DataContext = _viewModel
        AddHandler _viewModel.InviteCodeCopyRequested, AddressOf CopyInviteCode
        AddHandler PreviewKeyDown, AddressOf CoursesWindow_PreviewKeyDown
    End Sub

    Private Sub CoursesWindow_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then _viewModel.ClosePopups()
    End Sub

    Private Sub CopyInviteCode(sender As Object, e As InviteCodeEventArgs)
        Clipboard.SetText(e.InviteCode)
        _viewModel.StatusText = "Invite code copied. Share it with your students."
    End Sub
End Class
