Imports MySql.Data.MySqlClient

Public Class ProfileViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _authentication As IAuthenticationService
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _fullName As String
    Private _loginCode As String
    Private _email As String
    Private _role As String
    Private _currentPassword As String
    Private _newPassword As String
    Private _confirmPassword As String

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   authentication As IAuthenticationService,
                   session As SessionService,
                   navigation As INavigationService)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If authentication Is Nothing Then Throw New ArgumentNullException(NameOf(authentication))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))

        _connectionFactory = connectionFactory
        _authentication = authentication
        _session = session
        _navigation = navigation
        SaveProfileCommand = New RelayCommand(Sub(parameter) SaveProfile())
        ChangePasswordCommand = New RelayCommand(Sub(parameter) ChangePassword())
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                             RaiseEvent CloseRequested(Me, EventArgs.Empty)
                                         End Sub)
        LoadProfile()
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
            If SetProperty(_fullName, value) Then OnPropertyChanged(NameOf(ProfileName))
        End Set
    End Property

    Public Property LoginCode As String
        Get
            Return _loginCode
        End Get
        Private Set(value As String)
            SetProperty(_loginCode, value)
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

    Private Sub LoadProfile()
        Dim user = _session.CurrentUser
        If user Is Nothing Then
            StatusMessage = "Please sign in to view your profile."
            Return
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Const sql As String = "SELECT u.login_code, u.full_name, u.email, r.role_name " &
                                      "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
                                      "WHERE u.user_id = @user_id AND u.is_active = 1 LIMIT 1"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then
                            StatusMessage = "Your account could not be found or is inactive."
                            Return
                        End If

                        LoginCode = reader.GetString(0)
                        FullName = reader.GetString(1)
                        Email = If(reader.IsDBNull(2), String.Empty, reader.GetString(2))
                        Role = reader.GetString(3)
                    End Using
                End Using
            End Using

            user.FullName = FullName
            user.LoginCode = LoginCode
            user.Email = Email
        Catch ex As Exception
            StatusMessage = "Unable to load profile: " & ex.Message
        End Try
    End Sub

    Private Sub SaveProfile()
        If String.IsNullOrWhiteSpace(FullName) Then
            StatusMessage = "Please enter your full name."
            Return
        End If

        Dim user = _session.CurrentUser
        If user Is Nothing Then
            StatusMessage = "Please sign in again before saving your profile."
            Return
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Const sql As String = "UPDATE users SET full_name = @full_name, email = @email, updated_at = NOW() " &
                                      "WHERE user_id = @user_id AND is_active = 1"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@full_name", FullName.Trim())
                    cmd.Parameters.AddWithValue("@email", If(String.IsNullOrWhiteSpace(Email), CType(DBNull.Value, Object), Email.Trim()))
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    cmd.ExecuteNonQuery()
                End Using

                Using cmd As New MySqlCommand("SELECT COUNT(*) FROM users WHERE user_id = @user_id AND is_active = 1", conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then
                        StatusMessage = "Your account could not be found or is inactive."
                        Return
                    End If
                End Using
            End Using

            FullName = FullName.Trim()
            Email = Email.Trim()
            user.FullName = FullName
            user.Email = Email
            StatusMessage = "Profile updated successfully."
        Catch ex As Exception
            StatusMessage = "Unable to update profile: " & ex.Message
        End Try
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

        Dim user = _session.CurrentUser
        If user Is Nothing Then
            StatusMessage = "Please sign in again before changing your password."
            Return
        End If

        Dim message As String = String.Empty
        If _authentication.ChangePassword(user.UserId, CurrentPassword, NewPassword, message) Then
            CurrentPassword = String.Empty
            NewPassword = String.Empty
            ConfirmPassword = String.Empty
        End If
        StatusMessage = message
    End Sub
End Class
