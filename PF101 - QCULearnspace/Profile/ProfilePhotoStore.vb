Imports System.IO
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports MySql.Data.MySqlClient

Public NotInheritable Class ProfilePhotoStore
    Private Sub New()
    End Sub

    Public Shared Function Load(userId As Integer, connectionFactory As IDbConnectionFactory) As ImageSource
        If userId <= 0 OrElse connectionFactory Is Nothing Then Return Nothing

        Try
            Dim imageBytes As Byte() = Nothing
            Using connection = connectionFactory.CreateConnection()
                connection.Open()
                Using command As New MySqlCommand(
                    "SELECT profile_photo_data FROM users WHERE user_id = @user_id LIMIT 1",
                    connection)
                    command.Parameters.AddWithValue("@user_id", userId)
                    Using reader = command.ExecuteReader()
                        If Not reader.Read() Then Return Nothing
                        If Not reader.IsDBNull(0) Then imageBytes = DirectCast(reader("profile_photo_data"), Byte())
                    End Using
                End Using
            End Using

            Dim photo = Load(imageBytes)
            If photo IsNot Nothing Then Return photo
        Catch
        End Try

        Return Nothing
    End Function

    Public Shared Sub Save(userId As Integer, imageBytes As Byte(), connectionFactory As IDbConnectionFactory)
        If userId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(userId))
        If imageBytes Is Nothing OrElse imageBytes.Length = 0 Then Throw New ArgumentException("Photo data is required.", NameOf(imageBytes))
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))

        Using connection = connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "UPDATE users SET profile_photo_data = @photo, updated_at = NOW() WHERE user_id = @user_id",
                connection)
                command.Parameters.Add("@photo", MySqlDbType.MediumBlob).Value = imageBytes
                command.Parameters.AddWithValue("@user_id", userId)
                If command.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The profile record was not found.")
            End Using
        End Using
    End Sub

    Public Shared Function Load(imageBytes As Byte()) As ImageSource
        If imageBytes Is Nothing OrElse imageBytes.Length = 0 Then Return Nothing

        Try
            Using imageStream As New MemoryStream(imageBytes)
                Dim bitmap As New BitmapImage()
                bitmap.BeginInit()
                bitmap.CacheOption = BitmapCacheOption.OnLoad
                bitmap.DecodePixelWidth = 400
                bitmap.StreamSource = imageStream
                bitmap.EndInit()
                bitmap.Freeze()
                Return bitmap
            End Using
        Catch
            Return Nothing
        End Try
    End Function

End Class
