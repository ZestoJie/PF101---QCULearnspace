Imports System.Data
Imports System.IO

Public Class ClassDetailsSubmissionActionsViewModel
    Inherits ViewModelBase

    Private ReadOnly _courseId As Integer
    Private ReadOnly _session As SessionService
    Private ReadOnly _repository As IClassDetailsRepository
    Private ReadOnly _submissionFileService As ISubmissionFileService
    Private ReadOnly _editor As ClassDetailsEditorViewModel
    Private ReadOnly _isStudent As Func(Of Boolean)
    Private ReadOnly _selectedActivityId As Func(Of Integer?)
    Private ReadOnly _selectedStudentSubmission As Func(Of DataRow)
    Private ReadOnly _ensureInstructorOwnsClass As Action
    Private ReadOnly _reloadClass As Action
    Private ReadOnly _showPopup As Action(Of String)
    Private ReadOnly _showToast As Action(Of String)
    Private ReadOnly _setStatusMessage As Action(Of String)

    Public Sub New(courseId As Integer,
                   session As SessionService,
                   repository As IClassDetailsRepository,
                   submissionFileService As ISubmissionFileService,
                   editor As ClassDetailsEditorViewModel,
                   isStudent As Func(Of Boolean),
                   selectedActivityId As Func(Of Integer?),
                   selectedStudentSubmission As Func(Of DataRow),
                   ensureInstructorOwnsClass As Action,
                   reloadClass As Action,
                   showPopup As Action(Of String),
                   showToast As Action(Of String),
                   setStatusMessage As Action(Of String))
        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If repository Is Nothing Then Throw New ArgumentNullException(NameOf(repository))
        If submissionFileService Is Nothing Then Throw New ArgumentNullException(NameOf(submissionFileService))
        If editor Is Nothing Then Throw New ArgumentNullException(NameOf(editor))
        If isStudent Is Nothing Then Throw New ArgumentNullException(NameOf(isStudent))
        If selectedActivityId Is Nothing Then Throw New ArgumentNullException(NameOf(selectedActivityId))
        If selectedStudentSubmission Is Nothing Then Throw New ArgumentNullException(NameOf(selectedStudentSubmission))
        If ensureInstructorOwnsClass Is Nothing Then Throw New ArgumentNullException(NameOf(ensureInstructorOwnsClass))
        If reloadClass Is Nothing Then Throw New ArgumentNullException(NameOf(reloadClass))
        If showPopup Is Nothing Then Throw New ArgumentNullException(NameOf(showPopup))
        If showToast Is Nothing Then Throw New ArgumentNullException(NameOf(showToast))
        If setStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(setStatusMessage))

        _courseId = courseId
        _session = session
        _repository = repository
        _submissionFileService = submissionFileService
        _editor = editor
        _isStudent = isStudent
        _selectedActivityId = selectedActivityId
        _selectedStudentSubmission = selectedStudentSubmission
        _ensureInstructorOwnsClass = ensureInstructorOwnsClass
        _reloadClass = reloadClass
        _showPopup = showPopup
        _showToast = showToast
        _setStatusMessage = setStatusMessage
    End Sub

    Public Sub OpenSelectedStudentSubmissionFile()
        Try
            Dim submission = _selectedStudentSubmission()
            If submission Is Nothing OrElse submission.IsNull("SubmissionId") Then
                Throw New InvalidOperationException("No submitted file is available for this assignment.")
            End If

            Dim submissionFile = _submissionFileService.LoadForStudent(
                _courseId,
                Convert.ToInt32(submission("SubmissionId")),
                _session.CurrentUser.UserId)
            _submissionFileService.OpenInDefaultApplication(submissionFile)
            _setStatusMessage(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub SubmitAssignment()
        Try
            If Not _isStudent() Then
                Throw New UnauthorizedAccessException("Only enrolled students can submit assignments.")
            End If

            Dim selectedActivity = _selectedActivityId()
            If Not selectedActivity.HasValue Then
                Throw New ArgumentException("Select an assignment first.")
            End If

            If String.IsNullOrWhiteSpace(_editor.SubmissionFilePath) AndAlso
               String.IsNullOrWhiteSpace(_editor.SubmissionContent) Then
                Throw New ArgumentException("Attach a file or enter submission content.")
            End If

            Dim submittedFileBytes As Byte() = Nothing
            Dim submittedFileName As String = Nothing
            If Not String.IsNullOrWhiteSpace(_editor.SubmissionFilePath) Then
                Dim fullPath = Path.GetFullPath(_editor.SubmissionFilePath.Trim())
                If Not File.Exists(fullPath) Then
                    Throw New FileNotFoundException("The selected submission file could not be found.", fullPath)
                End If

                submittedFileBytes = File.ReadAllBytes(fullPath)
                submittedFileName = Path.GetFileName(fullPath)
            End If

            _repository.SubmitAssignment(
                _courseId,
                selectedActivity.Value,
                _session.CurrentUser.UserId,
                _editor.SubmissionFilePath,
                submittedFileName,
                submittedFileBytes,
                _editor.SubmissionContent)

            _showToast("Assignment submitted successfully.")
            _editor.SubmissionFilePath = String.Empty
            _editor.SubmissionContent = String.Empty
            _reloadClass()
            _showPopup(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub CreateSubmission()
        Try
            _ensureInstructorOwnsClass()
            If String.IsNullOrWhiteSpace(_editor.SubmissionTitle) Then
                Throw New ArgumentException("Enter a submission title.")
            End If
            If String.IsNullOrWhiteSpace(_editor.SubmissionClass) Then
                Throw New ArgumentException("Enter a class.")
            End If
            If String.IsNullOrWhiteSpace(_editor.SubmissionFilePath) Then
                Throw New ArgumentException("Insert a submission.")
            End If

            _showToast("Submission created successfully.")
            _editor.SubmissionTitle = String.Empty
            _editor.SubmissionClass = String.Empty
            _editor.SubmissionFilePath = String.Empty
            _showPopup(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub GradeSubmission(row As DataRowView, gradeActivityId As Integer, gradeUserId As Integer)
        Try
            _ensureInstructorOwnsClass()
            Dim activityId = gradeActivityId
            Dim userId = gradeUserId

            If row IsNot Nothing Then
                activityId = Convert.ToInt32(row("ActivityId"))
                userId = Convert.ToInt32(row("UserId"))
            End If

            If activityId <= 0 OrElse userId <= 0 Then
                Throw New ArgumentException("Select a submission first.")
            End If

            Dim score As Decimal
            If Not Decimal.TryParse(If(_editor.GradeScore, String.Empty).Trim(), score) Then
                Throw New ArgumentException("Enter a valid grade.")
            End If
            If score < 0D OrElse score > 100D Then
                Throw New ArgumentException("Grade must be between 0 and 100 percent.")
            End If

            _repository.GradeSubmission(
                _courseId,
                activityId,
                userId,
                score,
                _editor.SubmissionRemarks)

            _showToast("Submission graded.")
            _editor.GradeScore = String.Empty
            _editor.SubmissionRemarks = String.Empty
            _reloadClass()
            _showPopup(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub
End Class
