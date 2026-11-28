Imports System.Security.Cryptography
Imports MySql.Data.MySqlClient

Public Class AuthenticationService
    Implements IAuthenticationService

    Private ReadOnly _connectionFactory As IDbConnectionFactory

    Public Sub New(connectionFactory As IDbConnectionFactory)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        _connectionFactory = connectionFactory
    End Sub

    Public Function Authenticate(loginCode As String, password As String) As (Success As Boolean, User As Session.UserInfo, ErrorMessage As String) Implements IAuthenticationService.Authenticate
        If String.IsNullOrWhiteSpace(loginCode) OrElse String.IsNullOrEmpty(password) Then
            Return (False, Nothing, "Your ID/code and password are required.")
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Const sql As String = "SELECT u.user_id, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name), " &
                                      "u.login_code, u.password_hash, r.role_name, u.first_name, u.middle_name, u.last_name " &
                                      "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
                                      "WHERE u.login_code = @login_code AND u.is_active = 1 LIMIT 1"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@login_code", loginCode.Trim())
                    Using rdr = cmd.ExecuteReader()
                        If Not rdr.Read() Then Return (False, Nothing, "Invalid ID/code or password.")
                        If Not VerifyPassword(password, rdr.GetString(3)) Then Return (False, Nothing, "Invalid ID/code or password.")

                        Dim user As New Session.UserInfo With {
                            .UserId = rdr.GetInt32(0),
                            .FullName = rdr.GetString(1),
                            .Name = New PersonName With {
                                .FirstName = If(rdr.IsDBNull(5), String.Empty, rdr.GetString(5)),
                                .MiddleName = If(rdr.IsDBNull(6), String.Empty, rdr.GetString(6)),
                                .LastName = If(rdr.IsDBNull(7), String.Empty, rdr.GetString(7))
                            },
                            .LoginCode = rdr.GetString(2),
                            .Role = rdr.GetString(4)
                        }
                        Return (True, user, String.Empty)
                    End Using
                End Using
            End Using
        Catch ex As MySqlException
            Return (False, Nothing, "Database connection failed: " & ex.Message)
        Catch ex As Exception
            Return (False, Nothing, ex.Message)
        End Try
    End Function

    Public Function CreateUser(name As PersonName, studentId As String, password As String, ByRef message As String) As Boolean Implements IAuthenticationService.CreateUser
        message = String.Empty
        If name Is Nothing OrElse String.IsNullOrWhiteSpace(name.FirstName) OrElse
           String.IsNullOrWhiteSpace(name.LastName) OrElse String.IsNullOrWhiteSpace(studentId) OrElse
           String.IsNullOrEmpty(password) Then
            message = "First name, last name, Student ID, and password are required."
            Return False
        End If
        If name.FirstName.Trim().Length > 100 OrElse name.LastName.Trim().Length > 100 OrElse
           If(name.MiddleName, String.Empty).Trim().Length > 100 Then
            message = "Each name field must be 100 characters or fewer."
            Return False
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Dim roleId As Object
                Using roleCmd As New MySqlCommand("SELECT role_id FROM roles WHERE role_name = @role_name LIMIT 1", conn)
                    roleCmd.Parameters.AddWithValue("@role_name", "student")
                    roleId = roleCmd.ExecuteScalar()
                End Using
                If roleId Is Nothing OrElse roleId Is DBNull.Value Then
                    Using createRole As New MySqlCommand("INSERT INTO roles (role_name, description) VALUES ('student', 'Learner account')", conn)
                        createRole.ExecuteNonQuery()
                    End Using
                    Using roleCmd As New MySqlCommand("SELECT role_id FROM roles WHERE role_name = 'student' LIMIT 1", conn)
                        roleId = roleCmd.ExecuteScalar()
                    End Using
                End If

                Dim hash = HashPassword(password)
                Const sql As String = "INSERT INTO users (role_id, first_name, middle_name, last_name, full_name, login_code, password_hash, is_active, created_at, updated_at) " &
                                      "VALUES (@role_id, @first_name, @middle_name, @last_name, @full_name, @login_code, @password_hash, 1, NOW(), NOW())"
                Using ins As New MySqlCommand(sql, conn)
                    ins.Parameters.AddWithValue("@role_id", roleId)
                    ins.Parameters.AddWithValue("@first_name", name.FirstName.Trim())
                    ins.Parameters.AddWithValue("@middle_name", If(String.IsNullOrWhiteSpace(name.MiddleName), CType(DBNull.Value, Object), name.MiddleName.Trim()))
                    ins.Parameters.AddWithValue("@last_name", name.LastName.Trim())
                    ins.Parameters.AddWithValue("@full_name", name.DisplayName)
                    ins.Parameters.AddWithValue("@login_code", studentId.Trim())
                    ins.Parameters.AddWithValue("@password_hash", hash)
                    ins.ExecuteNonQuery()
                    Return True
                End Using
            End Using
        Catch ex As MySqlException
            message = "MySQL Error " & ex.Number.ToString() & ": " & ex.Message
            Return False
        Catch ex As Exception
            message = ex.Message
            Return False
        End Try
    End Function

    Public Function ResetPassword(loginCode As String,
                              newPassword As String,
                              ByRef message As String) As Boolean Implements IAuthenticationService.ResetPassword

        message = String.Empty

        If String.IsNullOrWhiteSpace(loginCode) OrElse
       String.IsNullOrWhiteSpace(newPassword) Then

            message = "Your ID/code and new password are required."
            Return False
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Const sql As String =
                "UPDATE users SET password_hash = @password_hash, " &
                "updated_at = NOW() " &
                "WHERE login_code = @login_code AND is_active = 1"

                Using cmd As New MySqlCommand(sql, conn)

                    cmd.Parameters.AddWithValue("@password_hash",
                                            HashPassword(newPassword))

                    cmd.Parameters.AddWithValue("@login_code", loginCode.Trim())

                    Dim rowsAffected = cmd.ExecuteNonQuery()

                    If rowsAffected = 0 Then
                        message = "Account not found or inactive."
                        Return False
                    End If

                    message = "Password successfully updated!"
                    Return True

                End Using
            End Using

        Catch ex As Exception
            message = "Password reset failed: " & ex.Message
            Return False
        End Try

    End Function

    Public Function ChangePassword(userId As Integer,
                                   currentPassword As String,
                                   newPassword As String,
                                   ByRef message As String) As Boolean Implements IAuthenticationService.ChangePassword
        message = String.Empty
        If userId <= 0 OrElse String.IsNullOrEmpty(currentPassword) OrElse String.IsNullOrEmpty(newPassword) Then
            message = "User and password values are required."
            Return False
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Dim storedHash As String
                Using cmd As New MySqlCommand("SELECT password_hash FROM users WHERE user_id = @user_id AND is_active = 1 LIMIT 1", conn)
                    cmd.Parameters.AddWithValue("@user_id", userId)
                    Dim result = cmd.ExecuteScalar()
                    If result Is Nothing OrElse result Is DBNull.Value Then
                        message = "Account not found or inactive."
                        Return False
                    End If
                    storedHash = Convert.ToString(result)
                End Using

                If Not VerifyPassword(currentPassword, storedHash) Then
                    message = "Current password is incorrect."
                    Return False
                End If

                Const sql As String = "UPDATE users SET password_hash = @password_hash, updated_at = NOW() WHERE user_id = @user_id AND is_active = 1"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@password_hash", HashPassword(newPassword))
                    cmd.Parameters.AddWithValue("@user_id", userId)
                    If cmd.ExecuteNonQuery() = 0 Then
                        message = "Account not found or inactive."
                        Return False
                    End If
                End Using
            End Using

            message = "Password updated successfully."
            Return True
        Catch ex As Exception
            message = "Password change failed: " & ex.Message
            Return False
        End Try
    End Function

    Private Function HashPassword(password As String) As String
        Const iterations As Integer = 100000
        Dim salt(15) As Byte
        Using rng = RandomNumberGenerator.Create()
            rng.GetBytes(salt)
        End Using
        Dim hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32)
        Return String.Format("PBKDF2${0}${1}${2}", iterations, Convert.ToBase64String(salt), Convert.ToBase64String(hash))
    End Function

    Private Function VerifyPassword(password As String, storedHash As String) As Boolean
        Dim parts = storedHash.Split("$"c)
        If parts.Length <> 4 OrElse parts(0) <> "PBKDF2" Then Return False
        Dim iterations = Integer.Parse(parts(1))
        Dim salt = Convert.FromBase64String(parts(2))
        Dim expected = Convert.FromBase64String(parts(3))
        Dim actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length)
        Return CryptographicOperations.FixedTimeEquals(actual, expected)
    End Function

End Class

Public Module Auth
    Public ReadOnly Property ConnectionString As String
        Get
            Return ApplicationServices.Current.Database.ConnectionString
        End Get
    End Property
End Module
