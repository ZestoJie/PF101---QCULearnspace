Public Interface IFilePreviewService
    Function CreateImage(imageBytes As Byte()) As System.Windows.Media.ImageSource
    Function PreviewCourseFile(fileName As String, fileBytes As Byte()) As FilePreviewResult
    Function PreviewSubmissionFile(submissionFile As SubmissionFile) As FilePreviewResult
End Interface
