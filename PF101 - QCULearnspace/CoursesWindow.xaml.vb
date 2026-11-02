Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class CoursesWindow
    Inherits UserControl

    Private _courses As DataTable

    Private ReadOnly Property IsTeacher As Boolean
        Get
            Return Session.CurrentUser IsNot Nothing AndAlso (Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) OrElse Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase))
        End Get
    End Property

    Public Sub New()
        InitializeComponent()

        If IsTeacher Then
            JoinClassPanel.Visibility = Visibility.Collapsed
            CreateCourseButton.Visibility = Visibility.Visible
            CopyInviteCodeButton.Visibility = Visibility.Visible
        Else
            JoinClassPanel.Visibility = Visibility.Visible
            CreateCourseButton.Visibility = Visibility.Collapsed
            CopyInviteCodeButton.Visibility = Visibility.Collapsed
        End If

        LoadCourses()
    End Sub

    Private Sub LoadCourses()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Dim sql As String
                If IsTeacher Then
                    sql = "SELECT c.course_id AS CourseId, c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, " &
                          "'Not specified' AS Schedule, i.full_name AS InstructorName, '' AS Progress, " &
                          "(SELECT COUNT(*) FROM course_members students WHERE students.course_id = c.course_id AND students.role_in_course = 'student') AS StudentCount " &
                          "FROM courses c INNER JOIN users i ON i.user_id = c.instructor_id " &
                          "WHERE c.instructor_id = @user_id ORDER BY c.course_name"
                Else
                    sql = "SELECT c.course_id AS CourseId, c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, " &
                          "'Not specified' AS Schedule, i.full_name AS InstructorName, " &
                          "CONCAT(COALESCE(ROUND(100 * (SELECT COUNT(*) FROM submissions s INNER JOIN activities sa ON sa.activity_id = s.activity_id WHERE sa.course_id = c.course_id AND s.user_id = @user_id) / NULLIF((SELECT COUNT(*) FROM activities aa WHERE aa.course_id = c.course_id), 0), 0), 0), '%') AS Progress, " &
                          "(SELECT COUNT(*) FROM course_members students WHERE students.course_id = c.course_id AND students.role_in_course = 'student') AS StudentCount " &
                          "FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id INNER JOIN users i ON i.user_id = c.instructor_id " &
                          "WHERE cm.user_id = @user_id ORDER BY c.course_name"
                End If
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    Using adapter As New MySqlDataAdapter(cmd)
                        _courses = New DataTable()
                        adapter.Fill(_courses)
                    End Using
                End Using
            End Using
            CoursesGrid.ItemsSource = _courses.DefaultView
        Catch ex As Exception
            MessageBox.Show("Unable to load classes: " & ex.Message, "Database error", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Sub ApplyFilter()
        If _courses Is Nothing Then Return
        Dim text = SearchBox.Text.Replace("'", "''").Replace("[", "[").Trim()
        If String.IsNullOrWhiteSpace(text) Then
            _courses.DefaultView.RowFilter = String.Empty
        Else
            _courses.DefaultView.RowFilter = String.Format("CourseCode LIKE '%{0}%' OR CourseName LIKE '%{0}%' OR ClassCode LIKE '%{0}%' OR InstructorName LIKE '%{0}%'", text)
        End If
    End Sub

    Private Sub SearchBox_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        ApplyFilter()
    End Sub

    Private Sub SemesterComboBox_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        ApplyFilter()
    End Sub

    Private Sub CopyInviteCode_Click(sender As Object, e As RoutedEventArgs)
        Dim row = TryCast(CoursesGrid.SelectedItem, DataRowView)
        If row Is Nothing Then
            StatusText.Text = "Select one of your classes first."
            Return
        End If

        Clipboard.SetText(row("ClassCode").ToString())
        StatusText.Text = "Invite code copied. Share it with your students."
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.NavigateHome()
    End Sub

    Private Sub OpenSection(section As String)
        AppNavigator.Navigate(New StudentSectionWindow(section))
    End Sub

    Private Sub Materials_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("materials")
    End Sub

    Private Sub Announcements_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("announcements")
    End Sub

    Private Sub Assignments_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("activities")
    End Sub

    Private Sub Booking_Click(sender As Object, e As RoutedEventArgs)
        OpenSection("booking")
    End Sub

    Private Sub JoinClass_Click(sender As Object, e As RoutedEventArgs)
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()

                Dim courseId As Object
                Using find As New MySqlCommand("SELECT course_id FROM courses WHERE class_code = @class_code", conn)
                    find.Parameters.AddWithValue("@class_code", JoinClassCodeBox.Text.Trim())
                    courseId = find.ExecuteScalar()
                End Using

                If courseId Is Nothing Then
                    Throw New ArgumentException("Class code was not found.")
                End If

                Using join As New MySqlCommand("INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'student', NOW())", conn)
                    join.Parameters.AddWithValue("@course_id", courseId)
                    join.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    join.ExecuteNonQuery()
                End Using
            End Using

            StatusText.Text = "You joined the class."
            LoadCourses()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub CreateCourse_Click(sender As Object, e As RoutedEventArgs)
        Dim createWindow As New CreateCourseWindow() With {.Owner = Window.GetWindow(Me)}
        createWindow.ShowDialog()
        LoadCourses()
    End Sub

    Private Sub CoursesGrid_MouseDoubleClick(sender As Object, e As Input.MouseButtonEventArgs)
        Dim row = TryCast(CoursesGrid.SelectedItem, DataRowView)
        If row Is Nothing Then Return
        Dim details As New ClassDetailsWindow(row("CourseCode").ToString())
        AppNavigator.ShowDialog(details)
    End Sub
End Class