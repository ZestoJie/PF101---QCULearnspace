Public Interface ISubmissionFileService
    Function LoadForInstructor(courseId As Integer, submissionId As Integer) As SubmissionFile
    Function LoadForStudent(courseId As Integer, submissionId As Integer, userId As Integer) As SubmissionFile
    Sub OpenInDefaultApplication(submissionFile As SubmissionFile)
    Sub SaveTo(submissionFile As SubmissionFile, destinationPath As String)
End Interface
