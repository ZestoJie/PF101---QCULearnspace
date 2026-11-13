Imports Microsoft.Win32
Imports System.Windows.Controls

Partial Public Class ClassDetailsWindow
    Inherits UserControl

    Private ReadOnly _viewModel As ClassDetailsViewModel

    Public Sub New(courseId As Integer, Optional selectedActivityId As Integer? = Nothing)
        InitializeComponent()
        _viewModel = New ClassDetailsViewModel(courseId,
                                               ApplicationServices.Current.Database,
                                               ApplicationServices.Current.Session,
                                               selectedActivityId)
        DataContext = _viewModel
        AddHandler _viewModel.CopyInviteCodeRequested, Sub(sender, args) Clipboard.SetText(_viewModel.InviteCode)
    End Sub

    Private Sub BrowseMaterial_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then _viewModel.MaterialPath = dialog.FileName
    End Sub
End Class