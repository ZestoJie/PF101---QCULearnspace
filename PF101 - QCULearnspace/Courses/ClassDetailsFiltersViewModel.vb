Imports System.Data

Public Class ClassDetailsFiltersViewModel
    Inherits ViewModelBase

    Private ReadOnly _filterService As IClassDetailsFilterService
    Private _materials As DataTable
    Private _activities As DataTable
    Private _students As DataTable
    Private _submissions As DataTable
    Private _grades As DataTable
    Private _isInstructor As Boolean
    Private _materialSearchText As String
    Private _activitySearchText As String
    Private _activityStatusFilter As String = String.Empty
    Private _studentSearchText As String
    Private _studentSortField As String = "Last Name"
    Private _submissionSearchText As String
    Private _selectedSubmissionAssignmentId As Integer
    Private _showUngradedSubmissions As Boolean = True
    Private _showGradedSubmissions As Boolean
    Private _gradeSearchText As String

    Public Sub New(filterService As IClassDetailsFilterService)
        If filterService Is Nothing Then Throw New ArgumentNullException(NameOf(filterService))
        _filterService = filterService
    End Sub

    Public Property MaterialSearchText As String
        Get
            Return _materialSearchText
        End Get
        Set(value As String)
            If SetProperty(_materialSearchText, value) Then ApplyMaterialFilter()
        End Set
    End Property

    Public Property ShowUngradedSubmissions As Boolean
        Get
            Return _showUngradedSubmissions
        End Get
        Set(value As Boolean)
            If SetProperty(_showUngradedSubmissions, value) Then ApplySubmissionFilter()
        End Set
    End Property

    Public Property ShowGradedSubmissions As Boolean
        Get
            Return _showGradedSubmissions
        End Get
        Set(value As Boolean)
            If SetProperty(_showGradedSubmissions, value) Then ApplySubmissionFilter()
        End Set
    End Property

    Public Property SelectedSubmissionAssignmentId As Integer
        Get
            Return _selectedSubmissionAssignmentId
        End Get
        Set(value As Integer)
            If SetProperty(_selectedSubmissionAssignmentId, value) Then ApplySubmissionFilter()
        End Set
    End Property

    Public Property ActivitySearchText As String
        Get
            Return _activitySearchText
        End Get
        Set(value As String)
            If SetProperty(_activitySearchText, value) Then ApplyActivityFilter()
        End Set
    End Property

    Public Property StudentSearchText As String
        Get
            Return _studentSearchText
        End Get
        Set(value As String)
            If SetProperty(_studentSearchText, value) Then ApplyStudentFilter()
        End Set
    End Property

    Public Property StudentSortField As String
        Get
            Return _studentSortField
        End Get
        Set(value As String)
            If SetProperty(_studentSortField, value) Then ApplyStudentSort()
        End Set
    End Property

    Public Property SubmissionSearchText As String
        Get
            Return _submissionSearchText
        End Get
        Set(value As String)
            If SetProperty(_submissionSearchText, value) Then ApplySubmissionFilter()
        End Set
    End Property

    Public Property GradeSearchText As String
        Get
            Return _gradeSearchText
        End Get
        Set(value As String)
            If SetProperty(_gradeSearchText, value) Then ApplyGradeFilter()
        End Set
    End Property

    Public Sub UpdateContext(materials As DataTable,
                             activities As DataTable,
                             students As DataTable,
                             submissions As DataTable,
                             grades As DataTable,
                             isInstructor As Boolean)
        _materials = materials
        _activities = activities
        _students = students
        _submissions = submissions
        _grades = grades
        _isInstructor = isInstructor
        ApplyMaterialFilter()
        ApplyActivityFilter()
        ApplyStudentFilter()
        ApplySubmissionFilter()
        ApplyGradeFilter()
    End Sub

    Public Sub SetGrades(grades As DataTable)
        _grades = grades
        ApplyGradeFilter()
    End Sub

    Public Sub SetActivityStatusFilter(status As String)
        _activityStatusFilter = If(_activityStatusFilter = status, String.Empty, status)
        ApplyActivityFilter()
    End Sub

    Private Sub ApplyMaterialFilter()
        If _materials Is Nothing Then Return
        _materials.DefaultView.RowFilter = _filterService.BuildMaterialFilter(MaterialSearchText)
    End Sub

    Private Sub ApplyActivityFilter()
        If _activities Is Nothing Then Return
        _activities.DefaultView.RowFilter = _filterService.BuildActivityFilter(
            ActivitySearchText,
            _activityStatusFilter,
            DateTime.Now)
    End Sub

    Private Sub ApplyStudentFilter()
        If _students Is Nothing Then Return
        _students.DefaultView.RowFilter = _filterService.BuildStudentFilter(StudentSearchText)
        ApplyStudentSort()
    End Sub

    Private Sub ApplyStudentSort()
        If _students Is Nothing Then Return
        _students.DefaultView.Sort = _filterService.BuildStudentSort(StudentSortField)
    End Sub

    Private Sub ApplySubmissionFilter()
        If _submissions Is Nothing Then Return
        _submissions.DefaultView.RowFilter = _filterService.BuildSubmissionFilter(
            SubmissionSearchText,
            _isInstructor,
            SelectedSubmissionAssignmentId,
            ShowUngradedSubmissions,
            ShowGradedSubmissions)
    End Sub

    Private Sub ApplyGradeFilter()
        If _grades Is Nothing Then Return
        _grades.DefaultView.RowFilter = _filterService.BuildGradeFilter(GradeSearchText)
    End Sub
End Class
