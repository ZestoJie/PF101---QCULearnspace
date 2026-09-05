Imports System.Security.Cryptography
Imports System.Text
Imports MySql.Data.MySqlClient

Public Module Auth
    Public ConnectionString As String = "Server=localhost;User ID=root;Password=;Database=QCULearnspace;SslMode=Disabled"

    Public Function Authenticate(username As String, password As String) As (Boolean, String)
        If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrEmpty(password) Then
            Return (False, Nothing)
        End If

        Try
            Using conn As New MySqlConnection(ConnectionString)
                conn.Open()
                EnsureUsersTable(conn)
                Using cmd As New MySqlCommand("SELECT password_hash, salt, role FROM users WHERE username = @u LIMIT 1", conn)
                    cmd.Parameters.AddWithValue("@u", username)
                    Using rdr = cmd.ExecuteReader()
                        If Not rdr.Read() Then Return (False, Nothing)

                        Dim hashObj As String = If(Not rdr.IsDBNull(0), rdr.GetString(0), Nothing)
                        Dim salt As String = If(Not rdr.IsDBNull(1), rdr.GetString(1), Nothing)
                        Dim role As String = If(Not rdr.IsDBNull(2), rdr.GetString(2), "user")

                        If Not String.IsNullOrEmpty(hashObj) Then
                            If Not String.IsNullOrEmpty(salt) Then
                                Dim computed = ComputeHash(salt & password)
                                If StringComparer.OrdinalIgnoreCase.Equals(computed, hashObj) Then
                                    Return (True, role)
                                End If
                            Else
                                ' No salt stored — allow plain-text match or hashed match
                                If StringComparer.Ordinal.Equals(password, hashObj) OrElse StringComparer.OrdinalIgnoreCase.Equals(ComputeHash(password), hashObj) Then
                                    Return (True, role)
                                End If
                            End If
                        End If

                    End Using
                End Using
            End Using
        Catch
            Return (False, Nothing)
        End Try

        Return (False, Nothing)
    End Function

    Public Function CreateUser(username As String, password As String, role As String, ByRef message As String) As Boolean
        message = String.Empty
        If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrEmpty(password) Then
            message = "Username and password are required."
            Return False
        End If

        Try
            Using conn As New MySqlConnection(ConnectionString)
                conn.Open()
                EnsureUsersTable(conn)

                Using chk As New MySqlCommand("SELECT COUNT(*) FROM users WHERE username = @u", conn)
                    chk.Parameters.AddWithValue("@u", username)
                    Dim existsCount = Convert.ToInt32(chk.ExecuteScalar())
                    If existsCount > 0 Then
                        message = "Username already exists."
                        Return False
                    End If
                End Using

                Dim salt = GenerateSalt(16)
                Dim hash = ComputeHash(salt & password)

                Using ins As New MySqlCommand("INSERT INTO users (username, password_hash, salt, role) VALUES (@u, @h, @s, @r)", conn)
                    ins.Parameters.AddWithValue("@u", username)
                    ins.Parameters.AddWithValue("@h", hash)
                    ins.Parameters.AddWithValue("@s", salt)
                    ins.Parameters.AddWithValue("@r", If(String.IsNullOrEmpty(role), "user", role))
                    Dim affected = ins.ExecuteNonQuery()
                    If affected > 0 Then
                        Return True
                    Else
                        message = "Failed to create user."
                        Return False
                    End If
                End Using
            End Using
        Catch ex As Exception
            message = ex.Message
            Return False
        End Try
    End Function

    Private Sub EnsureUsersTable(conn As MySqlConnection)
        Const sql As String = "CREATE TABLE IF NOT EXISTS users (" &
                              "id INT AUTO_INCREMENT PRIMARY KEY, " &
                              "username VARCHAR(255) NOT NULL UNIQUE, " &
                              "password_hash VARCHAR(255) NOT NULL, " &
                              "salt VARCHAR(255) NOT NULL, " &
                              "role VARCHAR(50) NOT NULL DEFAULT 'user');"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Function GenerateSalt(length As Integer) As String
        Dim bytes(length - 1) As Byte
        Using rng As RandomNumberGenerator = RandomNumberGenerator.Create()
            rng.GetBytes(bytes)
        End Using
        Dim sb As New StringBuilder(length * 2)
        For Each b In bytes
            sb.Append(b.ToString("x2"))
        Next
        Return sb.ToString()
    End Function

    Private Function ComputeHash(text As String) As String
        Using sha As SHA256 = SHA256.Create()
            Dim bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text))
            Dim sb As New StringBuilder()
            For Each b In bytes
                sb.Append(b.ToString("x2"))
            Next
            Return sb.ToString()
        End Using
    End Function

End Module
