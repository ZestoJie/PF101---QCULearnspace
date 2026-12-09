Public Interface IFilePreviewService
    Function CreateImage(imageBytes As Byte()) As System.Windows.Media.ImageSource
    Function PreviewCourseFile(path As String) As FilePreviewResult
    Function PreviewSubmissionFile(submissionFile As SubmissionFile) As FilePreviewResult
End Interface
