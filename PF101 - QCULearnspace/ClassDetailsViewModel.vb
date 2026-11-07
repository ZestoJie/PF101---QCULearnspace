Imports System.Data
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class ClassDetailsViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private _courseTitle As String
    Private _courseMeta As String
    Private _description As String
    Private _instructor As String
    Private _inviteCode As String
    Private _materials As DataTable
    Private _activities As DataTable
    Private _students As DataTable
    Private _canManageCourse As Boolean

    Public Sub New(courseCode As String, connectionFactory As IDbConnectionFactory, session As SessionService)
        If String.IsNullOrWhiteSpace(courseCode) Then Throw New ArgumentException("A course code is required.", NameOf(courseCode))
        _connectionFactory = connectionFactory
        _session = session
        CopyInviteCodeCommand = New RelayCommand(Sub(parameter) RaiseEvent CopyInviteCodeRequested(Me, EventArgs.Empty), Function(parameter) CanCopyInviteCode)
        LoadClass(courseCode)
    End Sub

    Public ReadOnly Property CopyInviteCodeCommand As RelayCommand
    Public Event CopyInviteCodeRequested As EventHandler

    Public Property CourseTitle As String
        Get
            Return _courseTitle
        End Get
        Private Set(value As String)
            SetProperty(_courseTitle, value)
        End Set
    End Property

    Public Property CourseMeta As String
        Get
            Return _courseMeta
        End Get
        Private Set(value As String)
            SetProperty(_courseMeta, value)
        End Set
    End Property

    Public Property Description As String
        Get
            Return _description
        End Get
        Private Set(value As String)
            SetProperty(_description, value)
        End Set
    End Property

    Public Property Instructor As String
        Get
            Return _instructor
        End Get
        Private Set(value As String)
            SetProperty(_instructor, value)
        End Set
    End Property

    Public Property InviteCode As String
        Get
            Return _inviteCode
        End Get
        Private Set(value As String)
            SetProperty(_inviteCode, value)
        End Set
    End Property

    Public ReadOnly Property Materials As DataView
        Get
            Return If(_materials Is Nothing, Nothing, _materials.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Activities As DataView
        Get
            Return If(_activities Is Nothing, Nothing, _activities.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Students As DataView
        Get
            Return If(_students Is Nothing, Nothing, _students.DefaultView)
        End Get
    End Property

    Public ReadOnly Property CopyInviteVisibility As Visibility
        Get
            Return If(CanCopyInviteCode, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property RosterVisibility As Visibility
        Get
            Return CopyInviteVisibility
        End Get
    End Property

    Private ReadOnly Property CanCopyInviteCode As Boolean
        Get
            Return _canManageCourse AndAlso Not String.IsNullOrWhiteSpace(InviteCode)
        End Get
    End Property

    Private Sub LoadClass(courseCode As String)
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Dim courseId As Integer
                Dim instructorId As Integer
                Using cmd As New MySqlCommand("SELECT c.course_id, c.course_name, c.class_code, c.description, u.full_name, c.instructor_id FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id WHERE c.course_code = @code", conn)
                    cmd.Parameters.AddWithValue("@code", courseCode)
                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("Class not found.")
                        courseId = reader.GetInt32(0)
                        CourseTitle = reader.GetString(1)
                        InviteCode = reader.GetString(2)
                        CourseMeta = "Invite code: " & InviteCode & "  •  " & courseCode
                        Description = If(reader.IsDBNull(3), "No class description provided.", reader.GetString(3))
                        Instructor = "Teacher: " & reader.GetString(4)
                        instructorId = reader.GetInt32(5)
                    End Using
                End Using

                _materials = GetTable(conn, "SELECT title AS 'File Title', description AS Description, file_type AS Type, uploaded_at AS Date, file_path AS FilePath FROM learning_materials WHERE course_id = @course_id ORDER BY uploaded_at DESC", courseId)
                _activities = GetTable(conn, "SELECT activity_id AS ID, title AS Title, type AS Type, due_date AS 'Due Date', max_score AS 'Max Score' FROM activities WHERE course_id = @course_id ORDER BY due_date", courseId)
                Dim user = _session.CurrentUser
                Dim isOwner = user IsNot Nothing AndAlso user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase) AndAlso user.UserId = instructorId
                _canManageCourse = isOwner
                If isOwner Then _students = GetTable(conn, "SELECT u.full_name AS Student, u.email AS Email, cm.joined_at AS 'Joined At' FROM course_members cm INNER JOIN users u ON u.user_id = cm.user_id WHERE cm.course_id = @course_id AND cm.role_in_course = 'student' ORDER BY u.full_name", courseId)
                OnPropertyChanged(NameOf(Materials))
                OnPropertyChanged(NameOf(Activities))
                OnPropertyChanged(NameOf(Students))
                OnPropertyChanged(NameOf(CopyInviteVisibility))
                OnPropertyChanged(NameOf(RosterVisibility))
                CopyInviteCodeCommand.NotifyCanExecuteChanged()
            End Using
        Catch ex As Exception
            ErrorMessage = ex.Message
        End Try
    End Sub

    Private Function GetTable(conn As MySqlConnection, sql As String, courseId As Integer) As DataTable
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@course_id", courseId)
            Using adapter As New MySqlDataAdapter(cmd)
                Dim result As New DataTable()
                adapter.Fill(result)
                Return result
            End Using
        End Using
    End Function
End Class
