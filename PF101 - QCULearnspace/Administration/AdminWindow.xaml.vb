Imports System.Data
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media

Partial Public Class AdminWindow
    Inherits UserControl

    ' =========================================================================
    ' DATABASE TABLES
    ' =========================================================================
    Private usersTable As DataTable
    Private coursesTable As DataTable
    Private ReadOnly _viewModel As AdminViewModel

    ' Pagination variables
    Private ReadOnly pageSize As Integer = 5
    Private usersCurrentPage As Integer = 1
    Private coursesCurrentPage As Integer = 1

    ' Selected row identifiers
    Private selectedUserId As String = String.Empty

    ' =========================================================================
    ' CONSTRUCTOR & INITIALIZATION
    ' =========================================================================
    Public Sub New()
        ' 1. Initialize tables first so controls that fire events during rendering find valid data
        InitializeTables()

        ' 2. Construct the visual elements
        InitializeComponent()
        _viewModel = New AdminViewModel(ApplicationServices.Current.Database,
                                         ApplicationServices.Current.Session,
                                         ApplicationServices.Current.Navigation)
        DataContext = _viewModel

        ' 3. Populate dashboard metrics and display default view
        ShowPanel(DashboardPanel, "Dashboard", "Overview and administrative summary")
        LoadDashboard()
    End Sub

    Public Sub ToggleSidebar()
        Dim parentGrid = TryCast(VisualTreeHelper.GetParent(SidebarPanel), Grid)
        If parentGrid Is Nothing OrElse parentGrid.ColumnDefinitions.Count = 0 Then Return

        If SidebarPanel.Visibility = Visibility.Visible Then
            SidebarPanel.Visibility = Visibility.Collapsed
            parentGrid.ColumnDefinitions(0).Width = New GridLength(0)
        Else
            SidebarPanel.Visibility = Visibility.Visible
            parentGrid.ColumnDefinitions(0).Width = New GridLength(218)
        End If
    End Sub

    Private Sub InitializeTables()
        ' Initialize Users Table
        usersTable = New DataTable()
        usersTable.Columns.Add("ID", GetType(String))
        usersTable.Columns.Add("Name", GetType(String))
        usersTable.Columns.Add("LoginCode", GetType(String))
        usersTable.Columns.Add("Role", GetType(String))
        usersTable.Columns.Add("Status", GetType(String))

        ' Initialize Courses Table
        coursesTable = New DataTable()
        coursesTable.Columns.Add("CourseCode", GetType(String))
        coursesTable.Columns.Add("ClassCode", GetType(String))
        coursesTable.Columns.Add("Title", GetType(String))
        coursesTable.Columns.Add("Description", GetType(String))
        coursesTable.Columns.Add("Instructor", GetType(String))
        coursesTable.Columns.Add("Students", GetType(Integer))
        coursesTable.Columns.Add("CreatedAt", GetType(DateTime))

    End Sub

    ' =========================================================================
    ' SIDEBAR NAVIGATION & PANEL SWITCHING
    ' =========================================================================
    Private Sub ShowPanel(activeGrid As Grid, title As String, subtitle As String)
        If DashboardPanel Is Nothing Then Return

        DashboardPanel.Visibility = Visibility.Collapsed
        UsersPanel.Visibility = Visibility.Collapsed
        CoursesPanel.Visibility = Visibility.Collapsed
        ReportsPanel.Visibility = Visibility.Collapsed
        SettingsPanel.Visibility = Visibility.Collapsed

        activeGrid.Visibility = Visibility.Visible
        If PageHeader IsNot Nothing Then PageHeader.PageTitle = title
        If PageHeader IsNot Nothing Then PageHeader.PageSubtitle = subtitle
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

    Private Sub Reports_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(ReportsPanel, "Reports & Analytics", "View system metrics, trends, and logs")
        LoadReportView("user")
    End Sub

    Private Sub Settings_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(SettingsPanel, "System Settings", "Settings are unavailable in the current database schema")
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        Dim result = MessageBox.Show("Are you sure you want to log out?", "Confirm Logout", MessageBoxButton.YesNo, MessageBoxImage.Question)
        If result = MessageBoxResult.Yes Then
            _viewModel.Logout()
        End If
    End Sub

    ' =========================================================================
    ' 1. DASHBOARD LOGIC
    ' =========================================================================
    Private Sub LoadDashboard()
        If TotalUsersText Is Nothing Then Return

        Try
            Dim data = _viewModel.GetDashboardData()
            TotalUsersText.Text = data.TotalUsers.ToString()
            TotalCoursesText.Text = data.TotalCourses.ToString()
            RecentUsersList.ItemsSource = data.RecentUsers
        Catch ex As Exception
            StatusText.Text = "Unable to load dashboard data: " & ex.Message
            RecentUsersList.ItemsSource = Nothing
        End Try
    End Sub

    ' =========================================================================
    ' 2. USERS MANAGEMENT
    ' =========================================================================
    Private Sub LoadUsersFromDatabase()
        Try
            usersTable = _viewModel.LoadUsers()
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
            filteredRows = filteredRows.Where(Function(r) r("Name").ToString().ToLower().Contains(keyword) OrElse r("LoginCode").ToString().ToLower().Contains(keyword) OrElse r("ID").ToString().ToLower().Contains(keyword)).ToArray()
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
                UserLoginCodeTextBox.Text = rowView("LoginCode").ToString()
                ToggleUserActiveButton.Content = If(rowView("Status").ToString() = "Active", "Deactivate", "Activate")
            End If
        Else
            selectedUserId = String.Empty
            If UserLoginCodeTextBox IsNot Nothing Then UserLoginCodeTextBox.Clear()
            If SelectedUserText IsNot Nothing Then SelectedUserText.Text = "No user selected"
        End If
    End Sub

    Private Sub SaveUserLoginCode_Click(sender As Object, e As RoutedEventArgs)
        If Not _viewModel.IsAdministrator Then
            MessageBox.Show("Only an administrator can change login IDs/codes.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If String.IsNullOrWhiteSpace(selectedUserId) Then
            MessageBox.Show("Please select a user first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            _viewModel.UpdateUserLoginCode(Convert.ToInt32(selectedUserId), UserLoginCodeTextBox.Text)
            LoadUsersFromDatabase()
            RefreshUsersGrid()
            StatusText.Text = $"Updated login ID/code for user {selectedUserId}."
        Catch ex As Exception
            StatusText.Text = "Unable to update login ID/code: " & ex.Message
            MessageBox.Show(StatusText.Text, "ID/code update failed", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Sub ApplyUserRole_Click(sender As Object, e As RoutedEventArgs)
        If Not _viewModel.IsAdministrator Then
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
            _viewModel.UpdateUserRole(Convert.ToInt32(selectedUserId), newRole)
            LoadUsersFromDatabase()
            RefreshUsersGrid()
            StatusText.Text = $"Updated user {selectedUserId} role to {newRole}."
        Catch ex As Exception
            StatusText.Text = "Unable to update user role: " & ex.Message
            MessageBox.Show(StatusText.Text, "Role update failed", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Sub ToggleUserActive_Click(sender As Object, e As RoutedEventArgs)
        If Not _viewModel.IsAdministrator Then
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
            If Convert.ToInt32(selectedUserId) = _viewModel.CurrentUserId AndAlso Not isActive Then
                MessageBox.Show("You cannot deactivate your own administrator account.", "Action blocked", MessageBoxButton.OK, MessageBoxImage.Warning)
                Return
            End If
            Try
                _viewModel.SetUserActive(Convert.ToInt32(selectedUserId), isActive)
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
            Dim instructors = _viewModel.LoadInstructors()
            Dim instructorPicker As ComboBox = TryCast(FindName("AdminCourseInstructorBox"), ComboBox)
            instructorPicker.ItemsSource = instructors.DefaultView
            instructorPicker.DisplayMemberPath = "FullName"
            instructorPicker.SelectedValuePath = "UserId"
            If instructors.Rows.Count > 0 Then instructorPicker.SelectedIndex = 0
        Catch ex As Exception
            StatusText.Text = "Unable to load instructors: " & ex.Message
        End Try
    End Sub

    Private Sub LoadCoursesFromDatabase()
        Try
            coursesTable = _viewModel.LoadCourses()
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

    Private Sub AddCourse_Click(sender As Object, e As RoutedEventArgs)
        If Not _viewModel.IsAdministrator Then
            MessageBox.Show("Only an administrator can create courses.", "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        Dim code = AdminCourseCodeBox.Text.Trim()
        Dim classCode = AdminClassCodeBox.Text.Trim()
        Dim title = AdminCourseNameBox.Text.Trim()
        Dim desc = AdminCourseDescriptionBox.Text.Trim()
        Dim instructorPicker As ComboBox = TryCast(FindName("AdminCourseInstructorBox"), ComboBox)

        If String.IsNullOrWhiteSpace(code) OrElse String.IsNullOrWhiteSpace(classCode) OrElse String.IsNullOrWhiteSpace(title) OrElse instructorPicker.SelectedValue Is Nothing Then
            MessageBox.Show("Course code, class code, course title, and instructor are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            _viewModel.AddCourse(code, classCode, title, desc, Convert.ToInt32(instructorPicker.SelectedValue))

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
        activeBtn.Style = CType(FindResource("TabButtonActive"), Style)
    End Sub

    Private Sub LoadReportView(reportTag As String)
        If ReportTitleText Is Nothing Then Return

        Try
            Dim report = _viewModel.GetReport(reportTag)
            ReportTitleText.Text = report.Title
            ReportText.Text = report.Content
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
                SettingsStubText.Text = $"{btn.Content} settings are unavailable because the current database schema does not store them."
            End If
        End If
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