Imports System.Collections.ObjectModel
Imports System.Linq

Public Class SubmissionsViewModel
    Inherits ViewModelBase

    Private ReadOnly _allSubmissions As New ObservableCollection(Of Submission)
    Private ReadOnly _submissions As New ObservableCollection(Of Submission)
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _selectedCourse As String = "All Courses"
    Private _selectedActivity As String = "All Types"
    Private _selectedStatus As String = "All Status"
    Private _searchText As String

    Public Sub New(session As SessionService, navigation As INavigationService)
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _session = session
        _navigation = navigation
        ViewCommand = New RelayCommand(Sub(parameter) ViewSubmission(TryCast(parameter, Submission)))
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                             RaiseEvent CloseRequested(Me, EventArgs.Empty)
                                         End Sub)
        ApplyFilters()
    End Sub

    Public ReadOnly Property Submissions As ObservableCollection(Of Submission)
        Get
            Return _submissions
        End Get
    End Property

    Public ReadOnly Property ViewCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand
    Public Event CloseRequested As EventHandler

    Public Property SelectedCourse As String
        Get
            Return _selectedCourse
        End Get
        Set(value As String)
            If SetProperty(_selectedCourse, value) Then ApplyFilters()
        End Set
    End Property

    Public Property SelectedActivity As String
        Get
            Return _selectedActivity
        End Get
        Set(value As String)
            If SetProperty(_selectedActivity, value) Then ApplyFilters()
        End Set
    End Property

    Public Property SelectedStatus As String
        Get
            Return _selectedStatus
        End Get
        Set(value As String)
            If SetProperty(_selectedStatus, value) Then ApplyFilters()
        End Set
    End Property

    Public Property SearchText As String
        Get
            Return _searchText
        End Get
        Set(value As String)
            If SetProperty(_searchText, value) Then ApplyFilters()
        End Set
    End Property

    Private Sub ApplyFilters()
        Dim search = If(SearchText, String.Empty).Trim()
        Dim results = _allSubmissions.Where(
            Function(item)
                Return (SelectedCourse = "All Courses" OrElse item.Course = SelectedCourse) AndAlso
                       (SelectedActivity = "All Types" OrElse item.Activity = SelectedActivity) AndAlso
                       (SelectedStatus = "All Status" OrElse item.Status = SelectedStatus) AndAlso
                       (search.Length = 0 OrElse item.Student.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            End Function).ToList()
        _submissions.Clear()
        For Each item In results
            _submissions.Add(item)
        Next
    End Sub

    Private Sub ViewSubmission(submission As Submission)
        If submission Is Nothing Then Return
        StatusMessage = String.Join(Environment.NewLine, {
            "Student: " & submission.Student,
            "Activity: " & submission.Activity,
            "Course: " & submission.Course,
            "Submitted: " & submission.Submitted,
            "Status: " & submission.Status
        })
    End Sub
End Class

Public Class Submission
    Public Property Student As String
    Public Property Activity As String
    Public Property Course As String
    Public Property Submitted As String
    Public Property Status As String
End Class
