Public Class RegisterViewModel
    Inherits ViewModelBase

    Private ReadOnly _authentication As IAuthenticationService
    Private _fullName As String
    Private _email As String
    Private _password As String
    Private _confirmPassword As String

    Public Sub New(authentication As IAuthenticationService)
        _authentication = authentication
        RegisterCommand = New RelayCommand(Sub(parameter) Register())
        CancelCommand = New RelayCommand(Sub(parameter) Close(False))
    End Sub

    Public Property FullName As String
        Get
            Return _fullName
        End Get
        Set(value As String)
            SetProperty(_fullName, value)
        End Set
    End Property

    Public Property Email As String
        Get
            Return _email
        End Get
        Set(value As String)
            SetProperty(_email, value)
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

    Public Property ConfirmPassword As String
        Get
            Return _confirmPassword
        End Get
        Set(value As String)
            SetProperty(_confirmPassword, value)
        End Set
    End Property

    Public Property RegisteredEmail As String
    Public Property DialogResult As Boolean?
    Public ReadOnly Property RegisterCommand As RelayCommand
    Public ReadOnly Property CancelCommand As RelayCommand

    Public Event CloseRequested As EventHandler

    Private Sub Register()
        ErrorMessage = String.Empty

        If String.IsNullOrWhiteSpace(FullName) OrElse String.IsNullOrWhiteSpace(Email) OrElse String.IsNullOrEmpty(Password) Then
            ErrorMessage = "Full name, email, and password are required."
            Return
        End If

        If Not Email.Contains("@") Then
            ErrorMessage = "Enter a valid email address."
            Return
        End If

        If Password <> ConfirmPassword Then
            ErrorMessage = "Passwords do not match."
            Return
        End If

        Dim message As String = String.Empty
        If _authentication.CreateUser(FullName, Email, Password, message) Then
            RegisteredEmail = Email.Trim()
            Close(True)
        Else
            ErrorMessage = "Registration failed: " & message
        End If
    End Sub

    Private Sub Close(result As Boolean)
        DialogResult = result
        RaiseEvent CloseRequested(Me, EventArgs.Empty)
    End Sub
End Class
