Imports System.Windows

Partial Public Class ClassDetailsWindow
    Inherits Window

    Public Sub New(courseCode As String)
        InitializeComponent()
        Dim viewModel As New ClassDetailsViewModel(courseCode,
                                                  ApplicationServices.Current.Database,
                                                  ApplicationServices.Current.Session)
        DataContext = viewModel
        AddHandler viewModel.CopyInviteCodeRequested, Sub(sender, args)
                                                          Clipboard.SetText(viewModel.InviteCode)
                                                          MessageBox.Show("Invite code copied. Share it with your students.", "Class invitation", MessageBoxButton.OK, MessageBoxImage.Information)
                                                      End Sub
    End Sub
End Class