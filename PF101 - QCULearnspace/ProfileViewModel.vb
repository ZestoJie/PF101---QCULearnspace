Public Class ProfileViewModel
    Inherits ViewModelBase

    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _fullName As String = "Juan Dela Cruz"
    Private _email As String = "juan.delacruz@qcu.edu.ph"
    Private _role As String = "Faculty"
    Private _phone As String = "09XXXXXXXXX"
    Private _currentPassword As String
    Private _newPassword As String
    Private _confirmPassword As String

    Public Sub New(session As SessionService, navigation As INavigationService)
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _session = session
        _navigation = navigation
        SaveProfileCommand = New RelayCommand(Sub(parameter) SaveProfile())
        ChangePasswordCommand = New RelayCommand(Sub(parameter) ChangePassword())
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                             RaiseEvent CloseRequested(Me, EventArgs.Empty)
                                         End Sub)
    End Sub

    Public ReadOnly Property SaveProfileCommand As RelayCommand
    Public ReadOnly Property ChangePasswordCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand
    Public Event CloseRequested As EventHandler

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

    Public Property Role As String
        Get
            Return _role
        End Get
        Set(value As String)
            SetProperty(_role, value)
        End Set
    End Property

    Public Property Phone As String
        Get
            Return _phone
        End Get
        Set(value As String)
            SetProperty(_phone, value)
        End Set
    End Property

    Public ReadOnly Property ProfileName As String
        Get
            Return FullName
        End Get
    End Property

    Public Property CurrentPassword As String
        Get
            Return _currentPassword
        End Get
        Set(value As String)
            SetProperty(_currentPassword, value)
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

    Private Sub SaveProfile()
        If String.IsNullOrWhiteSpace(FullName) OrElse String.IsNullOrWhiteSpace(Email) OrElse String.IsNullOrWhiteSpace(Phone) Then
            StatusMessage = "Please complete all account information."
            Return
        End If

        OnPropertyChanged(NameOf(ProfileName))
        StatusMessage = "Profile updated successfully!"
    End Sub

    Private Sub ChangePassword()
        If String.IsNullOrEmpty(CurrentPassword) OrElse String.IsNullOrEmpty(NewPassword) OrElse String.IsNullOrEmpty(ConfirmPassword) Then
            StatusMessage = "Please complete all password fields."
            Return
        End If

        If NewPassword <> ConfirmPassword Then
            StatusMessage = "New passwords do not match."
            Return
        End If

        If NewPassword.Length < 8 Then
            StatusMessage = "Password must contain at least 8 characters."
            Return
        End If

        StatusMessage = "Password validation successful. Database connection is not yet implemented."
        CurrentPassword = String.Empty
        NewPassword = String.Empty
        ConfirmPassword = String.Empty
    End Sub
End Class
