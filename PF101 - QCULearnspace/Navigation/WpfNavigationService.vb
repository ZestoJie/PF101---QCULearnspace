Imports System.Windows
Imports System.Windows.Controls

Public Class WpfNavigationService
    Implements INavigationService

    Public Sub Navigate(view As UserControl) Implements INavigationService.Navigate
        Dim shell = TryCast(Application.Current.MainWindow, AppShellWindow)
        If shell Is Nothing Then Throw New InvalidOperationException("The application shell is not available.")
        shell.NavigateTo(view)
    End Sub

    Public Sub NavigateHome() Implements INavigationService.NavigateHome
        Dim user = ApplicationServices.Current.Session.CurrentUser
        If user Is Nothing Then
            NavigateToLogin()
        ElseIf user.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            Navigate(New AdminWindow())
        ElseIf user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) Then
            Navigate(New FacultyWindow())
        Else
            Navigate(New MainWindow())
        End If
    End Sub

    Public Sub NavigateToLogin() Implements INavigationService.NavigateToLogin
        Navigate(New LoginView())
    End Sub

    Public Sub NavigateToForgotPassword() Implements INavigationService.NavigateToForgotPassword
        Navigate(New ForgotPasswordView())
    End Sub

    Public Function ShowDialog(dialog As Window) As Boolean? Implements INavigationService.ShowDialog
        If dialog Is Nothing Then Throw New ArgumentNullException(NameOf(dialog))
        dialog.Owner = Application.Current.MainWindow
        Return dialog.ShowDialog()
    End Function
End Class
