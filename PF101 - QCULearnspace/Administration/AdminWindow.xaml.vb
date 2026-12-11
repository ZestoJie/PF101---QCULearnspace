Imports System.Data
Imports System.IO
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports Microsoft.Win32

Partial Public Class AdminWindow
    Inherits UserControl

    Private studentsTable As DataTable
    Private facultyTable As DataTable
    Private coursesTable As DataTable
    Private ReadOnly _viewModel As AdminViewModel

    Private editingStudentUserId As Integer? = Nothing
    Private editingFacultyUserId As Integer? = Nothing
    Private editingCourseId As Integer? = Nothing

    Public Sub New()
        InitializeComponent()
        _viewModel = New AdminViewModel(ApplicationServices.Current.Database,
                                         ApplicationServices.Current.Session,
                                         ApplicationServices.Current.Navigation)
        DataContext = _viewModel

        Try
            _viewModel.EnsureWireframeSchema()
        Catch ex As Exception
            If StatusText IsNot Nothing Then StatusText.Text = "Database schema check: " & ex.Message
        End Try

        LoadAdminHeaderPhoto()
        ShowPanel(DashboardPanel, NavDashboard, "Dashboard", "QCU LearnSpace - ADMIN")
        LoadDashboard()
    End Sub

    ' Preserved for UniversalHeader hamburger button compatibility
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

    ' =========================================================================
    ' SIDEBAR NAVIGATION & PANEL SWITCHING
    ' =========================================================================
    Private Sub ShowPanel(activeGrid As Grid, activeButton As Button, title As String, subtitle As String)
        If DashboardPanel Is Nothing Then Return

        DashboardPanel.Visibility = Visibility.Collapsed
        StudentsPanel.Visibility = Visibility.Collapsed
        FacultyPanel.Visibility = Visibility.Collapsed
        ClassesPanel.Visibility = Visibility.Collapsed
        ProfilePanel.Visibility = Visibility.Collapsed

        NavDashboard.Style = CType(FindResource("SidebarButton"), Style)
        NavStudents.Style = CType(FindResource("SidebarButton"), Style)
        NavFaculty.Style = CType(FindResource("SidebarButton"), Style)
        NavClasses.Style = CType(FindResource("SidebarButton"), Style)
        NavProfile.Style = CType(FindResource("SidebarButton"), Style)

        activeGrid.Visibility = Visibility.Visible
        activeButton.Style = CType(FindResource("SidebarButtonActive"), Style)

        If PageHeader IsNot Nothing Then
            PageHeader.PageTitle = title
            PageHeader.PageSubtitle = subtitle
        End If
        If StatusText IsNot Nothing Then StatusText.Text = $"Viewing {title}."
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(DashboardPanel, NavDashboard, "Dashboard", "QCU LearnSpace - ADMIN")
        LoadDashboard()
    End Sub

    Private Sub Students_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(StudentsPanel, NavStudents, "Student Manage", "QCU LearnSpace - ADMIN")
        LoadStudentsFromDatabase()
        RefreshStudentsGrid()
    End Sub

    Private Sub Faculty_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(FacultyPanel, NavFaculty, "Faculty Manage", "QCU LearnSpace - ADMIN")
        LoadFacultyFromDatabase()
        RefreshFacultyGrid()
    End Sub

    Private Sub Classes_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(ClassesPanel, NavClasses, "Class Manage", "QCU LearnSpace - ADMIN")
        LoadCoursesFromDatabase()
        RefreshCoursesGrid()
    End Sub

    Private Sub Profile_Click(sender As Object, e As RoutedEventArgs)
        ShowPanel(ProfilePanel, NavProfile, "Profile", "QCU LearnSpace - ADMIN")
        LoadProfileView()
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
        If TotalStudentsText Is Nothing Then Return

        Try
            Dim data = _viewModel.GetDashboardData()
            WelcomeBannerText.Text = $"Welcome, {data.AdminFullName}!"
            TotalStudentsText.Text = data.TotalStudents.ToString()
            TotalFacultyText.Text = data.TotalFaculty.ToString()
            TotalClassesText.Text = data.TotalClasses.ToString()
            ActiveClassesText.Text = data.ActiveClasses.ToString()

            RecentStudentsList.ItemsSource = data.RecentStudents
            RecentFacultyList.ItemsSource = data.RecentFaculty
            RecentClassesList.ItemsSource = data.RecentClasses
        Catch ex As Exception
            StatusText.Text = "Unable to load dashboard data: " & ex.Message
        End Try
    End Sub

    ' =========================================================================
    ' 2. STUDENT MANAGEMENT
    ' =========================================================================
    Private Sub LoadStudentsFromDatabase()
        Try
            studentsTable = _viewModel.LoadStudents()
        Catch ex As Exception
            StatusText.Text = "Unable to load students: " & ex.Message
        End Try
    End Sub

    Private Sub RefreshStudentsGrid()
        If studentsTable Is Nothing OrElse StudentsGrid Is Nothing Then Return

        Dim keyword As String = If(StudentSearchBox IsNot Nothing, StudentSearchBox.Text.Trim().ToLower(), String.Empty)
        If StudentSearchPlaceholder IsNot Nothing Then
            StudentSearchPlaceholder.Visibility = If(String.IsNullOrEmpty(keyword), Visibility.Visible, Visibility.Collapsed)
        End If

        Dim statusFilter As String = If(StudentStatusFilter?.SelectedItem IsNot Nothing, CType(StudentStatusFilter.SelectedItem, ComboBoxItem).Content.ToString(), "All Statuses")

        Dim filtered = studentsTable.AsEnumerable().Where(Function(r)
                                                              Dim matchesStatus = (statusFilter = "All Statuses") OrElse r("Status").ToString().Equals(statusFilter, StringComparison.OrdinalIgnoreCase)
                                                              Dim matchesKeyword = String.IsNullOrEmpty(keyword) OrElse
                                                                                   r("StudentID").ToString().ToLower().Contains(keyword) OrElse
                                                                                   r("FullName").ToString().ToLower().Contains(keyword) OrElse
                                                                                   r("Email").ToString().ToLower().Contains(keyword) OrElse
                                                                                   r("Program").ToString().ToLower().Contains(keyword)
                                                              Return matchesStatus AndAlso matchesKeyword
                                                          End Function)

        StudentsGrid.ItemsSource = If(filtered.Any(), filtered.CopyToDataTable().DefaultView, Nothing)
    End Sub

    Private Sub StudentSearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        RefreshStudentsGrid()
    End Sub

    Private Sub StudentStatusFilter_Changed(sender As Object, e As SelectionChangedEventArgs)
        RefreshStudentsGrid()
    End Sub

    Private Sub OpenAddStudent_Click(sender As Object, e As RoutedEventArgs)
        editingStudentUserId = Nothing
        StudentModalTitle.Text = "Add Student"
        ModalStudentSaveBtn.Content = "Add Student"
        ModalStudentIdBox.Clear()
        ModalStudentFirstNameBox.Clear()
        ModalStudentMiddleNameBox.Clear()
        ModalStudentLastNameBox.Clear()
        ModalStudentEmailBox.Clear()
        ModalStudentProgramBox.Clear()
        ModalStudentYearBox.Clear()
        ModalStudentSectionBox.Clear()
        ModalStudentPasswordBox.Clear()
        ModalStudentStatusCombo.SelectedIndex = 0
        StudentModalOverlay.Visibility = Visibility.Visible
    End Sub

    Private Sub EditStudentRow_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        Dim rowView = TryCast(btn?.Tag, DataRowView)
        If rowView Is Nothing Then Return

        editingStudentUserId = Convert.ToInt32(rowView("UserId"))
        StudentModalTitle.Text = "Edit Student"
        ModalStudentSaveBtn.Content = "Save Changes"
        ModalStudentIdBox.Text = rowView("StudentID").ToString()
        ModalStudentFirstNameBox.Text = rowView("FirstName").ToString()
        ModalStudentMiddleNameBox.Text = rowView("MiddleName").ToString()
        ModalStudentLastNameBox.Text = rowView("LastName").ToString()
        ModalStudentEmailBox.Text = rowView("Email").ToString()
        ModalStudentProgramBox.Text = rowView("Program").ToString()
        ModalStudentYearBox.Text = rowView("YearLevel").ToString()
        ModalStudentSectionBox.Text = rowView("Section").ToString()
        ModalStudentPasswordBox.Clear()
        ModalStudentStatusCombo.SelectedIndex = If(rowView("Status").ToString() = "ACTIVE", 0, 1)
        StudentModalOverlay.Visibility = Visibility.Visible
    End Sub

    Private Sub CancelStudentModal_Click(sender As Object, e As RoutedEventArgs)
        StudentModalOverlay.Visibility = Visibility.Collapsed
    End Sub

    Private Sub SaveStudentModal_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim isActive As Boolean = (ModalStudentStatusCombo.SelectedIndex = 0)
            _viewModel.SaveStudent(editingStudentUserId,
                                   ModalStudentIdBox.Text,
                                   New PersonName With {
                                       .FirstName = ModalStudentFirstNameBox.Text,
                                       .MiddleName = ModalStudentMiddleNameBox.Text,
                                       .LastName = ModalStudentLastNameBox.Text
                                   },
                                   ModalStudentEmailBox.Text,
                                   ModalStudentProgramBox.Text,
                                   ModalStudentYearBox.Text,
                                   ModalStudentSectionBox.Text,
                                   ModalStudentPasswordBox.Password,
                                   isActive)

            StudentModalOverlay.Visibility = Visibility.Collapsed
            LoadStudentsFromDatabase()
            RefreshStudentsGrid()
            StatusText.Text = If(editingStudentUserId.HasValue, "Student record updated successfully.", "New student registered successfully.")
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Student Save Error", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    ' =========================================================================
    ' 3. FACULTY MANAGEMENT
    ' =========================================================================
    Private Sub LoadFacultyFromDatabase()
        Try
            facultyTable = _viewModel.LoadFaculty()
        Catch ex As Exception
            StatusText.Text = "Unable to load faculty: " & ex.Message
        End Try
    End Sub

    Private Sub RefreshFacultyGrid()
        If facultyTable Is Nothing OrElse FacultyGrid Is Nothing Then Return

        Dim keyword As String = If(FacultySearchBox IsNot Nothing, FacultySearchBox.Text.Trim().ToLower(), String.Empty)
        If FacultySearchPlaceholder IsNot Nothing Then
            FacultySearchPlaceholder.Visibility = If(String.IsNullOrEmpty(keyword), Visibility.Visible, Visibility.Collapsed)
        End If

        Dim statusFilter As String = If(FacultyStatusFilter?.SelectedItem IsNot Nothing, CType(FacultyStatusFilter.SelectedItem, ComboBoxItem).Content.ToString(), "All Statuses")

        Dim filtered = facultyTable.AsEnumerable().Where(Function(r)
                                                             Dim matchesStatus = (statusFilter = "All Statuses") OrElse r("Status").ToString().Equals(statusFilter, StringComparison.OrdinalIgnoreCase)
                                                             Dim matchesKeyword = String.IsNullOrEmpty(keyword) OrElse
                                                                                  r("FacultyID").ToString().ToLower().Contains(keyword) OrElse
                                                                                  r("FullName").ToString().ToLower().Contains(keyword) OrElse
                                                                                  r("Department").ToString().ToLower().Contains(keyword)
                                                             Return matchesStatus AndAlso matchesKeyword
                                                         End Function)

        FacultyGrid.ItemsSource = If(filtered.Any(), filtered.CopyToDataTable().DefaultView, Nothing)
    End Sub

    Private Sub FacultySearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        RefreshFacultyGrid()
    End Sub

    Private Sub FacultyStatusFilter_Changed(sender As Object, e As SelectionChangedEventArgs)
        RefreshFacultyGrid()
    End Sub

    Private Sub OpenAddFaculty_Click(sender As Object, e As RoutedEventArgs)
        editingFacultyUserId = Nothing
        FacultyModalTitle.Text = "Add Faculty"
        ModalFacultySaveBtn.Content = "Add Faculty"
        ModalFacultyIdBox.Clear()
        ModalFacultyFirstNameBox.Clear()
        ModalFacultyMiddleNameBox.Clear()
        ModalFacultyLastNameBox.Clear()
        ModalFacultyEmailBox.Clear()
        ModalFacultyDeptBox.Clear()
        ModalFacultyPasswordBox.Clear()
        ModalFacultyStatusCombo.SelectedIndex = 0
        FacultyModalOverlay.Visibility = Visibility.Visible
    End Sub

    Private Sub EditFacultyRow_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        Dim rowView = TryCast(btn?.Tag, DataRowView)
        If rowView Is Nothing Then Return

        editingFacultyUserId = Convert.ToInt32(rowView("UserId"))
        FacultyModalTitle.Text = "Edit Faculty"
        ModalFacultySaveBtn.Content = "Save Changes"
        ModalFacultyIdBox.Text = rowView("FacultyID").ToString()
        ModalFacultyFirstNameBox.Text = rowView("FirstName").ToString()
        ModalFacultyMiddleNameBox.Text = rowView("MiddleName").ToString()
        ModalFacultyLastNameBox.Text = rowView("LastName").ToString()
        ModalFacultyEmailBox.Text = rowView("Email").ToString()
        ModalFacultyDeptBox.Text = rowView("Department").ToString()
        ModalFacultyPasswordBox.Clear()
        ModalFacultyStatusCombo.SelectedIndex = If(rowView("Status").ToString() = "ACTIVE", 0, 1)
        FacultyModalOverlay.Visibility = Visibility.Visible
    End Sub

    Private Sub CancelFacultyModal_Click(sender As Object, e As RoutedEventArgs)
        FacultyModalOverlay.Visibility = Visibility.Collapsed
    End Sub

    Private Sub SaveFacultyModal_Click(sender As Object, e As RoutedEventArgs)
        Try
            Dim isActive As Boolean = (ModalFacultyStatusCombo.SelectedIndex = 0)
            _viewModel.SaveFaculty(editingFacultyUserId,
                                   ModalFacultyIdBox.Text,
                                   New PersonName With {
                                       .FirstName = ModalFacultyFirstNameBox.Text,
                                       .MiddleName = ModalFacultyMiddleNameBox.Text,
                                       .LastName = ModalFacultyLastNameBox.Text
                                   },
                                   ModalFacultyEmailBox.Text,
                                   ModalFacultyDeptBox.Text,
                                   ModalFacultyPasswordBox.Password,
                                   isActive)

            FacultyModalOverlay.Visibility = Visibility.Collapsed
            LoadFacultyFromDatabase()
            RefreshFacultyGrid()
            StatusText.Text = If(editingFacultyUserId.HasValue, "Faculty record updated successfully.", "New faculty member added successfully.")
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Faculty Save Error", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    ' =========================================================================
    ' 4. CLASS / COURSE MANAGEMENT
    ' =========================================================================
    Private Sub LoadCoursesFromDatabase()
        Try
            coursesTable = _viewModel.LoadCourses()
        Catch ex As Exception
            StatusText.Text = "Unable to load classes: " & ex.Message
        End Try
    End Sub

    Private Sub PopulateClassInstructors()
        Dim instructors = _viewModel.LoadActiveInstructors()
        ModalClassInstructorCombo.ItemsSource = instructors.DefaultView
        ModalClassInstructorCombo.DisplayMemberPath = "FullName"
        ModalClassInstructorCombo.SelectedValuePath = "UserId"
        If instructors.Rows.Count > 0 Then ModalClassInstructorCombo.SelectedIndex = 0
    End Sub

    Private Sub RefreshCoursesGrid()
        If coursesTable Is Nothing OrElse ClassesGrid Is Nothing Then Return

        Dim keyword As String = If(ClassSearchBox IsNot Nothing, ClassSearchBox.Text.Trim().ToLower(), String.Empty)
        If ClassSearchPlaceholder IsNot Nothing Then
            ClassSearchPlaceholder.Visibility = If(String.IsNullOrEmpty(keyword), Visibility.Visible, Visibility.Collapsed)
        End If

        Dim statusFilter As String = If(ClassStatusFilter?.SelectedItem IsNot Nothing, CType(ClassStatusFilter.SelectedItem, ComboBoxItem).Content.ToString(), "All Statuses")

        Dim filtered = coursesTable.AsEnumerable().Where(Function(r)
                                                             Dim matchesStatus = (statusFilter = "All Statuses") OrElse r("Status").ToString().Equals(statusFilter, StringComparison.OrdinalIgnoreCase)
                                                             Dim matchesKeyword = String.IsNullOrEmpty(keyword) OrElse
                                                                                  r("ClassName").ToString().ToLower().Contains(keyword) OrElse
                                                                                  r("CourseCode").ToString().ToLower().Contains(keyword) OrElse
                                                                                  r("ClassCode").ToString().ToLower().Contains(keyword) OrElse
                                                                                  r("Instructor").ToString().ToLower().Contains(keyword)
                                                             Return matchesStatus AndAlso matchesKeyword
                                                         End Function)

        ClassesGrid.ItemsSource = If(filtered.Any(), filtered.CopyToDataTable().DefaultView, Nothing)
    End Sub

    Private Sub ClassSearch_TextChanged(sender As Object, e As TextChangedEventArgs)
        RefreshCoursesGrid()
    End Sub

    Private Sub ClassStatusFilter_Changed(sender As Object, e As SelectionChangedEventArgs)
        RefreshCoursesGrid()
    End Sub

    Private Sub OpenAddClass_Click(sender As Object, e As RoutedEventArgs)
        PopulateClassInstructors()
        editingCourseId = Nothing
        ClassModalTitle.Text = "Add Class"
        ModalClassSaveBtn.Content = "Add Class"
        ModalCourseCodeBox.Clear()
        ModalClassCodeBox.Clear()
        ModalClassNameBox.Clear()
        ModalClassDescBox.Clear()
        ModalClassStatusCombo.SelectedIndex = 0
        ClassModalOverlay.Visibility = Visibility.Visible
    End Sub

    Private Sub EditClassRow_Click(sender As Object, e As RoutedEventArgs)
        Dim btn = TryCast(sender, Button)
        Dim rowView = TryCast(btn?.Tag, DataRowView)
        If rowView Is Nothing Then Return

        PopulateClassInstructors()
        editingCourseId = Convert.ToInt32(rowView("CourseId"))
        ClassModalTitle.Text = "Edit Class"
        ModalClassSaveBtn.Content = "Save Changes"
        ModalCourseCodeBox.Text = rowView("CourseCode").ToString()
        ModalClassCodeBox.Text = rowView("ClassCode").ToString()
        ModalClassNameBox.Text = rowView("ClassName").ToString()
        ModalClassDescBox.Text = rowView("Description").ToString()
        ModalClassInstructorCombo.SelectedValue = Convert.ToInt32(rowView("InstructorId"))
        ModalClassStatusCombo.SelectedIndex = If(rowView("Status").ToString() = "ACTIVE", 0, 1)
        ClassModalOverlay.Visibility = Visibility.Visible
    End Sub

    Private Sub CancelClassModal_Click(sender As Object, e As RoutedEventArgs)
        ClassModalOverlay.Visibility = Visibility.Collapsed
    End Sub

    Private Sub SaveClassModal_Click(sender As Object, e As RoutedEventArgs)
        If ModalClassInstructorCombo.SelectedValue Is Nothing Then
            MessageBox.Show("Please select an active instructor.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Dim isActive As Boolean = (ModalClassStatusCombo.SelectedIndex = 0)
            _viewModel.SaveCourse(editingCourseId,
                                  ModalCourseCodeBox.Text,
                                  ModalClassCodeBox.Text,
                                  ModalClassNameBox.Text,
                                  ModalClassDescBox.Text,
                                  Convert.ToInt32(ModalClassInstructorCombo.SelectedValue),
                                  isActive)

            ClassModalOverlay.Visibility = Visibility.Collapsed
            LoadCoursesFromDatabase()
            RefreshCoursesGrid()
            StatusText.Text = If(editingCourseId.HasValue, "Class updated successfully.", "New class created successfully.")
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Class Save Error", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    ' =========================================================================
    ' 5. PROFILE & PHOTO UPLOAD LOGIC
    ' =========================================================================
    Private Sub LoadAdminHeaderPhoto()
        Try
            Dim photoPath = _viewModel.GetAdminProfile().ProfilePhotoPath
            If String.IsNullOrWhiteSpace(photoPath) OrElse Not File.Exists(photoPath) Then Return

            Dim photo = ProfilePhotoStore.Load(File.ReadAllBytes(photoPath))
            If photo IsNot Nothing Then
                ApplicationServices.Current.Session.SetProfilePhoto(photo)
            End If
        Catch
        End Try
    End Sub

    Private Sub LoadProfileView()
        Try
            Dim profile = _viewModel.GetAdminProfile()
            ProfileCardNameText.Text = profile.FullName
            ProfileAdminIdText.Text = $"ADMIN ID: {profile.LoginCode}"

            Dim name = profile.Name
            ProfFirstNameLabel.Text = name.FirstName.ToUpper()
            ProfFirstNameBox.Text = name.FirstName
            ProfMiddleNameLabel.Text = If(String.IsNullOrWhiteSpace(name.MiddleName), "Not set", name.MiddleName.ToUpper())
            ProfMiddleNameBox.Text = name.MiddleName
            ProfLastNameLabel.Text = name.LastName.ToUpper()
            ProfLastNameBox.Text = name.LastName

            ProfEmailLabel.Text = If(String.IsNullOrWhiteSpace(profile.Email), "Not set", profile.Email)
            ProfEmailBox.Text = profile.Email

            ProfContactLabel.Text = If(String.IsNullOrWhiteSpace(profile.ContactNumber), "Not set", profile.ContactNumber)
            ProfContactBox.Text = profile.ContactNumber

            ProfDepartmentLabel.Text = profile.Department
            ProfDepartmentBox.Text = profile.Department

            ProfPositionLabel.Text = profile.PositionTitle
            ProfPositionBox.Text = profile.PositionTitle

            ProfCampusLabel.Text = profile.Campus.ToUpper()
            ProfCampusBox.Text = profile.Campus

            If Not String.IsNullOrWhiteSpace(profile.ProfilePhotoPath) AndAlso File.Exists(profile.ProfilePhotoPath) Then
                Dim bitmap As New BitmapImage()
                bitmap.BeginInit()
                bitmap.CacheOption = BitmapCacheOption.OnLoad
                bitmap.UriSource = New Uri(profile.ProfilePhotoPath, UriKind.Absolute)
                bitmap.EndInit()
                ProfileImageBrush.ImageSource = bitmap
            Else
                ProfileImageBrush.ImageSource = Nothing
            End If

            SetProfileEditMode(False)
        Catch ex As Exception
            StatusText.Text = "Unable to load profile: " & ex.Message
        End Try
    End Sub

    Private Sub EditProfile_Click(sender As Object, e As RoutedEventArgs)
        SetProfileEditMode(True)
    End Sub

    Private Sub SaveProfile_Click(sender As Object, e As RoutedEventArgs)
        Try
            _viewModel.SaveAdminProfile(New PersonName With {
                                            .FirstName = ProfFirstNameBox.Text,
                                            .MiddleName = ProfMiddleNameBox.Text,
                                            .LastName = ProfLastNameBox.Text
                                        },
                                        ProfEmailBox.Text,
                                        ProfContactBox.Text,
                                        ProfDepartmentBox.Text,
                                        ProfPositionBox.Text,
                                        ProfCampusBox.Text)
            LoadProfileView()
            StatusText.Text = "Profile information updated successfully."
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Profile Save Error", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Sub ChangeProfilePhoto_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog With {
            .Title = "Select Profile Photo",
            .Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
        }

        If dialog.ShowDialog() = True Then
            Try
                _viewModel.SaveAdminPhoto(dialog.FileName)
                LoadProfileView()
                StatusText.Text = "Profile photo updated successfully."
            Catch ex As Exception
                MessageBox.Show(ex.Message, "Photo Upload Error", MessageBoxButton.OK, MessageBoxImage.Warning)
            End Try
        End If
    End Sub

    Private Sub SetProfileEditMode(isEditing As Boolean)
        EditProfileButton.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        SaveProfileButton.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)

        ProfFirstNameLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfFirstNameBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)
        ProfMiddleNameLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfMiddleNameBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)
        ProfLastNameLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfLastNameBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)

        ProfEmailLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfEmailBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)

        ProfContactLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfContactBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)

        ProfDepartmentLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfDepartmentBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)

        ProfPositionLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfPositionBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)

        ProfCampusLabel.Visibility = If(isEditing, Visibility.Collapsed, Visibility.Visible)
        ProfCampusBox.Visibility = If(isEditing, Visibility.Visible, Visibility.Collapsed)
    End Sub

End Class