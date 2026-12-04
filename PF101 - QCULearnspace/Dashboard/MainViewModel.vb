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
        AssignmentsCommand = New RelayCommand(Sub(parameter) NavigateToAssignments())
        CalendarCommand = New RelayCommand(Sub(parameter) _navigation.Navigate(New CalendarWindow()))
        ProfileCommand = New RelayCommand(Sub(parameter) ShowProfile())
        OpenCourseCommand = New RelayCommand(Sub(parameter) OpenCourse(TryCast(parameter, CourseSummary)), Function(parameter) TypeOf parameter Is CourseSummary)
        OpenActivityCommand = New RelayCommand(Sub(parameter) OpenActivity(TryCast(parameter, CompletedTaskSummary)), Function(parameter) TypeOf parameter Is CompletedTaskSummary)
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                         End Sub)

        Courses = New ObservableCollection(Of CourseSummary)()
        Announcements = New ObservableCollection(Of AnnouncementSummary)()
        RecentActivities = New ObservableCollection(Of RecentActivitySummary)()
        CompletedActivities = New ObservableCollection(Of CompletedTaskSummary)()
        RefreshUserState()
    End Sub

    Public ReadOnly Property LoginCommand As RelayCommand
    Public ReadOnly Property RegisterCommand As RelayCommand
    Public ReadOnly Property DashboardCommand As RelayCommand
    Public ReadOnly Property CoursesCommand As RelayCommand
    Public ReadOnly Property AssignmentsCommand As RelayCommand
    Public ReadOnly Property CalendarCommand As RelayCommand
    Public ReadOnly Property ProfileCommand As RelayCommand
    Public ReadOnly Property OpenCourseCommand As RelayCommand
    Public ReadOnly Property OpenActivityCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand

    Public Event RegisterRequested As EventHandler

    Public ReadOnly Property Courses As ObservableCollection(Of CourseSummary)
    Public ReadOnly Property Announcements As ObservableCollection(Of AnnouncementSummary)
    Public ReadOnly Property RecentActivities As ObservableCollection(Of RecentActivitySummary)
    Public ReadOnly Property CompletedActivities As ObservableCollection(Of CompletedTaskSummary)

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
    Public Property CompletedCount As String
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

    Public ReadOnly Property RecentActivitiesEmptyVisibility As Visibility
        Get
            Return If(RecentActivities.Count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property CompletedActivitiesEmptyVisibility As Visibility
        Get
            Return If(CompletedActivities.Count = 0, Visibility.Visible, Visibility.Collapsed)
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
                LoadRecentActivities(conn)
                LoadCompletedActivities(conn)
                LoadPendingCount(conn)
                LoadUpcomingCount(conn)
                LoadCompletedCount(conn)
            End Using
            ErrorMessage = String.Empty
        Catch ex As Exception
            ErrorMessage = "Connect the QCULearnspace database to load live course data. " & ex.Message
        End Try
    End Sub

    Private Sub LoadCourses(conn As MySqlConnection)
        Courses.Clear()
        Const sql As String = "SELECT c.course_id, c.course_code, c.class_code, c.course_name, CONCAT_WS(' ', i.first_name, NULLIF(i.middle_name, ''), i.last_name) " &
                              "FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id " &
                              "INNER JOIN users i ON i.user_id = c.instructor_id WHERE cm.user_id = @user_id ORDER BY c.course_name"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    Courses.Add(New CourseSummary With {
                        .CourseId = reader.GetInt32(0),
                        .CourseCode = reader.GetString(1),
                        .ClassCode = reader.GetString(2),
                        .CourseName = reader.GetString(3),
                        .InstructorName = reader.GetString(4)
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

    Private Sub LoadRecentActivities(conn As MySqlConnection)
        RecentActivities.Clear()
        Const sql As String =
            "SELECT Title, Summary, CourseName, ActivityType, ActivityDate FROM (" &
            "SELECT an.title AS Title, LEFT(COALESCE(an.content, ''), 160) AS Summary, c.course_name AS CourseName, " &
            "'Announcement' AS ActivityType, an.created_at AS ActivityDate " &
            "FROM announcements an INNER JOIN courses c ON c.course_id = an.course_id " &
            "INNER JOIN course_members cm ON cm.course_id = an.course_id " &
            "WHERE cm.user_id = @user_id AND an.is_active = 1 " &
            "UNION ALL " &
            "SELECT a.title, CONCAT(LEFT(COALESCE(a.description, ''), 120), " &
            "CASE WHEN a.due_date IS NULL THEN '' ELSE CONCAT(' · Due ', DATE_FORMAT(a.due_date, '%b %e, %Y %h:%i %p')) END), " &
            "c.course_name, 'Assignment', a.created_at " &
            "FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
            "INNER JOIN course_members cm ON cm.course_id = a.course_id " &
            "WHERE cm.user_id = @user_id AND a.is_active = 1 " &
            "UNION ALL " &
            "SELECT q.title, CASE WHEN q.due_at IS NULL THEN 'No deadline' " &
            "ELSE CONCAT('Due ', DATE_FORMAT(q.due_at, '%b %e, %Y %h:%i %p')) END, " &
            "c.course_name, 'Quiz', q.created_at " &
            "FROM quizzes q INNER JOIN courses c ON c.course_id = q.course_id " &
            "INNER JOIN course_members cm ON cm.course_id = q.course_id " &
            "WHERE cm.user_id = @user_id AND q.is_active = 1" &
            ") AS RecentItems ORDER BY ActivityDate DESC LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    RecentActivities.Add(New RecentActivitySummary With {
                        .Title = reader.GetString(0),
                        .Summary = If(reader.IsDBNull(1), String.Empty, reader.GetString(1)),
                        .CourseName = reader.GetString(2),
                        .ActivityType = reader.GetString(3),
                        .ActivityDate = reader.GetDateTime(4).ToString("MMM d, yyyy h:mm tt")
                    })
                End While
            End Using
        End Using
        OnPropertyChanged(NameOf(RecentActivitiesEmptyVisibility))
    End Sub

    Private Sub LoadCompletedActivities(conn As MySqlConnection)
        CompletedActivities.Clear()
        Const sql As String = "SELECT a.activity_id, c.course_id, a.title, COALESCE(s.submitted_at, a.due_date), c.course_name " &
                              "FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN submissions s ON s.activity_id = a.activity_id AND s.user_id = @user_id " &
                              "WHERE EXISTS (SELECT 1 FROM course_members cm WHERE cm.course_id = a.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student') " &
                              "AND (s.submitted_at IS NOT NULL OR COALESCE(s.status, '') IN ('submitted', 'graded', 'late')) " &
                              "ORDER BY COALESCE(s.submitted_at, a.due_date) DESC LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    CompletedActivities.Add(New CompletedTaskSummary With {
                        .ActivityId = reader.GetInt32(0),
                        .CourseId = reader.GetInt32(1),
                        .Title = reader.GetString(2),
                        .SubmittedAt = If(reader.IsDBNull(3), "Date unavailable", reader.GetDateTime(3).ToString("MMM d, yyyy h:mm tt")),
                        .CourseName = reader.GetString(4)
                    })
                End While
            End Using
        End Using
        OnPropertyChanged(NameOf(CompletedActivitiesEmptyVisibility))
    End Sub

    Private Sub LoadCompletedCount(conn As MySqlConnection)
        Const sql As String = "SELECT COUNT(DISTINCT a.activity_id) FROM activities a " &
                              "INNER JOIN submissions s ON s.activity_id = a.activity_id AND s.user_id = @user_id " &
                              "WHERE EXISTS (SELECT 1 FROM course_members cm WHERE cm.course_id = a.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student') " &
                              "AND (s.submitted_at IS NOT NULL OR COALESCE(s.status, '') IN ('submitted', 'graded', 'late'))"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            CompletedCount = Convert.ToInt32(cmd.ExecuteScalar()).ToString()
        End Using
        OnPropertyChanged(NameOf(CompletedCount))
    End Sub

    Private Sub LoadPendingCount(conn As MySqlConnection)
        Const sql As String = "SELECT COUNT(DISTINCT a.activity_id) FROM activities a " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student' " &
                              "LEFT JOIN submissions s ON s.activity_id = a.activity_id AND s.user_id = @user_id " &
                              "WHERE a.due_date >= NOW() AND (s.activity_id IS NULL OR (s.submitted_at IS NULL AND COALESCE(s.status, '') NOT IN ('submitted', 'graded', 'late')))"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            PendingCount = Convert.ToInt32(cmd.ExecuteScalar()).ToString()
        End Using
        OnPropertyChanged(NameOf(PendingCount))
    End Sub

    Private Sub LoadUpcomingCount(conn As MySqlConnection)
        Const sql As String = "SELECT COUNT(DISTINCT a.activity_id) FROM activities a " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student' " &
                              "WHERE a.due_date >= NOW()"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
            UpcomingCount = Convert.ToInt32(cmd.ExecuteScalar()).ToString()
        End Using
        OnPropertyChanged(NameOf(UpcomingCount))
    End Sub

    Private Sub NavigateToCourses()
        If _session.CurrentUser IsNot Nothing Then _navigation.Navigate(New CoursesWindow())
    End Sub

    Private Sub NavigateToAssignments()
        If _session.CurrentUser IsNot Nothing Then _navigation.Navigate(New AssignmentsWindow())
    End Sub

    Private Sub OpenCourse(course As CourseSummary)
        If course IsNot Nothing Then _navigation.Navigate(New ClassDetailsWindow(course.CourseId))
    End Sub

    Private Sub OpenActivity(activity As CompletedTaskSummary)
        If activity IsNot Nothing Then _navigation.Navigate(New ClassDetailsWindow(activity.CourseId, activity.ActivityId))
    End Sub

    Private Sub ShowProfile()
        If _session.CurrentUser Is Nothing Then Return
        _navigation.Navigate(New ProfileWindow())
        RefreshUserState()
    End Sub
End Class

Public Class CourseSummary
    Public Property CourseId As Integer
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

Public Class RecentActivitySummary
    Public Property Title As String
    Public Property Summary As String
    Public Property CourseName As String
    Public Property ActivityType As String
    Public Property ActivityDate As String
End Class

Public Class CompletedTaskSummary
    Public Property ActivityId As Integer
    Public Property CourseId As Integer
    Public Property Title As String
    Public Property SubmittedAt As String
    Public Property CourseName As String
End Class

