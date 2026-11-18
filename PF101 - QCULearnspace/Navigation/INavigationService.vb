Imports System.Windows
Imports System.Windows.Controls

Public Interface INavigationService
    Sub Navigate(view As UserControl)
    Sub NavigateHome()
    Sub NavigateToLogin()
    Sub NavigateToForgotPassword()
    Function ShowDialog(dialog As Window) As Boolean?
End Interface
