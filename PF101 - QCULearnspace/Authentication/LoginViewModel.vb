Public Class LoginViewModel
    Inherits ViewModelBase

    Private ReadOnly _authentication As IAuthenticationService
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _loginCode As String
    Private _password As String

    Public Sub New(authentication As IAuthenticationService,
                   session As SessionService,
                   navigation As INavigationService)
        _authentication = authentication
        _session = session
        _navigation = navigation
        LoginCommand = New RelayCommand(Sub(parameter) SignIn())
        ForgotPasswordCommand = New RelayCommand(Sub(parameter) _navigation.NavigateToForgotPassword())
        RegisterCommand = New RelayCommand(Sub(parameter) RaiseEvent RegisterRequested(Me, EventArgs.Empty))
    End Sub

    Public Property LoginCode As String
        Get
            Return _loginCode
        End Get
        Set(value As String)
            SetProperty(_loginCode, value)
        End Set
    End Property

    Public Property Password As String
        Get
            Return _password
        End Get
        Set(value As String)
            SetProperty(_password, value)
        End Set
    End Property

    Public ReadOnly Property LoginCommand As RelayCommand
    Public ReadOnly Property ForgotPasswordCommand As RelayCommand
    Public ReadOnly Property RegisterCommand As RelayCommand

    Public Event RegisterRequested As EventHandler

    Private Sub SignIn()
        ErrorMessage = String.Empty
        Dim result = _authentication.Authenticate(LoginCode, Password)
        If Not result.Success Then
            ErrorMessage = result.ErrorMessage
            Return
        End If

        _session.CurrentUser = result.User
        Try
            _navigation.NavigateHome()
        Catch
            _session.CurrentUser = Nothing
            Throw
        End Try
    End Sub
End Class
