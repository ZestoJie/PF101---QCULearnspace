Imports System.Windows
Imports System.Windows.Controls

Partial Public Class AppShellWindow
    Inherits Window

    Private ReadOnly _viewModel As AppShellViewModel

    Public Sub New()
        InitializeComponent()
        _viewModel = New AppShellViewModel()
        DataContext = _viewModel
    End Sub

    Public Sub NavigateTo(view As UserControl)
        _viewModel.CurrentView = view
    End Sub
End Class
