Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Partial Public Class AdminWindow
    Inherits Window

    Private Const PageSize As Integer = 8

    Private _users As DataTable
    Private _courses As DataTable
    Private _facilities As DataTable
    Private _bookings As DataTable

    Private _usersPage As Integer = 1
    Private _coursesPage As Integer = 1
    Private _facilitiesPage As Integer = 1
    Private _bookingsPage As Integer = 1

    Private _selectedUserId As Integer
    Private _selectedBookingId As Integer
    Private _activeReport As String = "user"

    Public Sub New()
        InitializeComponent()
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only administrators can access this portal.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Close()
            Return
        End If
        Try
            ShowPage("dashboard")
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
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
            Case "dashboard"
                DashboardPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "Welcome, " & Session.CurrentUser.FullName & "!"
                PageSubtitleText.Text = "Here's what is happening in your system today"
                LoadDashboard()
            Case "users"
                UsersPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "User Management"
                PageSubtitleText.Text = "Manage Student, Teacher, and Administrator accounts"
                LoadUsers()
            Case "courses"
                CoursesPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "Course Management"
                PageSubtitleText.Text = "Manage and organize all the courses in the system"
                LoadCourses()
            Case "facilities"
                FacilitiesPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "Facility Management"
                PageSubtitleText.Text = "Manage campus facilities and their availability"
                LoadFacilities()
            Case "bookings"
                BookingsPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "Booking Management"
                PageSubtitleText.Text = "View and manage all facility bookings"
                LoadBookings()
            Case "reports"
                ReportsPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "Reports"
                PageSubtitleText.Text = "View system reports and analytics"
                LoadReports()
            Case "settings"
                SettingsPanel.Visibility = Visibility.Visible
                PageTitleText.Text = "System Settings"
                PageSubtitleText.Text = "Configure system preferences and settings"
                ShowSettingsTab("general")
        End Select
    End Sub

    ' ===================== Pagination helpers =====================
    Private Function PagedView(table As DataTable, page As Integer) As DataView
        If table Is Nothing Then Return Nothing
        Dim totalRows = table.DefaultView.Count
        Dim totalPages = Math.Max(1, CInt(Math.Ceiling(totalRows / PageSize)))
        If page < 1 Then page = 1
        If page > totalPages Then page = totalPages
        Dim result = table.Clone()
        Dim start = (page - 1) * PageSize
        Dim [end] = Math.Min(start + PageSize - 1, totalRows - 1)
        For i = start To [end]
            result.ImportRow(table.DefaultView(i).Row)
        Next
        Return result.DefaultView
    End Function

    Private Function TotalPages(table As DataTable) As Integer
        If table Is Nothing Then Return 1
        Return Math.Max(1, CInt(Math.Ceiling(table.DefaultView.Count / PageSize)))
    End Function

    Private Sub RenderPageNumbers(host As ItemsControl, current As Integer, total As Integer, onNavigate As Action(Of Integer))
        Dim buttons As New List(Of UIElement)()
        For i = 1 To total
            Dim pageNum = i
            Dim b As New Button With {
                .Content = pageNum.ToString(),
                .Tag = pageNum
            }
            b.Style = CType(FindResource(If(pageNum = current, "PageButtonActive", "PageButton")), Style)
            AddHandler b.Click, Sub() onNavigate(pageNum)
            buttons.Add(b)
        Next
        host.ItemsSource = buttons
    End Sub

    ' ===================== Dashboard =====================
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

    ' ===================== Users =====================
    Private Sub LoadUsers()
        Try
            _users = Query("SELECT u.user_id AS ID, u.full_name AS Name, u.email AS Email, r.role_name AS Role, IF(u.is_active = 1, 'Active', 'Inactive') AS Status, u.created_at AS Registered FROM users u INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC")
            _usersPage = 1
            RefreshUsersGrid()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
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
        _usersPage = 1
    End Sub

    Private Sub RefreshUsersGrid()
        If _users Is Nothing Then Return
        ApplyUserFilter()
        UsersGrid.ItemsSource = PagedView(_users, _usersPage)
        RenderPageNumbers(UsersPageNumbers, _usersPage, TotalPages(_users), Sub(p)
                                                                                _usersPage = p
                                                                                UsersGrid.ItemsSource = PagedView(_users, _usersPage)
                                                                                RenderPageNumbers(UsersPageNumbers, _usersPage, TotalPages(_users), AddressOf NavigateUsers)
                                                                            End Sub)
    End Sub

    Private Sub NavigateUsers(p As Integer)
        _usersPage = p
        UsersGrid.ItemsSource = PagedView(_users, _usersPage)
        RenderPageNumbers(UsersPageNumbers, _usersPage, TotalPages(_users), AddressOf NavigateUsers)
    End Sub

    Private Sub UsersPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If _usersPage > 1 Then NavigateUsers(_usersPage - 1)
    End Sub
    Private Sub UsersNextPage_Click(sender As Object, e As RoutedEventArgs)
        If _usersPage < TotalPages(_users) Then NavigateUsers(_usersPage + 1)
    End Sub
    Private Sub UserSearch_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        RefreshUsersGrid()
    End Sub
    Private Sub UserFilter_Changed(sender As Object, e As Controls.SelectionChangedEventArgs)
        RefreshUsersGrid()
    End Sub
    Private Sub UsersGrid_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        Dim row = TryCast(UsersGrid.SelectedItem, DataRowView)
        If row Is Nothing Then
            _selectedUserId = 0
            SelectedUserText.Text = "No user selected"
            Return
        End If
        _selectedUserId = Convert.ToInt32(row("ID"))
        SelectedUserText.Text = String.Format("{0} ({1}) - {2}, {3}", row("Name"), row("Email"), row("Role"), row("Status"))
        ToggleUserActiveButton.Content = If(row("Status").ToString() = "Active", "Deactivate", "Activate")
    End Sub

    Private Sub ApplyUserRole_Click(sender As Object, e As RoutedEventArgs)
        If _selectedUserId = 0 Then StatusText.Text = "Select a user first." : Return
        Dim roleItem = TryCast(UserNewRoleCombo.SelectedItem, Controls.ComboBoxItem)
        If roleItem Is Nothing Then StatusText.Text = "Choose a role." : Return
        Dim roleName = roleItem.Content.ToString()
        If _selectedUserId = Session.CurrentUser.UserId AndAlso roleName <> "admin" Then
            StatusText.Text = "You cannot demote your own administrator account."
            Return
        End If
        Try
            Dim rows = Execute("UPDATE users u INNER JOIN roles r ON r.role_name = @role SET u.role_id = r.role_id, u.updated_at = NOW() WHERE u.user_id = @id",
                New MySqlParameter("@role", roleName), New MySqlParameter("@id", _selectedUserId))
            StatusText.Text = If(rows > 0, "Role updated to " & roleName & ".", "User not found.")
            LoadUsers()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub ToggleUserActive_Click(sender As Object, e As RoutedEventArgs)
        If _selectedUserId = 0 Then StatusText.Text = "Select a user first." : Return
        If _selectedUserId = Session.CurrentUser.UserId Then
            StatusText.Text = "You cannot deactivate your own account."
            Return
        End If
        Dim row = TryCast(UsersGrid.SelectedItem, DataRowView)
        If row Is Nothing Then Return
        Dim makeActive = row("Status").ToString() <> "Active"
        Try
            Execute("UPDATE users SET is_active = @active, updated_at = NOW() WHERE user_id = @id",
                New MySqlParameter("@active", If(makeActive, 1, 0)), New MySqlParameter("@id", _selectedUserId))
            StatusText.Text = If(makeActive, "Account activated.", "Account deactivated.")
            LoadUsers()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    ' ===================== Courses =====================
    Private Sub LoadCourses()
        Try
            _courses = Query("SELECT c.course_id AS ID, c.course_code AS Code, c.course_name AS Title, c.class_code AS Section, u.full_name AS Instructor, (SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id) AS Members FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id ORDER BY c.course_name")
            _coursesPage = 1
            RefreshCoursesGrid()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub ApplyCourseFilter()
        If _courses Is Nothing Then Return
        Dim term = CourseSearchBox.Text.Trim().Replace("'", "''")
        If term = String.Empty Then
            _courses.DefaultView.RowFilter = String.Empty
        Else
            _courses.DefaultView.RowFilter = String.Format("Code LIKE '%{0}%' OR Title LIKE '%{0}%' OR Section LIKE '%{0}%' OR Instructor LIKE '%{0}%'", term)
        End If
        _coursesPage = 1
    End Sub

    Private Sub RefreshCoursesGrid()
        If _courses Is Nothing Then Return
        ApplyCourseFilter()
        AdminCoursesGrid.ItemsSource = PagedView(_courses, _coursesPage)
        RenderPageNumbers(CoursesPageNumbers, _coursesPage, TotalPages(_courses), AddressOf NavigateCourses)
    End Sub

    Private Sub NavigateCourses(p As Integer)
        _coursesPage = p
        AdminCoursesGrid.ItemsSource = PagedView(_courses, _coursesPage)
        RenderPageNumbers(CoursesPageNumbers, _coursesPage, TotalPages(_courses), AddressOf NavigateCourses)
    End Sub

    Private Sub CoursesPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If _coursesPage > 1 Then NavigateCourses(_coursesPage - 1)
    End Sub
    Private Sub CoursesNextPage_Click(sender As Object, e As RoutedEventArgs)
        If _coursesPage < TotalPages(_courses) Then NavigateCourses(_coursesPage + 1)
    End Sub
    Private Sub CourseSearch_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        RefreshCoursesGrid()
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

    ' ===================== Facilities =====================
    Private Sub LoadFacilities()
        Try
            _facilities = Query("SELECT facility_id AS ID, name AS Facility, type AS Type, capacity AS Capacity, location AS Location, IF(is_active = 1, 'Active', 'Inactive') AS Status FROM facilities ORDER BY name")
            _facilitiesPage = 1
            RefreshFacilitiesGrid()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub ApplyFacilityFilter()
        If _facilities Is Nothing Then Return
        Dim term = FacilitySearchBox.Text.Trim().Replace("'", "''")
        If term = String.Empty Then
            _facilities.DefaultView.RowFilter = String.Empty
        Else
            _facilities.DefaultView.RowFilter = String.Format("Facility LIKE '%{0}%' OR Type LIKE '%{0}%' OR Location LIKE '%{0}%'", term)
        End If
        _facilitiesPage = 1
    End Sub

    Private Sub RefreshFacilitiesGrid()
        If _facilities Is Nothing Then Return
        ApplyFacilityFilter()
        AdminFacilitiesGrid.ItemsSource = PagedView(_facilities, _facilitiesPage)
        RenderPageNumbers(FacilitiesPageNumbers, _facilitiesPage, TotalPages(_facilities), AddressOf NavigateFacilities)
    End Sub

    Private Sub NavigateFacilities(p As Integer)
        _facilitiesPage = p
        AdminFacilitiesGrid.ItemsSource = PagedView(_facilities, _facilitiesPage)
        RenderPageNumbers(FacilitiesPageNumbers, _facilitiesPage, TotalPages(_facilities), AddressOf NavigateFacilities)
    End Sub

    Private Sub FacilitiesPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If _facilitiesPage > 1 Then NavigateFacilities(_facilitiesPage - 1)
    End Sub
    Private Sub FacilitiesNextPage_Click(sender As Object, e As RoutedEventArgs)
        If _facilitiesPage < TotalPages(_facilities) Then NavigateFacilities(_facilitiesPage + 1)
    End Sub
    Private Sub FacilitySearch_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        RefreshFacilitiesGrid()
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

    ' ===================== Bookings =====================
    Private Sub LoadBookings()
        Try
            _bookings = Query("SELECT r.reservation_id AS ID, f.name AS Facility, u.full_name AS User, r.reservation_date AS Date, CONCAT(r.start_time, ' - ', r.end_time) AS 'Time', r.purpose AS Purpose, r.status AS Status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id INNER JOIN users u ON u.user_id = r.user_id ORDER BY r.created_at DESC")
            _bookingsPage = 1
            RefreshBookingsGrid()
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub ApplyBookingFilter()
        If _bookings Is Nothing Then Return
        Dim term = BookingSearchBox.Text.Trim().Replace("'", "''")
        Dim filters As New List(Of String)()
        If term <> String.Empty Then filters.Add(String.Format("Facility LIKE '%{0}%' OR User LIKE '%{0}%' OR Purpose LIKE '%{0}%'", term))
        Dim statusItem = TryCast(BookingStatusFilter.SelectedItem, Controls.ComboBoxItem)
        If statusItem IsNot Nothing AndAlso statusItem.Content.ToString() <> "All Status" Then filters.Add("Status = '" & statusItem.Content.ToString() & "'")
        _bookings.DefaultView.RowFilter = String.Join(" AND ", filters)
        _bookingsPage = 1
    End Sub

    Private Sub RefreshBookingsGrid()
        If _bookings Is Nothing Then Return
        ApplyBookingFilter()
        AdminBookingsGrid.ItemsSource = PagedView(_bookings, _bookingsPage)
        RenderPageNumbers(BookingsPageNumbers, _bookingsPage, TotalPages(_bookings), AddressOf NavigateBookings)
    End Sub

    Private Sub NavigateBookings(p As Integer)
        _bookingsPage = p
        AdminBookingsGrid.ItemsSource = PagedView(_bookings, _bookingsPage)
        RenderPageNumbers(BookingsPageNumbers, _bookingsPage, TotalPages(_bookings), AddressOf NavigateBookings)
    End Sub

    Private Sub BookingsPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If _bookingsPage > 1 Then NavigateBookings(_bookingsPage - 1)
    End Sub
    Private Sub BookingsNextPage_Click(sender As Object, e As RoutedEventArgs)
        If _bookingsPage < TotalPages(_bookings) Then NavigateBookings(_bookingsPage + 1)
    End Sub
    Private Sub BookingSearch_TextChanged(sender As Object, e As Controls.TextChangedEventArgs)
        RefreshBookingsGrid()
    End Sub
    Private Sub BookingFilter_Changed(sender As Object, e As Controls.SelectionChangedEventArgs)
        RefreshBookingsGrid()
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

    ' ===================== Reports =====================
    Private Sub LoadReports()
        ShowReportTab(_activeReport)
    End Sub

    Private Sub ShowReportTab(kind As String)
        _activeReport = kind
        SetReportTabStyles()
        Dim rangeClause As String = ReportRangeClause()
        Try
            Select Case kind
                Case "user"
                    ReportTitleText.Text = "User Registration Reports"
                    Dim r = Query("SELECT COUNT(*) AS total, SUM(roles.role_name = 'student') AS students, SUM(roles.role_name = 'instructor') AS teachers, SUM(roles.role_name = 'admin') AS admins FROM users INNER JOIN roles ON roles.role_id = users.role_id WHERE 1=1 " & rangeClause.Replace("{col}", "users.created_at")).Rows(0)
                    ReportText.Text = String.Format("Total Users: {0}{1}Students: {2}{1}Instructors: {3}{1}Administrators: {4}", r("total"), Environment.NewLine, Nz(r("students")), Nz(r("teachers")), Nz(r("admins")))
                Case "course"
                    ReportTitleText.Text = "Course Enrollment Reports"
                    Dim r = Query("SELECT COUNT(*) AS total, (SELECT COUNT(*) FROM course_members) AS enrollments FROM courses WHERE 1=1 " & rangeClause.Replace("{col}", "courses.created_at")).Rows(0)
                    Dim top = Query("SELECT c.course_code AS Code, c.course_name AS Title, COUNT(cm.member_id) AS Students FROM courses c LEFT JOIN course_members cm ON cm.course_id = c.course_id GROUP BY c.course_id ORDER BY Students DESC LIMIT 5")
                    Dim sb As New Text.StringBuilder()
                    sb.AppendLine(String.Format("Total Courses: {0}", r("total")))
                    sb.AppendLine(String.Format("Total Enrollments: {0}", r("enrollments")))
                    sb.AppendLine()
                    sb.AppendLine("Top classes by enrollment:")
                    For Each row As DataRow In top.Rows
                        sb.AppendLine(String.Format("  {0} - {1}: {2} students", row("Code"), row("Title"), row("Students")))
                    Next
                    ReportText.Text = sb.ToString()
                Case "facility"
                    ReportTitleText.Text = "Facility Usage Reports"
                    Dim r = Query("SELECT COUNT(*) AS total FROM facilities WHERE is_active = 1").Rows(0)
                    Dim usage = Query("SELECT f.name AS Facility, COUNT(r.reservation_id) AS Bookings FROM facilities f LEFT JOIN reservations r ON r.facility_id = f.facility_id " & If(rangeClause.Length > 0, "AND 1=1 " & rangeClause.Replace("{col}", "r.created_at"), "") & " GROUP BY f.facility_id ORDER BY Bookings DESC")
                    Dim sb As New Text.StringBuilder()
                    sb.AppendLine(String.Format("Active Facilities: {0}", r("total")))
                    sb.AppendLine()
                    sb.AppendLine("Usage by facility:")
                    For Each row As DataRow In usage.Rows
                        sb.AppendLine(String.Format("  {0}: {1} bookings", row("Facility"), row("Bookings")))
                    Next
                    ReportText.Text = sb.ToString()
                Case "booking"
                    ReportTitleText.Text = "Booking Summary Reports"
                    Dim r = Query("SELECT COUNT(*) AS total, SUM(status = 'pending') AS pending, SUM(status = 'approved') AS approved, SUM(status = 'declined') AS declined FROM reservations WHERE 1=1 " & rangeClause.Replace("{col}", "reservations.created_at")).Rows(0)
                    ReportText.Text = String.Format("Total Bookings: {0}{1}Pending: {2}{1}Approved: {3}{1}Declined: {4}", r("total"), Environment.NewLine, Nz(r("pending")), Nz(r("approved")), Nz(r("declined")))
            End Select
        Catch ex As Exception
            ReportText.Text = ex.Message
        End Try
    End Sub

    Private Function Nz(value As Object) As String
        Return If(IsDBNull(value), "0", value.ToString())
    End Function

    Private Function ReportRangeClause() As String
        Dim item = TryCast(ReportRangeCombo.SelectedItem, Controls.ComboBoxItem)
        If item Is Nothing Then Return String.Empty
        Select Case item.Content.ToString()
            Case "Last 7 days"
                Return "AND {col} >= DATE_SUB(NOW(), INTERVAL 7 DAY)"
            Case "Last 30 days"
                Return "AND {col} >= DATE_SUB(NOW(), INTERVAL 30 DAY)"
            Case "This academic year"
                Return "AND YEAR({col}) = YEAR(NOW())"
            Case Else
                Return String.Empty
        End Select
    End Function

    Private Sub SetReportTabStyles()
        Dim tabs As Button() = {ReportTabUser, ReportTabCourse, ReportTabFacility, ReportTabBooking}
        For Each t In tabs
            t.Style = CType(FindResource(If(t.Tag.ToString() = _activeReport, "TabButtonActive", "TabButton")), Style)
        Next
    End Sub

    Private Sub ReportTab_Click(sender As Object, e As RoutedEventArgs)
        Dim b = TryCast(sender, Button)
        If b IsNot Nothing Then ShowReportTab(b.Tag.ToString())
    End Sub
    Private Sub ReportList_Click(sender As Object, e As RoutedEventArgs)
        Dim b = TryCast(sender, Button)
        If b IsNot Nothing Then ShowReportTab(b.Tag.ToString())
    End Sub
    Private Sub GenerateReport_Click(sender As Object, e As RoutedEventArgs)
        ShowReportTab(_activeReport)
        StatusText.Text = "Report generated."
    End Sub

    ' ===================== Settings =====================
    Private Sub ShowSettingsTab(tab As String)
        Dim tabs As Button() = {SettingsTabGeneral, SettingsTabSecurity, SettingsTabNotifications, SettingsTabBackup}
        For Each t In tabs
            t.Style = CType(FindResource(If(t.Tag.ToString() = tab, "TabButtonActive", "TabButton")), Style)
        Next
        Select Case tab
            Case "general"
                SettingsTitleText.Text = "General Settings"
                SettingsGeneralPanel.Visibility = Visibility.Visible
                SettingsStubText.Visibility = Visibility.Collapsed
            Case Else
                SettingsTitleText.Text = Char.ToUpper(tab(0)) & tab.Substring(1) & " Settings"
                SettingsGeneralPanel.Visibility = Visibility.Collapsed
                SettingsStubText.Visibility = Visibility.Visible
                SettingsStubText.Text = "The " & tab & " settings section is not configured yet. Add the corresponding fields and persistence to enable it."
        End Select
    End Sub

    Private Sub SettingsTab_Click(sender As Object, e As RoutedEventArgs)
        Dim b = TryCast(sender, Button)
        If b IsNot Nothing Then ShowSettingsTab(b.Tag.ToString())
    End Sub

    Private Sub SaveSettings_Click(sender As Object, e As RoutedEventArgs)
        StatusText.Text = "Settings saved for this session. Add a settings table to persist them in the database."
    End Sub

    Private Sub CancelSettings_Click(sender As Object, e As RoutedEventArgs)
        ShowSettingsTab("general")
        StatusText.Text = String.Empty
    End Sub

    ' ===================== Navigation =====================
    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        ShowPage("dashboard")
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
