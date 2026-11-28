Imports System.Data
Imports System.Windows
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports MySql.Data.MySqlClient

Public Class CoursesViewModel
    Inherits ViewModelBase

    Private Shared ReadOnly ClassIcons As String() = {
        ChrW(&HE8A5),
        ChrW(&HE943),
        ChrW(&HE9D2),
        ChrW(&HE968),
        ChrW(&HE790)
    }

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _courses As DataTable
    Private _searchText As String
    Private _statusText As String
    Private _joinClassCode As String
    Private _isJoinPopupOpen As Boolean
    Private _isCreatePopupOpen As Boolean

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation
        JoinClassCommand = New RelayCommand(Sub(parameter) OpenJoinPopup(), Function(parameter) Not IsTeacher)
        ConfirmJoinCommand = New RelayCommand(Sub(parameter) ConfirmJoin())
        CreateCourseCommand = New RelayCommand(Sub(parameter) OpenCreatePopup(), Function(parameter) IsTeacher)
        ClosePopupsCommand = New RelayCommand(Sub(parameter) ClosePopups())
        CopyInviteCodeCommand = New RelayCommand(Sub(parameter) CopyInviteCode(TryCast(parameter, DataRowView)), Function(parameter) IsTeacher)
        OpenCourseCommand = New RelayCommand(Sub(parameter) OpenCourse(TryCast(parameter, DataRowView)))
        CreateForm = New CreateCourseViewModel(connectionFactory, session)
        AddHandler CreateForm.CloseRequested, AddressOf CreateFormClosed

        LoadCourses()
    End Sub

    Public ReadOnly Property JoinClassCommand As RelayCommand
    Public ReadOnly Property ConfirmJoinCommand As RelayCommand
    Public ReadOnly Property CreateCourseCommand As RelayCommand
    Public ReadOnly Property ClosePopupsCommand As RelayCommand
    Public ReadOnly Property CopyInviteCodeCommand As RelayCommand
    Public ReadOnly Property OpenCourseCommand As RelayCommand
    Public Property CreateForm As CreateCourseViewModel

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

    Public Property StatusText As String
        Get
            Return _statusText
        End Get
        Set(value As String)
            SetProperty(_statusText, value)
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

    Public ReadOnly Property JoinPopupVisibility As Visibility
        Get
            Return If(_isJoinPopupOpen, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property CreatePopupVisibility As Visibility
        Get
            Return If(_isCreatePopupOpen, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property EmptyVisibility As Visibility
        Get
            Dim count = If(_courses Is Nothing, 0, _courses.DefaultView.Count)
            Return If(count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public Sub ReloadCourses()
        LoadCourses()
    End Sub

    Public Sub ClosePopups()
        _isJoinPopupOpen = False
        _isCreatePopupOpen = False
        OnPropertyChanged(NameOf(JoinPopupVisibility))
        OnPropertyChanged(NameOf(CreatePopupVisibility))
    End Sub

    Private Sub LoadCourses()
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Dim sql As String
                If IsTeacher Then
                    sql = "SELECT c.course_id AS CourseId, c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, c.course_image AS CourseImage, " &
                          "'Not specified' AS Schedule, CONCAT_WS(' ', i.first_name, NULLIF(i.middle_name, ''), i.last_name) AS InstructorName, '' AS Progress, " &
                          "(SELECT COUNT(*) FROM course_members students WHERE students.course_id = c.course_id AND students.role_in_course = 'student') AS StudentCount " &
                          "FROM courses c INNER JOIN users i ON i.user_id = c.instructor_id " &
                          "WHERE c.instructor_id = @user_id OR EXISTS (SELECT 1 FROM course_members instructors " &
                          "WHERE instructors.course_id = c.course_id AND instructors.user_id = @user_id AND instructors.role_in_course = 'instructor') " &
                          "ORDER BY c.course_name"
                Else
                    sql = "SELECT c.course_id AS CourseId, c.course_code AS CourseCode, c.course_name AS CourseName, c.class_code AS ClassCode, c.course_image AS CourseImage, " &
                          "'Not specified' AS Schedule, CONCAT_WS(' ', i.first_name, NULLIF(i.middle_name, ''), i.last_name) AS InstructorName, " &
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

            DecorateCourses()
            OnPropertyChanged(NameOf(Courses))
            ApplyFilter()
            StatusText = String.Empty
        Catch ex As Exception
            StatusText = "Unable to load classes: " & ex.Message
        End Try
    End Sub

    Private Sub DecorateCourses()
        If _courses Is Nothing Then Return
        If Not _courses.Columns.Contains("IconGlyph") Then _courses.Columns.Add("IconGlyph", GetType(String))
        If Not _courses.Columns.Contains("CoursePhoto") Then _courses.Columns.Add("CoursePhoto", GetType(ImageSource))
        If Not _courses.Columns.Contains("MetaLine") Then _courses.Columns.Add("MetaLine", GetType(String))
        If Not _courses.Columns.Contains("DetailLine") Then _courses.Columns.Add("DetailLine", GetType(String))

        For Each row As DataRow In _courses.Rows
            Dim courseId = 0
            Integer.TryParse(row("CourseId").ToString(), courseId)
            row("IconGlyph") = ClassIcons(Math.Abs(courseId) Mod ClassIcons.Length)
            row("CoursePhoto") = If(row.IsNull("CourseImage"), Nothing, LoadImageFromBytes(DirectCast(row("CourseImage"), Byte())))
            row("MetaLine") = row("ClassCode").ToString() & "  ·  " & row("InstructorName").ToString()
            Dim students = row("StudentCount").ToString() & " students"
            Dim progress = row("Progress").ToString()
            row("DetailLine") = If(String.IsNullOrWhiteSpace(progress), students, students & "   |   " & progress & " complete")
        Next
    End Sub

    Private Shared Function LoadImageFromBytes(imageBytes As Byte()) As ImageSource
        If imageBytes Is Nothing OrElse imageBytes.Length = 0 Then Return Nothing

        Try
            Using stream As New IO.MemoryStream(imageBytes)
                Dim image As New BitmapImage()
                image.BeginInit()
                image.CacheOption = BitmapCacheOption.OnLoad
                image.StreamSource = stream
                image.EndInit()
                image.Freeze()
                Return image
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    Private Sub ApplyFilter()
        If _courses Is Nothing Then Return

        Dim text = If(SearchText, String.Empty).Trim()
        If String.IsNullOrWhiteSpace(text) Then
            _courses.DefaultView.RowFilter = String.Empty
        Else
            Dim escapedText = text.Replace("'", "''").Replace("[", "[[]").Replace("]", "[]]").Replace("%", "[%]").Replace("*", "[*]")
            _courses.DefaultView.RowFilter = $"CourseCode LIKE '%{escapedText}%' OR CourseName LIKE '%{escapedText}%' OR ClassCode LIKE '%{escapedText}%' OR InstructorName LIKE '%{escapedText}%'"
        End If

        OnPropertyChanged(NameOf(EmptyVisibility))
    End Sub

    Private Sub OpenJoinPopup()
        JoinClassCode = String.Empty
        StatusText = String.Empty
        _isCreatePopupOpen = False
        _isJoinPopupOpen = True
        OnPropertyChanged(NameOf(JoinPopupVisibility))
        OnPropertyChanged(NameOf(CreatePopupVisibility))
    End Sub

    Private Sub OpenCreatePopup()
        If CreateForm IsNot Nothing Then RemoveHandler CreateForm.CloseRequested, AddressOf CreateFormClosed
        CreateForm = New CreateCourseViewModel(_connectionFactory, _session)
        AddHandler CreateForm.CloseRequested, AddressOf CreateFormClosed
        OnPropertyChanged(NameOf(CreateForm))
        StatusText = String.Empty
        _isJoinPopupOpen = False
        _isCreatePopupOpen = True
        OnPropertyChanged(NameOf(JoinPopupVisibility))
        OnPropertyChanged(NameOf(CreatePopupVisibility))
    End Sub

    Private Sub CreateFormClosed(sender As Object, e As EventArgs)
        ClosePopups()
        LoadCourses()
        StatusText = "Class created. Share the invite code with your students."
    End Sub

    Private Sub ConfirmJoin()
        If JoinClass(JoinClassCode) Then
            JoinClassCode = String.Empty
            ClosePopups()
        End If
    End Sub

    Public Function JoinClass(classCode As String) As Boolean
        StatusText = String.Empty
        If String.IsNullOrWhiteSpace(classCode) Then
            StatusText = "Enter a class code."
            Return False
        End If
        If IsTeacher OrElse _session.CurrentUser Is Nothing Then
            StatusText = "Only students can join a class."
            Return False
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Dim courseId As Object
                Using find As New MySqlCommand("SELECT course_id FROM courses WHERE class_code = @class_code", conn)
                    find.Parameters.AddWithValue("@class_code", classCode.Trim())
                    courseId = find.ExecuteScalar()
                End Using

                If courseId Is Nothing OrElse courseId Is DBNull.Value Then
                    Throw New ArgumentException("Class code was not found.")
                End If

                Using membership As New MySqlCommand("SELECT COUNT(*) FROM course_members WHERE course_id = @course_id AND user_id = @user_id", conn)
                    membership.Parameters.AddWithValue("@course_id", courseId)
                    membership.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    If Convert.ToInt32(membership.ExecuteScalar()) > 0 Then Throw New InvalidOperationException("You have already joined this class.")
                End Using

                Using join As New MySqlCommand("INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'student', NOW())", conn)
                    join.Parameters.AddWithValue("@course_id", courseId)
                    join.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    join.ExecuteNonQuery()
                End Using
            End Using

            LoadCourses()
            StatusText = "You joined the class."
            Return True
        Catch ex As Exception
            StatusText = ex.Message
            Return False
        End Try
    End Function

    Private Sub CopyInviteCode(row As DataRowView)
        If row Is Nothing Then
            StatusText = "Select one of your classes first."
            Return
        End If

        RaiseEvent InviteCodeCopyRequested(Me, New InviteCodeEventArgs(row("ClassCode").ToString()))
    End Sub

    Private Sub OpenCourse(row As DataRowView)
        If row Is Nothing Then Return
        _navigation.Navigate(New ClassDetailsWindow(Convert.ToInt32(row("CourseId"))))
    End Sub

End Class

Public Class InviteCodeEventArgs
    Inherits EventArgs

    Public Sub New(inviteCode As String)
        Me.InviteCode = inviteCode
    End Sub

    Public ReadOnly Property InviteCode As String
End Class
