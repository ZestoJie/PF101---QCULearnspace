Imports System.Collections
Imports System.IO
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports Microsoft.Win32
Imports System.Data
Imports System.Diagnostics
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class ClassDetailsViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _courseId As Integer
    Private ReadOnly _selectedTabIndex As Integer

    Private _courseIcon As ImageSource
    Private _courseTitle As String
    Private _courseMeta As String
    Private _description As String
    Private _instructor As String
    Private _inviteCode As String
    Private _materials As DataTable
    Private _announcements As DataTable
    Private _activities As DataTable
    Private _submissions As DataTable
    Private _submissionSearchText As String
    Private _createQuizPopupVisibility As Visibility = Visibility.Collapsed
    Private _quizTitle As String
    Private _quizClass As String
    Private _quizFilePath As String
    Private _submissionTitle As String
    Private _submissionClass As String
    Private _submissionFilePath As String
    Private _students As DataTable
    Private _canManageCourse As Boolean
    Private _isStudent As Boolean
    Private _materialTitle As String
    Private _materialDescription As String
    Private _materialPath As String
    Private _announcementTitle As String
    Private _announcementContent As String
    Private _activityTitle As String
    Private _activityDescription As String
    Private _activityType As String
    Private _activityDueDate As String
    Private _activityMaxScore As String
    Private _activityAttachmentPath As String
    Private _selectedActivityId As Integer?
    Private _submissionContent As String
    Private _gradeScore As String
    Private _statusMessage As String
    Private _activePopup As String
    Private _studentSearchText As String
    Private _gradeActivityId As Integer
    Private _gradeUserId As Integer
    Private _gradeTarget As String
    Private _gradeSearchText As String
    Private _grades As DataTable

    Public Sub New(courseId As Integer,
                   connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   Optional selectedActivityId As Integer? = Nothing,
                   Optional openSubmitPopup As Boolean = False)

        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))

        _courseId = courseId
        _connectionFactory = connectionFactory
        _session = session
        _selectedActivityId = selectedActivityId

        ' Tab order:
        ' 0 Overview
        ' 1 Materials
        ' 2 Announcements
        ' 3 Assignments
        ' 4 Quizzes
        ' 5 Submissions
        _selectedTabIndex = If(openSubmitPopup, 5,
                               If(selectedActivityId.HasValue, 3, 0))

        CopyInviteCodeCommand = New RelayCommand(
            Sub(parameter) CopyInviteCode(),
            Function(parameter) _canManageCourse AndAlso Not String.IsNullOrWhiteSpace(InviteCode))

        OpenCreateSubmissionPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("submission"),
            Function(parameter) _canManageCourse)

        CreateSubmissionCommand = New RelayCommand(
            Sub(parameter) CreateSubmission(),
            Function(parameter) _canManageCourse)

        ChangeCourseIconCommand = New RelayCommand(
            Sub(parameter) ChangeCourseIcon(),
            Function(parameter) _canManageCourse)

        UploadMaterialCommand = New RelayCommand(
            Sub(parameter) UploadMaterial(),
            Function(parameter) _canManageCourse)

        PostAnnouncementCommand = New RelayCommand(
            Sub(parameter) PostAnnouncement(),
            Function(parameter) _canManageCourse)

        CreateActivityCommand = New RelayCommand(
            Sub(parameter) CreateActivity(),
            Function(parameter) _canManageCourse)

        SubmitAssignmentCommand = New RelayCommand(
            Sub(parameter) SubmitAssignment(),
            Function(parameter) _isStudent AndAlso SelectedActivityNeedsSubmission)

        CreateQuizCommand = New RelayCommand(
            Sub(parameter) CreateQuiz(),
            Function(parameter) _canManageCourse)

        CloseCreateQuizPopupCommand = New RelayCommand(
            Sub(parameter) CloseCreateQuizPopup())

        OpenCreateQuizPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("quiz"),
            Function(parameter) _canManageCourse)

        GradeSubmissionCommand = New RelayCommand(
            Sub(parameter) GradeSubmission(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse)

        OpenActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) OpenActivityAttachment(TryCast(parameter, String)))

        OpenSelectedActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) OpenActivityAttachment(SelectedActivityAttachmentPath),
            Function(parameter) Not String.IsNullOrWhiteSpace(SelectedActivityAttachmentPath))

        OpenSelectedSubmissionFileCommand = New RelayCommand(
            Sub(parameter) OpenActivityAttachment(SelectedActivitySubmissionFilePath),
            Function(parameter) Not String.IsNullOrWhiteSpace(SelectedActivitySubmissionFilePath))

        OpenMaterialPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("material"),
            Function(parameter) _canManageCourse)

        OpenAnnouncementPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("announcement"),
            Function(parameter) _canManageCourse)

        OpenAssignmentPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("assignment"),
            Function(parameter) _canManageCourse)

        OpenSubmitPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("submit"),
            Function(parameter) _isStudent AndAlso SelectedActivityNeedsSubmission)

        OpenGradePopupCommand = New RelayCommand(
            Sub(parameter) OpenGradePopup(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse)

        ClosePopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup(String.Empty))

        LoadClass()

        If openSubmitPopup AndAlso _isStudent AndAlso SelectedActivityNeedsSubmission Then
            ShowPopup("submit")
        End If
    End Sub

    Public ReadOnly Property CopyInviteCodeCommand As RelayCommand
    Public ReadOnly Property ChangeCourseIconCommand As RelayCommand
    Public ReadOnly Property UploadMaterialCommand As RelayCommand
    Public ReadOnly Property PostAnnouncementCommand As RelayCommand
    Public ReadOnly Property CreateActivityCommand As RelayCommand
    Public ReadOnly Property SubmitAssignmentCommand As RelayCommand

    Public Property QuizSearchText As String
    Public ReadOnly Property OpenCreateQuizPopupCommand As RelayCommand
    Public ReadOnly Property CloseCreateQuizPopupCommand As RelayCommand
    Public ReadOnly Property CreateQuizCommand As RelayCommand
    Public ReadOnly Property Quizzes As IEnumerable

    Public ReadOnly Property OpenCreateSubmissionPopupCommand As RelayCommand
    Public ReadOnly Property CreateSubmissionCommand As RelayCommand
    Public ReadOnly Property GradeSubmissionCommand As RelayCommand
    Public ReadOnly Property OpenActivityAttachmentCommand As RelayCommand
    Public ReadOnly Property OpenSelectedActivityAttachmentCommand As RelayCommand
    Public ReadOnly Property OpenSelectedSubmissionFileCommand As RelayCommand
    Public ReadOnly Property OpenMaterialPopupCommand As RelayCommand
    Public ReadOnly Property OpenAnnouncementPopupCommand As RelayCommand
    Public ReadOnly Property OpenAssignmentPopupCommand As RelayCommand
    Public ReadOnly Property OpenSubmitPopupCommand As RelayCommand
    Public ReadOnly Property OpenGradePopupCommand As RelayCommand
    Public ReadOnly Property ClosePopupCommand As RelayCommand

    Public Event CopyInviteCodeRequested As EventHandler

    Public Property CourseTitle As String
        Get
            Return _courseTitle
        End Get
        Private Set(value As String)
            SetProperty(_courseTitle, value)
        End Set
    End Property

    Public Property ActivityAttachmentPath As String
        Get
            Return _activityAttachmentPath
        End Get
        Set(value As String)
            SetProperty(_activityAttachmentPath, value)
        End Set
    End Property

    Public ReadOnly Property SelectedTabIndex As Integer
        Get
            Return _selectedTabIndex
        End Get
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

    Public ReadOnly Property Announcements As DataView
        Get
            Return If(_announcements Is Nothing, Nothing, _announcements.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Activities As DataView
        Get
            Return If(_activities Is Nothing, Nothing, _activities.DefaultView)
        End Get
    End Property

    Public ReadOnly Property Submissions As DataView
        Get
            Return If(_submissions Is Nothing, Nothing, _submissions.DefaultView)
        End Get
    End Property

    Public Property SubmissionSearchText As String
        Get
            Return _submissionSearchText
        End Get
        Set(value As String)
            If SetProperty(_submissionSearchText, value) Then
                ApplySubmissionFilter()
            End If
        End Set
    End Property

    Public Property SubmissionTitle As String
        Get
            Return _submissionTitle
        End Get
        Set(value As String)
            SetProperty(_submissionTitle, value)
        End Set
    End Property

    Public Property SubmissionClass As String
        Get
            Return _submissionClass
        End Get
        Set(value As String)
            SetProperty(_submissionClass, value)
        End Set
    End Property

    Public ReadOnly Property Students As DataView
        Get
            Return If(_students Is Nothing, Nothing, _students.DefaultView)
        End Get
    End Property

    Public ReadOnly Property InstructorVisibility As Visibility
        Get
            Return If(_canManageCourse, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property StudentVisibility As Visibility
        Get
            Return If(_isStudent, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SubmitButtonVisibility As Visibility
        Get
            Return If(SelectedActivityNeedsSubmission, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public Property CourseIcon As ImageSource
        Get
            Return _courseIcon
        End Get
        Set(value As ImageSource)
            SetProperty(_courseIcon, value)
        End Set
    End Property

    Public ReadOnly Property CopyInviteVisibility As Visibility
        Get
            Return If(_canManageCourse, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SelectedActivityTitle As String
        Get
            Return SelectedActivityValue("Title")
        End Get
    End Property

    Public ReadOnly Property SelectedActivityDescription As String
        Get
            Return SelectedActivityValue("Description")
        End Get
    End Property

    Public ReadOnly Property SelectedActivityDueDate As String
        Get
            Dim value = SelectedActivityValue("Due Date")
            Dim dueDate As DateTime

            If Not DateTime.TryParse(value, dueDate) Then Return "No due date"

            Return dueDate.ToString("MMM d, yyyy h:mm tt")
        End Get
    End Property

    Public ReadOnly Property RosterVisibility As Visibility
        Get
            Return InstructorVisibility
        End Get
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

    Public Property SelectedActivityId As Integer?
        Get
            Return _selectedActivityId
        End Get
        Set(value As Integer?)
            If SetProperty(_selectedActivityId, value) Then
                OnPropertyChanged(NameOf(SelectedActivityAttachmentPath))
                NotifySelectedActivitySubmissionProperties()
                RefreshRoleCommands()
                OpenSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
                OpenSelectedSubmissionFileCommand.NotifyCanExecuteChanged()
            End If
        End Set
    End Property

    Public ReadOnly Property SelectedActivityAttachmentPath As String
        Get
            If Not SelectedActivityId.HasValue OrElse _activities Is Nothing Then Return String.Empty

            For Each row As DataRow In _activities.Rows
                If Not row.IsNull("ID") AndAlso Convert.ToInt32(row("ID")) = SelectedActivityId.Value Then
                    Return If(row.IsNull("AttachmentPath"), String.Empty, Convert.ToString(row("AttachmentPath")))
                End If
            Next

            Return String.Empty
        End Get
    End Property

    Public ReadOnly Property SelectedActivityNeedsSubmission As Boolean
        Get
            Return _isStudent AndAlso
                   SelectedActivityId.HasValue AndAlso
                   SelectedStudentSubmissionRow() Is Nothing
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionStatus As String
        Get
            Dim submission = SelectedStudentSubmissionRow()

            If submission Is Nothing Then
                If Not SelectedActivityNeedsSubmission Then Return "Select an assignment"

                Dim dueDate As DateTime
                If DateTime.TryParse(SelectedActivityValue("Due Date"), dueDate) AndAlso dueDate < DateTime.Now Then
                    Return "Missed — not submitted"
                End If

                Return "Not submitted"
            End If

            If Not submission.IsNull("Status") AndAlso
               Convert.ToString(submission("Status")).Equals("graded", StringComparison.OrdinalIgnoreCase) Then
                Return "Graded"
            End If

            Return "Submitted — awaiting grade"
        End Get
    End Property

    Public ReadOnly Property SelectedActivityGrade As String
        Get
            Dim submission = SelectedStudentSubmissionRow()

            If submission Is Nothing OrElse
               submission.IsNull("Status") OrElse
               Not Convert.ToString(submission("Status")).Equals("graded", StringComparison.OrdinalIgnoreCase) Then
                Return "Not graded"
            End If

            Return Convert.ToString(submission("Grade"))
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmittedAt As String
        Get
            Dim submission = SelectedStudentSubmissionRow()

            If submission Is Nothing OrElse submission.IsNull("Submitted At") Then Return String.Empty

            Return Convert.ToDateTime(submission("Submitted At")).ToString("MMM d, yyyy h:mm tt")
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFilePath As String
        Get
            Dim submission = SelectedStudentSubmissionRow()

            If submission Is Nothing OrElse submission.IsNull("File Path") Then Return String.Empty

            Return Convert.ToString(submission("File Path"))
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionContent As String
        Get
            Dim submission = SelectedStudentSubmissionRow()

            If submission Is Nothing OrElse submission.IsNull("Content") Then Return String.Empty

            Return Convert.ToString(submission("Content"))
        End Get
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

    Public Property StudentSearchText As String
        Get
            Return _studentSearchText
        End Get
        Set(value As String)
            If SetProperty(_studentSearchText, value) Then
                ApplyStudentFilter()
            End If
        End Set
    End Property

    Public Property GradeTarget As String
        Get
            Return _gradeTarget
        End Get
        Private Set(value As String)
            SetProperty(_gradeTarget, value)
        End Set
    End Property

    Public ReadOnly Property AnyPopupVisibility As Visibility
        Get
            Return If(String.IsNullOrEmpty(_activePopup), Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property MaterialPopupVisibility As Visibility
        Get
            Return PopupVisibility("material")
        End Get
    End Property

    Public ReadOnly Property AnnouncementPopupVisibility As Visibility
        Get
            Return PopupVisibility("announcement")
        End Get
    End Property

    Public ReadOnly Property AssignmentPopupVisibility As Visibility
        Get
            Return PopupVisibility("assignment")
        End Get
    End Property

    Public ReadOnly Property SubmitPopupVisibility As Visibility
        Get
            Return PopupVisibility("submit")
        End Get
    End Property

    Public ReadOnly Property CreateSubmissionPopupVisibility As Visibility
        Get
            Return PopupVisibility("submission")
        End Get
    End Property

    Public Property QuizTitle As String
        Get
            Return _quizTitle
        End Get
        Set(value As String)
            SetProperty(_quizTitle, value)
        End Set
    End Property

    Public ReadOnly Property CreateQuizPopupVisibility As Visibility
        Get
            Return PopupVisibility("quiz")
        End Get
    End Property

    Public Property QuizClass As String
        Get
            Return _quizClass
        End Get
        Set(value As String)
            SetProperty(_quizClass, value)
        End Set
    End Property

    Public Property QuizFilePath As String
        Get
            Return _quizFilePath
        End Get
        Set(value As String)
            SetProperty(_quizFilePath, value)
        End Set
    End Property

    Public ReadOnly Property GradePopupVisibility As Visibility
        Get
            Return PopupVisibility("grade")
        End Get
    End Property

    Public Property GradeScore As String
        Get
            Return _gradeScore
        End Get
        Set(value As String)
            SetProperty(_gradeScore, value)
        End Set
    End Property

    Public Property GradeSearchText As String
        Get
            Return _gradeSearchText
        End Get
        Set(value As String)
            If SetProperty(_gradeSearchText, value) Then
                ApplyGradeFilter()
            End If
        End Set
    End Property

    Public Property Grades As DataTable
        Get
            Return _grades
        End Get
        Set(value As DataTable)
            SetProperty(_grades, value)
            OnPropertyChanged(NameOf(GradeSearchText))
        End Set
    End Property

    Public Property StatusMessage As String
        Get
            Return _statusMessage
        End Get
        Set(value As String)
            SetProperty(_statusMessage, value)
        End Set
    End Property

    Private Sub LoadClass()
        Try
            Dim user = _session.CurrentUser

            If user Is Nothing Then
                Throw New UnauthorizedAccessException("Sign in to open a class.")
            End If

            Dim isInstructor = user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase)
            _isStudent = user.Role.Equals("student", StringComparison.OrdinalIgnoreCase)

            If Not isInstructor AndAlso Not _isStudent Then
                Throw New UnauthorizedAccessException("Only students and instructors can open a class.")
            End If

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Dim instructorId As Integer
                Dim courseImageBytes As Byte() = Nothing

                Using cmd As New MySqlCommand(
                    "SELECT c.course_id, c.course_code, c.course_name, c.class_code, " &
                    "c.description, u.full_name, c.instructor_id, c.course_image " &
                    "FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id " &
                    "WHERE c.course_id = @course_id " &
                    "AND ((@is_instructor = 1 AND c.instructor_id = @user_id) " &
                    "OR (@is_instructor = 0 AND EXISTS (" &
                    "SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id " &
                    "AND cm.user_id = @user_id AND cm.role_in_course = 'student')))", conn)

                    cmd.Parameters.AddWithValue("@course_id", _courseId)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    cmd.Parameters.AddWithValue("@is_instructor", If(isInstructor, 1, 0))

                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then
                            Throw New UnauthorizedAccessException("You are not enrolled in or the instructor of this class.")
                        End If

                        CourseMeta = reader.GetString(1)
                        CourseTitle = reader.GetString(2)
                        InviteCode = reader.GetString(3)
                        Description = If(reader.IsDBNull(4), "No class description provided.", reader.GetString(4))
                        Instructor = "Instructor: " & reader.GetString(5)
                        instructorId = reader.GetInt32(6)

                        If Not reader.IsDBNull(7) Then
                            courseImageBytes = DirectCast(reader("course_image"), Byte())
                        End If
                    End Using
                End Using

                ' Load the saved course photo for both Faculty and Student POV.
                CourseIcon = LoadImageFromBytes(courseImageBytes)

                _canManageCourse = isInstructor AndAlso user.UserId = instructorId

                _materials = GetTable(conn,
                    "SELECT lm.title AS Title, lm.description AS Description, lm.file_type AS Type, " &
                    "lm.uploaded_at AS Date, lm.file_path AS FilePath, u.full_name AS 'Uploaded By' " &
                    "FROM learning_materials lm INNER JOIN users u ON u.user_id = lm.uploaded_by " &
                    "WHERE lm.course_id = @course_id ORDER BY lm.uploaded_at DESC")

                _announcements = GetTable(conn,
                    "SELECT a.title AS Title, a.content AS Content, u.full_name AS Author, a.created_at AS Date " &
                    "FROM announcements a INNER JOIN users u ON u.user_id = a.posted_by " &
                    "WHERE a.course_id = @course_id AND a.is_active = 1 ORDER BY a.created_at DESC")

                _activities = GetTable(conn,
                    "SELECT activity_id AS ID, title AS Title, description AS Description, type AS Type, " &
                    "due_date AS 'Due Date', max_score AS 'Max Score', attachment_path AS AttachmentPath " &
                    "FROM activities WHERE course_id = @course_id ORDER BY due_date")

                If _canManageCourse Then
                    _submissions = GetTable(conn,
                        "SELECT s.activity_id AS ActivityId, s.user_id AS UserId, u.full_name AS Student, " &
                        "a.title AS Assignment, s.submitted_at AS 'Submitted At', s.status AS Status, " &
                        "COALESCE(s.grade, '--') AS Grade, s.file_path AS 'File Path', s.content AS Content " &
                        "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                        "INNER JOIN users u ON u.user_id = s.user_id " &
                        "WHERE a.course_id = @course_id ORDER BY s.submitted_at DESC")

                    _students = GetTable(conn,
                        "SELECT u.full_name AS Student, cm.joined_at AS 'Joined At' " &
                        "FROM course_members cm INNER JOIN users u ON u.user_id = cm.user_id " &
                        "WHERE cm.course_id = @course_id AND cm.role_in_course = 'student' " &
                        "ORDER BY u.full_name")
                Else
                    _submissions = GetTable(conn,
                        "SELECT s.activity_id AS ActivityId, a.title AS Assignment, " &
                        "s.submitted_at AS 'Submitted At', s.status AS Status, " &
                        "COALESCE(s.grade, '--') AS Grade, s.file_path AS 'File Path', s.content AS Content " &
                        "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                        "WHERE a.course_id = @course_id AND s.user_id = @user_id " &
                        "ORDER BY s.submitted_at DESC", user.UserId)
                End If
            End Using

            OnPropertyChanged(NameOf(Materials))
            OnPropertyChanged(NameOf(Announcements))
            OnPropertyChanged(NameOf(Activities))
            OnPropertyChanged(NameOf(SelectedActivityAttachmentPath))
            OnPropertyChanged(NameOf(Submissions))
            OnPropertyChanged(NameOf(Students))

            NotifySelectedActivitySubmissionProperties()

            OnPropertyChanged(NameOf(InstructorVisibility))
            OnPropertyChanged(NameOf(StudentVisibility))
            OnPropertyChanged(NameOf(CopyInviteVisibility))
            OnPropertyChanged(NameOf(RosterVisibility))

            OpenSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
            OpenSelectedSubmissionFileCommand.NotifyCanExecuteChanged()

            RefreshRoleCommands()
            CopyInviteCodeCommand.NotifyCanExecuteChanged()

            ApplySubmissionFilter()

            ErrorMessage = String.Empty

        Catch ex As Exception
            ErrorMessage = ex.Message
        End Try
    End Sub

    Private Function LoadImageFromBytes(imageBytes As Byte()) As ImageSource
        If imageBytes Is Nothing OrElse imageBytes.Length = 0 Then
            Return Nothing
        End If

        Using stream As New MemoryStream(imageBytes)
            Dim image As New BitmapImage()
            image.BeginInit()
            image.CacheOption = BitmapCacheOption.OnLoad
            image.StreamSource = stream
            image.EndInit()
            image.Freeze()

            Return image
        End Using
    End Function

    Private Sub RefreshRoleCommands()
        ChangeCourseIconCommand.NotifyCanExecuteChanged()
        UploadMaterialCommand.NotifyCanExecuteChanged()
        PostAnnouncementCommand.NotifyCanExecuteChanged()
        CreateActivityCommand.NotifyCanExecuteChanged()
        SubmitAssignmentCommand.NotifyCanExecuteChanged()
        CreateQuizCommand.NotifyCanExecuteChanged()
        OpenCreateQuizPopupCommand.NotifyCanExecuteChanged()
        OpenCreateSubmissionPopupCommand.NotifyCanExecuteChanged()
        CreateSubmissionCommand.NotifyCanExecuteChanged()
        OpenMaterialPopupCommand.NotifyCanExecuteChanged()
        OpenAnnouncementPopupCommand.NotifyCanExecuteChanged()
        OpenAssignmentPopupCommand.NotifyCanExecuteChanged()
        OpenSubmitPopupCommand.NotifyCanExecuteChanged()
        OpenGradePopupCommand.NotifyCanExecuteChanged()
        GradeSubmissionCommand.NotifyCanExecuteChanged()
    End Sub

    Private Function GetTable(conn As MySqlConnection,
                              sql As String,
                              Optional userId As Integer? = Nothing) As DataTable

        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@course_id", _courseId)

            If userId.HasValue Then
                cmd.Parameters.AddWithValue("@user_id", userId.Value)
            End If

            Using adapter As New MySqlDataAdapter(cmd)
                Dim result As New DataTable()
                adapter.Fill(result)
                Return result
            End Using
        End Using
    End Function

    Private Function SelectedStudentSubmissionRow() As DataRow
        If Not _isStudent OrElse Not SelectedActivityId.HasValue OrElse _submissions Is Nothing Then
            Return Nothing
        End If

        For Each row As DataRow In _submissions.Rows
            If Not row.IsNull("ActivityId") AndAlso
               Convert.ToInt32(row("ActivityId")) = SelectedActivityId.Value Then
                Return row
            End If
        Next

        Return Nothing
    End Function

    Private Function SelectedActivityValue(columnName As String) As String
        If Not SelectedActivityId.HasValue OrElse _activities Is Nothing Then
            Return String.Empty
        End If

        For Each row As DataRow In _activities.Rows
            If Not row.IsNull("ID") AndAlso Convert.ToInt32(row("ID")) = SelectedActivityId.Value Then
                Return If(row.IsNull(columnName), String.Empty, Convert.ToString(row(columnName)))
            End If
        Next

        Return String.Empty
    End Function

    Private Sub NotifySelectedActivitySubmissionProperties()
        OnPropertyChanged(NameOf(SelectedActivityNeedsSubmission))
        OnPropertyChanged(NameOf(SelectedActivityTitle))
        OnPropertyChanged(NameOf(SelectedActivityDescription))
        OnPropertyChanged(NameOf(SelectedActivityDueDate))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionStatus))
        OnPropertyChanged(NameOf(SelectedActivityGrade))
        OnPropertyChanged(NameOf(SelectedActivitySubmittedAt))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionFilePath))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionContent))
        OnPropertyChanged(NameOf(SubmitButtonVisibility))
    End Sub

    Private Sub UploadMaterial()
        Try
            EnsureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(MaterialTitle) OrElse
               String.IsNullOrWhiteSpace(MaterialPath) Then
                Throw New ArgumentException("Enter a title and select a material file.")
            End If

            Execute(
                "INSERT INTO learning_materials (course_id, uploaded_by, title, description, file_path, file_type, uploaded_at) " &
                "VALUES (@course_id, @user_id, @title, @description, @path, @type, NOW())",
                New MySqlParameter("@user_id", _session.CurrentUser.UserId),
                New MySqlParameter("@title", MaterialTitle.Trim()),
                New MySqlParameter("@description", If(MaterialDescription, String.Empty).Trim()),
                New MySqlParameter("@path", MaterialPath.Trim()),
                New MySqlParameter("@type", IO.Path.GetExtension(MaterialPath.Trim())))

            StatusMessage = "Learning material added to this class."

            MaterialTitle = String.Empty
            MaterialDescription = String.Empty
            MaterialPath = String.Empty

            LoadClass()
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub PostAnnouncement()
        Try
            EnsureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(AnnouncementTitle) OrElse
               String.IsNullOrWhiteSpace(AnnouncementContent) Then
                Throw New ArgumentException("Enter an announcement title and message.")
            End If

            Execute(
                "INSERT INTO announcements (course_id, posted_by, title, content, is_active, created_at, updated_at) " &
                "VALUES (@course_id, @user_id, @title, @content, 1, NOW(), NOW())",
                New MySqlParameter("@user_id", _session.CurrentUser.UserId),
                New MySqlParameter("@title", AnnouncementTitle.Trim()),
                New MySqlParameter("@content", AnnouncementContent.Trim()))

            StatusMessage = "Announcement posted to this class."

            AnnouncementTitle = String.Empty
            AnnouncementContent = String.Empty

            LoadClass()
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub CreateActivity()
        Try
            EnsureInstructorOwnsClass()

            Dim dueDate As DateTime
            Dim maxScore As Decimal

            If String.IsNullOrWhiteSpace(ActivityTitle) Then
                Throw New ArgumentException("Enter an assignment title.")
            End If

            If Not DateTime.TryParse(If(ActivityDueDate, String.Empty).Trim(), dueDate) Then
                Throw New ArgumentException("Enter a valid due date.")
            End If

            If Not Decimal.TryParse(If(ActivityMaxScore, String.Empty).Trim(), maxScore) OrElse maxScore <= 0 Then
                Throw New ArgumentException("Maximum score must be a positive number.")
            End If

            Execute(
                "INSERT INTO activities (course_id, created_by, title, description, type, due_date, max_score, attachment_path, created_at) " &
                "VALUES (@course_id, @user_id, @title, @description, @type, @due_date, @max_score, @attachment_path, NOW())",
                New MySqlParameter("@user_id", _session.CurrentUser.UserId),
                New MySqlParameter("@title", ActivityTitle.Trim()),
                New MySqlParameter("@description", If(ActivityDescription, String.Empty).Trim()),
                New MySqlParameter("@type", If(String.IsNullOrWhiteSpace(ActivityType), "assignment", ActivityType.Trim())),
                New MySqlParameter("@due_date", dueDate),
                New MySqlParameter("@max_score", maxScore),
                New MySqlParameter("@attachment_path",
                    If(String.IsNullOrWhiteSpace(ActivityAttachmentPath),
                       CType(DBNull.Value, Object),
                       ActivityAttachmentPath.Trim())))

            StatusMessage = "Assignment added to this class."

            ActivityTitle = String.Empty
            ActivityDescription = String.Empty
            ActivityDueDate = String.Empty
            ActivityMaxScore = String.Empty
            ActivityAttachmentPath = String.Empty

            LoadClass()
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub OpenActivityAttachment(path As String)
        If String.IsNullOrWhiteSpace(path) Then
            StatusMessage = "No attachment is available for this assignment."
            Return
        End If

        Try
            Dim fullPath = IO.Path.GetFullPath(path.Trim())

            If Not IO.File.Exists(fullPath) Then
                Throw New IO.FileNotFoundException(
                    "The assignment attachment could not be found on this device.",
                    fullPath)
            End If

            Process.Start(New ProcessStartInfo(fullPath) With {
                .UseShellExecute = True
            })

            StatusMessage = String.Empty

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub SubmitAssignment()
        Try
            If Not _isStudent Then
                Throw New UnauthorizedAccessException("Only enrolled students can submit assignments.")
            End If

            If Not SelectedActivityId.HasValue Then
                Throw New ArgumentException("Select an assignment first.")
            End If

            If String.IsNullOrWhiteSpace(SubmissionFilePath) AndAlso
               String.IsNullOrWhiteSpace(SubmissionContent) Then
                Throw New ArgumentException("Attach a file or enter submission content.")
            End If

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Using activity As New MySqlCommand(
                    "SELECT COUNT(*) FROM activities a " &
                    "INNER JOIN course_members cm ON cm.course_id = a.course_id " &
                    "WHERE a.activity_id = @activity_id AND a.course_id = @course_id " &
                    "AND cm.user_id = @user_id AND cm.role_in_course = 'student'", conn)

                    activity.Parameters.AddWithValue("@activity_id", SelectedActivityId.Value)
                    activity.Parameters.AddWithValue("@course_id", _courseId)
                    activity.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)

                    If Convert.ToInt32(activity.ExecuteScalar()) = 0 Then
                        Throw New UnauthorizedAccessException("That assignment is not part of this class.")
                    End If
                End Using

                Using cmd As New MySqlCommand(
                    "INSERT INTO submissions (activity_id, user_id, file_path, content, submitted_at, status) " &
                    "VALUES (@activity_id, @user_id, @file_path, @content, NOW(), 'submitted') " &
                    "ON DUPLICATE KEY UPDATE file_path = @file_path, content = @content, " &
                    "submitted_at = NOW(), grade = NULL, status = 'submitted'", conn)

                    cmd.Parameters.AddWithValue("@activity_id", SelectedActivityId.Value)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    cmd.Parameters.AddWithValue("@file_path", If(SubmissionFilePath, String.Empty).Trim())
                    cmd.Parameters.AddWithValue("@content", If(SubmissionContent, String.Empty).Trim())

                    cmd.ExecuteNonQuery()
                End Using
            End Using

            StatusMessage = "Assignment submitted successfully."

            SubmissionFilePath = String.Empty
            SubmissionContent = String.Empty

            LoadClass()
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub OpenGradePopup(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()

            If row Is Nothing Then
                StatusMessage = "Select a submission first."
                Return
            End If

            _gradeActivityId = Convert.ToInt32(row("ActivityId"))
            _gradeUserId = Convert.ToInt32(row("UserId"))

            GradeTarget = row("Student").ToString() & " — " & row("Assignment").ToString()
            GradeScore = String.Empty

            ShowPopup("grade")

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub ApplySubmissionFilter()
        If _submissions Is Nothing Then Return

        Dim search = If(SubmissionSearchText, String.Empty).Trim()
        search = search.Replace("'", "''")

        If search.Length = 0 Then
            _submissions.DefaultView.RowFilter = String.Empty
        ElseIf _canManageCourse Then
            _submissions.DefaultView.RowFilter =
                $"Convert([Student], 'System.String') LIKE '%{search}%'"
        Else
            _submissions.DefaultView.RowFilter =
                $"Convert([Assignment], 'System.String') LIKE '%{search}%'"
        End If
    End Sub

    Private Sub ShowPopup(kind As String)
        Dim requestedPopup = If(kind, String.Empty)

        Select Case requestedPopup
            Case "material", "announcement", "assignment", "quiz", "submission", "grade"
                If Not _canManageCourse Then
                    StatusMessage = "Only the instructor who created this class can access this feature."
                    Return
                End If

            Case "submit"
                If Not _isStudent Then
                    StatusMessage = "Only enrolled students can submit assignments."
                    Return
                End If

                If Not SelectedActivityNeedsSubmission Then
                    StatusMessage = "Select an assignment that still needs submission."
                    Return
                End If
        End Select

        _activePopup = requestedPopup

        If _activePopup <> String.Empty Then
            StatusMessage = String.Empty
        End If

        OnPropertyChanged(NameOf(AnyPopupVisibility))
        OnPropertyChanged(NameOf(MaterialPopupVisibility))
        OnPropertyChanged(NameOf(AnnouncementPopupVisibility))
        OnPropertyChanged(NameOf(AssignmentPopupVisibility))
        OnPropertyChanged(NameOf(SubmitPopupVisibility))
        OnPropertyChanged(NameOf(CreateQuizPopupVisibility))
        OnPropertyChanged(NameOf(CreateSubmissionPopupVisibility))
        OnPropertyChanged(NameOf(GradePopupVisibility))
    End Sub

    Private Function PopupVisibility(kind As String) As Visibility
        Return If(String.Equals(_activePopup, kind, StringComparison.Ordinal),
                  Visibility.Visible,
                  Visibility.Collapsed)
    End Function

    Private Sub ShowCreateQuizPopup()
        If Not _canManageCourse Then Return

        QuizTitle = String.Empty
        QuizClass = CourseTitle
        QuizFilePath = String.Empty

        _createQuizPopupVisibility = Visibility.Visible
        ShowPopup("quiz")
    End Sub

    Private Sub CloseCreateQuizPopup()
        _createQuizPopupVisibility = Visibility.Collapsed
        ShowPopup(String.Empty)
        OnPropertyChanged(NameOf(CreateQuizPopupVisibility))
    End Sub

    Private Sub CreateQuiz()
        Try
            EnsureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(QuizTitle) Then
                Throw New ArgumentException("Enter a quiz title.")
            End If

            If String.IsNullOrWhiteSpace(QuizClass) Then
                Throw New ArgumentException("Enter the class.")
            End If

            If String.IsNullOrWhiteSpace(QuizFilePath) Then
                Throw New ArgumentException("Insert a quiz file.")
            End If

            StatusMessage = "Quiz created successfully."
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub CreateSubmission()
        Try
            EnsureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(SubmissionTitle) Then
                Throw New ArgumentException("Enter a submission title.")
            End If

            If String.IsNullOrWhiteSpace(SubmissionClass) Then
                Throw New ArgumentException("Enter a class.")
            End If

            If String.IsNullOrWhiteSpace(SubmissionFilePath) Then
                Throw New ArgumentException("Insert a submission.")
            End If

            StatusMessage = "Submission created successfully."

            SubmissionTitle = String.Empty
            SubmissionClass = String.Empty
            SubmissionFilePath = String.Empty

            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub ApplyStudentFilter()
        If _students Is Nothing Then Return

        Dim search = If(StudentSearchText, String.Empty).Trim().Replace("'", "''")

        If search.Length = 0 Then
            _students.DefaultView.RowFilter = String.Empty
        Else
            _students.DefaultView.RowFilter =
                $"Convert([Student], 'System.String') LIKE '%{search}%'"
        End If
    End Sub

    Private Sub GradeSubmission(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()

            Dim activityId = _gradeActivityId
            Dim userId = _gradeUserId

            If row IsNot Nothing Then
                activityId = Convert.ToInt32(row("ActivityId"))
                userId = Convert.ToInt32(row("UserId"))
            End If

            If activityId <= 0 OrElse userId <= 0 Then
                Throw New ArgumentException("Select a submission first.")
            End If

            Dim score As Decimal

            If Not Decimal.TryParse(If(GradeScore, String.Empty).Trim(), score) Then
                Throw New ArgumentException("Enter a valid grade.")
            End If

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Using cmd As New MySqlCommand(
                    "UPDATE submissions s " &
                    "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                    "SET s.grade = @grade, s.status = 'graded' " &
                    "WHERE s.activity_id = @activity_id AND s.user_id = @user_id " &
                    "AND a.course_id = @course_id", conn)

                    cmd.Parameters.AddWithValue("@grade", score)
                    cmd.Parameters.AddWithValue("@activity_id", activityId)
                    cmd.Parameters.AddWithValue("@user_id", userId)
                    cmd.Parameters.AddWithValue("@course_id", _courseId)

                    If cmd.ExecuteNonQuery() = 0 Then
                        Throw New InvalidOperationException("The selected submission was not found in this class.")
                    End If
                End Using
            End Using

            StatusMessage = "Submission graded."
            GradeScore = String.Empty

            LoadClass()
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub ApplyGradeFilter()
        If Grades Is Nothing Then Return

        Dim search = If(GradeSearchText, String.Empty).Trim().Replace("'", "''")

        Grades.DefaultView.RowFilter =
            If(search.Length = 0,
               String.Empty,
               $"Convert([Student], 'System.String') LIKE '%{search}%'")
    End Sub

    Private Sub EnsureInstructorOwnsClass()
        If Not _canManageCourse OrElse _session.CurrentUser Is Nothing Then
            Throw New UnauthorizedAccessException(
                "Only the instructor who created this class can manage it.")
        End If
    End Sub

    Private Sub Execute(sql As String, ParamArray parameters() As MySqlParameter)
        Using conn = _connectionFactory.CreateConnection()
            conn.Open()

            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@course_id", _courseId)
                cmd.Parameters.AddRange(parameters)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CopyInviteCode()
        Try
            EnsureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(InviteCode) Then
                StatusMessage = "No invite code is available to copy."
                Return
            End If

            Clipboard.SetText(InviteCode)
            StatusMessage = "Invite code copied."

        Catch ex As Exception
            StatusMessage = "Unable to copy the invite code: " & ex.Message
        End Try
    End Sub

    Private Sub ChangeCourseIcon()
        Try
            EnsureInstructorOwnsClass()

            Dim dialog As New OpenFileDialog With {
                .Title = "Choose a course photo",
                .Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp"
            }

            If dialog.ShowDialog() <> True Then Return

            Dim imageBytes As Byte() = File.ReadAllBytes(dialog.FileName)

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Using cmd As New MySqlCommand(
                    "UPDATE courses SET course_image = @image, updated_at = NOW() " &
                    "WHERE course_id = @course_id AND instructor_id = @user_id", conn)

                    cmd.Parameters.Add("@image", MySqlDbType.MediumBlob).Value = imageBytes
                    cmd.Parameters.AddWithValue("@course_id", _courseId)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)

                    If cmd.ExecuteNonQuery() = 0 Then
                        Throw New InvalidOperationException("Unable to save the course photo.")
                    End If
                End Using
            End Using

            CourseIcon = LoadImageFromBytes(imageBytes)
            StatusMessage = "Course photo saved successfully."

        Catch ex As Exception
            StatusMessage = "Unable to change the course photo: " & ex.Message
        End Try
    End Sub

End Class