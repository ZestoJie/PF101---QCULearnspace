Imports System.Data
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class CoursesViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _courses As DataTable
    Private _searchText As String
    Private _joinClassCode As String
    Private _statusText As String

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation
        HomeCommand = New RelayCommand(Sub(parameter) _navigation.NavigateHome())
        MaterialsCommand = New RelayCommand(Sub(parameter) OpenSection("materials"))
        AnnouncementsCommand = New RelayCommand(Sub(parameter) OpenSection("announcements"))
        ActivitiesCommand = New RelayCommand(Sub(parameter) OpenSection("activities"))
        BookingCommand = New RelayCommand(Sub(parameter) OpenSection("booking"))
        JoinClassCommand = New RelayCommand(Sub(parameter) JoinClass(), Function(parameter) Not IsTeacher)
        CreateCourseCommand = New RelayCommand(Sub(parameter) RaiseEvent CreateCourseRequested(Me, EventArgs.Empty), Function(parameter) IsTeacher)
        CopyInviteCodeCommand = New RelayCommand(Sub(parameter) CopyInviteCode(TryCast(parameter, DataRowView)), Function(parameter) IsTeacher)
        OpenCourseCommand = New RelayCommand(Sub(parameter) OpenCourse(TryCast(parameter, DataRowView)))

        LoadCourses()
    End Sub

    Public ReadOnly Property HomeCommand As RelayCommand
    Public ReadOnly Property MaterialsCommand As RelayCommand
    Public ReadOnly Property AnnouncementsCommand As RelayCommand
    Public ReadOnly Property ActivitiesCommand As RelayCommand
    Public ReadOnly Property BookingCommand As RelayCommand
    Public ReadOnly Property JoinClassCommand As RelayCommand
    Public ReadOnly Property CreateCourseCommand As RelayCommand
    Public ReadOnly Property CopyInviteCodeCommand As RelayCommand
    Public ReadOnly Property OpenCourseCommand As RelayCommand

    Public Event CreateCourseRequested As EventHandler
    Public Event InviteCodeCopyRequested As EventHandler(Of InviteCodeEventArgs)

    Public ReadOnly Property IsTeacher As Boolean
        Get
            Dim user = _session.CurrentUser
            Return user IsNot Nothing AndAlso (user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) OrElse user.Role.Equals("admin", StringComparison.OrdinalIgnoreCase))
        End Get
    End Property

    Public ReadOnly Property TeacherVisibility As Visibility
        Get
            Return If(IsTeacher, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property StudentVisibility As Visibility
        Get
            Return If(IsTeacher, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property Courses As DataView
        Get
            Return If(_courses Is Nothing, Nothing, _courses.DefaultView)
        End Get
    End Property

    Public Property SearchText As String
        Get
            Return _searchText
        End Get
        Set(value As String)
            If SetProperty(_searchText, value) Then ApplyFilter()
        End Set
    End Property

    Public Property JoinClassCode As String
        Get
            Return _joinClassCode
        End Get
        Set(value As String)
            SetProperty(_joinClassCode, value)
        End Set
    End Property

    Public Property StatusText As String
        Get
            Return _statusText
        End Get
        Set(value As String)
            SetProperty(_statusText, value)
        End Set
    End Property

    Public Sub ReloadCourses()
        LoadCourses()
    End Sub

    Private Sub LoadCourses()
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Dim sql As String
                If IsTeacher Then
                    sql = "SELECT c.course_id AS CourseId, c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, " &
                          "'Not specified' AS Schedule, i.full_name AS InstructorName, '' AS Progress, " &
                          "(SELECT COUNT(*) FROM course_members students WHERE students.course_id = c.course_id AND students.role_in_course = 'student') AS StudentCount " &
                          "FROM courses c INNER JOIN users i ON i.user_id = c.instructor_id " &
                          "WHERE c.instructor_id = @user_id ORDER BY c.course_name"
                Else
                    sql = "SELECT c.course_id AS CourseId, c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, " &
                          "'Not specified' AS Schedule, i.full_name AS InstructorName, " &
                          "CONCAT(COALESCE(ROUND(100 * (SELECT COUNT(*) FROM submissions s INNER JOIN activities sa ON sa.activity_id = s.activity_id WHERE sa.course_id = c.course_id AND s.user_id = @user_id) / NULLIF((SELECT COUNT(*) FROM activities aa WHERE aa.course_id = c.course_id), 0), 0), 0), '%') AS Progress, " &
                          "(SELECT COUNT(*) FROM course_members students WHERE students.course_id = c.course_id AND students.role_in_course = 'student') AS StudentCount " &
                          "FROM course_members cm INNER JOIN courses c ON c.course_id = cm.course_id INNER JOIN users i ON i.user_id = c.instructor_id " &
                          "WHERE cm.user_id = @user_id ORDER BY c.course_name"
                End If

                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    Using adapter As New MySqlDataAdapter(cmd)
                        _courses = New DataTable()
                        adapter.Fill(_courses)
                    End Using
                End Using
            End Using

            OnPropertyChanged(NameOf(Courses))
            ApplyFilter()
            StatusText = String.Empty
        Catch ex As Exception
            StatusText = "Unable to load classes: " & ex.Message
        End Try
    End Sub

    Private Sub ApplyFilter()
        If _courses Is Nothing Then Return

        Dim text = If(SearchText, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(text) Then
            _courses.DefaultView.RowFilter = String.Empty
        Else
            Dim escapedText = text.Replace("'", "''").Replace("[", "[[]").Replace("]", "[]]").Replace("%", "[%]").Replace("*", "[*]")
            _courses.DefaultView.RowFilter = $"CourseCode LIKE '%{escapedText}%' OR CourseName LIKE '%{escapedText}%' OR ClassCode LIKE '%{escapedText}%' OR InstructorName LIKE '%{escapedText}%'"
        End If
    End Sub

    Private Sub JoinClass()
        StatusText = String.Empty
        If String.IsNullOrWhiteSpace(JoinClassCode) Then
            StatusText = "Enter a class code."
            Return
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Dim courseId As Object
                Using find As New MySqlCommand("SELECT course_id FROM courses WHERE class_code = @class_code", conn)
                    find.Parameters.AddWithValue("@class_code", JoinClassCode.Trim())
                    courseId = find.ExecuteScalar()
                End Using

                If courseId Is Nothing OrElse courseId Is DBNull.Value Then
                    Throw New ArgumentException("Class code was not found.")
                End If

                Using join As New MySqlCommand("INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'student', NOW())", conn)
                    join.Parameters.AddWithValue("@course_id", courseId)
                    join.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    join.ExecuteNonQuery()
                End Using
            End Using

            StatusText = "You joined the class."
            LoadCourses()
        Catch ex As Exception
            StatusText = ex.Message
        End Try
    End Sub

    Private Sub CopyInviteCode(row As DataRowView)
        If row Is Nothing Then
            StatusText = "Select one of your classes first."
            Return
        End If

        RaiseEvent InviteCodeCopyRequested(Me, New InviteCodeEventArgs(row("ClassCode").ToString()))
    End Sub

    Private Sub OpenCourse(row As DataRowView)
        If row Is Nothing Then Return
        _navigation.ShowDialog(New ClassDetailsWindow(row("CourseCode").ToString()))
    End Sub

    Private Sub OpenSection(section As String)
        _navigation.Navigate(New StudentSectionWindow(section))
    End Sub
End Class

Public Class InviteCodeEventArgs
    Inherits EventArgs

    Public Sub New(inviteCode As String)
        Me.InviteCode = inviteCode
    End Sub

    Public ReadOnly Property InviteCode As String
End Class
