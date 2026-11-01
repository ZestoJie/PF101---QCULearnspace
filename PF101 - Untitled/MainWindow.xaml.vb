Imports MySql.Data.MySqlClient
Imports System.Collections.ObjectModel
Imports System.Windows

Partial Public Class MainWindow
    Inherits Window

    Private _loginWindow As LoginWindow
    Private _registerWindow As RegisterWindow
    Private _coursesWindow As CoursesWindow

    Public Sub New()
        InitializeComponent()
        UpdateUIState()
    End Sub

    Private Sub UpdateUIState()
        Dim signedIn = Session.CurrentUser IsNot Nothing
        DashboardPanel.Visibility = If(signedIn, Visibility.Visible, Visibility.Collapsed)
        SignedOutPanel.Visibility = If(signedIn, Visibility.Collapsed, Visibility.Visible)
        UserNameText.Text = If(signedIn, Session.CurrentUser.FullName, String.Empty)
        WelcomeText.Text = If(signedIn, "Welcome, " & Session.CurrentUser.FullName, "Welcome to QCULearnspace")
        If signedIn Then LoadDashboard()
    End Sub

    Private Sub LoadDashboard()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                LoadCourses(conn)
                LoadAnnouncements(conn)
                LoadActivities(conn)
                LoadReservations(conn)
            End Using
            DataStatusText.Text = String.Empty
        Catch ex As Exception
            DataStatusText.Text = "Connect the QCULearnspace database to load live course data. " & ex.Message
        End Try
    End Sub

    Private Sub LoadCourses(conn As MySqlConnection)
        Dim items As New ObservableCollection(Of CourseSummary)()
        Const sql As String = "SELECT c.course_code, c.class_code, c.course_name, i.full_name " &
                              "FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id " &
                              "INNER JOIN users i ON i.user_id = c.instructor_id WHERE cm.user_id = @user_id ORDER BY c.course_name"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    items.Add(New CourseSummary With {.CourseCode = reader.GetString(0), .ClassCode = reader.GetString(1), .CourseName = reader.GetString(2), .InstructorName = reader.GetString(3)})
                End While
            End Using
        End Using
        CoursesList.ItemsSource = items
        CoursesEmptyText.Visibility = If(items.Count = 0, Visibility.Visible, Visibility.Collapsed)
        EnrolledCountText.Text = items.Count.ToString()
    End Sub

    Private Sub LoadAnnouncements(conn As MySqlConnection)
        Dim items As New ObservableCollection(Of AnnouncementSummary)()
        Const sql As String = "SELECT a.title, LEFT(a.content, 160), c.course_name FROM announcements a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE cm.user_id = @user_id AND a.is_active = 1 ORDER BY a.created_at DESC LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    items.Add(New AnnouncementSummary With {.Title = reader.GetString(0), .Summary = reader.GetString(1), .CourseName = reader.GetString(2)})
                End While
            End Using
        End Using
        AnnouncementsList.ItemsSource = items
        AnnouncementsEmptyText.Visibility = If(items.Count = 0, Visibility.Visible, Visibility.Collapsed)
        NotificationCountText.Text = items.Count.ToString()
    End Sub

    Private Sub LoadActivities(conn As MySqlConnection)
        Dim items As New ObservableCollection(Of ActivitySummary)()
        Const sql As String = "SELECT a.title, a.due_date, c.course_name FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE cm.user_id = @user_id AND a.due_date >= NOW() ORDER BY a.due_date LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    items.Add(New ActivitySummary With {.Title = reader.GetString(0), .DueDate = reader.GetDateTime(1).ToString("MMM d, yyyy h:mm tt"), .CourseName = reader.GetString(2)})
                End While
            End Using
        End Using
        ActivitiesList.ItemsSource = items
        ActivitiesEmptyText.Visibility = If(items.Count = 0, Visibility.Visible, Visibility.Collapsed)
        UpcomingCountText.Text = items.Count.ToString()
        PendingCountText.Text = items.Count.ToString()
    End Sub

    Private Sub LoadReservations(conn As MySqlConnection)
        Dim items As New ObservableCollection(Of ReservationSummary)()
        Const sql As String = "SELECT f.name, r.reservation_date, r.start_time, r.end_time, r.status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id " &
                              "WHERE r.user_id = @user_id AND r.reservation_date >= CURDATE() ORDER BY r.reservation_date, r.start_time LIMIT 5"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    items.Add(New ReservationSummary With {.FacilityName = reader.GetString(0), .Schedule = reader.GetDateTime(1).ToString("MMM d, yyyy") & " " & reader.GetValue(2).ToString() & " - " & reader.GetValue(3).ToString(), .Status = reader.GetString(4)})
                End While
            End Using
        End Using
        ReservationsList.ItemsSource = items
        ReservationsEmptyText.Visibility = If(items.Count = 0, Visibility.Visible, Visibility.Collapsed)
    End Sub

    Private Sub LoginButton_Click(sender As Object, e As RoutedEventArgs)
        _loginWindow = New LoginWindow With {.Owner = Me}
        Dim loginSucceeded = _loginWindow.ShowDialog()
        _loginWindow = Nothing
        If loginSucceeded <> True OrElse Session.CurrentUser Is Nothing Then Return

        If Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) OrElse
           Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) Then
            Dim landingWindow As Window
            If Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
                landingWindow = New AdminWindow()
            Else
                landingWindow = New FacultyWindow()
            End If

            landingWindow.Show()
            Application.Current.MainWindow = landingWindow
            Close()
        Else
            UpdateUIState()
        End If
    End Sub

    Private Sub RegisterButton_Click(sender As Object, e As RoutedEventArgs)
        _registerWindow = New RegisterWindow With {.Owner = Me}
        If _registerWindow.ShowDialog() = True Then MessageBox.Show("Registration successful. You can now sign in.", "Account created", MessageBoxButton.OK, MessageBoxImage.Information)
        _registerWindow = Nothing
    End Sub

    Private Sub LogoutButton_Click(sender As Object, e As RoutedEventArgs)
        Session.CurrentUser = Nothing
        UpdateUIState()
    End Sub

    Private Sub DashboardButton_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing Then LoginButton_Click(sender, e)
    End Sub

    Private Sub MyCoursesButton_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing Then Return
        If _coursesWindow IsNot Nothing AndAlso _coursesWindow.IsVisible Then
            _coursesWindow.Activate()
            Return
        End If
        _coursesWindow = New CoursesWindow With {.Owner = Me}
        AddHandler _coursesWindow.Closed, Sub() _coursesWindow = Nothing
        _coursesWindow.Show()
    End Sub

    Private Sub MaterialsButton_Click(sender As Object, e As RoutedEventArgs)
        OpenStudentSection("materials")
    End Sub

    Private Sub AnnouncementsButton_Click(sender As Object, e As RoutedEventArgs)
        OpenStudentSection("announcements")
    End Sub

    Private Sub AssignmentsButton_Click(sender As Object, e As RoutedEventArgs)
        OpenStudentSection("activities")
    End Sub

    Private Sub SubmissionsButton_Click(sender As Object, e As RoutedEventArgs)
        OpenStudentSection("submissions")
    End Sub

    Private Sub BookingButton_Click(sender As Object, e As RoutedEventArgs)
        OpenStudentSection("booking")
    End Sub

    Private Sub ReservationsButton_Click(sender As Object, e As RoutedEventArgs)
        OpenStudentSection("reservations")
    End Sub

    Private Sub ProfileButton_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing Then Return
        Dim profile As New ProfileWindow With {.Owner = Me}
        profile.ShowDialog()
        UserNameText.Text = Session.CurrentUser.FullName
    End Sub

    Private Sub OpenStudentSection(section As String)
        If Session.CurrentUser Is Nothing Then Return
        Dim window As New StudentSectionWindow(section) With {.Owner = Me}
        window.Show()
    End Sub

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
End Class