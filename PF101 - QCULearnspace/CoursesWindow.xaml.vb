Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Partial Public Class CoursesWindow
    Inherits Window

    Private _courses As DataTable

    Private ReadOnly Property IsTeacher As Boolean
        Get
            Return Session.CurrentUser IsNot Nothing AndAlso (Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) OrElse Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase))
        End Get
    End Property

    Public Sub New()
        InitializeComponent()
        JoinClassPanel.Visibility = If(IsTeacher, Visibility.Collapsed, Visibility.Visible)
        CreateClassPanel.Visibility = If(IsTeacher, Visibility.Visible, Visibility.Collapsed)
        LoadCourses()
    End Sub

    Private Sub LoadCourses()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, " &
                                      "'Not specified' AS Schedule, i.full_name AS InstructorName, " &
                                      "CONCAT(COALESCE(ROUND(100 * (SELECT COUNT(*) FROM submissions s INNER JOIN activities sa ON sa.activity_id = s.activity_id WHERE sa.course_id = c.course_id AND s.user_id = @user_id) / NULLIF((SELECT COUNT(*) FROM activities aa WHERE aa.course_id = c.course_id), 0), 0), 0), '%') AS Progress " &
                                      "FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id INNER JOIN users i ON i.user_id = c.instructor_id " &
                                      "WHERE cm.user_id = @user_id ORDER BY c.course_name"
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

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub

    Private Sub OpenSection(section As String)
        Dim window As New StudentSectionWindow(section) With {.Owner = Owner}
        window.Show()
        Close()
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
                If courseId Is Nothing Then Throw New ArgumentException("Class code was not found.")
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
        Try
            If String.IsNullOrWhiteSpace(CourseCodeBox.Text) OrElse String.IsNullOrWhiteSpace(CourseNameBox.Text) OrElse String.IsNullOrWhiteSpace(ClassCodeBox.Text) Then Throw New ArgumentException("Course code, class code, and course name are required.")
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using transaction = conn.BeginTransaction()
                    Using course As New MySqlCommand("INSERT INTO courses (course_code, class_code, course_name, description, instructor_id, created_at, updated_at) VALUES (@code, @class, @name, @description, @instructor, NOW(), NOW())", conn, transaction)
                        course.Parameters.AddWithValue("@code", CourseCodeBox.Text.Trim())
                        course.Parameters.AddWithValue("@class", ClassCodeBox.Text.Trim())
                        course.Parameters.AddWithValue("@name", CourseNameBox.Text.Trim())
                        course.Parameters.AddWithValue("@description", CourseDescriptionBox.Text.Trim())
                        course.Parameters.AddWithValue("@instructor", Session.CurrentUser.UserId)
                        course.ExecuteNonQuery()
                        Using member As New MySqlCommand("INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'instructor', NOW())", conn, transaction)
                            member.Parameters.AddWithValue("@course_id", course.LastInsertedId)
                            member.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                            member.ExecuteNonQuery()
                        End Using
                    End Using
                    transaction.Commit()
                End Using
            End Using
            StatusText.Text = "Class created."
            LoadCourses()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub CoursesGrid_MouseDoubleClick(sender As Object, e As Input.MouseButtonEventArgs)
        Dim row = TryCast(CoursesGrid.SelectedItem, DataRowView)
        If row Is Nothing Then Return
        Dim details As New ClassDetailsWindow(row("CourseCode").ToString()) With {.Owner = Me}
        details.ShowDialog()
    End Sub
End Class