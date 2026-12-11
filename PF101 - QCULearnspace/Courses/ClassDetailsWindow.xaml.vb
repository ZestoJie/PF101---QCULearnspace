Imports Microsoft.Win32
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input

Partial Public Class ClassDetailsWindow
    Inherits UserControl

    Private ReadOnly _viewModel As ClassDetailsViewModels

    Public Sub New(courseId As Integer,
                   Optional selectedActivityId As Integer? = Nothing,
                   Optional initialTabIndex As Integer? = Nothing)
        InitializeComponent()
        Dim services = ApplicationServices.Current
        Dim repository As IClassDetailsRepository = New ClassDetailsRepository(services.Database)
        _viewModel = New ClassDetailsViewModels(courseId,
                                               services.Session,
                                               repository,
                                               New SubmissionFileService(repository),
                                               New QuizService(services.Database),
                                               New FilePreviewService(),
                                               New ClassDetailsFilterService(),
                                               selectedActivityId,
                                               initialTabIndex)
        DataContext = _viewModel
        AddHandler _viewModel.CopyInviteCodeRequested, Sub(sender, args) Clipboard.SetText(_viewModel.InviteCode)
        AddHandler PreviewKeyDown, AddressOf ClassDetailsWindow_PreviewKeyDown
    End Sub

    Private Sub ClassDetailsWindow_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then _viewModel.ClosePopupCommand.Execute(Nothing)
    End Sub

    Private Sub BrowseMaterial_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then
            Try
                _viewModel.SelectMaterialFile(dialog.FileName)
            Catch ex As Exception
                MessageBox.Show(ex.Message, "Material Upload Error", MessageBoxButton.OK, MessageBoxImage.Warning)
            End Try
        End If
    End Sub

    Private Sub BrowseActivityAttachment_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then
            Try
                _viewModel.SelectActivityAttachment(dialog.FileName)
            Catch ex As Exception
                MessageBox.Show(ex.Message, "Attachment Upload Error", MessageBoxButton.OK, MessageBoxImage.Warning)
            End Try
        End If
    End Sub

    Private Sub BrowseSubmission_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then _viewModel.SelectSubmissionFile(dialog.FileName)
    End Sub

    Private Sub MaterialSearchBox_TextChanged(sender As Object, e As TextChangedEventArgs)
        MaterialSearchPlaceholder.Visibility = If(String.IsNullOrWhiteSpace(MaterialSearchBox.Text),
                                                  Visibility.Visible,
                                                  Visibility.Collapsed)

        Dim materials = _viewModel.Materials
        If materials Is Nothing Then Return

        Dim search = If(MaterialSearchBox.Text, String.Empty).Trim().Replace("'", "''")
        If String.IsNullOrWhiteSpace(search) Then
            materials.RowFilter = String.Empty
            Return
        End If

        Dim pattern = "'%" & search & "%'"
        materials.RowFilter = "Title LIKE " & pattern &
                               " OR Description LIKE " & pattern &
                               " OR [Type] LIKE " & pattern &
                               " OR [Uploaded By] LIKE " & pattern
    End Sub
End Class