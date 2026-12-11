Imports System.Data
Imports System.Windows.Media

Public Class ClassDetailsCourseDataViewModel
    Inherits ViewModelBase

    Private ReadOnly _courseId As Integer
    Private ReadOnly _session As SessionService
    Private ReadOnly _repository As IClassDetailsRepository
    Private ReadOnly _filePreviewService As IFilePreviewService
    Private _courseTitle As String
    Private _courseMeta As String
    Private _description As String
    Private _instructor As String
    Private _inviteCode As String
    Private _courseIcon As ImageSource
    Private _courseInstructorId As Integer?
    Private _canManageCourse As Boolean
    Private _isStudent As Boolean
    Private _materials As DataTable
    Private _announcements As DataTable
    Private _activities As DataTable
    Private _submissionAssignmentChoices As DataTable
    Private _submissions As DataTable
    Private _students As DataTable
    Private _instructors As DataTable

    Public Sub New(courseId As Integer,
                   session As SessionService,
                   repository As IClassDetailsRepository,
                   filePreviewService As IFilePreviewService)
        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If repository Is Nothing Then Throw New ArgumentNullException(NameOf(repository))
        If filePreviewService Is Nothing Then Throw New ArgumentNullException(NameOf(filePreviewService))

        _courseId = courseId
        _session = session
        _repository = repository
        _filePreviewService = filePreviewService
    End Sub

    Public Property CourseTitle As String
        Get
            Return _courseTitle
        End Get
        Private Set(value As String)
            SetProperty(_courseTitle, value)
        End Set
    End Property

    Public Property CourseMeta As String
        Get
            Return _courseMeta
        End Get
        Private Set(value As String)
            SetProperty(_courseMeta, value)
        End Set
    End Property

    Public Property Description As String
        Get
            Return _description
        End Get
        Private Set(value As String)
            SetProperty(_description, value)
        End Set
    End Property

    Public Property Instructor As String
        Get
            Return _instructor
        End Get
        Private Set(value As String)
            SetProperty(_instructor, value)
        End Set
    End Property

    Public Property InviteCode As String
        Get
            Return _inviteCode
        End Get
        Private Set(value As String)
            SetProperty(_inviteCode, value)
        End Set
    End Property

    Public Property CourseIcon As ImageSource
        Get
            Return _courseIcon
        End Get
        Set(value As ImageSource)
            SetProperty(_courseIcon, value)
        End Set
    End Property

    Public ReadOnly Property CourseInstructorId As Integer?
        Get
            Return _courseInstructorId
        End Get
    End Property

    Public ReadOnly Property CanManageCourse As Boolean
        Get
            Return _canManageCourse
        End Get
    End Property

    Public ReadOnly Property IsStudent As Boolean
        Get
            Return _isStudent
        End Get
    End Property

    Public ReadOnly Property Materials As DataView
        Get
            Return If(_materials Is Nothing, Nothing, _materials.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Announcements As DataView
        Get
            Return If(_announcements Is Nothing, Nothing, _announcements.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Activities As DataView
        Get
            Return If(_activities Is Nothing, Nothing, _activities.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Submissions As DataView
        Get
            Return If(_submissions Is Nothing, Nothing, _submissions.DefaultView)
        End Get
    End Property

    Public ReadOnly Property SubmissionAssignmentChoices As DataView
        Get
            Return If(_submissionAssignmentChoices Is Nothing, Nothing, _submissionAssignmentChoices.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Students As DataView
        Get
            Return If(_students Is Nothing, Nothing, _students.DefaultView)
        End Get
    End Property

    Public ReadOnly Property InstructorChoices As DataView
        Get
            Return If(_instructors Is Nothing, Nothing, _instructors.DefaultView)
        End Get
    End Property

    Friend ReadOnly Property MaterialsTable As DataTable
        Get
            Return _materials
        End Get
    End Property

    Friend ReadOnly Property ActivitiesTable As DataTable
        Get
            Return _activities
        End Get
    End Property

    Friend ReadOnly Property SubmissionsTable As DataTable
        Get
            Return _submissions
        End Get
    End Property

    Friend ReadOnly Property SubmissionAssignmentChoicesTable As DataTable
        Get
            Return _submissionAssignmentChoices
        End Get
    End Property

    Friend ReadOnly Property StudentsTable As DataTable
        Get
            Return _students
        End Get
    End Property

    Public Function LoadClass(showArchivedRecords As Boolean) As Boolean
        Try
            Dim user = _session.CurrentUser
            If user Is Nothing Then Throw New UnauthorizedAccessException("Sign in to open a class.")

            Dim isInstructor = user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase)
            Dim isStudent = user.Role.Equals("student", StringComparison.OrdinalIgnoreCase)
            If Not isInstructor AndAlso Not isStudent Then
                Throw New UnauthorizedAccessException("Only students and instructors can open a class.")
            End If

            Dim course = _repository.LoadCourseDetails(_courseId, user.UserId, isInstructor)
            CourseMeta = If(String.IsNullOrWhiteSpace(course.CourseCode), "Course code not available yet.", course.CourseCode)
            CourseTitle = If(String.IsNullOrWhiteSpace(course.Title), "Course name not available yet.", course.Title)
            InviteCode = If(String.IsNullOrWhiteSpace(course.InviteCode), "Class code not available yet.", course.InviteCode)
            Description = If(String.IsNullOrWhiteSpace(course.Description), "No course description has been added yet.", course.Description)
            Instructor = If(String.IsNullOrWhiteSpace(course.InstructorName), "Instructor not assigned yet.", "Instructor: " & course.InstructorName)
            CourseIcon = _filePreviewService.CreateImage(course.ImageBytes)
            _courseInstructorId = course.InstructorId
            If SetProperty(_canManageCourse, isInstructor, NameOf(CanManageCourse)) Then OnPropertyChanged(NameOf(CanManageCourse))
            If SetProperty(_isStudent, isStudent, NameOf(isStudent)) Then OnPropertyChanged(NameOf(isStudent))

            Dim snapshot = _repository.LoadClassData(_courseId, user.UserId, isInstructor, showArchivedRecords)
            _instructors = snapshot.Instructors
            _materials = snapshot.Materials
            _announcements = snapshot.Announcements
            _activities = snapshot.Activities
            _submissionAssignmentChoices = snapshot.SubmissionAssignmentChoices
            _submissions = snapshot.Submissions
            _students = snapshot.Students
            OnPropertyChanged(NameOf(InstructorChoices))
            OnPropertyChanged(NameOf(Materials))
            OnPropertyChanged(NameOf(Announcements))
            OnPropertyChanged(NameOf(Activities))
            OnPropertyChanged(NameOf(SubmissionAssignmentChoices))
            OnPropertyChanged(NameOf(Submissions))
            OnPropertyChanged(NameOf(Students))
            ErrorMessage = String.Empty
            Return True
        Catch ex As Exception
            ErrorMessage = ex.Message
            Return False
        End Try
    End Function
End Class
