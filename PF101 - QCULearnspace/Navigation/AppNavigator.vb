Imports System.Windows
Imports System.Windows.Controls

Public Module AppNavigator
    Public Sub Navigate(view As UserControl)
        Dim shell = TryCast(Application.Current.MainWindow, AppShellWindow)
        If shell Is Nothing Then Throw New InvalidOperationException("The application shell is not available.")
        shell.NavigateTo(view)
    End Sub

    Public Function ShowDialog(dialog As Window) As Boolean?
        dialog.Owner = Application.Current.MainWindow
        Return dialog.ShowDialog()
    End Function

    Public Sub Logout(Optional source As Window = Nothing)
        Session.CurrentUser = Nothing
        Navigate(New LoginView())
        If source IsNot Nothing Then source.Close()
    End Sub

    Public Sub NavigateHome()
        If Session.CurrentUser Is Nothing Then
            Navigate(New LoginView())
        ElseIf Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            Navigate(New AdminWindow())
        ElseIf Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) Then
            Navigate(New FacultyWindow())
        Else
            Navigate(New MainWindow())
        End If
    End Sub
End Module
