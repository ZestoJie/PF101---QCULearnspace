Imports System.Collections.ObjectModel
Imports System.Linq

Public Class AnnouncementsViewModel
    Inherits ViewModelBase

    Private ReadOnly _allAnnouncements As ObservableCollection(Of Announcement)
    Private ReadOnly _filteredAnnouncements As ObservableCollection(Of Announcement)
    Private _searchText As String
    Private _selectedCourse As String = "All Courses"
    Private _selectedAnnouncement As Announcement

    Public Sub New()
        _allAnnouncements = New ObservableCollection(Of Announcement) From {
            New Announcement With {.Course = "CC101 - Introduction to Computing", .Title = "Class Suspension (September 10)", .Author = "Prof. Bernabe", .AnnouncementDate = "Sept. 11, 2026", .Status = "Active"},
            New Announcement With {.Course = "CC101 - Introduction to Computing", .Title = "Project Guidelines", .Author = "Prof. Soriano", .AnnouncementDate = "Sept. 16, 2026", .Status = "Active"},
            New Announcement With {.Course = "CC101 - Introduction to Computing", .Title = "Midterm Schedule", .Author = "Prof. Nadera", .AnnouncementDate = "Sept. 12, 2026", .Status = "Active"},
            New Announcement With {.Course = "CC101 - Introduction to Computing", .Title = "Midterm Schedule", .Author = "Prof. Jumoc", .AnnouncementDate = "Sept. 15, 2026", .Status = "Active"}
        }
        _filteredAnnouncements = New ObservableCollection(Of Announcement)()
        CreateAnnouncementCommand = New RelayCommand(Sub(parameter) StatusMessage = "Create Announcement clicked!")
        EditAnnouncementCommand = New RelayCommand(Sub(parameter) EditAnnouncement(TryCast(parameter, Announcement)))
        AttachmentCommand = New RelayCommand(Sub(parameter) ViewAttachment(TryCast(parameter, Announcement)))
        RefreshAnnouncements()
    End Sub

    Public ReadOnly Property Announcements As ObservableCollection(Of Announcement)
        Get
            Return _filteredAnnouncements
        End Get
    End Property

    Public ReadOnly Property CreateAnnouncementCommand As RelayCommand
    Public ReadOnly Property EditAnnouncementCommand As RelayCommand
    Public ReadOnly Property AttachmentCommand As RelayCommand

    Public Property SearchText As String
        Get
            Return _searchText
        End Get
        Set(value As String)
            If SetProperty(_searchText, value) Then RefreshAnnouncements()
        End Set
    End Property

    Public Property SelectedCourse As String
        Get
            Return _selectedCourse
        End Get
        Set(value As String)
            If SetProperty(_selectedCourse, value) Then RefreshAnnouncements()
        End Set
    End Property

    Public Property SelectedAnnouncement As Announcement
        Get
            Return _selectedAnnouncement
        End Get
        Set(value As Announcement)
            SetProperty(_selectedAnnouncement, value)
        End Set
    End Property

    Private Sub RefreshAnnouncements()
        Dim search = If(SearchText, String.Empty).Trim()
        Dim results = _allAnnouncements.Where(
            Function(item)
                Dim matchesSearch = String.IsNullOrWhiteSpace(search) OrElse
                    item.Title.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    item.Author.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    item.Course.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    item.Status.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                Dim matchesCourse = SelectedCourse = "All Courses" OrElse item.Course = SelectedCourse
                Return matchesSearch AndAlso matchesCourse
            End Function).ToList()

        _filteredAnnouncements.Clear()
        For Each item In results
            _filteredAnnouncements.Add(item)
        Next
    End Sub

    Private Sub EditAnnouncement(announcement As Announcement)
        If announcement Is Nothing Then
            StatusMessage = "Please select an announcement first."
            Return
        End If
        SelectedAnnouncement = announcement
        StatusMessage = "Selected announcement: " & announcement.Title
    End Sub

    Private Sub ViewAttachment(announcement As Announcement)
        If announcement Is Nothing Then
            StatusMessage = "Please select an announcement first."
            Return
        End If
        SelectedAnnouncement = announcement
        StatusMessage = "Attachment for: " & announcement.Title
    End Sub
End Class

Public Class Announcement
    Public Property Course As String
    Public Property Title As String
    Public Property Author As String
    Public Property AnnouncementDate As String
    Public Property Status As String
End Class
