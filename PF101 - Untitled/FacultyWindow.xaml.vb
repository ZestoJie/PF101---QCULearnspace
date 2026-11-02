Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Partial Public Class FacultyWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only teachers can access this portal.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Close()
            Return
        End If
        WelcomeText.Text = "Welcome, " & Session.CurrentUser.FullName & "!"
        LoadDashboard()
    End Sub

    Private Function Query(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Using adapter As New MySqlDataAdapter(cmd)
                    Dim table As New DataTable()
                    adapter.Fill(table)
                    Return table
                End Using
            End Using
        End Using
    End Function

    Private Sub LoadDashboard()
        Try
            Dim userId = Session.CurrentUser.UserId

            Dim courses = Query(
            "SELECT c.course_id AS ID, c.course_code AS Code, c.course_name AS Title, c.class_code AS Section, " &
            "(SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id) AS Students " &
            "FROM courses c " &
            "WHERE c.instructor_id = @user_id " &
            "ORDER BY c.course_name ASC",
            New MySqlParameter("@user_id", userId))

            If courses.Rows.Count > 0 Then
                ClassesList.ItemsSource = courses.DefaultView
                ClassesList.Visibility = Visibility.Visible
                NoClassesText.Visibility = Visibility.Collapsed
            Else
                ClassesList.ItemsSource = Nothing
                ClassesList.Visibility = Visibility.Collapsed
                NoClassesText.Visibility = Visibility.Visible
            End If

            ClassesCountText.Text = courses.Rows.Count.ToString()

            Dim submissions = Query(
            "SELECT s.submission_id AS ID, u.full_name AS Student, a.title AS Assignment, c.course_code AS Course, " &
            "s.submitted_at AS Submitted, s.status AS Status " &
            "FROM submissions s " &
            "INNER JOIN activities a ON a.activity_id = s.activity_id " &
            "INNER JOIN users u ON u.user_id = s.user_id " &
            "INNER JOIN courses c ON c.course_id = a.course_id " &
            "WHERE c.instructor_id = @user_id " &
            "ORDER BY s.submitted_at DESC LIMIT 10",
            New MySqlParameter("@user_id", userId))

            If submissions.Rows.Count > 0 Then
                RecentSubmissionsList.ItemsSource = submissions.DefaultView
                RecentSubmissionsList.Visibility = Visibility.Visible
                NoSubmissionsText.Visibility = Visibility.Collapsed
            Else
                RecentSubmissionsList.ItemsSource = Nothing
                RecentSubmissionsList.Visibility = Visibility.Collapsed
                NoSubmissionsText.Visibility = Visibility.Visible
            End If

            PendingSubmissionsText.Text = Convert.ToInt32(
            Query("SELECT COUNT(*) AS total FROM submissions s " &
                  "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                  "INNER JOIN courses c ON c.course_id = a.course_id " &
                  "WHERE c.instructor_id = @user_id AND s.status IN ('submitted', 'pending', 'late')",
                  New MySqlParameter("@user_id", userId)).Rows(0)("total")).ToString()

            BookingsCountText.Text = Convert.ToInt32(
            Query("SELECT COUNT(*) AS total FROM reservations WHERE user_id = @user_id",
                  New MySqlParameter("@user_id", userId)).Rows(0)("total")).ToString()

            UpcomingClassesText.Text = courses.Rows.Count.ToString()

        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub OpenSection(section As String)
        Dim window As New StudentSectionWindow(section) With {.Owner = Me}
        window.Show()
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        LoadDashboard()
    End Sub
    Private Sub Classes_Click(sender As Object, e As RoutedEventArgs)
        Dim window As New CoursesWindow With {.Owner = Me}
        window.Show()
    End Sub
    Private Sub Materials_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("materials")
    End Sub
    Private Sub Announcements_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("announcements")
    End Sub
    Private Sub Activities_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("activities")
    End Sub
    Private Sub Submissions_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("submissions")
    End Sub
    Private Sub Booking_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("booking")
    End Sub
    Private Sub Reservations_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("reservations")
    End Sub
    Private Sub Profile_Click(sender As Object, e As RoutedEventArgs)
        Dim profile As New ProfileWindow With {.Owner = Me}
        profile.ShowDialog()
    End Sub
    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        Session.CurrentUser = Nothing
        Close()
    End Sub
End Class