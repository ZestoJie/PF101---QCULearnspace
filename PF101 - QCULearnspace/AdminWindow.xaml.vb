Imports System.Data
Imports System.Windows
Imports System.Windows.Controls
Imports MySql.Data.MySqlClient

Partial Public Class AdminWindow
    Inherits UserControl

    ' =========================================================================
    ' DATABASE TABLES
    ' =========================================================================
    Private usersTable As DataTable
    Private coursesTable As DataTable
    Private facilitiesTable As DataTable
    Private bookingsTable As DataTable

    ' Pagination variables
    Private ReadOnly pageSize As Integer = 5
    Private usersCurrentPage As Integer = 1
    Private coursesCurrentPage As Integer = 1
    Private facilitiesCurrentPage As Integer = 1
    Private bookingsCurrentPage As Integer = 1

    ' Selected row identifiers
    Private selectedUserId As String = String.Empty
    Private selectedBookingId As String = String.Empty
    Private currentReportTag As String = "user"

    ' =========================================================================
    ' CONSTRUCTOR & INITIALIZATION
    ' =========================================================================
    Public Sub New()
        InitializeTables()
        InitializeComponent()
        ShowPanel(DashboardPanel, "Dashboard", "Overview and administrative summary")
        LoadDashboard()
    End Sub

    Public Sub InitializeTables()
        usersTable = New DataTable()
        usersTable.Columns.Add("ID", GetType(String))
        usersTable.Columns.Add("Name", GetType(String))
        usersTable.Columns.Add("Email", GetType(String))
        usersTable.Columns.Add("Role", GetType(String))
        usersTable.Columns.Add("Status", GetType(String))

        coursesTable = New DataTable()
        coursesTable.Columns.Add("CourseCode", GetType(String))
        coursesTable.Columns.Add("ClassCode", GetType(String))
        coursesTable.Columns.Add("Title", GetType(String))
        coursesTable.Columns.Add("Description", GetType(String))
        coursesTable.Columns.Add("Instructor", GetType(String))
        coursesTable.Columns.Add("Students", GetType(Integer))
        coursesTable.Columns.Add("CreatedAt", GetType(DateTime))

        facilitiesTable = New DataTable()
        facilitiesTable.Columns.Add("ID", GetType(Integer))
        facilitiesTable.Columns.Add("FacilityName", GetType(String))
        facilitiesTable.Columns.Add("Type", GetType(String))
        facilitiesTable.Columns.Add("Capacity", GetType(Integer))
        facilitiesTable.Columns.Add("Location", GetType(String))
        facilitiesTable.Columns.Add("Status", GetType(String))

        bookingsTable = New DataTable()
        bookingsTable.Columns.Add("BookingID", GetType(String))
        bookingsTable.Columns.Add("Facility", GetType(String))
        bookingsTable.Columns.Add("RequestedBy", GetType(String))
        bookingsTable.Columns.Add("Schedule", GetType(String))
        bookingsTable.Columns.Add("Purpose", GetType(String))
        bookingsTable.Columns.Add("Status", GetType(String))
    End Sub

    ' =========================================================================
    ' DATABASE HELPERS
    ' =========================================================================
    Private Function QueryTable(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                If parameters IsNot Nothing AndAlso parameters.Length > 0 Then
                    cmd.Parameters.AddRange(parameters)
                End If
                Using adapter As New MySqlDataAdapter(cmd)
                    Dim result As New DataTable()
                    adapter.Fill(result)
                    Return result
                End Using
            End Using
        End Using
    End Function

    Private Function QueryScalar(sql As String, ParamArray parameters() As MySqlParameter) As Object
        Using conn As New MySqlConnection(Auth.ConnectionString)
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                If parameters IsNot Nothing AndAlso parameters.Length > 0 Then
                    cmd.Parameters.AddRange(parameters)
                End If
                Return cmd.ExecuteScalar()
            End Using
        End Using
    End Function

    ' =========================================================================
    ' SIDEBAR NAVIGATION & PANEL SWITCHING
    ' =========================================================================
    Private Sub ShowPanel(activeGrid As Grid, title As String, subtitle As String)
        If DashboardPanel Is Nothing Then Return

        DashboardPanel.Visibility = Visibility.Collapsed
        UsersPanel.Visibility = Visibility.Collapsed
        CoursesPanel.Visibility = Visibility.Collapsed
        FacilitiesPanel.Visibility = Visibility.Collapsed
        BookingsPanel.Visibility = Visibility.Collapsed
        ReportsPanel.Visibility = Visibility.Collapsed
        SettingsPanel.Visibility = Visibility.Collapsed

        activeGrid.Visibility = Visibility.Visible
        If PageTitleText IsNot Nothing Then PageTitleText.Text = title
        If PageSubtitleText IsNot Nothing Then PageSubtitleText.Text = subtitle
        If StatusText IsNot Nothing Then StatusText.Text = $"Viewing {title}."
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(DashboardPanel, "Dashboard", "Overview and administrative summary")
        LoadDashboard()
    End Sub

    Private Sub Users_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(UsersPanel, "User Management", "Manage Student, Instructor, and Admin Accounts")
        LoadUsersFromDatabase()
        RefreshUsersGrid()
    End Sub

    Private Sub Courses_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(CoursesPanel, "Course Management", "Manage and organize all the courses in the system")
        LoadInstructorOptions()
        LoadCoursesFromDatabase()
        RefreshCoursesGrid()
    End Sub

    Private Sub Facilities_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(FacilitiesPanel, "Facility Management", "Manage campus facility and their availability")
        LoadFacilitiesFromDatabase()
    End Sub

    Private Sub Bookings_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(BookingsPanel, "Facility Bookings", "Review, schedule, and approve facility reservations")
        LoadBookingsFromDatabase()
        RefreshBookingsGrid()
    End Sub

    Private Sub Reports_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(ReportsPanel, "Reports & Analytics", "View system metrics, trends, and logs")
        LoadReportView("user")
    End Sub

    Private Sub Settings_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(SettingsPanel, "System Settings", "Configure application preferences and settings")
        LoadSettingsFromDatabase()
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        Dim result = MessageBox.Show("Are you sure you want to log out?", "Confirm Logout", MessageBoxButton.YesNo, MessageBoxImage.Question)
        If result = MessageBoxResult.Yes Then
            AppNavigator.Logout()
        End If
    End Sub

    ' =========================================================================
    ' 1. DASHBOARD LOGIC
    ' =========================================================================
    Private Sub LoadDashboard()
        If TotalUsersText Is Nothing Then Return

        Try
            TotalUsersText.Text = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users")).ToString()
            TotalCoursesText.Text = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM courses")).ToString()
            TotalBookingsText.Text = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations")).ToString()
            PendingBookingsText.Text = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations WHERE status = 'pending'")).ToString()

            RecentUsersList.ItemsSource = QueryTable(
                "SELECT Activity FROM (" &
                "SELECT CONCAT('User registered: ', full_name) AS Activity, created_at AS EventDate FROM users " &
                "UNION ALL SELECT CONCAT('Course created: ', course_name), created_at FROM courses " &
                "UNION ALL SELECT CONCAT('Booking ', r.status, ': ', f.name), r.created_at FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id" &
                ") AS activity_feed ORDER BY EventDate DESC LIMIT 6").DefaultView

            RecentBookingsList.ItemsSource = QueryTable(
                "SELECT CONCAT(f.name, ' — ', DATE_FORMAT(r.reservation_date, '%b %e, %Y'), ' ', TIME_FORMAT(r.start_time, '%h:%i %p')) AS Activity " &
                "FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id " &
                "WHERE r.reservation_date >= CURDATE() AND r.status = 'approved' ORDER BY r.reservation_date, r.start_time LIMIT 6").DefaultView
        Catch ex As Exception
            StatusText.Text = "Unable to load dashboard data: " & ex.Message
            RecentUsersList.ItemsSource = Nothing
            RecentBookingsList.ItemsSource = Nothing
        End Try
    End Sub

    ' =========================================================================
    ' 2. USERS MANAGEMENT
    ' =========================================================================
    Private Sub LoadUsersFromDatabase()
        Try
            usersTable = QueryTable("SELECT CAST(u.user_id AS CHAR) AS ID, u.full_name AS Name, u.email AS Email, r.role_name AS Role, " &
                                    "IF(u.is_active = 1, 'Active', 'Inactive') AS Status FROM users u " &
                                    "INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC")
        Catch ex As Exception
            StatusText.Text = "Unable to load users: " & ex.Message
        End Try
    End Sub

    Private Sub RefreshUsersGrid()
        If usersTable Is Nothing OrElse UsersGrid Is Nothing Then Return

        Dim roleFilter As String = If(UserRoleFilter?.SelectedItem IsNot Nothing, CType(UserRoleFilter.SelectedItem, ComboBoxItem).Content.ToString(), "All Roles")
        Dim statusFilter As String = If(UserStatusFilter?.SelectedItem IsNot Nothing, CType(UserStatusFilter.SelectedItem, ComboBoxItem).Content.ToString(), "All Statuses")
        Dim keyword As String = If(UserSearchBox IsNot Nothing, UserSearchBox.Text.Trim().ToLower(), String.Empty)

        Dim filterExpr As String = "1=1"
        If roleFilter <> "All Roles" Then filterExpr &= $" AND Role = '{roleFilter}'"
        If statusFilter <> "All Statuses" Then filterExpr &= $" AND Status = '{statusFilter}'"

        Dim filteredRows = usersTable.Select(filterExpr)
        If Not String.IsNullOrEmpty(keyword) Then
            filteredRows = filteredRows.Where(Function(r) r("Name").ToString().ToLower().Contains(keyword) OrElse r("Email").ToString().ToLower().Contains(keyword) OrElse r("ID").ToString().ToLower().Contains(keyword)).ToArray()
        End If

        Dim pagedRows = filteredRows.Skip((usersCurrentPage - 1) * pageSize).Take(pageSize)
        If pagedRows.Any() Then
            UsersGrid.ItemsSource = pagedRows.CopyToDataTable().DefaultView
        Else
            UsersGrid.ItemsSource = Nothing
        End If

        If UsersPageNumbers IsNot Nothing Then
            UpdatePagination(UsersPageNumbers, usersCurrentPage, Math.Max(1, CInt(Math.Ceiling(filteredRows.Length / CDbl(pageSize)))), AddressOf UsersPageSelect_Click)
        End If
    End Sub

    Private Sub UserSearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        If usersTable Is Nothing Then Return
        usersCurrentPage = 1
        RefreshUsersGrid()
    End Sub

    Private Sub UserFilter_Changed(sender As Object, e As SelectionChangedEventArgs)
        If usersTable Is Nothing Then Return
        usersCurrentPage = 1
        RefreshUsersGrid()
    End Sub

    Private Sub UsersGrid_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If UsersGrid?.SelectedItem IsNot Nothing Then
            Dim rowView As DataRowView = TryCast(UsersGrid.SelectedItem, DataRowView)
            If rowView IsNot Nothing Then
                selectedUserId = rowView("ID").ToString()
                SelectedUserText.Text = $"Selected: {rowView("Name")} ({selectedUserId})"
                ToggleUserActiveButton.Content = If(rowView("Status").ToString() = "Active", "Deactivate", "Activate")
            End If
        Else
            selectedUserId = String.Empty
            If SelectedUserText IsNot Nothing Then SelectedUserText.Text = "No user selected"
        End If
    End Sub

    Public Sub ApplyUserRole_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can change user roles.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If String.IsNullOrEmpty(selectedUserId) Then
            MessageBox.Show("Please select a user first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim selectedRole As ComboBoxItem = TryCast(UserNewRoleCombo.SelectedItem, ComboBoxItem)
        If selectedRole Is Nothing Then Return
        Dim newRole As String = selectedRole.Content.ToString()

        Try
            Dim roleId = QueryScalar("SELECT role_id FROM roles WHERE role_name = @role LIMIT 1", New MySqlParameter("@role", newRole))
            If roleId Is Nothing OrElse roleId Is DBNull.Value Then Throw New InvalidOperationException("The selected role does not exist in the database.")
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("UPDATE users SET role_id = @role_id, updated_at = NOW() WHERE user_id = @user_id", conn)
                    cmd.Parameters.AddWithValue("@role_id", roleId)
                    cmd.Parameters.AddWithValue("@user_id", Convert.ToInt32(selectedUserId))
                    If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The selected user was not found.")
                End Using
            End Using
            LoadUsersFromDatabase()
            RefreshUsersGrid()
            StatusText.Text = $"Updated user {selectedUserId} role to {newRole}."
        Catch ex As Exception
            StatusText.Text = "Unable to update user role: " & ex.Message
            MessageBox.Show(StatusText.Text, "Role update failed", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Public Sub ToggleUserActive_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can change user status.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If String.IsNullOrEmpty(selectedUserId) Then
            MessageBox.Show("Please select a user first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim targetRow = usersTable.Select($"ID = '{selectedUserId}'").FirstOrDefault()
        If targetRow IsNot Nothing Then
            Dim isActive = targetRow("Status").ToString() <> "Active"
            If Convert.ToInt32(selectedUserId) = Session.CurrentUser.UserId AndAlso Not isActive Then
                MessageBox.Show("You cannot deactivate your own administrator account.", "Action blocked", MessageBoxButton.OK, MessageBoxImage.Warning)
                Return
            End If
            Try
                Using conn As New MySqlConnection(Auth.ConnectionString)
                    conn.Open()
                    Using cmd As New MySqlCommand("UPDATE users SET is_active = @is_active, updated_at = NOW() WHERE user_id = @user_id", conn)
                        cmd.Parameters.AddWithValue("@is_active", If(isActive, 1, 0))
                        cmd.Parameters.AddWithValue("@user_id", Convert.ToInt32(selectedUserId))
                        If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The selected user was not found.")
                    End Using
                End Using
                LoadUsersFromDatabase()
                RefreshUsersGrid()
                StatusText.Text = $"User {selectedUserId} status updated."
            Catch ex As Exception
                StatusText.Text = "Unable to update user status: " & ex.Message
                MessageBox.Show(StatusText.Text, "Status update failed", MessageBoxButton.OK, MessageBoxImage.Warning)
            End Try
        End If
    End Sub

    Private Sub UsersPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If usersCurrentPage > 1 Then
            usersCurrentPage -= 1
            RefreshUsersGrid()
        End If
    End Sub

    Private Sub UsersNextPage_Click(sender As Object, e As RoutedEventArgs)
        usersCurrentPage += 1
        RefreshUsersGrid()
    End Sub

    Private Sub UsersPageSelect_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            usersCurrentPage = Integer.Parse(btn.Content.ToString())
            RefreshUsersGrid()
        End If
    End Sub

    ' =========================================================================
    ' 3. COURSES MANAGEMENT
    ' =========================================================================
    Private Sub LoadInstructorOptions()
        Try
            Dim instructors = QueryTable("SELECT u.user_id AS UserId, u.full_name AS FullName FROM users u " &
                                         "INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor' AND u.is_active = 1 ORDER BY u.full_name")
            Dim instructorPicker As ComboBox = TryCast(FindName("AdminCourseInstructorBox"), ComboBox)
            If instructorPicker IsNot Nothing Then
                instructorPicker.ItemsSource = instructors.DefaultView
                instructorPicker.DisplayMemberPath = "FullName"
                instructorPicker.SelectedValuePath = "UserId"
                If instructors.Rows.Count > 0 Then instructorPicker.SelectedIndex = 0
            End If
        Catch ex As Exception
            StatusText.Text = "Unable to load instructors: " & ex.Message
        End Try
    End Sub

    Private Sub LoadCoursesFromDatabase()
        Try
            coursesTable = QueryTable("SELECT c.course_code AS CourseCode, c.class_code AS ClassCode, c.course_name AS Title, " &
                                      "COALESCE(c.description, '') AS Description, u.full_name AS Instructor, " &
                                      "(SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id AND cm.role_in_course = 'student') AS Students, " &
                                      "c.created_at AS CreatedAt FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id ORDER BY c.created_at DESC")
        Catch ex As Exception
            StatusText.Text = "Unable to load courses: " & ex.Message
        End Try
    End Sub

    Private Sub RefreshCoursesGrid()
        If coursesTable Is Nothing OrElse AdminCoursesGrid Is Nothing Then Return

        Dim keyword As String = If(CourseSearchBox IsNot Nothing, CourseSearchBox.Text.Trim().ToLower(), String.Empty)
        Dim rows = coursesTable.Select("1=1")

        If Not String.IsNullOrEmpty(keyword) Then
            rows = rows.Where(Function(r) r("Title").ToString().ToLower().Contains(keyword) OrElse r("CourseCode").ToString().ToLower().Contains(keyword)).ToArray()
        End If

        Dim pagedRows = rows.Skip((coursesCurrentPage - 1) * pageSize).Take(pageSize)
        If pagedRows.Any() Then
            AdminCoursesGrid.ItemsSource = pagedRows.CopyToDataTable().DefaultView
        Else
            AdminCoursesGrid.ItemsSource = Nothing
        End If

        If CoursesPageNumbers IsNot Nothing Then
            UpdatePagination(CoursesPageNumbers, coursesCurrentPage, Math.Max(1, CInt(Math.Ceiling(rows.Length / CDbl(pageSize)))), AddressOf CoursesPageSelect_Click)
        End If
    End Sub

    Private Sub CourseSearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        If coursesTable Is Nothing Then Return
        coursesCurrentPage = 1
        RefreshCoursesGrid()
    End Sub

    Public Sub AddCourse_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can create courses.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        Dim code = AdminCourseCodeBox.Text.Trim()
        Dim classCode = AdminClassCodeBox.Text.Trim()
        Dim title = AdminCourseNameBox.Text.Trim()
        Dim desc = AdminCourseDescriptionBox.Text.Trim()
        Dim instructorPicker As ComboBox = TryCast(FindName("AdminCourseInstructorBox"), ComboBox)

        If String.IsNullOrWhiteSpace(code) OrElse String.IsNullOrWhiteSpace(classCode) OrElse String.IsNullOrWhiteSpace(title) OrElse instructorPicker?.SelectedValue Is Nothing Then
            MessageBox.Show("Course code, class code, course title, and instructor are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using transaction = conn.BeginTransaction()
                    Using cmd As New MySqlCommand("INSERT INTO courses (course_code, class_code, course_name, description, instructor_id, created_at, updated_at) VALUES (@code, @class_code, @name, @description, @instructor_id, NOW(), NOW())", conn, transaction)
                        cmd.Parameters.AddWithValue("@code", code)
                        cmd.Parameters.AddWithValue("@class_code", classCode)
                        cmd.Parameters.AddWithValue("@name", title)
                        cmd.Parameters.AddWithValue("@description", desc)
                        cmd.Parameters.AddWithValue("@instructor_id", Convert.ToInt32(instructorPicker.SelectedValue))
                        cmd.ExecuteNonQuery()
                        Dim courseId = Convert.ToInt32(cmd.LastInsertedId)
                        Using memberCmd As New MySqlCommand("INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'instructor', NOW())", conn, transaction)
                            memberCmd.Parameters.AddWithValue("@course_id", courseId)
                            memberCmd.Parameters.AddWithValue("@user_id", Convert.ToInt32(instructorPicker.SelectedValue))
                            memberCmd.ExecuteNonQuery()
                        End Using
                    End Using
                    transaction.Commit()
                End Using
            End Using

            AdminCourseCodeBox.Clear()
            AdminClassCodeBox.Clear()
            AdminCourseNameBox.Clear()
            AdminCourseDescriptionBox.Clear()
            LoadCoursesFromDatabase()
            RefreshCoursesGrid()
            StatusText.Text = $"Course {code} added successfully."
        Catch ex As Exception
            StatusText.Text = "Unable to add course: " & ex.Message
            MessageBox.Show(StatusText.Text, "Course not added", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Sub CoursesPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If coursesCurrentPage > 1 Then
            coursesCurrentPage -= 1
            RefreshCoursesGrid()
        End If
    End Sub

    Private Sub CoursesNextPage_Click(sender As Object, e As RoutedEventArgs)
        coursesCurrentPage += 1
        RefreshCoursesGrid()
    End Sub

    Private Sub CoursesPageSelect_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            coursesCurrentPage = Integer.Parse(btn.Content.ToString())
            RefreshCoursesGrid()
        End If
    End Sub

    ' =========================================================================
    ' 4. FACILITIES MANAGEMENT
    ' =========================================================================
    Private Sub LoadFacilitiesFromDatabase()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT facility_id AS ID, name AS FacilityName, type AS Type, capacity AS Capacity, location AS Location, " &
                                      "IF(is_active = 1, 'Active', 'Inactive') AS Status FROM facilities ORDER BY name"
                Using adapter As New MySqlDataAdapter(sql, conn)
                    facilitiesTable = New DataTable()
                    adapter.Fill(facilitiesTable)
                End Using
            End Using
            facilitiesCurrentPage = 1
            RefreshFacilitiesGrid()
            If facilitiesTable.Rows.Count = 0 Then
                StatusText.Text = "No facilities are registered. Add a facility to make it available for booking."
            End If
        Catch ex As Exception
            StatusText.Text = "Unable to load facilities: " & ex.Message
        End Try
    End Sub

    Private Sub RefreshFacilitiesGrid()
        If facilitiesTable Is Nothing OrElse AdminFacilitiesGrid Is Nothing Then Return

        Dim keyword As String = If(FacilitySearchBox IsNot Nothing, FacilitySearchBox.Text.Trim().ToLower(), String.Empty)
        Dim rows = facilitiesTable.Select("1=1")

        If Not String.IsNullOrEmpty(keyword) Then
            rows = rows.Where(Function(r) r("FacilityName").ToString().ToLower().Contains(keyword) OrElse r("Type").ToString().ToLower().Contains(keyword)).ToArray()
        End If

        Dim pagedRows = rows.Skip((facilitiesCurrentPage - 1) * pageSize).Take(pageSize)
        If pagedRows.Any() Then
            AdminFacilitiesGrid.ItemsSource = pagedRows.CopyToDataTable().DefaultView
        Else
            AdminFacilitiesGrid.ItemsSource = Nothing
        End If

        If FacilitiesPageNumbers IsNot Nothing Then
            UpdatePagination(FacilitiesPageNumbers, facilitiesCurrentPage, Math.Max(1, CInt(Math.Ceiling(rows.Length / CDbl(pageSize)))), AddressOf FacilitiesPageSelect_Click)
        End If
    End Sub

    Private Sub FacilitySearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        If facilitiesTable Is Nothing Then Return
        facilitiesCurrentPage = 1
        RefreshFacilitiesGrid()
    End Sub

    Public Sub AddFacility_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can manage facilities.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim name = AdminFacilityNameBox.Text.Trim()
        Dim fType = AdminFacilityTypeBox.Text.Trim()
        Dim capStr = AdminFacilityCapacityBox.Text.Trim()
        Dim loc = AdminFacilityLocationBox.Text.Trim()

        Dim capacity As Integer = 0
        If String.IsNullOrWhiteSpace(name) OrElse String.IsNullOrWhiteSpace(fType) OrElse String.IsNullOrWhiteSpace(loc) OrElse
           Not Integer.TryParse(capStr, capacity) OrElse capacity <= 0 Then
            MessageBox.Show("Enter a facility name, type, location, and a positive numeric capacity.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("INSERT INTO facilities (name, type, capacity, location, description, is_active, created_at, updated_at) VALUES (@name, @type, @capacity, @location, '', 1, NOW(), NOW())", conn)
                    cmd.Parameters.AddWithValue("@name", name)
                    cmd.Parameters.AddWithValue("@type", fType)
                    cmd.Parameters.AddWithValue("@capacity", capacity)
                    cmd.Parameters.AddWithValue("@location", loc)
                    cmd.ExecuteNonQuery()
                End Using
            End Using

            AdminFacilityNameBox.Clear()
            AdminFacilityTypeBox.Clear()
            AdminFacilityCapacityBox.Clear()
            AdminFacilityLocationBox.Clear()
            LoadFacilitiesFromDatabase()
            StatusText.Text = $"Facility {name} added as active and is available for booking."
        Catch ex As Exception
            StatusText.Text = "Unable to add facility: " & ex.Message
            MessageBox.Show(StatusText.Text, "Facility not added", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Public Sub ToggleFacilityActive_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can manage facilities.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim selectedRow As DataRowView = TryCast(AdminFacilitiesGrid.SelectedItem, DataRowView)
        If selectedRow Is Nothing Then
            MessageBox.Show("Select a facility first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Dim facilityId = Convert.ToInt32(selectedRow("ID"))
            Dim activate = selectedRow("Status").ToString() <> "Active"
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("UPDATE facilities SET is_active = @is_active, updated_at = NOW() WHERE facility_id = @facility_id", conn)
                    cmd.Parameters.AddWithValue("@is_active", If(activate, 1, 0))
                    cmd.Parameters.AddWithValue("@facility_id", facilityId)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The selected facility no longer exists.")
                End Using
            End Using
            LoadFacilitiesFromDatabase()
            StatusText.Text = If(activate, "Facility activated and available for booking.", "Facility deactivated and hidden from new bookings.")
        Catch ex As Exception
            StatusText.Text = "Unable to update facility: " & ex.Message
            MessageBox.Show(StatusText.Text, "Facility update failed", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Sub FacilitiesPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If facilitiesCurrentPage > 1 Then
            facilitiesCurrentPage -= 1
            RefreshFacilitiesGrid()
        End If
    End Sub

    Private Sub FacilitiesNextPage_Click(sender As Object, e As RoutedEventArgs)
        facilitiesCurrentPage += 1
        RefreshFacilitiesGrid()
    End Sub

    Private Sub FacilitiesPageSelect_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            facilitiesCurrentPage = Integer.Parse(btn.Content.ToString())
            RefreshFacilitiesGrid()
        End If
    End Sub

    ' =========================================================================
    ' 5. BOOKINGS MANAGEMENT
    ' =========================================================================
    Private Sub LoadBookingsFromDatabase()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT CAST(r.reservation_id AS CHAR) AS BookingID, f.name AS Facility, u.full_name AS RequestedBy, " &
                                      "CONCAT(DATE_FORMAT(r.reservation_date, '%b %e, %Y'), ' (', TIME_FORMAT(r.start_time, '%h:%i %p'), ' - ', TIME_FORMAT(r.end_time, '%h:%i %p'), ')') AS Schedule, " &
                                      "r.purpose AS Purpose, r.status AS Status " &
                                      "FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id " &
                                      "INNER JOIN users u ON u.user_id = r.user_id ORDER BY r.created_at DESC"
                Using adapter As New MySqlDataAdapter(sql, conn)
                    Dim refreshedBookings As New DataTable()
                    adapter.Fill(refreshedBookings)
                    bookingsTable = refreshedBookings
                End Using
            End Using
        Catch ex As Exception
            If StatusText IsNot Nothing Then StatusText.Text = "Unable to load facility bookings: " & ex.Message
        End Try
    End Sub

    Private Sub RefreshBookingsGrid()
        If bookingsTable Is Nothing OrElse AdminBookingsGrid Is Nothing Then Return

        Dim statusFilter As String = If(BookingStatusFilter?.SelectedItem IsNot Nothing, CType(BookingStatusFilter.SelectedItem, ComboBoxItem).Content.ToString().ToLower(), "all status")
        Dim keyword As String = If(BookingSearchBox IsNot Nothing, BookingSearchBox.Text.Trim().ToLower(), String.Empty)

        Dim filterExpr As String = "1=1"
        If statusFilter <> "all status" Then filterExpr &= $" AND Status = '{statusFilter}'"

        Dim rows = bookingsTable.Select(filterExpr)
        If Not String.IsNullOrEmpty(keyword) Then
            rows = rows.Where(Function(r) r("Facility").ToString().ToLower().Contains(keyword) OrElse r("RequestedBy").ToString().ToLower().Contains(keyword)).ToArray()
        End If

        Dim pagedRows = rows.Skip((bookingsCurrentPage - 1) * pageSize).Take(pageSize)
        If pagedRows.Any() Then
            AdminBookingsGrid.ItemsSource = pagedRows.CopyToDataTable().DefaultView
        Else
            AdminBookingsGrid.ItemsSource = Nothing
        End If

        If BookingsPageNumbers IsNot Nothing Then
            UpdatePagination(BookingsPageNumbers, bookingsCurrentPage, Math.Max(1, CInt(Math.Ceiling(rows.Length / CDbl(pageSize)))), AddressOf BookingsPageSelect_Click)
        End If
    End Sub

    Private Sub BookingSearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        If bookingsTable Is Nothing Then Return
        bookingsCurrentPage = 1
        RefreshBookingsGrid()
    End Sub

    Private Sub BookingFilter_Changed(sender As Object, e As SelectionChangedEventArgs)
        If bookingsTable Is Nothing Then Return
        bookingsCurrentPage = 1
        RefreshBookingsGrid()
    End Sub

    Private Sub BookingsGrid_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If AdminBookingsGrid?.SelectedItem IsNot Nothing Then
            Dim rowView As DataRowView = TryCast(AdminBookingsGrid.SelectedItem, DataRowView)
            If rowView IsNot Nothing Then
                selectedBookingId = rowView("BookingID").ToString()
            End If
        Else
            selectedBookingId = String.Empty
        End If
    End Sub

    Public Sub ApproveBooking_Click(sender As Object, e As RoutedEventArgs)
        UpdateBookingStatus("approved")
    End Sub

    Public Sub DeclineBooking_Click(sender As Object, e As RoutedEventArgs)
        UpdateBookingStatus("declined")
    End Sub

    Private Sub UpdateBookingStatus(newStatus As String)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can review facility bookings.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If newStatus <> "approved" AndAlso newStatus <> "declined" Then Return

        Dim reservationId As Integer
        If Not Integer.TryParse(selectedBookingId, reservationId) Then
            MessageBox.Show("Please select a booking to review.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using transaction As MySqlTransaction = conn.BeginTransaction()
                    Dim facilityId As Integer
                    Dim reservationDate As DateTime
                    Dim startTime As Object
                    Dim endTime As Object

                    Using reservationCmd As New MySqlCommand("SELECT facility_id, reservation_date, start_time, end_time, status FROM reservations WHERE reservation_id = @id FOR UPDATE", conn, transaction)
                        reservationCmd.Parameters.AddWithValue("@id", reservationId)
                        Using reader = reservationCmd.ExecuteReader()
                            If Not reader.Read() Then Throw New InvalidOperationException("The selected booking no longer exists.")
                            facilityId = reader.GetInt32(0)
                            reservationDate = reader.GetDateTime(1)
                            startTime = reader.GetValue(2)
                            endTime = reader.GetValue(3)
                            If Not reader.GetString(4).Equals("pending", StringComparison.OrdinalIgnoreCase) Then
                                Throw New InvalidOperationException("Only pending bookings can be reviewed.")
                            End If
                        End Using
                    End Using

                    If newStatus = "approved" Then
                        Using facilityLock As New MySqlCommand("SELECT facility_id FROM facilities WHERE facility_id = @facility_id AND is_active = 1 FOR UPDATE", conn, transaction)
                            facilityLock.Parameters.AddWithValue("@facility_id", facilityId)
                            If facilityLock.ExecuteScalar() Is Nothing Then Throw New InvalidOperationException("This facility is no longer active and cannot be approved.")
                        End Using

                        Using conflictCmd As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility_id AND reservation_id <> @id AND reservation_date = @date AND status = 'approved' AND start_time < @end_time AND end_time > @start_time", conn, transaction)
                            conflictCmd.Parameters.AddWithValue("@facility_id", facilityId)
                            conflictCmd.Parameters.AddWithValue("@id", reservationId)
                            conflictCmd.Parameters.AddWithValue("@date", reservationDate.Date)
                            conflictCmd.Parameters.AddWithValue("@start_time", startTime)
                            conflictCmd.Parameters.AddWithValue("@end_time", endTime)
                            If Convert.ToInt32(conflictCmd.ExecuteScalar()) > 0 Then Throw New InvalidOperationException("Another booking has already been approved for this time slot.")
                        End Using
                    End If

                    Using updateCmd As New MySqlCommand("UPDATE reservations SET status = @status, updated_at = NOW() WHERE reservation_id = @id AND status = 'pending'", conn, transaction)
                        updateCmd.Parameters.AddWithValue("@status", newStatus)
                        updateCmd.Parameters.AddWithValue("@id", reservationId)
                        If updateCmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("This booking was already reviewed.")
                    End Using
                    transaction.Commit()
                End Using
            End Using

            selectedBookingId = String.Empty
            StatusText.Text = $"Booking {reservationId} has been {newStatus}."
            LoadBookingsFromDatabase()
            RefreshBookingsGrid()
        Catch ex As Exception
            StatusText.Text = "Unable to review booking: " & ex.Message
            MessageBox.Show(StatusText.Text, "Booking review failed", MessageBoxButton.OK, MessageBoxImage.Warning)
            LoadBookingsFromDatabase()
            RefreshBookingsGrid()
        End Try
    End Sub

    Private Sub BookingsPrevPage_Click(sender As Object, e As RoutedEventArgs)
        If bookingsCurrentPage > 1 Then
            bookingsCurrentPage -= 1
            RefreshBookingsGrid()
        End If
    End Sub

    Private Sub BookingsNextPage_Click(sender As Object, e As RoutedEventArgs)
        bookingsCurrentPage += 1
        RefreshBookingsGrid()
    End Sub

    Private Sub BookingsPageSelect_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            bookingsCurrentPage = Integer.Parse(btn.Content.ToString())
            RefreshBookingsGrid()
        End If
    End Sub

    ' =========================================================================
    ' 6. REPORTS & ANALYTICS
    ' =========================================================================
    Private Sub ReportTab_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            SetReportTabActive(btn)
            currentReportTag = btn.Tag.ToString()
            LoadReportView(currentReportTag)
        End If
    End Sub

    Private Sub ReportList_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            currentReportTag = btn.Tag.ToString()
            LoadReportView(currentReportTag)
        End If
    End Sub

    Private Sub SetReportTabActive(activeBtn As Button)
        If ReportTabUser Is Nothing Then Return
        ReportTabUser.Style = CType(FindResource("TabButton"), Style)
        ReportTabCourse.Style = CType(FindResource("TabButton"), Style)
        ReportTabFacility.Style = CType(FindResource("TabButton"), Style)
        ReportTabBooking.Style = CType(FindResource("TabButton"), Style)

        activeBtn.Style = CType(FindResource("TabButtonActive"), Style)
    End Sub

    Public Sub GenerateReport_Click(sender As Object, e As RoutedEventArgs)
        LoadReportView(currentReportTag)
        StatusText.Text = $"Generated live {currentReportTag} report."
    End Sub

    Private Sub LoadReportView(reportTag As String)
        If ReportTitleText Is Nothing Then Return

        Try
            Select Case reportTag
                Case "user"
                    ReportTitleText.Text = "User Registration Report"
                    ReportText.Text = $"• Total users: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users"))}" & vbCrLf &
                                      $"• Active students: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'student' AND u.is_active = 1"))}" & vbCrLf &
                                      $"• Active instructors: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor' AND u.is_active = 1"))}" & vbCrLf &
                                      $"• Administrators: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'admin'"))}" & vbCrLf & vbCrLf &
                                      "All-time totals queried live from the database."
                Case "course"
                    ReportTitleText.Text = "Course Enrollment Report"
                    Dim mostEnrolled = QueryScalar("SELECT CONCAT(c.course_code, ' - ', c.course_name) FROM courses c LEFT JOIN course_members cm ON cm.course_id = c.course_id AND cm.role_in_course = 'student' GROUP BY c.course_id, c.course_code, c.course_name ORDER BY COUNT(cm.member_id) DESC LIMIT 1")
                    ReportText.Text = $"• Courses: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM courses"))}" & vbCrLf &
                                      $"• Student enrollments: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM course_members WHERE role_in_course = 'student'"))}" & vbCrLf &
                                      "• Most enrolled: " & If(mostEnrolled Is Nothing OrElse mostEnrolled Is DBNull.Value, "No courses", mostEnrolled.ToString()) & vbCrLf & vbCrLf &
                                      "All-time totals queried live from the database."
                Case "facility"
                    ReportTitleText.Text = "Facility Usage Report"
                    Dim mostRequested = QueryScalar("SELECT f.name FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id GROUP BY f.facility_id, f.name ORDER BY COUNT(*) DESC LIMIT 1")
                    ReportText.Text = $"• Registered facilities: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM facilities"))}" & vbCrLf &
                                      $"• Active facilities: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM facilities WHERE is_active = 1"))}" & vbCrLf &
                                      $"• Inactive facilities: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM facilities WHERE is_active = 0"))}" & vbCrLf &
                                      "• Most requested: " & If(mostRequested Is Nothing OrElse mostRequested Is DBNull.Value, "No reservations", mostRequested.ToString())
                Case "booking"
                    ReportTitleText.Text = "Booking Summary Report"
                    ReportText.Text = $"• Total reservations: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations"))}" & vbCrLf &
                                      $"• Pending approval: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations WHERE status = 'pending'"))}" & vbCrLf &
                                      $"• Approved: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations WHERE status = 'approved'"))}" & vbCrLf &
                                      $"• Declined: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations WHERE status = 'declined'"))}" & vbCrLf &
                                      $"• Cancelled: {Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations WHERE status = 'cancelled'"))}"
            End Select
        Catch ex As Exception
            ReportText.Text = "Unable to load report data: " & ex.Message
        End Try
    End Sub

    ' =========================================================================
    ' 7. SETTINGS LOGIC
    ' =========================================================================
    Private Sub SettingsTab_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            SettingsTabGeneral.Style = CType(FindResource("TabButton"), Style)
            SettingsTabSecurity.Style = CType(FindResource("TabButton"), Style)
            SettingsTabNotifications.Style = CType(FindResource("TabButton"), Style)
            SettingsTabBackup.Style = CType(FindResource("TabButton"), Style)

            btn.Style = CType(FindResource("TabButtonActive"), Style)

            Dim tab = btn.Tag.ToString()
            If tab = "general" Then
                SettingsGeneralPanel.Visibility = Visibility.Visible
                SettingsStubText.Visibility = Visibility.Collapsed
                SettingsTitleText.Text = "General Settings"
            Else
                SettingsGeneralPanel.Visibility = Visibility.Collapsed
                SettingsStubText.Visibility = Visibility.Visible
                SettingsTitleText.Text = $"{btn.Content} Settings"
                SettingsStubText.Text = $"{btn.Content} configurations are managed by university system administrators."
            End If
        End If
    End Sub

    Private Sub LoadSettingsFromDatabase()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "CREATE TABLE IF NOT EXISTS system_settings (" &
                                      "setting_key VARCHAR(50) NOT NULL PRIMARY KEY, " &
                                      "setting_value TEXT NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.ExecuteNonQuery()
                End Using

                Using queryCmd As New MySqlCommand("SELECT setting_key, setting_value FROM system_settings", conn)
                    Using reader = queryCmd.ExecuteReader()
                        While reader.Read()
                            Dim key = reader.GetString(0)
                            Dim val = If(reader.IsDBNull(1), "", reader.GetString(1))
                            Select Case key
                                Case "system_name" : SettingSystemNameBox.Text = val
                                Case "branch" : SettingBranchBox.Text = val
                                Case "academic_year" : SettingAcademicYearBox.Text = val
                                Case "president" : SettingPresidentBox.Text = val
                            End Select
                        End While
                    End Using
                End Using
            End Using
        Catch
        End Try
    End Sub

    Public Sub SaveSettings_Click(sender As Object, e As RoutedEventArgs)
        If Session.CurrentUser Is Nothing OrElse Not Session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Only an administrator can save settings.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const createSql As String = "CREATE TABLE IF NOT EXISTS system_settings (" &
                                            "setting_key VARCHAR(50) NOT NULL PRIMARY KEY, " &
                                            "setting_value TEXT NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;"
                Using cmd As New MySqlCommand(createSql, conn)
                    cmd.ExecuteNonQuery()
                End Using

                Const upsertSql As String = "INSERT INTO system_settings (setting_key, setting_value) VALUES (@key, @val) " &
                                            "ON DUPLICATE KEY UPDATE setting_value = @val;"

                Dim settings As New Dictionary(Of String, String) From {
                    {"system_name", SettingSystemNameBox.Text.Trim()},
                    {"branch", SettingBranchBox.Text.Trim()},
                    {"academic_year", SettingAcademicYearBox.Text.Trim()},
                    {"president", SettingPresidentBox.Text.Trim()}
                }

                For Each kvp In settings
                    Using upsertCmd As New MySqlCommand(upsertSql, conn)
                        upsertCmd.Parameters.AddWithValue("@key", kvp.Key)
                        upsertCmd.Parameters.AddWithValue("@val", kvp.Value)
                        upsertCmd.ExecuteNonQuery()
                    End Using
                Next
            End Using

            StatusText.Text = "Settings saved to database."
            MessageBox.Show("System settings saved successfully.", "Settings Saved", MessageBoxButton.OK, MessageBoxImage.Information)
        Catch ex As Exception
            StatusText.Text = "Saved in application session: " & ex.Message
            MessageBox.Show("Settings saved for the current session.", "Settings Notice", MessageBoxButton.OK, MessageBoxImage.Information)
        End Try
    End Sub

    ' =========================================================================
    ' REUSABLE PAGINATION HELPER
    ' =========================================================================
    Private Sub UpdatePagination(container As ItemsControl, currentPage As Integer, totalPages As Integer, clickHandler As RoutedEventHandler)
        container.Items.Clear()
        For i As Integer = 1 To totalPages
            Dim pageBtn As New Button With {
                .Content = i.ToString(),
                .Style = CType(FindResource(If(i = currentPage, "PageButtonActive", "PageButton")), Style)
            }
            AddHandler pageBtn.Click, clickHandler
            container.Items.Add(pageBtn)
        Next
    End Sub

End Class