Imports Microsoft.Win32
Imports System.Data
Imports System.Windows.Controls

Partial Public Class StudentSectionWindow
    Inherits UserControl

    Private ReadOnly _section As String
    Private ReadOnly _viewModel As StudentSectionViewModel

    Public Sub New(section As String)
        InitializeComponent()
        _section = section.ToLowerInvariant()
        _viewModel = New StudentSectionViewModel(_section,
                                                ApplicationServices.Current.Session,
                                                ApplicationServices.Current.Database,
                                                ApplicationServices.Current.Navigation)
        DataContext = _viewModel
        AddHandler _viewModel.ReloadRequested, Sub(sender, args) _viewModel.ReloadSectionData()
    End Sub

    Private Sub FacilitySelected(sender As Object, e As SelectionChangedEventArgs)
        Dim row = TryCast(FacilitiesGrid.SelectedItem, DataRowView)
        _viewModel.FacilityId = If(row Is Nothing, String.Empty, row("ID").ToString())
    End Sub

    Private Sub ChooseMaterial_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then _viewModel.MaterialPath = dialog.FileName
    End Sub

    Private Sub ItemsGrid_MouseDoubleClick(sender As Object, e As Input.MouseButtonEventArgs)
        Dim row = TryCast(ItemsGrid.SelectedItem, DataRowView)
        If row Is Nothing Then Return

        If _section = "reservations" Then
            ApplicationServices.Current.Navigation.ShowDialog(New ReservationDetailWindow(Convert.ToInt32(row("ID"))))
            _viewModel.ReloadSectionData()
        ElseIf _section = "submissions" Then
            ApplicationServices.Current.Navigation.ShowDialog(New SubmissionDetailWindow(Convert.ToInt32(row("ID"))))
            _viewModel.ReloadSectionData()
        End If
    End Sub
End Class