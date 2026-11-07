Imports System.Windows
Imports System.Data
Imports System.Globalization
Imports MySql.Data.MySqlClient

Public Class StudentSectionViewModel
    Inherits ViewModelBase

    Private ReadOnly _section As String
    Private ReadOnly _session As SessionService
    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _navigation As INavigationService
    Private _statusMessage As String
    Private _searchText As String
    Private _submissionActivityId As String
    Private _submissionFilePath As String
    Private _submissionContent As String
    Private _facilityId As String
    Private _reservationDate As String
    Private _reservationStart As String
    Private _reservationEnd As String
    Private _reservationPurpose As String
    Private _materialCourseId As Integer?
    Private _materialTitle As String
    Private _materialDescription As String
    Private _materialPath As String
    Private _announcementCourseId As Integer?
    Private _announcementTitle As String
    Private _announcementContent As String
    Private _activityCourseId As Integer?
    Private _activityTitle As String
    Private _activityDescription As String
    Private _activityType As String
    Private _activityDueDate As String
    Private _activityMaxScore As String
    Private _gradeActivityId As String
    Private _gradeUserId As String
    Private _gradeScore As String
    Private _sectionTable As DataTable
    Private _facilityTable As DataTable
    Private _courseOptions As DataTable

    Public Sub New(section As String,
                   session As SessionService,
                   connectionFactory As IDbConnectionFactory,
                   navigation As INavigationService)
        If String.IsNullOrWhiteSpace(section) Then Throw New ArgumentException("A section name is required.", NameOf(section))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _section = section.ToLowerInvariant()
        _session = session
        _connectionFactory = connectionFactory
        _navigation = navigation

        HomeCommand = New RelayCommand(Sub(parameter) _navigation.NavigateHome())
        CoursesCommand = New RelayCommand(Sub(parameter) _navigation.Navigate(New CoursesWindow()))
        OpenSectionCommand = New RelayCommand(Sub(parameter) _navigation.Navigate(New StudentSectionWindow(CStr(parameter))))
        ProfileCommand = New RelayCommand(Sub(parameter) _navigation.ShowDialog(New ProfileWindow()))
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                         End Sub)
        SubmitAssignmentCommand = New RelayCommand(Sub(parameter) SubmitAssignment())
        SubmitBookingCommand = New RelayCommand(Sub(parameter) SubmitBooking())
        UploadMaterialCommand = New RelayCommand(Sub(parameter) UploadMaterial())
        PostAnnouncementCommand = New RelayCommand(Sub(parameter) PostAnnouncement())
        CreateActivityCommand = New RelayCommand(Sub(parameter) CreateActivity())
        GradeSubmissionCommand = New RelayCommand(Sub(parameter) GradeSubmission())
        LoadFacultyCourseOptions()
        LoadSectionData()
    End Sub

    Public ReadOnly Property HomeCommand As RelayCommand
    Public ReadOnly Property CoursesCommand As RelayCommand
    Public ReadOnly Property OpenSectionCommand As RelayCommand
    Public ReadOnly Property ProfileCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand
    Public ReadOnly Property SubmitAssignmentCommand As RelayCommand
    Public ReadOnly Property SubmitBookingCommand As RelayCommand
    Public ReadOnly Property UploadMaterialCommand As RelayCommand
    Public ReadOnly Property PostAnnouncementCommand As RelayCommand
    Public ReadOnly Property CreateActivityCommand As RelayCommand
    Public ReadOnly Property GradeSubmissionCommand As RelayCommand

    Public Event ReloadRequested As EventHandler

    Public Sub ReloadSectionData()
        LoadSectionData()
    End Sub

    Public ReadOnly Property SectionData As DataView
        Get
            Return If(_sectionTable Is Nothing, Nothing, _sectionTable.DefaultView)
        End Get
    End Property

    Public ReadOnly Property FacilityData As DataView
        Get
            Return If(_facilityTable Is Nothing, Nothing, _facilityTable.DefaultView)
        End Get
    End Property

    Public ReadOnly Property CourseOptions As DataView
        Get
            Return If(_courseOptions Is Nothing, Nothing, _courseOptions.DefaultView)
        End Get
    End Property

    Public Property StatusMessage As String
        Get
            Return _statusMessage
        End Get
        Set(value As String)
            SetProperty(_statusMessage, value)
        End Set
    End Property

    Public Property SearchText As String
        Get
            Return _searchText
        End Get
        Set(value As String)
            If SetProperty(_searchText, value) Then ApplyFilter()
        End Set
    End Property

    Public Property SubmissionActivityId As String
        Get
            Return _submissionActivityId
        End Get
        Set(value As String)
            SetProperty(_submissionActivityId, value)
        End Set
    End Property

    Public Property SubmissionFilePath As String
        Get
            Return _submissionFilePath
        End Get
        Set(value As String)
            SetProperty(_submissionFilePath, value)
        End Set
    End Property

    Public Property SubmissionContent As String
        Get
            Return _submissionContent
        End Get
        Set(value As String)
            SetProperty(_submissionContent, value)
        End Set
    End Property

    Public Property FacilityId As String
        Get
            Return _facilityId
        End Get
        Set(value As String)
            SetProperty(_facilityId, value)
        End Set
    End Property

    Public Property ReservationDate As String
        Get
            Return _reservationDate
        End Get
        Set(value As String)
            SetProperty(_reservationDate, value)
        End Set
    End Property

    Public Property ReservationStart As String
        Get
            Return _reservationStart
        End Get
        Set(value As String)
            SetProperty(_reservationStart, value)
        End Set
    End Property

    Public Property ReservationEnd As String
        Get
            Return _reservationEnd
        End Get
        Set(value As String)
            SetProperty(_reservationEnd, value)
        End Set
    End Property

    Public Property ReservationPurpose As String
        Get
            Return _reservationPurpose
        End Get
        Set(value As String)
            SetProperty(_reservationPurpose, value)
        End Set
    End Property

    Public Property MaterialCourseId As Integer?
        Get
            Return _materialCourseId
        End Get
        Set(value As Integer?)
            SetProperty(_materialCourseId, value)
        End Set
    End Property

    Public Property MaterialTitle As String
        Get
            Return _materialTitle
        End Get
        Set(value As String)
            SetProperty(_materialTitle, value)
        End Set
    End Property

    Public Property MaterialDescription As String
        Get
            Return _materialDescription
        End Get
        Set(value As String)
            SetProperty(_materialDescription, value)
        End Set
    End Property

    Public Property MaterialPath As String
        Get
            Return _materialPath
        End Get
        Set(value As String)
            SetProperty(_materialPath, value)
        End Set
    End Property

    Public Property AnnouncementCourseId As Integer?
        Get
            Return _announcementCourseId
        End Get
        Set(value As Integer?)
            SetProperty(_announcementCourseId, value)
        End Set
    End Property

    Public Property AnnouncementTitle As String
        Get
            Return _announcementTitle
        End Get
        Set(value As String)
            SetProperty(_announcementTitle, value)
        End Set
    End Property

    Public Property AnnouncementContent As String
        Get
            Return _announcementContent
        End Get
        Set(value As String)
            SetProperty(_announcementContent, value)
        End Set
    End Property

    Public Property ActivityCourseId As Integer?
        Get
            Return _activityCourseId
        End Get
        Set(value As Integer?)
            SetProperty(_activityCourseId, value)
        End Set
    End Property

    Public Property ActivityTitle As String
        Get
            Return _activityTitle
        End Get
        Set(value As String)
            SetProperty(_activityTitle, value)
        End Set
    End Property

    Public Property ActivityDescription As String
        Get
            Return _activityDescription
        End Get
        Set(value As String)
            SetProperty(_activityDescription, value)
        End Set
    End Property

    Public Property ActivityType As String
        Get
            Return _activityType
        End Get
        Set(value As String)
            SetProperty(_activityType, value)
        End Set
    End Property

    Public Property ActivityDueDate As String
        Get
            Return _activityDueDate
        End Get
        Set(value As String)
            SetProperty(_activityDueDate, value)
        End Set
    End Property

    Public Property ActivityMaxScore As String
        Get
            Return _activityMaxScore
        End Get
        Set(value As String)
            SetProperty(_activityMaxScore, value)
        End Set
    End Property

    Public Property GradeActivityId As String
        Get
            Return _gradeActivityId
        End Get
        Set(value As String)
            SetProperty(_gradeActivityId, value)
        End Set
    End Property

    Public Property GradeUserId As String
        Get
            Return _gradeUserId
        End Get
        Set(value As String)
            SetProperty(_gradeUserId, value)
        End Set
    End Property

    Public Property GradeScore As String
        Get
            Return _gradeScore
        End Get
        Set(value As String)
            SetProperty(_gradeScore, value)
        End Set
    End Property

    Public ReadOnly Property Title As String
        Get
            Select Case _section
                Case "materials" : Return "Learning Materials"
                Case "announcements" : Return "Announcements"
                Case "activities" : Return "Activities"
                Case "submissions" : Return "Submissions"
                Case "booking" : Return "Faculty Booking"
                Case "reservations" : Return "My Reservations"
                Case Else : Return String.Empty
            End Select
        End Get
    End Property

    Public ReadOnly Property Subtitle As String
        Get
            Select Case _section
                Case "materials" : Return "Access your class materials and resources"
                Case "announcements" : Return "View important updates and announcements"
                Case "activities" : Return "View and submit your class assignments"
                Case "submissions" : Return "Track your submitted assignments"
                Case "booking" : Return "Book campus facilities for academic and learning needs"
                Case "reservations" : Return "View and manage your facility bookings"
                Case Else : Return String.Empty
            End Select
        End Get
    End Property

    Public ReadOnly Property BookingPanelVisibility As Visibility
        Get
            Return SectionVisibility("booking")
        End Get
    End Property

    Public ReadOnly Property SubmissionPanelVisibility As Visibility
        Get
            Return If(_section = "submissions" AndAlso Not IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property MaterialPanelVisibility As Visibility
        Get
            Return If(_section = "materials" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property AnnouncementPanelVisibility As Visibility
        Get
            Return If(_section = "announcements" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property ActivityPanelVisibility As Visibility
        Get
            Return If(_section = "activities" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property GradePanelVisibility As Visibility
        Get
            Return If(_section = "submissions" AndAlso IsFaculty(), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property FilterBarVisibility As Visibility
        Get
            Return If(_section = "booking", Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public Function IsFaculty() As Boolean
        Dim user = _session.CurrentUser
        Return user IsNot Nothing AndAlso user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase)
    End Function

    Public Function IsAdmin() As Boolean
        Dim user = _session.CurrentUser
        Return user IsNot Nothing AndAlso user.Role.Equals("admin", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Sub SubmitAssignment()
        Try
            Dim activityId = RequiredInt(SubmissionActivityId, "Activity ID")
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using membership As New MySqlCommand("SELECT COUNT(*) FROM activities a INNER JOIN course_members cm ON cm.course_id = a.course_id WHERE a.activity_id = @activity_id AND cm.user_id = @user_id AND cm.role_in_course = 'student'", conn)
                    membership.Parameters.AddWithValue("@activity_id", activityId)
                    membership.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    If Convert.ToInt32(membership.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("Join the class before submitting this assignment.")
                End Using
                Using cmd As New MySqlCommand("INSERT INTO submissions (activity_id, user_id, file_path, content, submitted_at, status) VALUES (@activity_id, @user_id, @file_path, @content, NOW(), 'submitted') ON DUPLICATE KEY UPDATE file_path = @file_path, content = @content, submitted_at = NOW(), status = 'submitted'", conn)
                    cmd.Parameters.AddWithValue("@activity_id", activityId)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    cmd.Parameters.AddWithValue("@file_path", If(SubmissionFilePath, String.Empty).Trim())
                    cmd.Parameters.AddWithValue("@content", If(SubmissionContent, String.Empty).Trim())
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            StatusMessage = "Assignment submitted successfully."
            RaiseEvent ReloadRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub SubmitBooking()
        Try
            Dim selectedFacilityId = RequiredInt(FacilityId, "Facility ID")
            Dim dateValue As DateTime
            Dim startValue As DateTime
            Dim endValue As DateTime
            If Not DateTime.TryParseExact(If(ReservationDate, String.Empty).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, dateValue) Then Throw New ArgumentException("Use yyyy-MM-dd for the date.")
            If Not DateTime.TryParse(If(ReservationStart, String.Empty).Trim(), startValue) OrElse Not DateTime.TryParse(If(ReservationEnd, String.Empty).Trim(), endValue) Then Throw New ArgumentException("Enter valid start and end times.")
            If endValue.TimeOfDay <= startValue.TimeOfDay Then Throw New ArgumentException("End time must be after start time.")
            If dateValue.Date < Date.Today Then Throw New ArgumentException("Choose today or a future date.")
            If dateValue.Date = Date.Today AndAlso startValue.TimeOfDay <= DateTime.Now.TimeOfDay Then Throw New ArgumentException("Choose a start time that has not passed.")
            If String.IsNullOrWhiteSpace(ReservationPurpose) Then Throw New ArgumentException("Enter the purpose of the reservation.")

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using transaction As MySqlTransaction = conn.BeginTransaction()
                    Using facilityLock As New MySqlCommand("SELECT facility_id FROM facilities WHERE facility_id = @facility_id AND is_active = 1 FOR UPDATE", conn, transaction)
                        facilityLock.Parameters.AddWithValue("@facility_id", selectedFacilityId)
                        If facilityLock.ExecuteScalar() Is Nothing Then Throw New ArgumentException("Select an active facility.")
                    End Using
                    Using conflict As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility AND reservation_date = @date AND status IN ('pending', 'approved') AND start_time < @end AND end_time > @start", conn, transaction)
                        conflict.Parameters.AddWithValue("@facility", selectedFacilityId)
                        conflict.Parameters.AddWithValue("@date", dateValue.Date)
                        conflict.Parameters.AddWithValue("@start", startValue.TimeOfDay)
                        conflict.Parameters.AddWithValue("@end", endValue.TimeOfDay)
                        If Convert.ToInt32(conflict.ExecuteScalar()) > 0 Then Throw New ArgumentException("The facility is already requested or approved for that time.")
                    End Using
                    Using cmd As New MySqlCommand("INSERT INTO reservations (facility_id, user_id, reservation_date, start_time, end_time, purpose, status, created_at, updated_at) VALUES (@facility, @user_id, @date, @start, @end, @purpose, 'pending', NOW(), NOW())", conn, transaction)
                        cmd.Parameters.AddWithValue("@facility", selectedFacilityId)
                        cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                        cmd.Parameters.AddWithValue("@date", dateValue.Date)
                        cmd.Parameters.AddWithValue("@start", startValue.TimeOfDay)
                        cmd.Parameters.AddWithValue("@end", endValue.TimeOfDay)
                        cmd.Parameters.AddWithValue("@purpose", ReservationPurpose.Trim())
                        cmd.ExecuteNonQuery()
                    End Using
                    transaction.Commit()
                End Using
            End Using
            StatusMessage = "Booking request submitted and pending administrator approval."
            RaiseEvent ReloadRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub UploadMaterial()
        Try
            Dim courseId = SelectedCourseId(MaterialCourseId)
            EnsureTeacherOwnsCourse(courseId)
            Dim path = If(MaterialPath, String.Empty).Trim()
            Execute("INSERT INTO learning_materials (course_id, uploaded_by, title, description, file_path, file_type, uploaded_at) VALUES (@course_id, @user_id, @title, @description, @path, @type, NOW())",
                    New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", _session.CurrentUser.UserId), New MySqlParameter("@title", If(MaterialTitle, String.Empty).Trim()), New MySqlParameter("@description", If(MaterialDescription, String.Empty).Trim()), New MySqlParameter("@path", path), New MySqlParameter("@type", IO.Path.GetExtension(path)))
            StatusMessage = "Learning material uploaded."
            RaiseEvent ReloadRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub PostAnnouncement()
        Try
            Dim courseId = SelectedCourseId(AnnouncementCourseId)
            EnsureTeacherOwnsCourse(courseId)
            Execute("INSERT INTO announcements (course_id, posted_by, title, content, is_active, created_at, updated_at) VALUES (@course_id, @user_id, @title, @content, 1, NOW(), NOW())",
                    New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", _session.CurrentUser.UserId), New MySqlParameter("@title", If(AnnouncementTitle, String.Empty).Trim()), New MySqlParameter("@content", If(AnnouncementContent, String.Empty).Trim()))
            StatusMessage = "Announcement posted."
            RaiseEvent ReloadRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub CreateActivity()
        Try
            Dim dueDate As DateTime
            If Not DateTime.TryParse(If(ActivityDueDate, String.Empty).Trim(), dueDate) Then Throw New ArgumentException("Due date must be a valid date and time.")
            Dim score As Decimal
            If Not Decimal.TryParse(If(ActivityMaxScore, String.Empty).Trim(), score) Then Throw New ArgumentException("Maximum score must be a number.")
            Dim courseId = SelectedCourseId(ActivityCourseId)
            EnsureTeacherOwnsCourse(courseId)
            Execute("INSERT INTO activities (course_id, created_by, title, description, type, due_date, max_score, created_at) VALUES (@course_id, @user_id, @title, @description, @type, @due_date, @max_score, NOW())",
                    New MySqlParameter("@course_id", courseId), New MySqlParameter("@user_id", _session.CurrentUser.UserId), New MySqlParameter("@title", If(ActivityTitle, String.Empty).Trim()), New MySqlParameter("@description", If(ActivityDescription, String.Empty).Trim()), New MySqlParameter("@type", If(ActivityType, String.Empty).Trim()), New MySqlParameter("@due_date", dueDate), New MySqlParameter("@max_score", score))
            StatusMessage = "Activity created."
            RaiseEvent ReloadRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub GradeSubmission()
        Try
            Dim activityId = RequiredInt(GradeActivityId, "Activity ID")
            Dim studentId = RequiredInt(GradeUserId, "Student ID")
            Dim grade As Decimal
            If Not Decimal.TryParse(If(GradeScore, String.Empty).Trim(), grade) Then Throw New ArgumentException("Grade must be a number.")
            If Not IsAdmin() Then EnsureTeacherOwnsActivity(activityId)
            Execute("UPDATE submissions SET grade = @grade, status = 'graded' WHERE activity_id = @activity_id AND user_id = @user_id",
                    New MySqlParameter("@grade", grade), New MySqlParameter("@activity_id", activityId), New MySqlParameter("@user_id", studentId))
            StatusMessage = "Submission graded."
            RaiseEvent ReloadRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Function SelectedCourseId(courseId As Integer?) As Integer
        If Not courseId.HasValue Then Throw New ArgumentException("Select one of your classes.")
        Return courseId.Value
    End Function

    Private Function RequiredInt(value As String, fieldName As String) As Integer
        Dim result As Integer
        If Not Integer.TryParse(value, result) Then Throw New ArgumentException(fieldName & " must be a number.")
        Return result
    End Function

    Private Function Execute(sql As String, ParamArray parameters() As MySqlParameter) As Integer
        Using conn = _connectionFactory.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    Private Sub EnsureTeacherOwnsCourse(courseId As Integer)
        If IsAdmin() Then Return
        Using conn = _connectionFactory.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand("SELECT COUNT(*) FROM courses WHERE course_id = @course_id AND instructor_id = @user_id", conn)
                cmd.Parameters.AddWithValue("@course_id", courseId)
                cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("You can only manage your own classes.")
            End Using
        End Using
    End Sub

    Private Sub LoadFacultyCourseOptions()
        If Not IsFaculty() Then Return

        Try
            _courseOptions = Query("SELECT course_id AS CourseId, CONCAT(course_name, ' (', course_code, ')') AS CourseLabel FROM courses WHERE instructor_id = @user_id ORDER BY course_name",
                                   New MySqlParameter("@user_id", _session.CurrentUser.UserId))
            OnPropertyChanged(NameOf(CourseOptions))
        Catch ex As Exception
            StatusMessage = "Unable to load your classes: " & ex.Message
        End Try
    End Sub

    Private Sub LoadSectionData()
        Try
            Select Case _section
                Case "materials"
                    _sectionTable = Query("SELECT c.course_code AS Course, lm.title AS 'File Title', lm.file_type AS Type, u.full_name AS 'Uploaded By', lm.uploaded_at AS Date, lm.file_path AS FilePath FROM learning_materials lm INNER JOIN courses c ON c.course_id = lm.course_id INNER JOIN users u ON u.user_id = lm.uploaded_by INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id ORDER BY lm.uploaded_at DESC",
                                          New MySqlParameter("@user_id", _session.CurrentUser.UserId))
                Case "announcements"
                    _sectionTable = Query("SELECT c.course_name AS Course, a.title AS Title, u.full_name AS Author, a.created_at AS Date, IF(a.is_active = 1, 'Active', 'Archived') AS Status, a.content AS Content FROM announcements a INNER JOIN courses c ON c.course_id = a.course_id INNER JOIN users u ON u.user_id = a.posted_by INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id ORDER BY a.created_at DESC",
                                          New MySqlParameter("@user_id", _session.CurrentUser.UserId))
                Case "activities"
                    _sectionTable = Query("SELECT a.activity_id AS ID, a.title AS Title, c.course_code AS Course, a.due_date AS 'Due Date', IF(a.due_date < NOW(), 'Pending', 'Open') AS Status, a.max_score AS 'Max Score' FROM activities a INNER JOIN courses c ON c.course_id = a.course_id INNER JOIN course_members cm ON cm.course_id = c.course_id AND cm.user_id = @user_id ORDER BY a.due_date",
                                          New MySqlParameter("@user_id", _session.CurrentUser.UserId))
                Case "submissions"
                    If IsFaculty() Then
                        _sectionTable = Query("SELECT s.submission_id AS ID, u.full_name AS Student, a.title AS Assignment, c.course_code AS Course, s.submitted_at AS 'Submitted Date', s.status AS Status, COALESCE(s.grade, '--') AS Grade, s.file_path AS FilePath FROM submissions s INNER JOIN users u ON u.user_id = s.user_id INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id WHERE c.instructor_id = @user_id ORDER BY s.submitted_at DESC",
                                              New MySqlParameter("@user_id", _session.CurrentUser.UserId))
                    Else
                        _sectionTable = Query("SELECT s.submission_id AS ID, a.title AS Title, c.course_code AS Course, s.submitted_at AS 'Submitted Date', s.status AS Status, COALESCE(s.grade, '--') AS Grade, s.file_path AS FilePath FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id WHERE s.user_id = @user_id ORDER BY s.submitted_at DESC",
                                              New MySqlParameter("@user_id", _session.CurrentUser.UserId))
                    End If
                Case "booking"
                    _facilityTable = Query("SELECT facility_id AS ID, name AS Facility, type AS Type, capacity AS Capacity, location AS Location, description AS Description FROM facilities WHERE is_active = 1 ORDER BY name")
                    FacilityId = String.Empty
                    StatusMessage = If(_facilityTable.Rows.Count = 0,
                                       "No active facilities are available. Contact an administrator to add or activate a facility.",
                                       _facilityTable.Rows.Count.ToString() & " active facilities available. Select one to book.")
                    OnPropertyChanged(NameOf(FacilityData))
                Case "reservations"
                    _sectionTable = Query("SELECT r.reservation_id AS ID, f.name AS Facility, r.reservation_date AS 'Date', CONCAT(r.start_time, ' - ', r.end_time) AS 'Time', r.purpose AS Purpose, r.status AS Status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id WHERE r.user_id = @user_id ORDER BY r.reservation_date, r.start_time",
                                          New MySqlParameter("@user_id", _session.CurrentUser.UserId))
            End Select

            OnPropertyChanged(NameOf(SectionData))
            ApplyFilter()
        Catch ex As Exception
            StatusMessage = "Unable to load this section: " & ex.Message
        End Try
    End Sub

    Private Function Query(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn = _connectionFactory.CreateConnection()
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

    Private Sub ApplyFilter()
        If _sectionTable Is Nothing Then Return

        Dim term = If(SearchText, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(term) Then
            _sectionTable.DefaultView.RowFilter = String.Empty
            Return
        End If

        Dim escapedTerm = term.Replace("'", "''").Replace("[", "[[]").Replace("]", "[]]").Replace("%", "[%]").Replace("*", "[*]")
        Dim filters As New List(Of String)()
        For Each column As DataColumn In _sectionTable.Columns
            If column.DataType Is GetType(String) Then filters.Add("[" & column.ColumnName.Replace("]", "]]") & "] LIKE '%" & escapedTerm & "%'")
        Next
        _sectionTable.DefaultView.RowFilter = String.Join(" OR ", filters)
    End Sub

    Private Sub EnsureTeacherOwnsActivity(activityId As Integer)
        Using conn = _connectionFactory.CreateConnection()
            conn.Open()
            Using owner As New MySqlCommand("SELECT COUNT(*) FROM activities a INNER JOIN courses c ON c.course_id = a.course_id WHERE a.activity_id = @activity_id AND c.instructor_id = @user_id", conn)
                owner.Parameters.AddWithValue("@activity_id", activityId)
                owner.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                If Convert.ToInt32(owner.ExecuteScalar()) = 0 Then Throw New UnauthorizedAccessException("You can only grade assignments in your own classes.")
            End Using
        End Using
    End Sub

    Private Function SectionVisibility(section As String) As Visibility
        Return If(_section = section, Visibility.Visible, Visibility.Collapsed)
    End Function
End Class
