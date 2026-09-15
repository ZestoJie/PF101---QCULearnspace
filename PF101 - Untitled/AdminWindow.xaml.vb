Imports System.Data
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class AdminWindow
    Inherits Window

    ' =========================================================================
    ' IN-MEMORY DATA TABLES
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

    ' =========================================================================
    ' CONSTRUCTOR & INITIALIZATION
    ' =========================================================================
    Public Sub New()
        ' 1. Initialize tables first so controls that fire events during rendering find valid data
        InitializeTables()

        ' 2. Construct the visual elements
        InitializeComponent()

        ' 3. Populate dashboard metrics and display default view
        LoadDashboard()
        ShowPanel(DashboardPanel, "Dashboard", "Overview and administrative summary")
    End Sub

    Private Sub InitializeTables()
        ' Initialize Users Table
        usersTable = New DataTable()
        usersTable.Columns.Add("ID", GetType(String))
        usersTable.Columns.Add("Name", GetType(String))
        usersTable.Columns.Add("Email", GetType(String))
        usersTable.Columns.Add("Role", GetType(String))
        usersTable.Columns.Add("Status", GetType(String))

        usersTable.Rows.Add("STUD001", "Juan Dela Cruz", "dcruz@gmail.com", "student", "Active")
        usersTable.Rows.Add("STUD002", "Maria Santos", "santos@gmail.com", "instructor", "Active")
        usersTable.Rows.Add("STUD003", "Trisha Atabay", "atabay@gmail.com", "student", "Active")
        usersTable.Rows.Add("STUD004", "Rhejie Cabrera", "cabrera@mail.com", "student", "Active")
        usersTable.Rows.Add("STUD005", "Lara Tan", "tan@gmail.com", "instructor", "Active")

        ' Initialize Courses Table
        coursesTable = New DataTable()
        coursesTable.Columns.Add("CourseCode", GetType(String))
        coursesTable.Columns.Add("ClassCode", GetType(String))
        coursesTable.Columns.Add("Title", GetType(String))
        coursesTable.Columns.Add("Department", GetType(String))
        coursesTable.Columns.Add("Units", GetType(Integer))
        coursesTable.Columns.Add("Status", GetType(String))

        coursesTable.Rows.Add("CC101", "CS1A", "Introduction to Computing", "Computer Studies", 3, "Active")
        coursesTable.Rows.Add("CC105", "CS2B", "DSA", "Computer Studies", 3, "Active")
        coursesTable.Rows.Add("CC104", "IT2A", "Information Management", "Computer Studies", 3, "Active")
        coursesTable.Rows.Add("NC101", "CS3A", "Networks and Communication", "Computer Studies", 3, "Active")
        coursesTable.Rows.Add("DS102", "CS1B", "Discrete Structures 2", "Computer Studies", 3, "Active")

        ' Initialize Facilities Table
        facilitiesTable = New DataTable()
        facilitiesTable.Columns.Add("FacilityName", GetType(String))
        facilitiesTable.Columns.Add("Type", GetType(String))
        facilitiesTable.Columns.Add("Capacity", GetType(Integer))
        facilitiesTable.Columns.Add("Location", GetType(String))
        facilitiesTable.Columns.Add("Status", GetType(String))

        facilitiesTable.Rows.Add("Computer Laboratory 1", "Laboratory", 30, "Main Bldg Rm 501", "Active")
        facilitiesTable.Rows.Add("Conference Hall", "Hall", 50, "Admin Bldg 3rd Flr", "Active")
        facilitiesTable.Rows.Add("Audio Visual Room", "Room", 40, "Library 2nd Flr", "Active")
        facilitiesTable.Rows.Add("Indoor Court", "Sports", 100, "Gymnasium", "Active")
        facilitiesTable.Rows.Add("Collab Study Room", "Room", 20, "Library 1st Flr", "Active")

        ' Initialize Bookings Table
        bookingsTable = New DataTable()
        bookingsTable.Columns.Add("BookingID", GetType(String))
        bookingsTable.Columns.Add("Facility", GetType(String))
        bookingsTable.Columns.Add("RequestedBy", GetType(String))
        bookingsTable.Columns.Add("Schedule", GetType(String))
        bookingsTable.Columns.Add("Status", GetType(String))

        bookingsTable.Rows.Add("BK-1001", "Computer Laboratory 1", "Trisha Atabay", "Oct 12, 2026 (1:00 PM)", "pending")
        bookingsTable.Rows.Add("BK-1002", "Conference Hall", "Rhejie Cabrera", "Oct 14, 2026 (9:00 AM)", "approved")
        bookingsTable.Rows.Add("BK-1003", "Audio Visual Room", "Maria Santos", "Oct 18, 2026 (2:30 PM)", "pending")
    End Sub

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
        LoadDashboard()
        ShowPanel(DashboardPanel, "Dashboard", "Overview and administrative summary")
    End Sub

    Private Sub Users_Click(sender As Object, e As RoutedEventArgs)
        RefreshUsersGrid()
        ShowPanel(UsersPanel, "User Management", "Manage Student, Instructor, and Admin Accounts")
    End Sub

    Private Sub Courses_Click(sender As Object, e As RoutedEventArgs)
        RefreshCoursesGrid()
        ShowPanel(CoursesPanel, "Course Management", "Manage and organize all the courses in the system")
    End Sub

    Private Sub Facilities_Click(sender As Object, e As RoutedEventArgs)
        RefreshFacilitiesGrid()
        ShowPanel(FacilitiesPanel, "Facility Management", "Manage campus facility and their availability")
    End Sub

    Private Sub Bookings_Click(sender As Object, e As RoutedEventArgs)
        RefreshBookingsGrid()
        ShowPanel(BookingsPanel, "Facility Bookings", "Review, schedule, and approve facility reservations")
    End Sub

    Private Sub Reports_Click(sender As Object, e As RoutedEventArgs)
        LoadReportView("user")
        ShowPanel(ReportsPanel, "Reports & Analytics", "View system metrics, trends, and logs")
    End Sub

    Private Sub Settings_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(SettingsPanel, "System Settings", "Configure application preferences and system variables")
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        Dim result = MessageBox.Show("Are you sure you want to log out?", "Confirm Logout", MessageBoxButton.YesNo, MessageBoxImage.Question)
        If result = MessageBoxResult.Yes Then
            Dim loginWin As New LoginWindow()
            loginWin.Show()
            Me.Close()
        End If
    End Sub

    ' =========================================================================
    ' 1. DASHBOARD LOGIC
    ' =========================================================================
    Private Sub LoadDashboard()
        If TotalUsersText Is Nothing OrElse usersTable Is Nothing Then Return

        TotalUsersText.Text = usersTable.Rows.Count.ToString()
        TotalCoursesText.Text = coursesTable.Rows.Count.ToString()
        TotalBookingsText.Text = bookingsTable.Rows.Count.ToString()

        Dim pendingCount As Integer = bookingsTable.Select("Status = 'pending'").Length
        PendingBookingsText.Text = pendingCount.ToString()

        Dim recentActivities As New List(Of Object) From {
            New With {.Activity = "New User Registered (STUD005 - Lara Tan)"},
            New With {.Activity = "Booking Request Submitted (Lab Room 501)"},
            New With {.Activity = "New Course Created (CC104 - Information Management)"},
            New With {.Activity = "Faculty Training scheduled for October 10"}
        }
        RecentUsersList.ItemsSource = recentActivities

        Dim upcomingEvents As New List(Of Object) From {
            New With {.Activity = "Faculty Training - Oct 10, 2026 | 3:00 PM"},
            New With {.Activity = "System Maintenance - Sept 11, 2026 | 10:30 AM"},
            New With {.Activity = "Course Review Meeting - Sept 17, 2026 | 1:00 PM"}
        }
        RecentBookingsList.ItemsSource = upcomingEvents
    End Sub

    ' =========================================================================
    ' 2. USERS MANAGEMENT
    ' =========================================================================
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

    Private Sub ApplyUserRole_Click(sender As Object, e As RoutedEventArgs)
        If String.IsNullOrEmpty(selectedUserId) Then
            MessageBox.Show("Please select a user first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim newRole As String = CType(UserNewRoleCombo.SelectedItem, ComboBoxItem).Content.ToString()
        Dim targetRow = usersTable.Select($"ID = '{selectedUserId}'").FirstOrDefault()
        If targetRow IsNot Nothing Then
            targetRow("Role") = newRole
            RefreshUsersGrid()
            StatusText.Text = $"Updated user {selectedUserId} role to {newRole}."
        End If
    End Sub

    Private Sub ToggleUserActive_Click(sender As Object, e As RoutedEventArgs)
        If String.IsNullOrEmpty(selectedUserId) Then
            MessageBox.Show("Please select a user first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim targetRow = usersTable.Select($"ID = '{selectedUserId}'").FirstOrDefault()
        If targetRow IsNot Nothing Then
            Dim currentStatus = targetRow("Status").ToString()
            targetRow("Status") = If(currentStatus = "Active", "Inactive", "Active")
            RefreshUsersGrid()
            StatusText.Text = $"User {selectedUserId} status toggled."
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

    Private Sub AddCourse_Click(sender As Object, e As RoutedEventArgs)
        Dim code = AdminCourseCodeBox.Text.Trim()
        Dim classCode = AdminClassCodeBox.Text.Trim()
        Dim title = AdminCourseNameBox.Text.Trim()
        Dim desc = AdminCourseDescriptionBox.Text.Trim()

        If String.IsNullOrWhiteSpace(code) OrElse String.IsNullOrWhiteSpace(title) Then
            MessageBox.Show("Course Code and Course Title are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        coursesTable.Rows.Add(code, classCode, title, desc, 3, "Active")
        AdminCourseCodeBox.Clear()
        AdminClassCodeBox.Clear()
        AdminCourseNameBox.Clear()
        AdminCourseDescriptionBox.Clear()

        RefreshCoursesGrid()
        StatusText.Text = $"Course {code} added successfully."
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

    Private Sub AddFacility_Click(sender As Object, e As RoutedEventArgs)
        Dim name = AdminFacilityNameBox.Text.Trim()
        Dim fType = AdminFacilityTypeBox.Text.Trim()
        Dim capStr = AdminFacilityCapacityBox.Text.Trim()
        Dim loc = AdminFacilityLocationBox.Text.Trim()

        Dim capacity As Integer = 0
        If Not Integer.TryParse(capStr, capacity) Then
            MessageBox.Show("Please enter a valid numeric capacity.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        facilitiesTable.Rows.Add(name, fType, capacity, loc, "Active")
        AdminFacilityNameBox.Clear()
        AdminFacilityTypeBox.Clear()
        AdminFacilityCapacityBox.Clear()
        AdminFacilityLocationBox.Clear()

        RefreshFacilitiesGrid()
        StatusText.Text = $"Facility {name} added successfully."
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

    Private Sub ApproveBooking_Click(sender As Object, e As RoutedEventArgs)
        If String.IsNullOrEmpty(selectedBookingId) Then
            MessageBox.Show("Please select a booking to approve.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim row = bookingsTable.Select($"BookingID = '{selectedBookingId}'").FirstOrDefault()
        If row IsNot Nothing Then
            row("Status") = "approved"
            RefreshBookingsGrid()
            StatusText.Text = $"Booking {selectedBookingId} has been approved."
        End If
    End Sub

    Private Sub DeclineBooking_Click(sender As Object, e As RoutedEventArgs)
        If String.IsNullOrEmpty(selectedBookingId) Then
            MessageBox.Show("Please select a booking to decline.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim row = bookingsTable.Select($"BookingID = '{selectedBookingId}'").FirstOrDefault()
        If row IsNot Nothing Then
            row("Status") = "declined"
            RefreshBookingsGrid()
            StatusText.Text = $"Booking {selectedBookingId} has been declined."
        End If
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
            LoadReportView(btn.Tag.ToString())
        End If
    End Sub

    Private Sub ReportList_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            LoadReportView(btn.Tag.ToString())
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

    Private Sub LoadReportView(reportTag As String)
        If ReportTitleText Is Nothing OrElse usersTable Is Nothing Then Return

        Select Case reportTag
            Case "user"
                ReportTitleText.Text = "User Registration Report"
                ReportText.Text = $"• Total Registered: {usersTable.Rows.Count}" & vbCrLf &
                                  "• Active Students: 280" & vbCrLf &
                                  "• Active Instructors: 48" & vbCrLf &
                                  "• Administrators: 6" & vbCrLf & vbCrLf &
                                  "System usage shows highest registration activity during the first two weeks of September."
            Case "course"
                ReportTitleText.Text = "Course Enrollment Report"
                ReportText.Text = $"• Active Courses Offered: {coursesTable.Rows.Count}" & vbCrLf &
                                  "• Highest Enrolled: CC101 (Introduction to Computing)" & vbCrLf &
                                  "• Departments Covered: Computer Studies, Engineering"
            Case "facility"
                ReportTitleText.Text = "Facility Usage Report"
                ReportText.Text = $"• Total Registered Facilities: {facilitiesTable.Rows.Count}" & vbCrLf &
                                  "• Most Requested: Computer Laboratory 1" & vbCrLf &
                                  "• Current Operational Rate: 100%"
            Case "booking"
                ReportTitleText.Text = "Booking Summary Report"
                ReportText.Text = $"• Total Bookings Recorded: {bookingsTable.Rows.Count}" & vbCrLf &
                                  $"• Pending Approval: {bookingsTable.Select("Status = 'pending'").Length}" & vbCrLf &
                                  $"• Approved Reservations: {bookingsTable.Select("Status = 'approved'").Length}"
        End Select
    End Sub

    Private Sub GenerateReport_Click(sender As Object, e As RoutedEventArgs)
        Dim range As String = If(ReportRangeCombo?.SelectedItem IsNot Nothing, CType(ReportRangeCombo.SelectedItem, ComboBoxItem).Content.ToString(), "Selected range")
        StatusText.Text = $"Generated report dataset for range: {range}."
        MessageBox.Show($"Generated report for '{range}'. Ready for export.", "Report Generated", MessageBoxButton.OK, MessageBoxImage.Information)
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
                SettingsStubText.Text = $"Configuration settings for {btn.Content} are managed by database system administrators."
            End If
        End If
    End Sub

    Private Sub SaveSettings_Click(sender As Object, e As RoutedEventArgs)
        StatusText.Text = "System settings saved successfully."
        MessageBox.Show("General settings updated successfully.", "Saved", MessageBoxButton.OK, MessageBoxImage.Information)
    End Sub

    Private Sub CancelSettings_Click(sender As Object, e As RoutedEventArgs)
        SettingSystemNameBox.Text = "QCU LearnSpace"
        SettingBranchBox.Text = "QCU San Bartolome"
        SettingAcademicYearBox.Text = "2025 - 2026"
        SettingPresidentBox.Text = "Teresita V. Atienza"
        StatusText.Text = "Settings reverted to defaults."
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