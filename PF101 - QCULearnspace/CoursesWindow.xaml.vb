Imports System.Windows
Imports System.Windows.Controls

Partial Public Class CoursesWindow
    Inherits UserControl

    Private ReadOnly _viewModel As CoursesViewModel

    Public Sub New()
        InitializeComponent()
        _viewModel = New CoursesViewModel(ApplicationServices.Current.Database,
                                          ApplicationServices.Current.Session,
                                          ApplicationServices.Current.Navigation)
        DataContext = _viewModel
        AddHandler _viewModel.CreateCourseRequested, AddressOf CreateCourseDialog
        AddHandler _viewModel.JoinClassRequested, AddressOf JoinClassDialog
        AddHandler _viewModel.InviteCodeCopyRequested, AddressOf CopyInviteCode
    End Sub

    Private Sub JoinClassDialog(sender As Object, e As EventArgs)
        Dim joinWindow As New JoinClassWindow() With {.Owner = Window.GetWindow(Me)}
        If joinWindow.ShowDialog() = True Then _viewModel.JoinClass(joinWindow.ClassCode)
    End Sub

    Private Sub CreateCourseDialog(sender As Object, e As EventArgs)
        Dim createWindow As New CreateCourseWindow() With {.Owner = Window.GetWindow(Me)}
        createWindow.ShowDialog()
        _viewModel.ReloadCourses()
    End Sub

    Private Sub CopyInviteCode(sender As Object, e As InviteCodeEventArgs)
        Clipboard.SetText(e.InviteCode)
        _viewModel.StatusText = "Invite code copied. Share it with your students."
    End Sub
End Class