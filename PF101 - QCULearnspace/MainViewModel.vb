Imports System.Collections.ObjectModel
Imports System.Data
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class MainViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation

        LoginCommand = New RelayCommand(Sub(parameter) _navigation.NavigateToLogin())
        RegisterCommand = New RelayCommand(Sub(parameter) RaiseEvent RegisterRequested(Me, EventArgs.Empty))
        DashboardCommand = New RelayCommand(Sub(parameter) _navigation.NavigateHome())
        CoursesCommand = New RelayCommand(Sub(parameter) NavigateToCourses())
        OpenSectionCommand = New RelayCommand(Sub(parameter) NavigateToSection(CStr(parameter)))
        ProfileCommand = New RelayCommand(Sub(parameter) ShowProfile())
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                         End Sub)

        Courses = New ObservableCollection(Of CourseSummary)()
        Announcements = New ObservableCollection(Of AnnouncementSummary)()
        Activities = New ObservableCollection(Of ActivitySummary)()
        Reservations = New ObservableCollection(Of ReservationSummary)()
        RefreshUserState()
    End Sub

    Public ReadOnly Property LoginCommand As RelayCommand
    Public ReadOnly Property RegisterCommand As RelayCommand
    Public ReadOnly Property DashboardCommand As RelayCommand
    Public ReadOnly Property CoursesCommand As RelayCommand
    Public ReadOnly Property OpenSectionCommand As RelayCommand
    Public ReadOnly Property ProfileCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand

    Public Event RegisterRequested As EventHandler

    Public ReadOnly Property Courses As ObservableCollection(Of CourseSummary)
    Public ReadOnly Property Announcements As ObservableCollection(Of AnnouncementSummary)
    Public ReadOnly Property Activities As ObservableCollection(Of ActivitySummary)
    Public ReadOnly Property Reservations As ObservableCollection(Of ReservationSummary)

    Public Property IsSignedIn As Boolean
    Public Property UserName As String
    Public Property WelcomeText As String

    Public ReadOnly Property DashboardVisibility As Visibility
        Get
            Return If(IsSignedIn, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SignedOutVisibility As Visibility
        Get
            Return If(IsSignedIn, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public Property EnrolledCount As String
    Public Property PendingCount As String
    Public Property UpcomingCount As String
    Public Property NotificationCount As String

    Public ReadOnly Property CoursesEmptyVisibility As Visibility
        Get
            Return If(Courses.Count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property AnnouncementsEmptyVisibility As Visibility
        Get
            Return If(Announcements.Count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property ActivitiesEmptyVisibility As Visibility
        Get
            Return If(Activities.Count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property ReservationsEmptyVisibility As Visibility
        Get
            Return If(Reservations.Count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Private Sub RefreshUserState()
        Dim user = _session.CurrentUser
        IsSignedIn = user IsNot Nothing
        UserName = If(user Is Nothing, String.Empty, user.FullName)
        WelcomeText = If(user Is Nothing, "Welcome to QCULearnspace", "Welcome, " & user.FullName)
        OnPropertyChanged(NameOf(IsSignedIn))
        OnPropertyChanged(NameOf(UserName))
        OnPropertyChanged(NameOf(WelcomeText))
        OnPropertyChanged(NameOf(DashboardVisibility))
        OnPropertyChanged(NameOf(SignedOutVisibility))

        If IsSignedIn Then LoadDashboard()
    End Sub

    Private Sub LoadDashboard()
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                LoadCourses(conn)
                LoadAnnouncements(conn)
                LoadActivities(conn)
                LoadReservations(conn)
            End Using
            ErrorMessage = String.Empty
        Catch ex As Exception
            ErrorMessage = "Connect the QCULearnspace database to load live course data. " & ex.Message
        End Try
    End Sub

    Private Sub LoadCourses(conn As MySqlConnection)
        Courses.Clear()
        Const sql As String = "SELECT c.course_code, c.class_code, c.course_name, i.full_name " &
                              "FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id " &
                              "INNER JOIN users i ON i.user_id = c.instructor_id WHERE cm.user_id = @user_id ORDER BY c.course_name"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    Courses.Add(New CourseSummary With {
                        .CourseCode = reader.GetString(0),
                        .ClassCode = reader.GetString(1),
                        .CourseName = reader.GetString(2),
                        .InstructorName = reader.GetString(3)
                    })
                End While
            End Using
        End Using
        EnrolledCount = Courses.Count.ToString()
        OnPropertyChanged(NameOf(EnrolledCount))
        OnPropertyChanged(NameOf(CoursesEmptyVisibility))
    End Sub

    Private Sub LoadAnnouncements(conn As MySqlConnection)
        Announcements.Clear()
        Const sql As String = "SELECT a.title, LEFT(a.content, 160), c.course_name FROM announcements a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE cm.user_id = @user_id AND a.is_active = 1 ORDER BY a.created_at DESC LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    Announcements.Add(New AnnouncementSummary With {
                        .Title = reader.GetString(0),
                        .Summary = reader.GetString(1),
                        .CourseName = reader.GetString(2)
                    })
                End While
            End Using
        End Using
        NotificationCount = Announcements.Count.ToString()
        OnPropertyChanged(NameOf(NotificationCount))
        OnPropertyChanged(NameOf(AnnouncementsEmptyVisibility))
    End Sub

    Private Sub LoadActivities(conn As MySqlConnection)
        Activities.Clear()
        Const sql As String = "SELECT a.title, a.due_date, c.course_name FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE cm.user_id = @user_id AND a.due_date >= NOW() ORDER BY a.due_date LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    Activities.Add(New ActivitySummary With {
                        .Title = reader.GetString(0),
                        .DueDate = reader.GetDateTime(1).ToString("MMM d, yyyy h:mm tt"),
                        .CourseName = reader.GetString(2)
                    })
                End While
            End Using
        End Using
        UpcomingCount = Activities.Count.ToString()
        PendingCount = Activities.Count.ToString()
        OnPropertyChanged(NameOf(UpcomingCount))
        OnPropertyChanged(NameOf(PendingCount))
        OnPropertyChanged(NameOf(ActivitiesEmptyVisibility))
    End Sub

    Private Sub LoadReservations(conn As MySqlConnection)
        Reservations.Clear()
        Const sql As String = "SELECT f.name, r.reservation_date, r.start_time, r.end_time, r.status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id " &
                              "WHERE r.user_id = @user_id AND r.reservation_date >= CURDATE() ORDER BY r.reservation_date, r.start_time LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    Reservations.Add(New ReservationSummary With {
                        .FacilityName = reader.GetString(0),
                        .Schedule = reader.GetDateTime(1).ToString("MMM d, yyyy") & " " & reader.GetValue(2).ToString() & " - " & reader.GetValue(3).ToString(),
                        .Status = reader.GetString(4)
                    })
                End While
            End Using
        End Using
        OnPropertyChanged(NameOf(ReservationsEmptyVisibility))
    End Sub

    Private Sub NavigateToCourses()
        If _session.CurrentUser IsNot Nothing Then _navigation.Navigate(New CoursesWindow())
    End Sub

    Private Sub NavigateToSection(section As String)
        If _session.CurrentUser IsNot Nothing Then _navigation.Navigate(New StudentSectionWindow(section))
    End Sub

    Private Sub ShowProfile()
        If _session.CurrentUser Is Nothing Then Return
        _navigation.ShowDialog(New ProfileWindow())
        RefreshUserState()
    End Sub
End Class

Public Class CourseSummary
    Public Property CourseCode As String
    Public Property ClassCode As String
    Public Property CourseName As String
    Public Property InstructorName As String
End Class

Public Class AnnouncementSummary
    Public Property Title As String
    Public Property Summary As String
    Public Property CourseName As String
End Class

Public Class ActivitySummary
    Public Property Title As String
    Public Property DueDate As String
    Public Property CourseName As String
End Class

Public Class ReservationSummary
    Public Property FacilityName As String
    Public Property Schedule As String
    Public Property Status As String
End Class
