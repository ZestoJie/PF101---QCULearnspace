Imports MySql.Data.MySqlClient
Imports Microsoft.Win32
Imports System.Data
Imports System.Globalization
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class StudentSectionWindow
    Inherits UserControl

    Private ReadOnly _section As String
    Private _table As DataTable

    Public Sub New(section As String)
        InitializeComponent()
        _section = section.ToLowerInvariant()
        ConfigureSection()
        LoadFacultyCourseOptions()
        LoadSection()
    End Sub

    Private Sub ConfigureSection()
        BookingPanel.Visibility = If(_section = "booking", Visibility.Visible, Visibility.Collapsed)
        SubmissionPanel.Visibility = If(_section = "submissions" AndAlso Not IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        MaterialPanel.Visibility = If(_section = "materials" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        AnnouncementPanel.Visibility = If(_section = "announcements" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        ActivityPanel.Visibility = If(_section = "activities" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        GradePanel.Visibility = If(_section = "submissions" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        FilterBar.Visibility = If(_section = "booking", Visibility.Collapsed, Visibility.Visible)
        Select Case _section
            Case "materials"
                SectionTitleText.Text = "Learning Materials"
                SectionSubtitleText.Text = "Access your class materials and resources"
            Case "announcements"
                SectionTitleText.Text = "Announcements"
                SectionSubtitleText.Text = "View important updates and announcements"
            Case "activities"
                SectionTitleText.Text = "Activities"
                SectionSubtitleText.Text = "View and submit your class assignments"
            Case "submissions"
                SectionTitleText.Text = "Submissions"
                SectionSubtitleText.Text = "Track your submitted assignments"
            Case "booking"
                SectionTitleText.Text = "Faculty Booking"
                SectionSubtitleText.Text = "Book campus facilities for academic and learning needs"
            Case "reservations"
                SectionTitleText.Text = "My Reservations"
                SectionSubtitleText.Text = "View and manage your facility bookings"
        End Select
    End Sub

    Private Sub LoadSection()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Select Case _section
                    Case "materials" : LoadMaterials(conn)
                    Case "announcements" : LoadAnnouncements(conn)
                    Case "activities" : LoadActivities(conn)
                    Case "submissions" : LoadSubmissions(conn)
                    Case "booking" : LoadFacilities(conn)
                    Case "reservations" : LoadReservations(conn)
                End Select
            End Using
        Catch ex As Exception
            StatusText.Text = "Unable to load this section: " & ex.Message
        End Try
    End Sub

    Private Function Query(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn As New MySqlConnection(Auth.ConnectionString)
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

    Private Sub LoadFacultyCourseOptions()
        If Not IsFaculty() Then Return

        Try
            Dim courses = Query("SELECT course_id AS CourseId, CONCAT(course_name, ' (', course_code, ')') AS CourseLabel FROM courses WHERE instructor_id = @user_id ORDER BY course_name", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
            For Each selector As Controls.ComboBox In {MaterialCourseBox, AnnouncementCourseBox, ActivityCourseBox}
                selector.ItemsSource = courses.DefaultView
                selector.DisplayMemberPath = "CourseLabel"
                selector.SelectedValuePath = "CourseId"
            Next
        Catch ex As Exception
            StatusText.Text = "Unable to load your classes: " & ex.Message
        End Try
    End Sub

    Private Function SelectedCourseId(selector As Controls.ComboBox) As Integer
        If selector.SelectedValue Is Nothing OrElse selector.SelectedValue Is DBNull.Value Then
            Throw New ArgumentException("Select one of your classes.")
        End If
        Return Convert.ToInt32(selector.SelectedValue)
    End Function

    Private Sub LoadMaterials(conn As MySqlConnection)
        _table = Query("SELECT c.course_code AS Course, lm.title AS 'File Title', lm.file_type AS Type, u.full_name AS 'Uploaded By', lm.uploaded_at AS Date, lm.file_path AS FilePath FROM learning_materials lm INNER JOIN courses c ON c.course_id = lm.course_id INNER JOIN users u ON u.user_id = lm.uploaded_by INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id ORDER BY lm.uploaded_at DESC", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
        ItemsGrid.ItemsSource = _table.DefaultView
    End Sub

    Private Sub LoadAnnouncements(conn As MySqlConnection)
        _table = Query("SELECT c.course_name AS Course, a.title AS Title, u.full_name AS Author, a.created_at AS Date, IF(a.is_active = 1, 'Active', 'Archived') AS Status, a.content AS Content FROM announcements a INNER JOIN courses c ON c.course_id = a.course_id INNER JOIN users u ON u.user_id = a.posted_by INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id ORDER BY a.created_at DESC", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
        ItemsGrid.ItemsSource = _table.DefaultView
    End Sub

    Private Sub LoadActivities(conn As MySqlConnection)
        _table = Query("SELECT a.activity_id AS ID, a.title AS Title, c.course_code AS Course, a.due_date AS 'Due Date', IF(a.due_date < NOW(), 'Pending', 'Open') AS Status, a.max_score AS 'Max Score' FROM activities a INNER JOIN courses c ON c.course_id = a.course_id INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id ORDER BY a.due_date", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
        ItemsGrid.ItemsSource = _table.DefaultView
    End Sub

    Private Sub LoadSubmissions(conn As MySqlConnection)
        If IsFaculty() Then
            _table = Query("SELECT s.submission_id AS ID, u.full_name AS Student, a.title AS Assignment, c.course_code AS Course, s.submitted_at AS 'Submitted Date', s.status AS Status, COALESCE(s.grade, '--') AS Grade, s.file_path AS FilePath FROM submissions s INNER JOIN users u ON u.user_id = s.user_id INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id WHERE c.instructor_id = @user_id ORDER BY s.submitted_at DESC", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
        Else
            _table = Query("SELECT s.submission_id AS ID, a.title AS Title, c.course_code AS Course, s.submitted_at AS 'Submitted Date', s.status AS Status, COALESCE(s.grade, '--') AS Grade, s.file_path AS FilePath FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id WHERE s.user_id = @user_id ORDER BY s.submitted_at DESC", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
        End If
        ItemsGrid.ItemsSource = _table.DefaultView
    End Sub

    Private Function IsFaculty() As Boolean
        Return Session.CurrentUser IsNot Nothing AndAlso Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Function IsAdmin() As Boolean
        Return Session.CurrentUser IsNot Nothing AndAlso Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase)
    End Function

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
        If IsAdmin() Then Return
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand("SELECT COUNT(*) FROM courses WHERE course_id = @course_id AND instructor_id = @user_id", conn)
                cmd.Parameters.AddWithValue("@course_id", courseId)
                cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("You can only manage your own classes.")
            End Using
        End Using
    End Sub

    Private Sub LoadFacilities(conn As MySqlConnection)
        _table = Query("SELECT facility_id AS ID, name AS Facility, type AS Type, capacity AS Capacity, location AS Location, description AS Description FROM facilities WHERE is_active = 1 ORDER BY name")
        FacilitiesGrid.ItemsSource = _table.DefaultView
        FacilityIdBox.Clear()
        StatusText.Text = If(_table.Rows.Count = 0,
                             "No active facilities are available. Contact an administrator to add or activate a facility.",
                             _table.Rows.Count.ToString() & " active facilities available. Select one to book.")
    End Sub

    Private Sub LoadReservations(conn As MySqlConnection)
        _table = Query("SELECT r.reservation_id AS ID, f.name AS Facility, r.reservation_date AS 'Date', CONCAT(r.start_time, ' - ', r.end_time) AS 'Time', r.purpose AS Purpose, r.status AS Status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id WHERE r.user_id = @user_id ORDER BY r.reservation_date, r.start_time", New MySqlParameter("@user_id", Session.CurrentUser.UserId))
        ItemsGrid.ItemsSource = _table.DefaultView
    End Sub

    Private Sub ApplyFilter()
        If _table Is Nothing Then Return
        Dim term = SearchBox.Text.Trim().Replace("'", "''")
        If String.IsNullOrWhiteSpace(term) Then
            _table.DefaultView.RowFilter = String.Empty
        Else
            Dim filters As New List(Of String)()
            For Each column As DataColumn In _table.Columns
                If column.DataType Is GetType(String) Then filters.Add("[" & column.ColumnName.Replace("]", "]]") & "] LIKE '%" & term & "%'")
            Next
            _table.DefaultView.RowFilter = String.Join(" OR ", filters)
        End If
    End Sub

    Private Sub SearchBox_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        ApplyFilter()
    End Sub

    Private Sub FilterChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        ApplyFilter()
    End Sub

    Private Sub FacilitySelected(sender As Object, e As Controls.SelectionChangedEventArgs)
        Dim row = TryCast(FacilitiesGrid.SelectedItem, DataRowView)
        FacilityIdBox.Text = If(row Is Nothing, String.Empty, row("ID").ToString())
    End Sub

    Private Sub SubmitAssignment_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim activityId As Integer
            If Not Integer.TryParse(SubmissionActivityBox.Text, activityId) Then Throw New ArgumentException("Enter a valid activity ID.")
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using membership As New MySqlCommand("SELECT COUNT(*) FROM activities a INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE a.activity_id = @activity_id AND cm.user_id = @user_id AND cm.role_in_course = 'student'", conn)
                    membership.Parameters.AddWithValue("@activity_id", activityId)
                    membership.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    If Convert.ToInt32(membership.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("Join the class before submitting this assignment.")
                End Using
                Using cmd As New MySqlCommand("INSERT INTO submissions (activity_id, user_id, file_path, content, submitted_at, status) VALUES (@activity_id, @user_id, @file_path, @content, NOW(), 'submitted') ON DUPLICATE KEY UPDATE file_path = @file_path, content = @content, submitted_at = NOW(), status = 'submitted'", conn)
                    cmd.Parameters.AddWithValue("@activity_id", activityId)
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    cmd.Parameters.AddWithValue("@file_path", SubmissionFileBox.Text.Trim())
                    cmd.Parameters.AddWithValue("@content", SubmissionContentBox.Text.Trim())
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            StatusText.Text = "Assignment submitted successfully."
            LoadSection()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub SubmitBooking_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim dateValue As DateTime, startValue As DateTime, endValue As DateTime, facilityId As Integer
            If Not Integer.TryParse(FacilityIdBox.Text, facilityId) Then Throw New ArgumentException("Select a facility.")
            If Not DateTime.TryParseExact(ReservationDateBox.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, dateValue) Then Throw New ArgumentException("Use yyyy-MM-dd for the date.")
            If Not DateTime.TryParse(ReservationStartBox.Text.Trim(), startValue) OrElse Not DateTime.TryParse(ReservationEndBox.Text.Trim(), endValue) Then Throw New ArgumentException("Enter valid start and end times.")
            If endValue.TimeOfDay <= startValue.TimeOfDay Then Throw New ArgumentException("End time must be after start time.")
            If dateValue.Date < Date.Today Then Throw New ArgumentException("Choose today or a future date.")
            If dateValue.Date = Date.Today AndAlso startValue.TimeOfDay <= DateTime.Now.TimeOfDay Then Throw New ArgumentException("Choose a start time that has not passed.")
            If String.IsNullOrWhiteSpace(ReservationPurposeBox.Text) Then Throw New ArgumentException("Enter the purpose of the reservation.")
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using transaction As MySqlTransaction = conn.BeginTransaction()
                    Using facilityLock As New MySqlCommand("SELECT facility_id FROM facilities WHERE facility_id = @facility_id AND is_active = 1 FOR UPDATE", conn, transaction)
                        facilityLock.Parameters.AddWithValue("@facility_id", facilityId)
                        If facilityLock.ExecuteScalar() Is Nothing Then Throw New ArgumentException("Select an active facility.")
                    End Using
                    Using conflict As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility AND reservation_date = @date AND status IN ('pending', 'approved') AND start_time < @end AND end_time > @start", conn, transaction)
                        conflict.Parameters.AddWithValue("@facility", facilityId)
                        conflict.Parameters.AddWithValue("@date", dateValue.Date)
                        conflict.Parameters.AddWithValue("@start", startValue.TimeOfDay)
                        conflict.Parameters.AddWithValue("@end", endValue.TimeOfDay)
                        If Convert.ToInt32(conflict.ExecuteScalar()) > 0 Then Throw New ArgumentException("The facility is already requested or approved for that time.")
                    End Using
                    Using cmd As New MySqlCommand("INSERT INTO reservations (facility_id, user_id, reservation_date, start_time, end_time, purpose, status, created_at, updated_at) VALUES (@facility, @user_id, @date, @start, @end, @purpose, 'pending', NOW(), NOW())", conn, transaction)
                        cmd.Parameters.AddWithValue("@facility", facilityId)
                        cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                        cmd.Parameters.AddWithValue("@date", dateValue.Date)
                        cmd.Parameters.AddWithValue("@start", startValue.TimeOfDay)
                        cmd.Parameters.AddWithValue("@end", endValue.TimeOfDay)
                        cmd.Parameters.AddWithValue("@purpose", ReservationPurposeBox.Text.Trim())
                        cmd.ExecuteNonQuery()
                    End Using
                    transaction.Commit()
                End Using
            End Using
            StatusText.Text = "Booking request submitted and pending administrator approval."
            LoadSection()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub ChooseMaterial_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog()
        If dialog.ShowDialog() = True Then MaterialPathBox.Text = dialog.FileName
    End Sub

    Private Sub UploadMaterial_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim courseId = SelectedCourseId(MaterialCourseBox)
            EnsureTeacherOwnsCourse(courseId)
            Dim path = MaterialPathBox.Text.Trim()
            Execute("INSERT INTO learning_materials (course_id, uploaded_by, title, description, file_path, file_type, uploaded_at) VALUES (@course_id, @user_id, @title, @description, @path, @type, NOW())",
                New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@title", MaterialTitleBox.Text.Trim()), New MySqlParameter("@description", MaterialDescriptionBox.Text.Trim()), New MySqlParameter("@path", path), New MySqlParameter("@type", IO.Path.GetExtension(path)))
            StatusText.Text = "Learning material uploaded."
            LoadSection()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub PostAnnouncement_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim courseId = SelectedCourseId(AnnouncementCourseBox)
            EnsureTeacherOwnsCourse(courseId)
            Execute("INSERT INTO announcements (course_id, posted_by, title, content, is_active, created_at, updated_at) VALUES (@course_id, @user_id, @title, @content, 1, NOW(), NOW())",
                New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@title", AnnouncementTitleBox.Text.Trim()), New MySqlParameter("@content", AnnouncementContentBox.Text.Trim()))
            StatusText.Text = "Announcement posted."
            LoadSection()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub CreateActivity_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim dueDate As DateTime
            If Not DateTime.TryParse(ActivityDueDateBox.Text.Trim(), dueDate) Then Throw New ArgumentException("Due date must be a valid date and time.")
            Dim score As Decimal
            If Not Decimal.TryParse(ActivityMaxScoreBox.Text.Trim(), score) Then Throw New ArgumentException("Maximum score must be a number.")
            Dim courseId = SelectedCourseId(ActivityCourseBox)
            EnsureTeacherOwnsCourse(courseId)
            Execute("INSERT INTO activities (course_id, created_by, title, description, type, due_date, max_score, created_at) VALUES (@course_id, @user_id, @title, @description, @type, @due_date, @max_score, NOW())",
                New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", Session.CurrentUser.UserId), New MySqlParameter("@title", ActivityTitleBox.Text.Trim()), New MySqlParameter("@description", ActivityDescriptionBox.Text.Trim()), New MySqlParameter("@type", ActivityTypeBox.Text.Trim()), New MySqlParameter("@due_date", dueDate), New MySqlParameter("@max_score", score))
            StatusText.Text = "Activity created."
            LoadSection()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub GradeSubmission_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim activityId = RequiredInt(GradeActivityBox.Text, "Activity ID")
            Dim studentId = RequiredInt(GradeUserBox.Text, "Student ID")
            Dim grade As Decimal
            If Not Decimal.TryParse(GradeScoreBox.Text.Trim(), grade) Then Throw New ArgumentException("Grade must be a number.")
            If Not IsAdmin() Then
                Using conn As New MySqlConnection(Auth.ConnectionString)
                    conn.Open()
                    Using owner As New MySqlCommand("SELECT COUNT(*) FROM activities a INNER JOIN courses c ON c.course_id = a.course_id WHERE a.activity_id = @activity_id AND c.instructor_id = @user_id", conn)
                        owner.Parameters.AddWithValue("@activity_id", activityId)
                        owner.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                        If Convert.ToInt32(owner.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("You can only grade assignments in your own classes.")
                    End Using
                End Using
            End If
            Execute("UPDATE submissions SET grade = @grade, status = 'graded' WHERE activity_id = @activity_id AND user_id = @user_id",
                New MySqlParameter("@grade", grade), New MySqlParameter("@activity_id", activityId), New MySqlParameter("@user_id", studentId))
            StatusText.Text = "Submission graded."
            LoadSection()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub OpenSection(section As String)
        AppNavigator.Navigate(New StudentSectionWindow(section))
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.NavigateHome()
    End Sub
    Private Sub Classes_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.Navigate(New CoursesWindow())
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
        Dim profile As New ProfileWindow()
        AppNavigator.ShowDialog(profile)
    End Sub
    Private Sub ItemsGrid_MouseDoubleClick(sender As Object, e As Input.MouseButtonEventArgs)
        Dim row = TryCast(ItemsGrid.SelectedItem, DataRowView)
        If row Is Nothing Then Return
        If _section = "reservations" Then
            Dim details As New ReservationDetailWindow(Convert.ToInt32(row("ID")))
            AppNavigator.ShowDialog(details)
            LoadSection()
        ElseIf _section = "submissions" Then
            Dim details As New SubmissionDetailWindow(Convert.ToInt32(row("ID")))
            AppNavigator.ShowDialog(details)
            LoadSection()
        End If
    End Sub
    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.Logout()
    End Sub
End Class