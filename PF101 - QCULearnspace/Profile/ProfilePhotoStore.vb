Imports System.IO
Imports System.Linq
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Public NotInheritable Class ProfilePhotoStore
    Private Sub New()
    End Sub

    Public Shared Function Load(userId As Integer) As ImageSource
        Try
            Dim photoFolder = GetPhotoFolder()
            If Not Directory.Exists(photoFolder) Then Return Nothing

            Dim photoPath = Directory.GetFiles(
                photoFolder,
                "profile-" & userId.ToString() & ".*").
                OrderByDescending(Function(path) File.GetLastWriteTimeUtc(path)).
                FirstOrDefault()

            If String.IsNullOrWhiteSpace(photoPath) Then Return Nothing

            Dim bitmap As New BitmapImage()
            bitmap.BeginInit()
            bitmap.CacheOption = BitmapCacheOption.OnLoad
            bitmap.DecodePixelWidth = 400
            bitmap.UriSource = New Uri(photoPath, UriKind.Absolute)
            bitmap.EndInit()
            bitmap.Freeze()
            Return bitmap
        Catch
            Return Nothing
        End Try
    End Function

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

    Public Shared Function GetPhotoFolder() As String
        Return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QCULearnSpace",
            "ProfilePhotos")
    End Function
End Class
