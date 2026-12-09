Imports System.Diagnostics

Public NotInheritable Class SubmissionFileService
    Implements ISubmissionFileService

    Private ReadOnly _repository As IClassDetailsRepository

    Public Sub New(repository As IClassDetailsRepository)
        If repository Is Nothing Then Throw New ArgumentNullException(NameOf(repository))
        _repository = repository
    End Sub

    Public Function LoadForInstructor(courseId As Integer, submissionId As Integer) As SubmissionFile _
        Implements ISubmissionFileService.LoadForInstructor
        Return _repository.LoadInstructorSubmissionFile(courseId, submissionId)
    End Function

    Public Function LoadForStudent(courseId As Integer, submissionId As Integer, userId As Integer) As SubmissionFile _
        Implements ISubmissionFileService.LoadForStudent
        Return _repository.LoadStudentSubmissionFile(courseId, submissionId, userId)
    End Function

    Public Sub OpenInDefaultApplication(submissionFile As SubmissionFile) _
        Implements ISubmissionFileService.OpenInDefaultApplication
        If submissionFile Is Nothing Then Throw New ArgumentNullException(NameOf(submissionFile))

        If submissionFile.Data Is Nothing OrElse submissionFile.Data.Length = 0 Then
            If String.IsNullOrWhiteSpace(submissionFile.StoragePath) OrElse Not IO.File.Exists(submissionFile.StoragePath) Then
                Throw New InvalidOperationException("The submitted file is no longer available.")
            End If

            Process.Start(New ProcessStartInfo(IO.Path.GetFullPath(submissionFile.StoragePath)) With {
                .UseShellExecute = True
            })
            Return
        End If

        Dim folder = IO.Path.Combine(IO.Path.GetTempPath(), "QCULearnspace", "Submissions")
        IO.Directory.CreateDirectory(folder)
        Dim fileName = If(String.IsNullOrWhiteSpace(submissionFile.FileName), "submission", submissionFile.FileName)
        Dim filePath = IO.Path.Combine(folder, Guid.NewGuid().ToString("N") & IO.Path.GetExtension(fileName))
        IO.File.WriteAllBytes(filePath, submissionFile.Data)
        Process.Start(New ProcessStartInfo(filePath) With {.UseShellExecute = True})
    End Sub

    Public Sub SaveTo(submissionFile As SubmissionFile, destinationPath As String) _
        Implements ISubmissionFileService.SaveTo
        If submissionFile Is Nothing Then Throw New ArgumentNullException(NameOf(submissionFile))
        If String.IsNullOrWhiteSpace(destinationPath) Then Throw New ArgumentException("A destination path is required.", NameOf(destinationPath))
        If submissionFile.Data Is Nothing OrElse submissionFile.Data.Length = 0 Then
            Throw New InvalidOperationException("This submission has no stored file. Ask the student to submit it again.")
        End If

        IO.File.WriteAllBytes(destinationPath, submissionFile.Data)
    End Sub
End Class
