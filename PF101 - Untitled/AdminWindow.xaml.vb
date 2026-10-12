Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Partial Public Class AdminWindow
    Inherits Window

    Private _users As DataTable
    Private _selectedUserId As Integer
    Private _selectedBookingId As Integer

    Public Sub New()
        InitializeComponent()
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only administrators can access this portal.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Close()
            Return
        End If
        ShowPage("dashboard")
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

    Private Function Execute(sql As String, ParamArray parameters() As MySqlParameter) As Integer
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    Private Sub ShowPage(page As String)
        DashboardPanel.Visibility = Visibility.Collapsed
        UsersPanel.Visibility = Visibility.Collapsed
        CoursesPanel.Visibility = Visibility.Collapsed
        FacilitiesPanel.Visibility = Visibility.Collapsed
        BookingsPanel.Visibility = Visibility.Collapsed
        ReportsPanel.Visibility = Visibility.Collapsed
        SettingsPanel.Visibility = Visibility.Collapsed
        Select Case page
            Case "dashboard" : DashboardPanel.Visibility = Visibility.Visible : PageTitleText.Text = "Welcome, " & Session.CurrentUser.FullName & "!" : PageSubtitleText.Text = "Here's what is happening in your system today"
            Case "users" : UsersPanel.Visibility = Visibility.Visible : PageTitleText.Text = "User Management" : PageSubtitleText.Text = "Manage Student, Teacher, and Administrator accounts" : LoadUsers()
            Case "courses" : CoursesPanel.Visibility = Visibility.Visible : PageTitleText.Text = "Course Management" : PageSubtitleText.Text = "Manage and organize all the courses in the system" : LoadCourses()
            Case "facilities" : FacilitiesPanel.Visibility = Visibility.Visible : PageTitleText.Text = "Facility Management" : PageSubtitleText.Text = "Manage campus facilities and their availability" : LoadFacilities()
            Case "bookings" : BookingsPanel.Visibility = Visibility.Visible : PageTitleText.Text = "Booking Management" : PageSubtitleText.Text = "View and manage all facility bookings" : LoadBookings()
            Case "reports" : ReportsPanel.Visibility = Visibility.Visible : PageTitleText.Text = "Reports" : PageSubtitleText.Text = "View system reports and analytics" : LoadReports()
            Case "settings" : SettingsPanel.Visibility = Visibility.Visible : PageTitleText.Text = "System Settings" : PageSubtitleText.Text = "Configure system preferences"
        End Select
    End Sub

    Private Sub LoadDashboard()
        Try
            Dim users = Query("SELECT COUNT(*) AS total, SUM(is_active = 1) AS active FROM users")
            Dim courses = Query("SELECT COUNT(*) AS total FROM courses")
            Dim bookings = Query("SELECT COUNT(*) AS total, SUM(status = 'pending') AS pending FROM reservations")
            TotalUsersText.Text = users.Rows(0)("total").ToString()
            TotalCoursesText.Text = courses.Rows(0)("total").ToString()
            TotalBookingsText.Text = bookings.Rows(0)("total").ToString()
            PendingBookingsText.Text = If(IsDBNull(bookings.Rows(0)("pending")), "0", bookings.Rows(0)("pending").ToString())
            RecentUsersList.ItemsSource = Query("SELECT CONCAT(full_name, ' registered as ', r.role_name) AS Activity FROM users u INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC LIMIT 5").DefaultView
            RecentBookingsList.ItemsSource = Query("SELECT CONCAT(f.name, ' - ', r.status) AS Activity FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id ORDER BY r.created_at DESC LIMIT 5").DefaultView
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub LoadUsers()
        _users = Query("SELECT u.user_id AS ID, u.full_name AS Name, u.email AS Email, r.role_name AS Role, IF(u.is_active = 1, 'Active', 'Inactive') AS Status, u.created_at AS Registered FROM users u INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC")
        UsersGrid.ItemsSource = _users.DefaultView
    End Sub

    Private Sub ApplyUserFilter()
        If _users Is Nothing Then Return
        Dim term = UserSearchBox.Text.Trim().Replace("'", "''")
        Dim filters As New List(Of String)()
        If term <> String.Empty Then filters.Add(String.Format("Name LIKE '%{0}%' OR Email LIKE '%{0}%' OR Role LIKE '%{0}%'", term))
        Dim roleItem = TryCast(UserRoleFilter.SelectedItem, Controls.ComboBoxItem)
        If roleItem IsNot Nothing AndAlso roleItem.Content.ToString() <> "All Roles" Then filters.Add("Role = '" & roleItem.Content.ToString() & "'")
        Dim statusItem = TryCast(UserStatusFilter.SelectedItem, Controls.ComboBoxItem)
        If statusItem IsNot Nothing AndAlso statusItem.Content.ToString() <> "All Statuses" Then filters.Add("Status = '" & statusItem.Content.ToString() & "'")
        _users.DefaultView.RowFilter = String.Join(" AND ", filters)
    End Sub

    Private Sub LoadCourses()
        AdminCoursesGrid.ItemsSource = Query("SELECT c.course_id AS ID, c.course_code AS Code, c.course_name AS Title, c.class_code AS Section, u.full_name AS Instructor, (SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id) AS Members FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id ORDER BY c.course_name").DefaultView
    End Sub

    Private Sub LoadFacilities()
        AdminFacilitiesGrid.ItemsSource = Query("SELECT facility_id AS ID, name AS Facility, type AS Type, capacity AS Capacity, location AS Location, IF(is_active = 1, 'Active', 'Inactive') AS Status FROM facilities ORDER BY name").DefaultView
    End Sub

    Private Sub LoadBookings()
        AdminBookingsGrid.ItemsSource = Query("SELECT r.reservation_id AS ID, f.name AS Facility, u.full_name AS User, r.reservation_date AS Date, CONCAT(r.start_time, ' - ', r.end_time) AS 'Time', r.purpose AS Purpose, r.status AS Status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id INNER JOIN users u ON u.user_id = r.user_id ORDER BY r.created_at DESC").DefaultView
    End Sub

    Private Sub LoadReports()
        Dim users = Query("SELECT COUNT(*) AS total, SUM(r.role_name = 'student') AS students, SUM(r.role_name = 'instructor') AS teachers, SUM(r.role_name = 'admin') AS admins FROM users u INNER JOIN roles r ON r.role_id = u.role_id").Rows(0)
        Dim courses = Query("SELECT COUNT(*) AS total FROM courses").Rows(0)("total")
        Dim facilities = Query("SELECT COUNT(*) AS total FROM facilities WHERE is_active = 1").Rows(0)("total")
        Dim bookings = Query("SELECT COUNT(*) AS total FROM reservations").Rows(0)("total")
        ReportText.Text = String.Format("Total Users: {0}{1}Students: {2}{1}Teachers: {3}{1}Administrators: {4}{1}Courses: {5}{1}Active Facilities: {6}{1}Total Bookings: {7}", users("total"), Environment.NewLine, users("students"), users("teachers"), users("admins"), courses, facilities, bookings)
    End Sub

    Private Sub AddCourse_Click(sender As Object, e As RoutedEventArgs)
        Try
            Execute("INSERT INTO courses (course_code, class_code, course_name, description, instructor_id, created_at, updated_at) VALUES (@code, @class, @name, @description, @instructor, NOW(), NOW())",
                New MySqlParameter("@code", AdminCourseCodeBox.Text.Trim()), New MySqlParameter("@class", AdminClassCodeBox.Text.Trim()), New MySqlParameter("@name", AdminCourseNameBox.Text.Trim()), New MySqlParameter("@description", AdminCourseDescriptionBox.Text.Trim()), New MySqlParameter("@instructor", Session.CurrentUser.UserId))
            StatusText.Text = "Course added."
            LoadCourses()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub AddFacility_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim capacity As Integer
            If Not Integer.TryParse(AdminFacilityCapacityBox.Text, capacity) Then Throw New ArgumentException("Capacity must be a number.")
            Execute("INSERT INTO facilities (name, type, capacity, location, description, is_active, created_at, updated_at) VALUES (@name, @type, @capacity, @location, '', 1, NOW(), NOW())",
                New MySqlParameter("@name", AdminFacilityNameBox.Text.Trim()), New MySqlParameter("@type", AdminFacilityTypeBox.Text.Trim()), New MySqlParameter("@capacity", capacity), New MySqlParameter("@location", AdminFacilityLocationBox.Text.Trim()))
            StatusText.Text = "Facility added."
            LoadFacilities()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub UsersGrid_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        Dim row = TryCast(UsersGrid.SelectedItem, DataRowView)
        If row IsNot Nothing Then _selectedUserId = Convert.ToInt32(row("ID"))
    End Sub

    Private Sub BookingsGrid_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        Dim row = TryCast(AdminBookingsGrid.SelectedItem, DataRowView)
        If row IsNot Nothing Then _selectedBookingId = Convert.ToInt32(row("ID"))
    End Sub

    Private Sub SetBookingStatus(status As String)
        If _selectedBookingId = 0 Then StatusText.Text = "Select a booking first." : Return
        Try
            Execute("UPDATE reservations SET status = @status, updated_at = NOW() WHERE reservation_id = @id", New MySqlParameter("@status", status), New MySqlParameter("@id", _selectedBookingId))
            StatusText.Text = "Booking " & status & "."
            LoadBookings()
            LoadDashboard()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub ApproveBooking_Click(sender As Object, e As RoutedEventArgs)
        SetBookingStatus("approved")
    End Sub
    Private Sub DeclineBooking_Click(sender As Object, e As RoutedEventArgs)
        SetBookingStatus("declined")
    End Sub
    Private Sub UserSearch_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        ApplyUserFilter()
    End Sub
    Private Sub UserFilter_Changed(sender As Object, e As Controls.SelectionChangedEventArgs)
        ApplyUserFilter()
    End Sub

    Private Sub SaveSettings_Click(sender As Object, e As RoutedEventArgs)
        StatusText.Text = "Settings saved for this session. Add a settings table to persist them in the database."
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("dashboard")
        LoadDashboard()
    End Sub
    Private Sub Users_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("users")
    End Sub
    Private Sub Courses_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("courses")
    End Sub
    Private Sub Facilities_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("facilities")
    End Sub
    Private Sub Bookings_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("bookings")
    End Sub
    Private Sub Reports_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("reports")
    End Sub
    Private Sub Settings_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("settings")
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        Session.CurrentUser = Nothing
        Close()
    End Sub
End Class