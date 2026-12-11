Imports System.Data
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class FacultyViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _classes As DataTable
    Private _announcements As DataTable
    Private _recentSubmissions As DataTable
    Private _classesCount As String = "0"
    Private _totalStudentsCount As String = "0"
    Private _activeAssignmentsCount As String = "0"
    Private _pendingSubmissionsCount As String = "0"
    Private _upcomingClassesCount As String = "0"
    Private _isSidebarVisible As Boolean = True

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation

        DashboardCommand = New RelayCommand(Sub(parameter) LoadDashboard())
        ClassesCommand = New RelayCommand(Sub(parameter) _navigation.Navigate(New CoursesWindow()))
        CalendarCommand = New RelayCommand(Sub(parameter) _navigation.Navigate(New CalendarWindow()))
        ProfileCommand = New RelayCommand(Sub(parameter) _navigation.Navigate(New ProfileWindow()))
        ToggleSidebarCommand = New RelayCommand(Sub(parameter) ToggleSidebar())
        OpenClassCommand = New RelayCommand(Sub(parameter) OpenClass(TryCast(parameter, DataRowView)), Function(parameter) TypeOf parameter Is DataRowView)
        OpenAnnouncementCommand = New RelayCommand(Sub(parameter) OpenAnnouncement(TryCast(parameter, DataRowView)), Function(parameter) TypeOf parameter Is DataRowView)
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                         End Sub)

        Dim user = _session.CurrentUser
        If user Is Nothing OrElse Not user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) Then
            HasAccess = False
            ErrorMessage = "Only teachers can access this portal."
            Return
        End If

        HasAccess = True
        WelcomeText = "Welcome, " & user.FullName & "!"
        LoadDashboard()
    End Sub

    Public ReadOnly Property DashboardCommand As RelayCommand
    Public ReadOnly Property ClassesCommand As RelayCommand
    Public ReadOnly Property CalendarCommand As RelayCommand
    Public ReadOnly Property ProfileCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand
    Public ReadOnly Property ToggleSidebarCommand As RelayCommand
    Public ReadOnly Property OpenClassCommand As RelayCommand
    Public ReadOnly Property OpenAnnouncementCommand As RelayCommand

    Public Property HasAccess As Boolean
    Public Property WelcomeText As String

    Public ReadOnly Property SidebarVisibility As Visibility
        Get
            Return If(_isSidebarVisible, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property Classes As DataView
        Get
            Return If(_classes Is Nothing, Nothing, _classes.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Announcements As DataView
        Get
            Return If(_announcements Is Nothing, Nothing, _announcements.DefaultView)
        End Get
    End Property

    Public ReadOnly Property RecentSubmissions As DataView
        Get
            Return If(_recentSubmissions Is Nothing, Nothing, _recentSubmissions.DefaultView)
        End Get
    End Property

    Public Property TotalStudentsCount As String
        Get
            Return _totalStudentsCount
        End Get
        Private Set(value As String)
            SetProperty(_totalStudentsCount, value)
        End Set
    End Property

    Public Property ActiveAssignmentsCount As String
        Get
            Return _activeAssignmentsCount
        End Get
        Private Set(value As String)
            SetProperty(_activeAssignmentsCount, value)
        End Set
    End Property

    Public Property ClassesCount As String
        Get
            Return _classesCount
        End Get
        Private Set(value As String)
            SetProperty(_classesCount, value)
        End Set
    End Property

    Public Property PendingSubmissionsCount As String
        Get
            Return _pendingSubmissionsCount
        End Get
        Private Set(value As String)
            SetProperty(_pendingSubmissionsCount, value)
        End Set
    End Property

    Public Property UpcomingClassesCount As String
        Get
            Return _upcomingClassesCount
        End Get
        Private Set(value As String)
            SetProperty(_upcomingClassesCount, value)
        End Set
    End Property

    Public ReadOnly Property ClassesVisibility As Visibility
        Get
            Return If(_classes IsNot Nothing AndAlso _classes.Rows.Count > 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property NoClassesVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(ErrorMessage) AndAlso (_classes Is Nothing OrElse _classes.Rows.Count = 0), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property AnnouncementsVisibility As Visibility
        Get
            Return If(_announcements IsNot Nothing AndAlso _announcements.Rows.Count > 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property NoAnnouncementsVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(ErrorMessage) AndAlso (_announcements Is Nothing OrElse _announcements.Rows.Count = 0), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property RecentSubmissionsVisibility As Visibility
        Get
            Return If(_recentSubmissions IsNot Nothing AndAlso _recentSubmissions.Rows.Count > 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property NoSubmissionsVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(ErrorMessage) AndAlso
                      (_recentSubmissions Is Nothing OrElse _recentSubmissions.Rows.Count = 0),
                      Visibility.Visible,
                      Visibility.Collapsed)
        End Get
    End Property

    Private Sub LoadDashboard()
        Dim user = _session.CurrentUser
        If user Is Nothing Then Return

        Try
            _classes = Query("SELECT c.course_id AS ID, c.course_code AS Code, c.course_name AS Title, c.class_code AS Section, " &
                             "(SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id AND cm.role_in_course = 'student') AS Students " &
                             "FROM courses c WHERE c.instructor_id = @user_id ORDER BY c.course_name ASC",
                             New MySqlParameter("@user_id", user.UserId))
            _announcements = Query("SELECT a.course_id AS CourseId, a.title AS Title, c.course_name AS CourseName, a.content AS Content, a.created_at AS CreatedAt " &
                                   "FROM announcements a INNER JOIN courses c ON c.course_id = a.course_id " &
                                   "WHERE c.instructor_id = @user_id AND a.is_active = 1 ORDER BY a.created_at DESC LIMIT 5",
                                   New MySqlParameter("@user_id", user.UserId))
            _recentSubmissions = Query("SELECT s.submission_id AS ID, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, a.title AS Assignment, c.course_code AS Course, " &
                                       "s.submitted_at AS Submitted, s.status AS Status, " &
                                       "CASE WHEN s.grade IS NULL THEN '--' ELSE CONCAT(ROUND(s.grade / NULLIF(a.max_score, 0) * 100, 2), '%') END AS Grade " &
                                       "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                                       "INNER JOIN users u ON u.user_id = s.user_id INNER JOIN courses c ON c.course_id = a.course_id " &
                                       "WHERE c.instructor_id = @user_id ORDER BY s.submitted_at DESC LIMIT 10",
                                       New MySqlParameter("@user_id", user.UserId))
            ClassesCount = _classes.Rows.Count.ToString()
            TotalStudentsCount = QueryScalar("SELECT COUNT(DISTINCT cm.user_id) FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id WHERE c.instructor_id = @user_id AND cm.role_in_course = 'student'", user.UserId)
            ActiveAssignmentsCount = QueryScalar("SELECT COUNT(*) FROM activities a INNER JOIN courses c ON c.course_id = a.course_id WHERE c.instructor_id = @user_id AND a.due_date >= NOW()", user.UserId)
            PendingSubmissionsCount = QueryScalar("SELECT COUNT(*) AS total FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id WHERE c.instructor_id = @user_id AND s.status IN ('submitted', 'pending', 'late')", user.UserId)
            UpcomingClassesCount = _classes.Rows.Count.ToString()
            ErrorMessage = String.Empty
            OnPropertyChanged(NameOf(Classes))
            OnPropertyChanged(NameOf(Announcements))
            OnPropertyChanged(NameOf(RecentSubmissions))
            OnPropertyChanged(NameOf(ClassesVisibility))
            OnPropertyChanged(NameOf(NoClassesVisibility))
            OnPropertyChanged(NameOf(AnnouncementsVisibility))
            OnPropertyChanged(NameOf(NoAnnouncementsVisibility))
            OnPropertyChanged(NameOf(RecentSubmissionsVisibility))
            OnPropertyChanged(NameOf(NoSubmissionsVisibility))
        Catch ex As Exception
            ErrorMessage = ex.Message
            OnPropertyChanged(NameOf(NoClassesVisibility))
            OnPropertyChanged(NameOf(NoAnnouncementsVisibility))
            OnPropertyChanged(NameOf(NoSubmissionsVisibility))
        End Try
    End Sub

    Private Function Query(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn = _connectionFactory.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Using adapter As New MySqlDataAdapter(cmd)
                    Dim result As New DataTable()
                    adapter.Fill(result)
                    Return result
                End Using
            End Using
        End Using
    End Function

    Private Function QueryScalar(sql As String, userId As Integer) As String
        Using conn = _connectionFactory.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@user_id", userId)
                Return Convert.ToInt32(cmd.ExecuteScalar()).ToString()
            End Using
        End Using
    End Function

    Private Sub ToggleSidebar()
        _isSidebarVisible = Not _isSidebarVisible
        OnPropertyChanged(NameOf(SidebarVisibility))
    End Sub

    Private Sub OpenClass(row As DataRowView)
        If row IsNot Nothing Then _navigation.Navigate(New ClassDetailsWindow(Convert.ToInt32(row("ID"))))
    End Sub

    Private Sub OpenAnnouncement(row As DataRowView)
        If row IsNot Nothing Then _navigation.Navigate(New ClassDetailsWindow(Convert.ToInt32(row("CourseId"))))
    End Sub
End Class
