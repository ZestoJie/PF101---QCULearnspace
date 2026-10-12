Imports MySql.Data.MySqlClient
Imports Microsoft.Win32
Imports System.Data
Imports System.Globalization
Imports System.Windows

Partial Public Class WorkspaceWindow
    Inherits Window

    Private ReadOnly Property IsStaff As Boolean
        Get
            Return Session.CurrentUser IsNot Nothing AndAlso (Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) OrElse Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase))
        End Get
    End Property

    Private ReadOnly Property IsAdmin As Boolean
        Get
            Return Session.CurrentUser IsNot Nothing AndAlso Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    Public Sub New()
        InitializeComponent()
        WorkspaceSubtitle.Text = Session.CurrentUser.FullName & " • " & Session.CurrentUser.Role
        If Not IsStaff Then
            CourseEditor.Visibility = Visibility.Collapsed
            MaterialEditor.Visibility = Visibility.Collapsed
            AnnouncementEditor.Visibility = Visibility.Collapsed
            ActivityEditor.Visibility = Visibility.Collapsed
            FacilityEditor.Visibility = Visibility.Collapsed
            SubmissionGradeBox.Visibility = Visibility.Collapsed
            SubmissionUserIdBox.Visibility = Visibility.Collapsed
        End If
        If Not IsAdmin Then FacilityEditor.Visibility = Visibility.Collapsed
        If IsAdmin Then
            AdminUsersTab.Visibility = Visibility.Visible
        End If
        LoadAll()
    End Sub

    Private Sub LoadAll()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                LoadCourses(conn)
                LoadMaterials(conn)
                LoadAnnouncements(conn)
                LoadActivities(conn)
                LoadSubmissions(conn)
                LoadFacilities(conn)
                LoadReservations(conn)
                If IsAdmin Then LoadUsers(conn)
            End Using
            StatusText.Text = String.Empty
        Catch ex As Exception
            StatusText.Text = "Unable to load workspace data: " & ex.Message
        End Try
    End Sub

    Private Function QueryTable(conn As MySqlConnection, sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddRange(parameters)
            Using adapter As New MySqlDataAdapter(cmd)
                Dim table As New DataTable()
                adapter.Fill(table)
                Return table
            End Using
        End Using
    End Function

    Private Sub LoadCourses(conn As MySqlConnection)
        Const sql As String = "SELECT c.course_id, c.course_code, c.class_code, c.course_name, c.description, u.full_name AS instructor, " &
                              "(SELECT COUNT(*) FROM course_members m WHERE m.course_id = c.course_id) AS members " &
                              "FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id " &
                              "INNER JOIN course_members mine ON mine.course_id = c.course_id AND mine.user_id = @user_id " &
                              "ORDER BY c.course_name"
        CoursesGrid.ItemsSource = QueryTable(conn, sql, New MySqlParameter("@user_id", Session.CurrentUser.UserId)).DefaultView
    End Sub

    Private Sub LoadMaterials(conn As MySqlConnection)
        Const sql As String = "SELECT lm.material_id, c.course_code, c.course_name, lm.title, lm.description, lm.file_path, lm.file_type, lm.uploaded_at " &
                              "FROM learning_materials lm INNER JOIN courses c ON c.course_id = lm.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id " &
                              "ORDER BY lm.uploaded_at DESC"
        MaterialsGrid.ItemsSource = QueryTable(conn, sql, New MySqlParameter("@user_id", Session.CurrentUser.UserId)).DefaultView
    End Sub

    Private Sub LoadAnnouncements(conn As MySqlConnection)
        Const sql As String = "SELECT a.announcement_id, c.course_code, c.course_name, a.title, a.content, a.posted_by, a.created_at, a.is_active " &
                              "FROM announcements a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id " &
                              "ORDER BY a.created_at DESC"
        AnnouncementsGrid.ItemsSource = QueryTable(conn, sql, New MySqlParameter("@user_id", Session.CurrentUser.UserId)).DefaultView
    End Sub

    Private Sub LoadActivities(conn As MySqlConnection)
        Const sql As String = "SELECT a.activity_id, c.course_code, c.course_name, a.title, a.description, a.type, a.due_date, a.max_score, a.created_at " &
                              "FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
                              "INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id " &
                              "ORDER BY a.due_date IS NULL, a.due_date"
        ActivitiesGrid.ItemsSource = QueryTable(conn, sql, New MySqlParameter("@user_id", Session.CurrentUser.UserId)).DefaultView
    End Sub

    Private Sub LoadSubmissions(conn As MySqlConnection)
        Const sql As String = "SELECT s.submission_id, s.activity_id, a.title, s.user_id, u.full_name, s.file_path, s.content, s.submitted_at, s.grade, s.status " &
                              "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN users u ON u.user_id = s.user_id " &
                              "INNER JOIN course_members cm ON cm.course_id = a.course_id AND cm.user_id = @current_user " &
                              "WHERE @is_staff = 1 OR s.user_id = @current_user ORDER BY s.submitted_at DESC"
        SubmissionsGrid.ItemsSource = QueryTable(conn, sql,
            New MySqlParameter("@current_user", Session.CurrentUser.UserId),
            New MySqlParameter("@is_staff", If(IsStaff, 1, 0))).DefaultView
    End Sub

    Private Sub LoadUsers(conn As MySqlConnection)
        Const sql As String = "SELECT u.user_id, u.full_name, u.email, r.role_name, u.is_active, u.created_at, u.updated_at " &
                              "FROM users u INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC"
        UsersGrid.ItemsSource = QueryTable(conn, sql).DefaultView
    End Sub

    Private Sub LoadFacilities(conn As MySqlConnection)
        FacilitiesGrid.ItemsSource = QueryTable(conn, "SELECT facility_id, name, type, capacity, location, description, is_active FROM facilities WHERE is_active = 1 ORDER BY name").DefaultView
    End Sub

    Private Sub LoadReservations(conn As MySqlConnection)
        Const sql As String = "SELECT r.reservation_id, r.facility_id, f.name AS facility, r.reservation_date, r.start_time, r.end_time, r.purpose, r.status, r.user_id " &
                              "FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id " &
                              "WHERE r.user_id = @user_id OR @is_staff = 1 ORDER BY r.reservation_date, r.start_time"
        ReservationsGrid.ItemsSource = QueryTable(conn, sql,
            New MySqlParameter("@user_id", Session.CurrentUser.UserId),
            New MySqlParameter("@is_staff", If(IsStaff, 1, 0))).DefaultView
    End Sub

    Private Function Execute(sql As String, ParamArray parameters() As MySqlParameter) As Integer
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    Private Function RequiredInt(value As String, fieldName As String) As Integer
        Dim result As Integer
        If Not Integer.TryParse(value, result) Then Throw New ArgumentException(fieldName & " must be a number.")
        Return result
    End Function

    Private Sub EnsureTeacherOwnsCourse(courseId As Integer)
        If IsAdmin Then Return
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand("SELECT COUNT(*) FROM courses WHERE course_id = @course_id AND instructor_id = @user_id", conn)
                cmd.Parameters.AddWithValue("@course_id", courseId)
                cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("You can only manage your own classes.")
            End Using
        End Using
    End Sub

    Private Sub EnsureStudentJoinedActivity(activityId As Integer)
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand("SELECT COUNT(*) FROM activities a INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE a.activity_id = @activity_id AND cm.user_id = @user_id AND cm.role_in_course = 'student'", conn)
                cmd.Parameters.AddWithValue("@activity_id", activityId)
                cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("Join the class before submitting this assignment.")
            End Using
        End Using
    End Sub

    Private Sub RunAction(action As Action, successMessage As String)
        Try
            action()
            StatusText.Text = successMessage
            LoadAll()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub CreateCourse_Click(sender As Object, e As RoutedEventArgs)
        RunAction(Sub()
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
                  End Sub, "Course created.")
    End Sub

    Private Sub JoinClass_Click(sender As Object, e As RoutedEventArgs)
        If IsStaff Then
            StatusText.Text = "Teachers create classes instead of joining as students."
            Return
        End If
        RunAction(Sub()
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
                  End Sub, "You joined the course.")
    End Sub

    Private Sub ChooseMaterial_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then MaterialPathBox.Text = dialog.FileName
    End Sub

    Private Sub UploadMaterial_Click(sender As Object, e As RoutedEventArgs)
        RunAction(Sub()
                      Dim courseId = RequiredInt(MaterialCourseIdBox.Text, "Course ID")
                      EnsureTeacherOwnsCourse(courseId)
                      Dim path = MaterialPathBox.Text.Trim()
                      Execute("INSERT INTO learning_materials (course_id, uploaded_by, title, description, file_path, file_type, uploaded_at) VALUES (@course_id, @user_id, @title, @description, @path, @type, NOW())",
                          New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@title", MaterialTitleBox.Text.Trim()), New MySqlParameter("@description", MaterialDescriptionBox.Text.Trim()), New MySqlParameter("@path", path), New MySqlParameter("@type", IO.Path.GetExtension(path)))
                  End Sub, "Learning material uploaded.")
    End Sub

    Private Sub PostAnnouncement_Click(sender As Object, e As RoutedEventArgs)
        RunAction(Sub()
                      Dim courseId = RequiredInt(AnnouncementCourseIdBox.Text, "Course ID")
                      EnsureTeacherOwnsCourse(courseId)
                      Execute("INSERT INTO announcements (course_id, posted_by, title, content, is_active, created_at, updated_at) VALUES (@course_id, @user_id, @title, @content, 1, NOW(), NOW())",
                          New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@title", AnnouncementTitleBox.Text.Trim()), New MySqlParameter("@content", AnnouncementContentBox.Text.Trim()))
                  End Sub, "Announcement posted.")
    End Sub

    Private Sub CreateActivity_Click(sender As Object, e As RoutedEventArgs)
        RunAction(Sub()
                      Dim dueDate As DateTime
                      If Not DateTime.TryParse(ActivityDueDateBox.Text.Trim(), dueDate) Then Throw New ArgumentException("Due date must be a valid date and time.")
                      Dim score As Decimal
                      If Not Decimal.TryParse(ActivityMaxScoreBox.Text.Trim(), score) Then Throw New ArgumentException("Maximum score must be a number.")
                      Dim courseId = RequiredInt(ActivityCourseIdBox.Text, "Course ID")
                      EnsureTeacherOwnsCourse(courseId)
                      Execute("INSERT INTO activities (course_id, created_by, title, description, type, due_date, max_score, created_at) VALUES (@course_id, @user_id, @title, @description, @type, @due_date, @max_score, NOW())",
                          New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@title", ActivityTitleBox.Text.Trim()), New MySqlParameter("@description", ActivityDescriptionBox.Text.Trim()), New MySqlParameter("@type", ActivityTypeBox.Text.Trim()), New MySqlParameter("@due_date", dueDate), New MySqlParameter("@max_score", score))
                  End Sub, "Activity created.")
    End Sub

    Private Sub SubmitOrGrade_Click(sender As Object, e As RoutedEventArgs)
        RunAction(Sub()
                      Dim activityId = RequiredInt(SubmissionActivityIdBox.Text, "Activity ID")
                      If IsStaff AndAlso Not String.IsNullOrWhiteSpace(SubmissionGradeBox.Text) Then
                          If Not IsAdmin Then
                              Using conn As New MySqlConnection(Auth.ConnectionString)
                                  conn.Open()
                                  Using owner As New MySqlCommand("SELECT COUNT(*) FROM activities a INNER JOIN courses c ON c.course_id = a.course_id WHERE a.activity_id = @activity_id AND c.instructor_id = @user_id", conn)
                                      owner.Parameters.AddWithValue("@activity_id", activityId)
                                      owner.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                                      If Convert.ToInt32(owner.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("You can only grade assignments in your own classes.")
                                  End Using
                              End Using
                          End If
                          Dim grade As Decimal
                          If Not Decimal.TryParse(SubmissionGradeBox.Text, grade) Then Throw New ArgumentException("Grade must be a number.")
                          Execute("UPDATE submissions SET grade = @grade, status = 'graded' WHERE activity_id = @activity_id AND user_id = @user_id",
                              New MySqlParameter("@grade", grade), New MySqlParameter("@activity_id", activityId), New MySqlParameter("@user_id", RequiredInt(SubmissionUserIdBox.Text, "User ID")))
                      Else
                          EnsureStudentJoinedActivity(activityId)
                          Execute("INSERT INTO submissions (activity_id, user_id, file_path, content, submitted_at, status) VALUES (@activity_id, @user_id, @file_path, @content, NOW(), 'submitted') ON DUPLICATE KEY UPDATE file_path = @file_path, content = @content, submitted_at = NOW(), status = 'submitted'",
                              New MySqlParameter("@activity_id", activityId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@file_path", SubmissionFilePathBox.Text.Trim()), New MySqlParameter("@content", SubmissionContentBox.Text.Trim()))
                      End If
                  End Sub, If(IsStaff AndAlso Not String.IsNullOrWhiteSpace(SubmissionGradeBox.Text), "Submission graded.", "Activity submitted."))
    End Sub

    Private Sub AddFacility_Click(sender As Object, e As RoutedEventArgs)
        If Not IsAdmin Then
            StatusText.Text = "Only administrators can add facilities."
            Return
        End If
        RunAction(Sub() Execute("INSERT INTO facilities (name, type, capacity, location, description, is_active, created_at, updated_at) VALUES (@name, @type, @capacity, @location, @description, 1, NOW(), NOW())",
            New MySqlParameter("@name", FacilityNameBox.Text.Trim()), New MySqlParameter("@type", FacilityTypeBox.Text.Trim()), New MySqlParameter("@capacity", RequiredInt(FacilityCapacityBox.Text, "Capacity")), New MySqlParameter("@location", FacilityLocationBox.Text.Trim()), New MySqlParameter("@description", FacilityDescriptionBox.Text.Trim())), "Facility added.")
    End Sub

    Private Sub ReserveFacility_Click(sender As Object, e As RoutedEventArgs)
        RunAction(Sub()
                      Dim reservationDate As DateTime
                      Dim startTime As DateTime
                      Dim endTime As DateTime
                      If Not DateTime.TryParseExact(ReservationDateBox.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, reservationDate) Then Throw New ArgumentException("Reservation date must use yyyy-MM-dd.")
                      If Not DateTime.TryParse(ReservationStartBox.Text.Trim(), startTime) OrElse Not DateTime.TryParse(ReservationEndBox.Text.Trim(), endTime) Then Throw New ArgumentException("Reservation times must be valid.")
                      If endTime.TimeOfDay <= startTime.TimeOfDay Then Throw New ArgumentException("End time must be after start time.")
                      Using conn As New MySqlConnection(Auth.ConnectionString)
                          conn.Open()
                          Using conflict As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility_id AND reservation_date = @reservation_date AND status <> 'cancelled' AND start_time < @end_time AND end_time > @start_time", conn)
                              conflict.Parameters.AddWithValue("@facility_id", RequiredInt(ReservationFacilityIdBox.Text, "Facility ID"))
                              conflict.Parameters.AddWithValue("@reservation_date", reservationDate.Date)
                              conflict.Parameters.AddWithValue("@start_time", startTime.TimeOfDay)
                              conflict.Parameters.AddWithValue("@end_time", endTime.TimeOfDay)
                              If Convert.ToInt32(conflict.ExecuteScalar()) > 0 Then Throw New ArgumentException("That facility is already reserved during the selected time.")
                          End Using
                      End Using
                      Execute("INSERT INTO reservations (facility_id, user_id, reservation_date, start_time, end_time, purpose, status, created_at, updated_at) VALUES (@facility_id, @user_id, @reservation_date, @start_time, @end_time, @purpose, 'pending', NOW(), NOW())",
                          New MySqlParameter("@facility_id", RequiredInt(ReservationFacilityIdBox.Text, "Facility ID")), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@reservation_date", reservationDate.Date), New MySqlParameter("@start_time", startTime.TimeOfDay), New MySqlParameter("@end_time", endTime.TimeOfDay), New MySqlParameter("@purpose", ReservationPurposeBox.Text.Trim()))
                  End Sub, "Reservation requested.")
    End Sub

    Private _selectedReservationId As Integer
    Private Sub ReservationsGrid_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        Dim row = TryCast(ReservationsGrid.SelectedItem, DataRowView)
        If row IsNot Nothing AndAlso Not IsDBNull(row("reservation_id")) Then _selectedReservationId = Convert.ToInt32(row("reservation_id"))
    End Sub

    Private Sub CancelReservation_Click(sender As Object, e As RoutedEventArgs)
        If _selectedReservationId = 0 Then
            StatusText.Text = "Select a reservation first."
            Return
        End If
        RunAction(Sub() Execute("UPDATE reservations SET status = 'cancelled', updated_at = NOW() WHERE reservation_id = @id AND (user_id = @user_id OR @is_staff = 1)",
            New MySqlParameter("@id", _selectedReservationId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@is_staff", If(IsStaff, 1, 0))), "Reservation cancelled.")
        _selectedReservationId = 0
    End Sub

    Private _managedUserId As Integer
    Private Sub UsersGrid_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        Dim row = TryCast(UsersGrid.SelectedItem, DataRowView)
        If row Is Nothing Then Return
        _managedUserId = Convert.ToInt32(row("user_id"))
        ManagedUserIdBox.Text = _managedUserId.ToString()
        ManagedActiveCheckBox.IsChecked = Convert.ToBoolean(row("is_active"))
        Dim roleName = row("role_name").ToString()
        For Each item As Controls.ComboBoxItem In ManagedRoleComboBox.Items
            If item.Tag.ToString().Equals(roleName, StringComparison.OrdinalIgnoreCase) Then
                ManagedRoleComboBox.SelectedItem = item
                Exit For
            End If
        Next
    End Sub

    Private Sub SaveUserAccess_Click(sender As Object, e As RoutedEventArgs)
        If Not IsAdmin Then
            StatusText.Text = "Only administrators can manage users."
            Return
        End If
        If _managedUserId = 0 Then
            StatusText.Text = "Select a user first."
            Return
        End If
        If _managedUserId = Session.CurrentUser.UserId Then
            StatusText.Text = "You cannot change your own administrator access."
            Return
        End If
        Dim selectedRole = TryCast(ManagedRoleComboBox.SelectedItem, Controls.ComboBoxItem)
        If selectedRole Is Nothing Then
            StatusText.Text = "Select a role."
            Return
        End If
        Dim roleName = selectedRole.Tag.ToString()
        RunAction(Sub()
                      Execute("UPDATE users u INNER JOIN roles r ON r.role_name = @role_name SET u.role_id = r.role_id, u.is_active = @is_active, u.updated_at = NOW() WHERE u.user_id = @user_id",
                          New MySqlParameter("@role_name", roleName), New MySqlParameter("@is_active", If(ManagedActiveCheckBox.IsChecked = True, 1, 0)), New MySqlParameter("@user_id", _managedUserId))
                  End Sub, "User access updated.")
    End Sub
End Class