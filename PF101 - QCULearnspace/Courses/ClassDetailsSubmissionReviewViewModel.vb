Imports System.Data

Public Class ClassDetailsSubmissionReviewViewModel
    Inherits ViewModelBase

    Private ReadOnly _courseId As Integer
    Private ReadOnly _ensureInstructorOwnsClass As Action
    Private ReadOnly _submissions As ClassDetailsInstructorSubmissionsViewModel
    Private ReadOnly _preview As SubmissionPreviewViewModel
    Private ReadOnly _setStatusMessage As Action(Of String)
    Private ReadOnly _setGradeScore As Action(Of String)
    Private ReadOnly _notifyGradeFileCommands As Action
    Private ReadOnly _setPopupState As Action(Of String)
    Private ReadOnly _notifyAnyPopupVisibility As Action

    Public Sub New(courseId As Integer,
                   ensureInstructorOwnsClass As Action,
                   submissions As ClassDetailsInstructorSubmissionsViewModel,
                   preview As SubmissionPreviewViewModel,
                   setStatusMessage As Action(Of String),
                   setGradeScore As Action(Of String),
                   notifyGradeFileCommands As Action,
                   setPopupState As Action(Of String),
                   notifyAnyPopupVisibility As Action)
        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If ensureInstructorOwnsClass Is Nothing Then Throw New ArgumentNullException(NameOf(ensureInstructorOwnsClass))
        If submissions Is Nothing Then Throw New ArgumentNullException(NameOf(submissions))
        If preview Is Nothing Then Throw New ArgumentNullException(NameOf(preview))
        If setStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(setStatusMessage))
        If setGradeScore Is Nothing Then Throw New ArgumentNullException(NameOf(setGradeScore))
        If notifyGradeFileCommands Is Nothing Then Throw New ArgumentNullException(NameOf(notifyGradeFileCommands))
        If setPopupState Is Nothing Then Throw New ArgumentNullException(NameOf(setPopupState))
        If notifyAnyPopupVisibility Is Nothing Then Throw New ArgumentNullException(NameOf(notifyAnyPopupVisibility))

        _courseId = courseId
        _ensureInstructorOwnsClass = ensureInstructorOwnsClass
        _submissions = submissions
        _preview = preview
        _setStatusMessage = setStatusMessage
        _setGradeScore = setGradeScore
        _notifyGradeFileCommands = notifyGradeFileCommands
        _setPopupState = setPopupState
        _notifyAnyPopupVisibility = notifyAnyPopupVisibility
    End Sub

    Public Sub OpenSubmissionFile(row As DataRowView)
        ShowSubmissionFile(row)
    End Sub

    Public Sub PreviewSubmissionFile(row As DataRowView)
        ShowSubmissionFile(row)
    End Sub

    Public Sub DownloadSubmissionFile(row As DataRowView)
        Try
            _ensureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("SubmissionId") Then
                Throw New ArgumentException("Select a submission first.")
            End If
            _preview.Download(_courseId, Convert.ToInt32(row("SubmissionId")))
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub OpenGradePopup(row As DataRowView)
        Try
            _ensureInstructorOwnsClass()
            If row Is Nothing Then
                _setStatusMessage("Select a submission first.")
                Return
            End If

            _submissions.SelectGradeSubmission(row)
            _preview.SetDetails(row)
            _notifyGradeFileCommands()
            _setGradeScore(String.Empty)
            _setPopupState("grade")
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub PreviewGradeSubmissionFile()
        _preview.Show(_courseId, _submissions.GradeSubmissionId)
    End Sub

    Public Sub DownloadGradeSubmissionFile()
        _preview.Download(_courseId, _submissions.GradeSubmissionId)
    End Sub

    Public Sub CloseAllPopups(quiz As QuizViewModel,
                              closeSubmissionPreview As Action)
        _setPopupState(String.Empty)
        quiz.SetCreateQuizPopupVisibility(False)
        closeSubmissionPreview()
        quiz.CloseQuizScoresCommand.Execute(Nothing)
        _notifyAnyPopupVisibility()
    End Sub

    Private Sub ShowSubmissionFile(row As DataRowView)
        Try
            _ensureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("SubmissionId") Then
                Throw New ArgumentException("Select a submission first.")
            End If

            _preview.SetDetails(row)
            _preview.Show(_courseId, Convert.ToInt32(row("SubmissionId")))
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub
End Class
