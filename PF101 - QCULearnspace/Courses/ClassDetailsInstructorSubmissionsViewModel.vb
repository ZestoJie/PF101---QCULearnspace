Imports System.Data
Imports System.Windows

Public Class ClassDetailsInstructorSubmissionsViewModel
    Inherits ViewModelBase

    Private _grades As DataTable
    Private _gradeActivityId As Integer
    Private _gradeUserId As Integer
    Private _gradeSubmissionId As Integer
    Private _gradeTarget As String
    Private _selectedActivityId As Integer?
    Private _assignmentSubmissionTitle As String
    Private _assignmentSubmissions As DataView
    Private _assignmentSubmissionsVisibility As Visibility = Visibility.Collapsed
    Private ReadOnly _ensureInstructorOwnsClass As Action
    Private ReadOnly _setStatusMessage As Action(Of String)

    Public Sub New(ensureInstructorOwnsClass As Action, setStatusMessage As Action(Of String))
        If ensureInstructorOwnsClass Is Nothing Then Throw New ArgumentNullException(NameOf(ensureInstructorOwnsClass))
        If setStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(setStatusMessage))
        _ensureInstructorOwnsClass = ensureInstructorOwnsClass
        _setStatusMessage = setStatusMessage
    End Sub

    Public Property Grades As DataTable
        Get
            Return _grades
        End Get
        Set(value As DataTable)
            SetProperty(_grades, value)
        End Set
    End Property

    Public Property GradeActivityId As Integer
        Get
            Return _gradeActivityId
        End Get
        Friend Set(value As Integer)
            SetProperty(_gradeActivityId, value)
        End Set
    End Property

    Public Property GradeUserId As Integer
        Get
            Return _gradeUserId
        End Get
        Friend Set(value As Integer)
            SetProperty(_gradeUserId, value)
        End Set
    End Property

    Public Property GradeSubmissionId As Integer
        Get
            Return _gradeSubmissionId
        End Get
        Friend Set(value As Integer)
            SetProperty(_gradeSubmissionId, value)
        End Set
    End Property

    Public Property GradeTarget As String
        Get
            Return _gradeTarget
        End Get
        Friend Set(value As String)
            SetProperty(_gradeTarget, value)
        End Set
    End Property

    Public Property AssignmentSubmissionTitle As String
        Get
            Return _assignmentSubmissionTitle
        End Get
        Friend Set(value As String)
            SetProperty(_assignmentSubmissionTitle, value)
        End Set
    End Property

    Public Property AssignmentSubmissions As DataView
        Get
            Return _assignmentSubmissions
        End Get
        Friend Set(value As DataView)
            SetProperty(_assignmentSubmissions, value)
        End Set
    End Property

    Public Property AssignmentSubmissionsVisibility As Visibility
        Get
            Return _assignmentSubmissionsVisibility
        End Get
        Friend Set(value As Visibility)
            SetProperty(_assignmentSubmissionsVisibility, value)
        End Set
    End Property

    Public Sub OpenActivitySubmissions(row As DataRowView, submissions As DataTable)
        Try
            _ensureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("ID") Then Throw New ArgumentException("Select an assignment first.")
            If submissions Is Nothing Then Throw New InvalidOperationException("Submissions could not be loaded.")

            _selectedActivityId = Convert.ToInt32(row("ID"))
            AssignmentSubmissionTitle = Convert.ToString(row("Title"))
            Dim assignmentView As New DataView(submissions)
            assignmentView.RowFilter = "ActivityId = " & _selectedActivityId.Value.ToString()
            AssignmentSubmissions = assignmentView
            AssignmentSubmissionsVisibility = Visibility.Visible
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub CloseActivitySubmissions()
        AssignmentSubmissionsVisibility = Visibility.Collapsed
        _selectedActivityId = Nothing
        AssignmentSubmissionTitle = String.Empty
        AssignmentSubmissions = Nothing
    End Sub

    Public Sub SelectGradeSubmission(row As DataRowView)
        _gradeActivityId = Convert.ToInt32(row("ActivityId"))
        _gradeUserId = Convert.ToInt32(row("UserId"))
        _gradeSubmissionId = Convert.ToInt32(row("SubmissionId"))
        GradeTarget = row("Student").ToString() & " — " & row("Assignment").ToString()
        OnPropertyChanged(NameOf(GradeActivityId))
        OnPropertyChanged(NameOf(GradeUserId))
        OnPropertyChanged(NameOf(GradeSubmissionId))
    End Sub

End Class
