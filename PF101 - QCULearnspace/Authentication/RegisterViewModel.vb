Public Class RegisterViewModel
    Inherits ViewModelBase

    Private ReadOnly _authentication As IAuthenticationService
    Private ReadOnly _name As PersonName
    Private _studentId As String
    Private _password As String
    Private _confirmPassword As String

    Public Sub New(authentication As IAuthenticationService)
        _authentication = authentication
        _name = New PersonName()
        RegisterCommand = New RelayCommand(Sub(parameter) Register())
        CancelCommand = New RelayCommand(Sub(parameter) Close(False))
    End Sub

    Public ReadOnly Property Name As PersonName
        Get
            Return _name
        End Get
    End Property

    Public ReadOnly Property FullName As String
        Get
            Return _name.DisplayName
        End Get
    End Property

    Public Property StudentId As String
        Get
            Return _studentId
        End Get
        Set(value As String)
            SetProperty(_studentId, value)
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

    Public Property RegisteredStudentId As String
    Public Property DialogResult As Boolean?
    Public ReadOnly Property RegisterCommand As RelayCommand
    Public ReadOnly Property CancelCommand As RelayCommand

    Public Event CloseRequested As EventHandler

    Private Sub Register()
        ErrorMessage = String.Empty

        If String.IsNullOrWhiteSpace(Name.FirstName) OrElse String.IsNullOrWhiteSpace(Name.LastName) OrElse
           String.IsNullOrWhiteSpace(StudentId) OrElse String.IsNullOrEmpty(Password) Then
            ErrorMessage = "First name, last name, Student ID, and password are required."
            Return
        End If

        If Password <> ConfirmPassword Then
            ErrorMessage = "Passwords do not match."
            Return
        End If

        Dim message As String = String.Empty
        If _authentication.CreateUser(Name, StudentId, Password, message) Then
            RegisteredStudentId = StudentId.Trim()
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
