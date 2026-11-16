Public Class ForgotPasswordViewModel
    Inherits ViewModelBase

    Private ReadOnly _authentication As IAuthenticationService
    Private ReadOnly _navigation As INavigationService
    Private _loginCode As String
    Private _newPassword As String
    Private _confirmPassword As String

    Public Sub New(authentication As IAuthenticationService, navigation As INavigationService)
        _authentication = authentication
        _navigation = navigation
        ResetPasswordCommand = New RelayCommand(Sub(parameter) ResetPassword())
        BackToLoginCommand = New RelayCommand(Sub(parameter) _navigation.NavigateToLogin())
    End Sub

    Public Property LoginCode As String
        Get
            Return _loginCode
        End Get
        Set(value As String)
            SetProperty(_loginCode, value)
        End Set
    End Property

    Public Property NewPassword As String
        Get
            Return _newPassword
        End Get
        Set(value As String)
            SetProperty(_newPassword, value)
        End Set
    End Property

    Public Property ConfirmPassword As String
        Get
            Return _confirmPassword
        End Get
        Set(value As String)
            SetProperty(_confirmPassword, value)
        End Set
    End Property

    Public ReadOnly Property ResetPasswordCommand As RelayCommand
    Public ReadOnly Property BackToLoginCommand As RelayCommand

    Public Event PasswordResetSucceeded As EventHandler

    Private Sub ResetPassword()
        ErrorMessage = String.Empty
        StatusMessage = String.Empty

        If String.IsNullOrWhiteSpace(LoginCode) OrElse String.IsNullOrWhiteSpace(NewPassword) OrElse String.IsNullOrWhiteSpace(ConfirmPassword) Then
            ErrorMessage = "Please complete all fields."
            Return
        End If

        If NewPassword <> ConfirmPassword Then
            ErrorMessage = "Passwords do not match."
            Return
        End If

        Dim message As String = String.Empty
        If _authentication.ResetPassword(LoginCode, NewPassword, message) Then
            StatusMessage = message
            RaiseEvent PasswordResetSucceeded(Me, EventArgs.Empty)
        Else
            ErrorMessage = message
        End If
    End Sub
End Class
