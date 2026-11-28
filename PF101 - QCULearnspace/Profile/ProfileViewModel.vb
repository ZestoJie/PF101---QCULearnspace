Imports System.IO
Imports System.Linq
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports Microsoft.Win32
Imports MySql.Data.MySqlClient

Public Class ProfileViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _authentication As IAuthenticationService
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService

    Private ReadOnly _name As New PersonName()
    Private _loginCode As String
    Private _role As String
    Private _currentPassword As String
    Private _newPassword As String
    Private _confirmPassword As String
    Private _profilePhoto As ImageSource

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
        AddHandler Name.PropertyChanged, Sub(sender, args)
                                             If args.PropertyName = NameOf(PersonName.DisplayName) Then
                                                 OnPropertyChanged(NameOf(FullName))
                                                 OnPropertyChanged(NameOf(ProfileName))
                                             End If
                                         End Sub

        SaveProfileCommand = New RelayCommand(Sub(parameter) SaveProfile())
        ChangePasswordCommand = New RelayCommand(Sub(parameter) ChangePassword())
        UploadPhotoCommand = New RelayCommand(Sub(parameter) UploadPhoto())

        LogoutCommand = New RelayCommand(
            Sub(parameter)
                _session.CurrentUser = Nothing
                _navigation.NavigateToLogin()
            End Sub)

        LoadProfile()
    End Sub

    Public ReadOnly Property SaveProfileCommand As RelayCommand
    Public ReadOnly Property ChangePasswordCommand As RelayCommand
    Public ReadOnly Property UploadPhotoCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand

    Public ReadOnly Property Name As PersonName
        Get
            Return _name
        End Get
    End Property

    Public ReadOnly Property FullName As String
        Get
            Return Name.DisplayName
        End Get
    End Property

    Public Property LoginCode As String
        Get
            Return _loginCode
        End Get
        Private Set(value As String)
            SetProperty(_loginCode, value)
        End Set
    End Property

    Public Property Role As String
        Get
            Return _role
        End Get
        Set(value As String)
            If SetProperty(_role, value) Then
                OnPropertyChanged(NameOf(RoleDisplay))
            End If
        End Set
    End Property

    Public ReadOnly Property RoleDisplay As String
        Get
            Return If(Role, String.Empty).ToUpperInvariant()
        End Get
    End Property

    Public ReadOnly Property ProfileName As String
        Get
            Return FullName
        End Get
    End Property

    Public Property ProfilePhoto As ImageSource
        Get
            Return _profilePhoto
        End Get
        Private Set(value As ImageSource)
            SetProperty(_profilePhoto, value)
        End Set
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

        LoadProfilePhoto(user.UserId)

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Const sql As String =
                    "SELECT u.login_code, u.first_name, u.middle_name, u.last_name, r.role_name " &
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
                        Name.FirstName = If(reader.IsDBNull(1), String.Empty, reader.GetString(1))
                        Name.MiddleName = If(reader.IsDBNull(2), String.Empty, reader.GetString(2))
                        Name.LastName = If(reader.IsDBNull(3), String.Empty, reader.GetString(3))
                        Role = reader.GetString(4)
                    End Using
                End Using
            End Using

            user.Name = New PersonName With {
                .FirstName = Name.FirstName,
                .MiddleName = Name.MiddleName,
                .LastName = Name.LastName
            }
            user.FullName = user.Name.DisplayName
            user.LoginCode = LoginCode
        Catch ex As Exception
            StatusMessage = "Unable to load profile: " & ex.Message
        End Try
    End Sub

    Private Sub SaveProfile()
        If String.IsNullOrWhiteSpace(Name.FirstName) OrElse String.IsNullOrWhiteSpace(Name.LastName) Then
            StatusMessage = "Please enter your first and last name."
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

                Const sql As String =
                    "UPDATE users SET first_name = @first_name, middle_name = @middle_name, last_name = @last_name, " &
                    "full_name = @full_name, updated_at = NOW() " &
                    "WHERE user_id = @user_id AND is_active = 1"

                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@first_name", Name.FirstName.Trim())
                    cmd.Parameters.AddWithValue("@middle_name", If(String.IsNullOrWhiteSpace(Name.MiddleName), CType(DBNull.Value, Object), Name.MiddleName.Trim()))
                    cmd.Parameters.AddWithValue("@last_name", Name.LastName.Trim())
                    cmd.Parameters.AddWithValue("@full_name", Name.DisplayName)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    cmd.ExecuteNonQuery()
                End Using

                Using cmd As New MySqlCommand(
                    "SELECT COUNT(*) FROM users WHERE user_id = @user_id AND is_active = 1",
                    conn)

                    cmd.Parameters.AddWithValue("@user_id", user.UserId)

                    If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then
                        StatusMessage = "Your account could not be found or is inactive."
                        Return
                    End If
                End Using
            End Using

            user.Name = New PersonName With {
                .FirstName = Name.FirstName.Trim(),
                .MiddleName = If(Name.MiddleName, String.Empty).Trim(),
                .LastName = Name.LastName.Trim()
            }
            user.FullName = user.Name.DisplayName
            StatusMessage = "Profile updated successfully."
        Catch ex As Exception
            StatusMessage = "Unable to update profile: " & ex.Message
        End Try
    End Sub

    Private Sub ChangePassword()
        If String.IsNullOrEmpty(CurrentPassword) OrElse
           String.IsNullOrEmpty(NewPassword) OrElse
           String.IsNullOrEmpty(ConfirmPassword) Then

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

    Private Sub UploadPhoto()
        Dim user = _session.CurrentUser

        If user Is Nothing Then
            StatusMessage = "Please sign in before changing your photo."
            Return
        End If

        Dim dialog As New OpenFileDialog With {
            .Title = "Choose a profile photo",
            .Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.gif",
            .CheckFileExists = True,
            .Multiselect = False
        }

        If dialog.ShowDialog() <> True Then Return

        Try
            Dim fileInfo As New FileInfo(dialog.FileName)

            If fileInfo.Length > 10 * 1024 * 1024 Then
                StatusMessage = "Choose an image smaller than 10 MB."
                Return
            End If

            Dim imageBytes = File.ReadAllBytes(dialog.FileName)

            ' Decode the image before saving it, so invalid image files are rejected.
            Using imageStream As New MemoryStream(imageBytes)
                Dim bitmap As New BitmapImage()
                bitmap.BeginInit()
                bitmap.CacheOption = BitmapCacheOption.OnLoad
                bitmap.DecodePixelWidth = 400
                bitmap.StreamSource = imageStream
                bitmap.EndInit()
                bitmap.Freeze()
            End Using

            Dim photoFolder = GetPhotoFolder()
            Directory.CreateDirectory(photoFolder)

            Dim extension = Path.GetExtension(dialog.FileName).ToLowerInvariant()
            Dim destination = Path.Combine(
                photoFolder,
                "profile-" & user.UserId.ToString() & extension)

            ' Remove any previous photo format for this user.
            For Each oldPhoto In Directory.GetFiles(
                photoFolder,
                "profile-" & user.UserId.ToString() & ".*")

                File.Delete(oldPhoto)
            Next

            File.WriteAllBytes(destination, imageBytes)

            LoadProfilePhoto(user.UserId)
            StatusMessage = "Profile photo updated."
        Catch ex As Exception
            StatusMessage = "Unable to update profile photo: " & ex.Message
        End Try
    End Sub

    Private Sub LoadProfilePhoto(userId As Integer)
        Try
            Dim photoFolder = GetPhotoFolder()

            If Not Directory.Exists(photoFolder) Then
                ProfilePhoto = Nothing
                Return
            End If

            Dim photoPath = Directory.GetFiles(
                photoFolder,
                "profile-" & userId.ToString() & ".*").
                OrderByDescending(Function(path) File.GetLastWriteTimeUtc(path)).
                FirstOrDefault()

            If String.IsNullOrWhiteSpace(photoPath) Then
                ProfilePhoto = Nothing
                Return
            End If

            Dim bitmap As New BitmapImage()
            bitmap.BeginInit()
            bitmap.CacheOption = BitmapCacheOption.OnLoad
            bitmap.DecodePixelWidth = 400
            bitmap.UriSource = New Uri(photoPath, UriKind.Absolute)
            bitmap.EndInit()
            bitmap.Freeze()

            ProfilePhoto = bitmap
        Catch
            ProfilePhoto = Nothing
        End Try
    End Sub

    Private Function GetPhotoFolder() As String
        Return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QCULearnSpace",
            "ProfilePhotos")
    End Function
End Class