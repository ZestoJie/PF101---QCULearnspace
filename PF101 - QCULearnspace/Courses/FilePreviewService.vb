Imports System.IO
Imports System.Linq
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Public NotInheritable Class FilePreviewService
    Implements IFilePreviewService

    Private Shared ReadOnly ImageExtensions As String() = {".png", ".jpg", ".jpeg", ".jpe", ".bmp", ".gif", ".tif", ".tiff"}
    Private Shared ReadOnly CourseTextExtensions As String() = {".txt", ".csv", ".json", ".xml", ".md", ".sql", ".cs", ".vb", ".xaml", ".py", ".js", ".html", ".htm", ".css", ".log", ".yml", ".yaml"}
    Private Shared ReadOnly SubmissionTextExtensions As String() = {
        ".txt", ".csv", ".json", ".xml", ".md", ".sql", ".cs", ".vb", ".xaml",
        ".py", ".js", ".ts", ".jsx", ".tsx", ".html", ".htm", ".css", ".scss", ".less",
        ".java", ".c", ".h", ".cpp", ".hpp", ".go", ".rs", ".php", ".rb", ".swift",
        ".kt", ".kts", ".sh", ".bash", ".ps1", ".psm1", ".bat", ".cmd", ".yml", ".yaml",
        ".toml", ".ini", ".cfg", ".conf", ".config", ".properties", ".log", ".vue", ".svelte"
    }
    Private Shared ReadOnly PowerPointExtensions As String() = {".ppt", ".pptx", ".pptm", ".pps", ".ppsx", ".ppsm"}
    Private Shared ReadOnly WordExtensions As String() = {".doc", ".docx", ".docm", ".dot", ".dotx", ".dotm", ".rtf"}
    Private Const MaximumTextPreviewBytes As Integer = 2 * 1024 * 1024

    Public Function CreateImage(imageBytes As Byte()) As ImageSource _
        Implements IFilePreviewService.CreateImage
        Return LoadImageFromBytes(imageBytes)
    End Function

    Public Function PreviewCourseFile(filePath As String) As FilePreviewResult _
        Implements IFilePreviewService.PreviewCourseFile
        If String.IsNullOrWhiteSpace(filePath) Then Throw New InvalidOperationException("No file is attached to this record.")
        If Not File.Exists(filePath) Then Throw New FileNotFoundException("The file could not be found on this device.", filePath)

        Dim fileName = System.IO.Path.GetFileName(filePath)
        Dim extension = System.IO.Path.GetExtension(filePath).ToLowerInvariant()
        Dim image As ImageSource = Nothing
        Dim text = String.Empty
        Dim message = String.Empty

        If ImageExtensions.Contains(extension) Then
            image = LoadImageFromBytes(File.ReadAllBytes(filePath))
            If image Is Nothing Then message = "This image could not be previewed. Download it to open it."
        ElseIf CourseTextExtensions.Contains(extension) Then
            Dim fileInfo As New FileInfo(filePath)
            If fileInfo.Length > MaximumTextPreviewBytes Then
                message = "This file is too large to preview. Download it to open it."
            Else
                text = File.ReadAllText(filePath)
            End If
        Else
            message = "Preview is not available for this file type. Download it to open it."
        End If

        Return New FilePreviewResult(fileName, image, text, message, False)
    End Function

    Public Function PreviewSubmissionFile(submissionFile As SubmissionFile) As FilePreviewResult _
        Implements IFilePreviewService.PreviewSubmissionFile
        If submissionFile Is Nothing Then Throw New ArgumentNullException(NameOf(submissionFile))

        Dim extension = System.IO.Path.GetExtension(If(submissionFile.FileName, String.Empty)).ToLowerInvariant()
        If String.IsNullOrWhiteSpace(extension) Then
            extension = System.IO.Path.GetExtension(If(submissionFile.StoragePath, String.Empty)).ToLowerInvariant()
        End If
        Dim image As ImageSource = Nothing
        Dim text = String.Empty
        Dim message = String.Empty
        Dim requiresExternalApp = False

        If ImageExtensions.Contains(extension) Then
            image = LoadImageFromBytes(submissionFile.Data)
            If image Is Nothing Then message = "This image could not be previewed. Use Download to save it."
        ElseIf SubmissionTextExtensions.Contains(extension) Then
            If submissionFile.Data.Length > MaximumTextPreviewBytes Then
                message = "This file is too large to preview. Use Download to save it."
            Else
                Using stream As New MemoryStream(submissionFile.Data)
                    Using reader As New StreamReader(stream, True)
                        text = reader.ReadToEnd()
                    End Using
                End Using
            End If
        ElseIf PowerPointExtensions.Contains(extension) Then
            requiresExternalApp = True
            message = "Opened in Microsoft PowerPoint."
        ElseIf WordExtensions.Contains(extension) Then
            requiresExternalApp = True
            message = "Opened in Microsoft Word."
        Else
            message = "Preview is not available for this file type. Use Download to save and open it."
        End If

        Return New FilePreviewResult(submissionFile.FileName, image, text, message, requiresExternalApp)
    End Function

    Private Shared Function LoadImageFromBytes(imageBytes As Byte()) As ImageSource
        If imageBytes Is Nothing OrElse imageBytes.Length = 0 Then Return Nothing

        Using stream As New MemoryStream(imageBytes)
            Dim image As New BitmapImage()
            image.BeginInit()
            image.CacheOption = BitmapCacheOption.OnLoad
            image.StreamSource = stream
            image.EndInit()
            image.Freeze()
            Return image
        End Using
    End Function
End Class
