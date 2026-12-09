Imports System.Collections
Imports System.Collections.ObjectModel
Imports System.IO
Imports System.Linq
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports Microsoft.Win32
Imports System.Data
Imports System.Diagnostics
Imports System.Windows
Imports System.Windows.Threading
Imports MySql.Data.MySqlClient

Public Class ClassDetailsViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _courseId As Integer
    Private _selectedTabIndex As Integer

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
    Private _quizDueDate As DateTime?
    Private _quizClass As String
    Private _quizFilePath As String
    Private ReadOnly _quizQuestions As ObservableCollection(Of QuizQuestionDraft)
    Private ReadOnly _quizzes As ObservableCollection(Of QuizCard)
    Private _showArchivedQuizzes As Boolean
    Private _selectedQuizScores As DataTable
    Private _selectedQuizScoreSort As String = "Last name (A-Z)"
    Private _quizScoresVisibility As Visibility = Visibility.Collapsed
    Private _quizScoresTitle As String
    Private _submissionTitle As String
    Private _submissionClass As String
    Private _submissionFilePath As String
    Private _students As DataTable
    Private _instructors As DataTable
    Private _selectedInstructorId As Integer?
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
    Private _activitySelectedDate As DateTime? = DateTime.Today
    Private _activityDueHour As String = "11"
    Private _activityDueMinute As String = "59"
    Private _activityDuePeriod As String = "PM"
    Private _activityMaxScore As String
    Private _activityAttachmentPath As String
    Private _selectedActivityId As Integer?
    Private _submissionContent As String
    Private _gradeScore As String
    Private _submissionRemarks As String
    Private _activePopup As String
    Private _studentSearchText As String
    Private _studentSortField As String = "Last Name"
    Private _showArchivedRecords As Boolean
    Private _gradeActivityId As Integer
    Private _gradeUserId As Integer
    Private _gradeSubmissionId As Integer
    Private _gradeTarget As String
    Private _gradeSearchText As String
    Private _selectedSubmissionActivityId As Integer?
    Private _assignmentSubmissionTitle As String
    Private _assignmentSubmissions As DataView
    Private _assignmentSubmissionsVisibility As Visibility = Visibility.Collapsed
    Private _grades As DataTable
    Private _submissionPreviewVisibility As Visibility = Visibility.Collapsed
    Private _submissionPreviewFileName As String
    Private _submissionPreviewDetails As String
    Private _submissionPreviewComment As String
    Private _submissionPreviewHasFile As Boolean
    Private _submissionPreviewImage As ImageSource
    Private _submissionPreviewText As String
    Private _submissionPreviewMessage As String
    Private _previewSubmissionId As Integer
    Private _materialSearchText As String
    Private _activitySearchText As String
    Private _activityStatusFilter As String = String.Empty
    Private _courseFilePreviewVisibility As Visibility = Visibility.Collapsed
    Private _courseFilePreviewFileName As String
    Private _courseFilePreviewImage As ImageSource
    Private _courseFilePreviewText As String
    Private _courseFilePreviewMessage As String
    Private _courseFilePreviewPath As String
    Private ReadOnly _toastTimer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(50)}
    Private _toastElapsed As TimeSpan
    Private _toastMessage As String
    Private _toastVisibility As Visibility = Visibility.Collapsed
    Private _toastOpacity As Double

    Public Sub New(courseId As Integer,
                   connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   Optional selectedActivityId As Integer? = Nothing,
                   Optional initialTabIndex As Integer? = Nothing)

        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))

        _courseId = courseId
        _connectionFactory = connectionFactory
        _session = session
        _selectedActivityId = selectedActivityId
        _quizQuestions = New ObservableCollection(Of QuizQuestionDraft)()
        _quizzes = New ObservableCollection(Of QuizCard)()
        AddHandler _quizzes.CollectionChanged, Sub(sender, args) SubmitQuizCommand.NotifyCanExecuteChanged()

        ' Tab order:
        ' 0 Overview
        ' 1 Materials
        ' 2 Announcements
        ' 3 Assignments
        ' 4 Quizzes
        ' 5 Submissions
        _selectedTabIndex = If(initialTabIndex.HasValue,
                               Math.Max(0, Math.Min(initialTabIndex.Value, 5)),
                               If(selectedActivityId.HasValue, 3, 0))
        AddHandler _toastTimer.Tick, Sub(sender, args) AdvanceToast()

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
        ArchiveCourseRecordCommand = New RelayCommand(
            Sub(parameter) ArchiveCourseRecord(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse AndAlso TypeOf parameter Is DataRowView)

        PostAnnouncementCommand = New RelayCommand(
            Sub(parameter) PostAnnouncement(),
            Function(parameter) _canManageCourse)

        CreateActivityCommand = New RelayCommand(
            Sub(parameter) CreateActivity(),
            Function(parameter) _canManageCourse)

        OpenActivitySubmissionsCommand = New RelayCommand(
            Sub(parameter) OpenActivitySubmissions(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse AndAlso TypeOf parameter Is DataRowView)

        CloseActivitySubmissionsCommand = New RelayCommand(
            Sub(parameter) CloseActivitySubmissions())

        SubmitAssignmentCommand = New RelayCommand(
            Sub(parameter) SubmitAssignment())

        CreateQuizCommand = New RelayCommand(
            Sub(parameter) CreateQuiz(),
            Function(parameter) _canManageCourse)

        AddQuizQuestionCommand = New RelayCommand(Sub(parameter) AddQuizQuestion(),
                                                  Function(parameter) _quizQuestions.Count < 20)
        SubmitQuizCommand = New RelayCommand(Sub(parameter) SubmitQuiz(TryCast(parameter, QuizCard)),
                                             Function(parameter) TypeOf parameter Is QuizCard)
        ArchiveQuizCommand = New RelayCommand(Sub(parameter) ArchiveQuiz(TryCast(parameter, QuizCard)),
                                              Function(parameter) _canManageCourse AndAlso TypeOf parameter Is QuizCard)
        ShowQuizScoresCommand = New RelayCommand(Sub(parameter) LoadQuizScores(TryCast(parameter, QuizCard)),
                                                 Function(parameter) _canManageCourse AndAlso TypeOf parameter Is QuizCard)
        CloseQuizScoresCommand = New RelayCommand(Sub(parameter) CloseQuizScores())

        CloseCreateQuizPopupCommand = New RelayCommand(
            Sub(parameter) CloseCreateQuizPopup())

        OpenCreateQuizPopupCommand = New RelayCommand(
            Sub(parameter) OpenCreateQuizPopup(),
            Function(parameter) _canManageCourse)

        GradeSubmissionCommand = New RelayCommand(
            Sub(parameter) GradeSubmission(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse)

        OpenActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) OpenActivityAttachment(TryCast(parameter, String)))
        PreviewCourseFileCommand = New RelayCommand(
            Sub(parameter) PreviewCourseFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)
        OpenActivityDetailsCommand = New RelayCommand(
            Sub(parameter) OpenActivityDetails(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)
        DownloadCourseFileCommand = New RelayCommand(
            Sub(parameter) DownloadCourseFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)
        CloseCourseFilePreviewCommand = New RelayCommand(
            Sub(parameter) CloseCourseFilePreview())
        DownloadCoursePreviewFileCommand = New RelayCommand(
            Sub(parameter) DownloadCoursePreviewFile(),
            Function(parameter) Not String.IsNullOrWhiteSpace(_courseFilePreviewPath) AndAlso IO.File.Exists(_courseFilePreviewPath))

        OpenSubmissionFileCommand = New RelayCommand(
            Sub(parameter) OpenSubmissionFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)

        PreviewSubmissionFileCommand = New RelayCommand(
            Sub(parameter) PreviewSubmissionFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)

        DownloadSubmissionFileCommand = New RelayCommand(
            Sub(parameter) DownloadSubmissionFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)

        PreviewGradeSubmissionFileCommand = New RelayCommand(
            Sub(parameter) PreviewGradeSubmissionFile(),
            Function(parameter) _gradeSubmissionId > 0)

        DownloadGradeSubmissionFileCommand = New RelayCommand(
            Sub(parameter) DownloadGradeSubmissionFile(),
            Function(parameter) _gradeSubmissionId > 0)

        DownloadPreviewSubmissionFileCommand = New RelayCommand(
            Sub(parameter) DownloadPreviewSubmissionFile(),
            Function(parameter) _previewSubmissionId > 0 AndAlso _submissionPreviewHasFile)

        CloseSubmissionPreviewCommand = New RelayCommand(
            Sub(parameter) CloseSubmissionPreview())

        OpenSelectedActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) OpenActivityAttachment(SelectedActivityAttachmentPath),
            Function(parameter) Not String.IsNullOrWhiteSpace(SelectedActivityAttachmentPath))
        PreviewSelectedActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) PreviewCourseFilePath(SelectedActivityAttachmentPath),
            Function(parameter) Not String.IsNullOrWhiteSpace(SelectedActivityAttachmentPath))

        OpenSelectedSubmissionFileCommand = New RelayCommand(
            Sub(parameter) OpenSelectedStudentSubmissionFile(),
            Function(parameter) SelectedActivityHasSubmittedFile)

        OpenMaterialPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("material"),
            Function(parameter) _canManageCourse)

        OpenAnnouncementPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("announcement"),
            Function(parameter) _canManageCourse)

        OpenAssignmentPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("assignment"),
            Function(parameter) _canManageCourse)

        SetActivityStatusFilterCommand = New RelayCommand(
            Sub(parameter) SetActivityStatusFilter(Convert.ToString(parameter)))

        OpenSubmitPopupCommand = New RelayCommand(
            Sub(parameter) ShowPopup("submit"),
            Function(parameter) _isStudent AndAlso selectedActivityId.HasValue)

        OpenGradePopupCommand = New RelayCommand(
            Sub(parameter) OpenGradePopup(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse)

        ClosePopupCommand = New RelayCommand(
            Sub(parameter) CloseAllPopups())

        LoadClass()

        If _isStudent AndAlso selectedActivityId.HasValue Then
            ShowPopup("submit")
        End If
    End Sub

    Private Sub PreviewCourseFile(row As DataRowView)
        Try
            If row Is Nothing Then Throw New ArgumentException("Select a file to preview.")
            Dim recordType = Convert.ToString(row("RecordType"))
            Dim pathColumn = If(recordType = "material", "FilePath", "AttachmentPath")
            Dim path = If(row.Row.IsNull(pathColumn), String.Empty, Convert.ToString(row(pathColumn)))
            PreviewCourseFilePath(path)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub PreviewCourseFilePath(path As String)
        Try
            If String.IsNullOrWhiteSpace(path) Then Throw New InvalidOperationException("No file is attached to this record.")

            _courseFilePreviewPath = path
            CourseFilePreviewFileName = IO.Path.GetFileName(path)
            CourseFilePreviewImage = Nothing
            CourseFilePreviewText = String.Empty
            CourseFilePreviewMessage = String.Empty

            If Not IO.File.Exists(path) Then Throw New IO.FileNotFoundException("The file could not be found on this device.", path)
            Dim extension = IO.Path.GetExtension(path).ToLowerInvariant()
            If {".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff"}.Contains(extension) Then
                CourseFilePreviewImage = LoadImageFromBytes(IO.File.ReadAllBytes(path))
                If CourseFilePreviewImage Is Nothing Then CourseFilePreviewMessage = "This image could not be previewed. Download it to open it."
            ElseIf {".txt", ".csv", ".json", ".xml", ".md", ".sql", ".cs", ".vb", ".xaml", ".py", ".js", ".html", ".htm", ".css", ".log", ".yml", ".yaml"}.Contains(extension) Then
                Dim fileInfo As New FileInfo(path)
                If fileInfo.Length > 2 * 1024 * 1024 Then
                    CourseFilePreviewMessage = "This file is too large to preview. Download it to open it."
                Else
                    CourseFilePreviewText = IO.File.ReadAllText(path)
                End If
            Else
                CourseFilePreviewMessage = "Preview is not available for this file type. Download it to open it."
            End If

            CourseFilePreviewVisibility = Visibility.Visible
            OnPropertyChanged(NameOf(AnyPopupVisibility))
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub OpenActivityDetails(row As DataRowView)
        Try
            If row Is Nothing OrElse row.Row.IsNull("ID") Then
                Throw New ArgumentException("Select an assignment first.")
            End If

            SelectedActivityId = Convert.ToInt32(row("ID"))
            ShowPopup("submit")
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub DownloadCourseFile(row As DataRowView)
        Try
            If row Is Nothing Then Throw New ArgumentException("Select a file to download.")
            Dim recordType = Convert.ToString(row("RecordType"))
            Dim pathColumn = If(recordType = "material", "FilePath", "AttachmentPath")
            Dim path = If(row.Row.IsNull(pathColumn), String.Empty, Convert.ToString(row(pathColumn)))
            If String.IsNullOrWhiteSpace(path) OrElse Not IO.File.Exists(path) Then
                Throw New FileNotFoundException("The file could not be found on this device.", path)
            End If

            Dim dialog As New SaveFileDialog With {
                .Title = "Download class file",
                .FileName = IO.Path.GetFileName(path),
                .Filter = "All files (*.*)|*.*",
                .AddExtension = True
            }
            If dialog.ShowDialog() = True Then
                IO.File.Copy(path, dialog.FileName, True)
                ShowToast("File downloaded successfully.")
            End If
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub CloseCourseFilePreview()
        CourseFilePreviewVisibility = Visibility.Collapsed
        CourseFilePreviewImage = Nothing
        CourseFilePreviewText = String.Empty
        CourseFilePreviewMessage = String.Empty
        _courseFilePreviewPath = String.Empty
        OnPropertyChanged(NameOf(AnyPopupVisibility))
    End Sub

    Private Sub DownloadCoursePreviewFile()
        Try
            If String.IsNullOrWhiteSpace(_courseFilePreviewPath) OrElse Not IO.File.Exists(_courseFilePreviewPath) Then
                Throw New FileNotFoundException("The file could not be found on this device.", _courseFilePreviewPath)
            End If

            Dim dialog As New SaveFileDialog With {
                .Title = "Download class file",
                .FileName = IO.Path.GetFileName(_courseFilePreviewPath),
                .Filter = "All files (*.*)|*.*",
                .AddExtension = True
            }
            If dialog.ShowDialog() = True Then
                IO.File.Copy(_courseFilePreviewPath, dialog.FileName, True)
                ShowToast("File downloaded successfully.")
            End If
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub ApplyMaterialFilter()
        If _materials Is Nothing Then Return
        Dim search = If(MaterialSearchText, String.Empty).Trim().Replace("'", "''")
        _materials.DefaultView.RowFilter = If(search.Length = 0,
            String.Empty,
            $"Convert([Title], 'System.String') LIKE '%{search}%' OR Convert([Description], 'System.String') LIKE '%{search}%' OR Convert([FileName], 'System.String') LIKE '%{search}%' OR Convert([Uploaded By], 'System.String') LIKE '%{search}%'")
    End Sub

    Private Sub ApplyActivityFilter()
        If _activities Is Nothing Then Return
        Dim search = If(ActivitySearchText, String.Empty).Trim().Replace("'", "''")
        Dim filters As New List(Of String)()

        If search.Length > 0 Then
            filters.Add($"(Convert([Title], 'System.String') LIKE '%{search}%' OR Convert([Description], 'System.String') LIKE '%{search}%' OR Convert([Type], 'System.String') LIKE '%{search}%' OR Convert([FileName], 'System.String') LIKE '%{search}%')")
        End If

        Dim dueDate = DateTime.Now.ToString("MM/dd/yyyy HH:mm:ss", Globalization.CultureInfo.InvariantCulture)
        Select Case _activityStatusFilter
            Case "Upcoming"
                filters.Add($"[Due Date] IS NOT NULL AND [Due Date] >= #{dueDate}# AND [IsCompleted] = false")
            Case "Past Due"
                filters.Add($"[Due Date] IS NOT NULL AND [Due Date] < #{dueDate}# AND [IsCompleted] = false")
            Case "Completed"
                filters.Add("[IsCompleted] = true")
        End Select

        _activities.DefaultView.RowFilter = String.Join(" AND ", filters)
    End Sub

    Private Sub SetActivityStatusFilter(status As String)
        _activityStatusFilter = If(_activityStatusFilter = status, String.Empty, status)
        ApplyActivityFilter()
    End Sub

    Public ReadOnly Property CopyInviteCodeCommand As RelayCommand
    Public ReadOnly Property ChangeCourseIconCommand As RelayCommand
    Public ReadOnly Property UploadMaterialCommand As RelayCommand
    Public ReadOnly Property ArchiveCourseRecordCommand As RelayCommand
    Public ReadOnly Property PostAnnouncementCommand As RelayCommand
    Public ReadOnly Property CreateActivityCommand As RelayCommand
    Public ReadOnly Property SubmitAssignmentCommand As RelayCommand

    Public Property QuizSearchText As String
    Public ReadOnly Property OpenCreateQuizPopupCommand As RelayCommand
    Public ReadOnly Property CloseCreateQuizPopupCommand As RelayCommand
    Public ReadOnly Property CreateQuizCommand As RelayCommand
    Public ReadOnly Property AddQuizQuestionCommand As RelayCommand
    Public ReadOnly Property SubmitQuizCommand As RelayCommand
    Public ReadOnly Property ArchiveQuizCommand As RelayCommand
    Public ReadOnly Property ShowQuizScoresCommand As RelayCommand
    Public ReadOnly Property CloseQuizScoresCommand As RelayCommand
    Public ReadOnly Property QuizQuestions As ObservableCollection(Of QuizQuestionDraft)
        Get
            Return _quizQuestions
        End Get
    End Property

    Public Property CourseFilePreviewVisibility As Visibility
        Get
            Return _courseFilePreviewVisibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_courseFilePreviewVisibility, value)
        End Set
    End Property

    Public ReadOnly Property QuizScoreSortOptions As String()
        Get
            Return {"Last name (A-Z)", "Highest score"}
        End Get
    End Property

    Public Property SelectedQuizScoreSort As String
        Get
            Return _selectedQuizScoreSort
        End Get
        Set(value As String)
            If SetProperty(_selectedQuizScoreSort, value) Then ApplyQuizScoreSort()
        End Set
    End Property

    Public Property QuizDueDate As DateTime?
        Get
            Return _quizDueDate
        End Get
        Set(value As DateTime?)
            SetProperty(_quizDueDate, value)
        End Set
    End Property

    Public Property CourseFilePreviewFileName As String
        Get
            Return _courseFilePreviewFileName
        End Get
        Private Set(value As String)
            SetProperty(_courseFilePreviewFileName, value)
        End Set
    End Property

    Public Property CourseFilePreviewImage As ImageSource
        Get
            Return _courseFilePreviewImage
        End Get
        Private Set(value As ImageSource)
            If SetProperty(_courseFilePreviewImage, value) Then OnPropertyChanged(NameOf(CourseFilePreviewImageVisibility))
        End Set
    End Property

    Public Property CourseFilePreviewText As String
        Get
            Return _courseFilePreviewText
        End Get
        Private Set(value As String)
            If SetProperty(_courseFilePreviewText, value) Then OnPropertyChanged(NameOf(CourseFilePreviewTextVisibility))
        End Set
    End Property

    Public Property CourseFilePreviewMessage As String
        Get
            Return _courseFilePreviewMessage
        End Get
        Private Set(value As String)
            If SetProperty(_courseFilePreviewMessage, value) Then OnPropertyChanged(NameOf(CourseFilePreviewMessageVisibility))
        End Set
    End Property

    Public ReadOnly Property CourseFilePreviewImageVisibility As Visibility
        Get
            Return If(CourseFilePreviewImage Is Nothing, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property CourseFilePreviewTextVisibility As Visibility
        Get
            Return If(String.IsNullOrEmpty(CourseFilePreviewText), Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property CourseFilePreviewMessageVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(CourseFilePreviewMessage), Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public Property ToastMessage As String
        Get
            Return _toastMessage
        End Get
        Private Set(value As String)
            SetProperty(_toastMessage, value)
        End Set
    End Property

    Private Sub ShowToast(message As String)
        _toastTimer.Stop()
        ToastMessage = message
        ToastOpacity = 1
        ToastVisibility = Visibility.Visible
        _toastElapsed = TimeSpan.Zero
        StatusMessage = String.Empty
        _toastTimer.Start()
    End Sub

    Private Sub AdvanceToast()
        _toastElapsed += _toastTimer.Interval
        If _toastElapsed.TotalSeconds <= 4 Then Return

        ToastOpacity = Math.Max(0, 1 - (_toastElapsed.TotalSeconds - 4))
        If _toastElapsed.TotalSeconds >= 5 Then
            _toastTimer.Stop()
            ToastVisibility = Visibility.Collapsed
            ToastMessage = String.Empty
            ToastOpacity = 0
        End If
    End Sub

    Public Property ToastVisibility As Visibility
        Get
            Return _toastVisibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_toastVisibility, value)
        End Set
    End Property

    Public Property ToastOpacity As Double
        Get
            Return _toastOpacity
        End Get
        Private Set(value As Double)
            SetProperty(_toastOpacity, value)
        End Set
    End Property

    Public Property ShowArchivedRecords As Boolean
        Get
            Return _showArchivedRecords
        End Get
        Set(value As Boolean)
            If SetProperty(_showArchivedRecords, value) AndAlso _canManageCourse Then LoadClass()
        End Set
    End Property

    Public Property ShowArchivedQuizzes As Boolean
        Get
            Return _showArchivedQuizzes
        End Get
        Set(value As Boolean)
            If SetProperty(_showArchivedQuizzes, value) AndAlso _canManageCourse Then LoadClass()
        End Set
    End Property

    Public Property SelectedQuizScores As DataTable
        Get
            Return _selectedQuizScores
        End Get
        Private Set(value As DataTable)
            SetProperty(_selectedQuizScores, value)
        End Set
    End Property

    Public Property QuizScoresVisibility As Visibility
        Get
            Return _quizScoresVisibility
        End Get
        Private Set(value As Visibility)
            If SetProperty(_quizScoresVisibility, value) Then OnPropertyChanged(NameOf(AnyPopupVisibility))
        End Set
    End Property

    Public Property QuizScoresTitle As String
        Get
            Return _quizScoresTitle
        End Get
        Private Set(value As String)
            SetProperty(_quizScoresTitle, value)
        End Set
    End Property

    Public ReadOnly Property Quizzes As IEnumerable
        Get
            Return _quizzes
        End Get
    End Property

    Public ReadOnly Property OpenCreateSubmissionPopupCommand As RelayCommand
    Public ReadOnly Property CreateSubmissionCommand As RelayCommand
    Public ReadOnly Property GradeSubmissionCommand As RelayCommand
    Public ReadOnly Property OpenActivityAttachmentCommand As RelayCommand
    Public ReadOnly Property PreviewCourseFileCommand As RelayCommand
    Public ReadOnly Property OpenActivityDetailsCommand As RelayCommand
    Public ReadOnly Property DownloadCourseFileCommand As RelayCommand
    Public ReadOnly Property SetActivityStatusFilterCommand As RelayCommand
    Public ReadOnly Property DownloadCoursePreviewFileCommand As RelayCommand
    Public ReadOnly Property CloseCourseFilePreviewCommand As RelayCommand
    Public ReadOnly Property OpenSubmissionFileCommand As RelayCommand
    Public ReadOnly Property PreviewSubmissionFileCommand As RelayCommand
    Public ReadOnly Property DownloadSubmissionFileCommand As RelayCommand
    Public ReadOnly Property PreviewGradeSubmissionFileCommand As RelayCommand
    Public ReadOnly Property DownloadGradeSubmissionFileCommand As RelayCommand
    Public ReadOnly Property DownloadPreviewSubmissionFileCommand As RelayCommand
    Public ReadOnly Property CloseSubmissionPreviewCommand As RelayCommand
    Public ReadOnly Property OpenSelectedActivityAttachmentCommand As RelayCommand
    Public ReadOnly Property PreviewSelectedActivityAttachmentCommand As RelayCommand
    Public ReadOnly Property OpenSelectedSubmissionFileCommand As RelayCommand
    Public ReadOnly Property OpenMaterialPopupCommand As RelayCommand
    Public ReadOnly Property OpenAnnouncementPopupCommand As RelayCommand
    Public ReadOnly Property OpenAssignmentPopupCommand As RelayCommand
    Public ReadOnly Property OpenSubmitPopupCommand As RelayCommand
    Public ReadOnly Property OpenGradePopupCommand As RelayCommand
    Public ReadOnly Property OpenActivitySubmissionsCommand As RelayCommand
    Public ReadOnly Property CloseActivitySubmissionsCommand As RelayCommand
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

    Public ReadOnly Property SelectedActivitySubmissionRemarks As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse Not submission.Table.Columns.Contains("Remarks") OrElse submission.IsNull("Remarks") Then
                Return String.Empty
            End If
            Return Convert.ToString(submission("Remarks"))
        End Get
    End Property

    Public ReadOnly Property InstructorChoices As DataView
        Get
            Return If(_instructors Is Nothing, Nothing, _instructors.DefaultView)
        End Get
    End Property

    Public Property SelectedInstructorId As Integer?
        Get
            Return _selectedInstructorId
        End Get
        Set(value As Integer?)
            SetProperty(_selectedInstructorId, value)
        End Set
    End Property

    Public Property SubmissionRemarks As String
        Get
            Return _submissionRemarks
        End Get
        Set(value As String)
            SetProperty(_submissionRemarks, value)
        End Set
    End Property

    Public Property ActivitySelectedDate As DateTime?
        Get
            Return _activitySelectedDate
        End Get
        Set(value As DateTime?)
            SetProperty(_activitySelectedDate, value)
        End Set
    End Property

    Public ReadOnly Property ActivityDueHours As IEnumerable(Of String)
        Get
            Return Enumerable.Range(1, 12).Select(Function(hour) hour.ToString("00"))
        End Get
    End Property

    Public ReadOnly Property ActivityDueMinutes As IEnumerable(Of String)
        Get
            Return Enumerable.Range(0, 60).Select(Function(minute) minute.ToString("00"))
        End Get
    End Property

    Public ReadOnly Property ActivityDuePeriods As IEnumerable(Of String)
        Get
            Return {"AM", "PM"}
        End Get
    End Property

    Public Property ActivityDueHour As String
        Get
            Return _activityDueHour
        End Get
        Set(value As String)
            SetProperty(_activityDueHour, value)
        End Set
    End Property

    Public Property ActivityDueMinute As String
        Get
            Return _activityDueMinute
        End Get
        Set(value As String)
            SetProperty(_activityDueMinute, value)
        End Set
    End Property

    Public Property ActivityDuePeriod As String
        Get
            Return _activityDuePeriod
        End Get
        Set(value As String)
            SetProperty(_activityDuePeriod, value)
        End Set
    End Property

    Public ReadOnly Property EarliestActivityDate As DateTime
        Get
            Return DateTime.Today
        End Get
    End Property

    Public Property StudentSortField As String
        Get
            Return _studentSortField
        End Get
        Set(value As String)
            If SetProperty(_studentSortField, value) Then ApplyStudentSort()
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

    Public Property ActivityAttachmentPath As String
        Get
            Return _activityAttachmentPath
        End Get
        Set(value As String)
            SetProperty(_activityAttachmentPath, value)
        End Set
    End Property

    Public Property SelectedTabIndex As Integer
        Get
            Return _selectedTabIndex
        End Get
        Private Set(value As Integer)
            SetProperty(_selectedTabIndex, value)
        End Set
    End Property

    Public Property AssignmentSubmissionTitle As String
        Get
            Return _assignmentSubmissionTitle
        End Get
        Private Set(value As String)
            SetProperty(_assignmentSubmissionTitle, value)
        End Set
    End Property

    Public Property AssignmentSubmissionsVisibility As Visibility
        Get
            Return _assignmentSubmissionsVisibility
        End Get
        Private Set(value As Visibility)
            If SetProperty(_assignmentSubmissionsVisibility, value) Then OnPropertyChanged(NameOf(AnyPopupVisibility))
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

    Public Property MaterialSearchText As String
        Get
            Return _materialSearchText
        End Get
        Set(value As String)
            If SetProperty(_materialSearchText, value) Then ApplyMaterialFilter()
        End Set
    End Property

    Public Property ActivitySearchText As String
        Get
            Return _activitySearchText
        End Get
        Set(value As String)
            If SetProperty(_activitySearchText, value) Then ApplyActivityFilter()
        End Set
    End Property

    Public ReadOnly Property Submissions As DataView
        Get
            Return If(_submissions Is Nothing, Nothing, _submissions.DefaultView)
        End Get
    End Property

    Public Property AssignmentSubmissions As DataView
        Get
            Return _assignmentSubmissions
        End Get
        Private Set(value As DataView)
            SetProperty(_assignmentSubmissions, value)
        End Set
    End Property

    Public ReadOnly Property NoStudentSubmissionsVisibility As Visibility
        Get
            Return If(_submissions Is Nothing OrElse _submissions.Rows.Count = 0,
                      Visibility.Visible,
                      Visibility.Collapsed)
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
            Return If(_isStudent AndAlso SelectedActivityId.HasValue, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionVisibility As Visibility
        Get
            Return If(StudentSubmissionIsComplete(SelectedStudentSubmissionRow()),
                      Visibility.Visible,
                      Visibility.Collapsed)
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
            If SetProperty(_materialPath, value) Then OnPropertyChanged(NameOf(MaterialFileName))
        End Set
    End Property

    Public ReadOnly Property MaterialFileName As String
        Get
            Return If(String.IsNullOrWhiteSpace(MaterialPath), String.Empty, IO.Path.GetFileName(MaterialPath))
        End Get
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
                OnPropertyChanged(NameOf(SelectedActivityAttachmentName))
                NotifySelectedActivitySubmissionProperties()
                RefreshRoleCommands()
                OpenSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
                PreviewSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
                OpenSelectedSubmissionFileCommand.NotifyCanExecuteChanged()

                If _isStudent AndAlso SelectedActivityId.HasValue Then
                    SubmissionFilePath = String.Empty
                    SubmissionContent = String.Empty
                    ShowPopup("submit")
                End If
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

    Public ReadOnly Property SelectedActivityAttachmentName As String
        Get
            Dim path = SelectedActivityAttachmentPath
            Return If(String.IsNullOrWhiteSpace(path), "No attachment provided", IO.Path.GetFileName(path))
        End Get
    End Property

    Public ReadOnly Property SelectedActivityNeedsSubmission As Boolean
        Get
            Return _isStudent AndAlso
                   SelectedActivityId.HasValue AndAlso
                   Not StudentSubmissionIsComplete(SelectedStudentSubmissionRow())
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionStatus As String
        Get
            Dim submission = SelectedStudentSubmissionRow()

            If Not StudentSubmissionIsComplete(submission) Then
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

    Public ReadOnly Property SelectedActivitySubmissionFileName As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing Then Return "No file attached"

            If Not submission.IsNull("FileName") AndAlso
               Not String.IsNullOrWhiteSpace(Convert.ToString(submission("FileName"))) Then
                Return IO.Path.GetFileName(Convert.ToString(submission("FileName")))
            End If

            Dim filePath = SelectedActivitySubmissionFilePath
            Return If(String.IsNullOrWhiteSpace(filePath),
                      "No file attached",
                      IO.Path.GetFileName(filePath))
        End Get
    End Property

    Public ReadOnly Property SelectedActivityHasSubmittedFile As Boolean
        Get
            Return StudentSubmissionIsComplete(SelectedStudentSubmissionRow()) AndAlso
                   Not String.Equals(SelectedActivitySubmissionFileName,
                                     "No file attached",
                                     StringComparison.OrdinalIgnoreCase)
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
            Return If(Not String.IsNullOrEmpty(_activePopup) OrElse
                      SubmissionPreviewVisibility = Visibility.Visible OrElse
                       CourseFilePreviewVisibility = Visibility.Visible OrElse
                       QuizScoresVisibility = Visibility.Visible OrElse
                       AssignmentSubmissionsVisibility = Visibility.Visible,
                      Visibility.Visible,
                      Visibility.Collapsed)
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

    Public ReadOnly Property SelectedActivityPopupTitle As String
        Get
            Return If(_isStudent, "Submit Assignment", "Assignment Details")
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

    Public Property SubmissionPreviewVisibility As Visibility
        Get
            Return _submissionPreviewVisibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_submissionPreviewVisibility, value)
        End Set
    End Property

    Public Property SubmissionPreviewFileName As String
        Get
            Return _submissionPreviewFileName
        End Get
        Private Set(value As String)
            SetProperty(_submissionPreviewFileName, value)
        End Set
    End Property

    Public Property SubmissionPreviewDetails As String
        Get
            Return _submissionPreviewDetails
        End Get
        Private Set(value As String)
            SetProperty(_submissionPreviewDetails, value)
        End Set
    End Property

    Public Property SubmissionPreviewComment As String
        Get
            Return _submissionPreviewComment
        End Get
        Private Set(value As String)
            SetProperty(_submissionPreviewComment, value)
        End Set
    End Property

    Public ReadOnly Property SubmissionPreviewHasFile As Boolean
        Get
            Return _submissionPreviewHasFile
        End Get
    End Property

    Public Property SubmissionPreviewImage As ImageSource
        Get
            Return _submissionPreviewImage
        End Get
        Private Set(value As ImageSource)
            SetProperty(_submissionPreviewImage, value)
        End Set
    End Property

    Public Property SubmissionPreviewText As String
        Get
            Return _submissionPreviewText
        End Get
        Private Set(value As String)
            SetProperty(_submissionPreviewText, value)
        End Set
    End Property

    Public Property SubmissionPreviewMessage As String
        Get
            Return _submissionPreviewMessage
        End Get
        Private Set(value As String)
            SetProperty(_submissionPreviewMessage, value)
        End Set
    End Property

    Public ReadOnly Property SubmissionPreviewImageVisibility As Visibility
        Get
            Return If(SubmissionPreviewImage Is Nothing, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property SubmissionPreviewTextVisibility As Visibility
        Get
            Return If(String.IsNullOrEmpty(SubmissionPreviewText), Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property SubmissionPreviewMessageVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(SubmissionPreviewMessage), Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property SubmissionPreviewCommentVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(SubmissionPreviewComment), Visibility.Collapsed, Visibility.Visible)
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
                Dim activeFlag = If(ShowArchivedRecords, 0, 1)

                Dim instructorId As Integer
                Dim courseImageBytes As Byte() = Nothing

                Using cmd As New MySqlCommand(
                    "SELECT c.course_id, c.course_code, c.course_name, c.class_code, " &
                    "c.description, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name), c.instructor_id, c.course_image " &
                    "FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id " &
                    "WHERE c.course_id = @course_id " &
                    "AND ((@is_instructor = 1 AND (c.instructor_id = @user_id OR EXISTS (" &
                    "SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id " &
                    "AND cm.user_id = @user_id AND cm.role_in_course = 'instructor'))) " &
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

                _canManageCourse = isInstructor

                Using instructorCommand As New MySqlCommand(
                    "SELECT u.user_id AS UserId, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName " &
                    "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
                    "WHERE r.role_name = 'instructor' AND u.is_active = 1 ORDER BY u.last_name, u.first_name, u.middle_name", conn)
                    Using adapter As New MySqlDataAdapter(instructorCommand)
                        _instructors = New DataTable()
                        adapter.Fill(_instructors)
                    End Using
                End Using
                SelectedInstructorId = instructorId

                _materials = GetTable(conn,
                    "SELECT lm.material_id AS RecordId, 'material' AS RecordType, lm.is_active AS IsActive, " &
                    "IF(lm.is_active = 1, 'Archive', 'Restore') AS ArchiveAction, " &
                    "lm.title AS Title, lm.description AS Description, lm.file_type AS Type, " &
                    "lm.uploaded_at AS Date, lm.file_path AS FilePath, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS 'Uploaded By' " &
                    "FROM learning_materials lm INNER JOIN users u ON u.user_id = lm.uploaded_by " &
                    "WHERE lm.course_id = @course_id AND lm.is_active = " & activeFlag.ToString() & " ORDER BY lm.uploaded_at DESC")

                If Not _materials.Columns.Contains("FileName") Then _materials.Columns.Add("FileName", GetType(String))
                For Each materialRow As DataRow In _materials.Rows
                    materialRow("FileName") = IO.Path.GetFileName(Convert.ToString(materialRow("FilePath")))
                Next
                ApplyMaterialFilter()

                _announcements = GetTable(conn,
                    "SELECT a.title AS Title, a.content AS Content, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Author, a.created_at AS Date " &
                    "FROM announcements a INNER JOIN users u ON u.user_id = a.posted_by " &
                    "WHERE a.course_id = @course_id AND a.is_active = 1 ORDER BY a.created_at DESC")

                _activities = GetTable(conn,
                    "SELECT activity_id AS ID, activity_id AS RecordId, 'activity' AS RecordType, is_active AS IsActive, " &
                    "IF(is_active = 1, 'Archive', 'Restore') AS ArchiveAction, title AS Title, " &
                    "description AS Description, type AS Type, due_date AS 'Due Date', " &
                    "CONCAT(max_score, '%') AS 'Max Score', attachment_path AS AttachmentPath, " &
                    "EXISTS (SELECT 1 FROM submissions s WHERE s.activity_id = activities.activity_id " &
                    "AND s.user_id = @user_id AND s.is_active = 1 " &
                    "AND (s.is_submitted = 1 OR s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late'))) AS IsCompleted " &
                    "FROM activities WHERE course_id = @course_id AND is_active = " & activeFlag.ToString() & " ORDER BY due_date", user.UserId)

                If Not _activities.Columns.Contains("FileName") Then _activities.Columns.Add("FileName", GetType(String))
                For Each activityRow As DataRow In _activities.Rows
                    activityRow("FileName") = IO.Path.GetFileName(Convert.ToString(activityRow("AttachmentPath")))
                Next
                ApplyActivityFilter()

                If _canManageCourse Then
                    _submissions = GetTable(conn,
                        "SELECT s.submission_id AS SubmissionId, s.activity_id AS ActivityId, s.user_id AS UserId, " &
                        "COALESCE(NULLIF(s.file_name, ''), s.file_path, '') AS FileName, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, " &
                        "a.title AS Assignment, s.submitted_at AS 'Submitted At', s.status AS Status, " &
                        "CASE WHEN s.grade IS NULL THEN '--' ELSE CONCAT(ROUND(s.grade / NULLIF(a.max_score, 0) * 100, 2), '%') END AS Grade, " &
                        "s.file_path AS 'File Path', s.content AS Content, " &
                        "s.remarks AS Remarks, s.is_active AS IsActive, " &
                        "IF(s.is_active = 1, 'Archive', 'Restore') AS ArchiveAction, 'submission' AS RecordType, " &
                        "s.submission_id AS RecordId " &
                        "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                        "INNER JOIN users u ON u.user_id = s.user_id " &
                        "WHERE a.course_id = @course_id AND a.is_active = 1 AND s.is_active = " & activeFlag.ToString() & " " &
                        "AND (s.is_submitted = 1 OR s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late')) " &
                        "ORDER BY s.submitted_at DESC")

                    _students = GetTable(conn,
                        "SELECT CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, cm.joined_at AS 'Joined At', " &
                        "u.first_name AS FirstName, u.middle_name AS MiddleName, u.last_name AS LastName " &
                        "FROM course_members cm INNER JOIN users u ON u.user_id = cm.user_id " &
                        "WHERE cm.course_id = @course_id AND cm.role_in_course = 'student' " &
                        "ORDER BY u.last_name, u.first_name, u.middle_name")
                Else
                    _submissions = GetTable(conn,
                        "SELECT s.submission_id AS SubmissionId, s.activity_id AS ActivityId, " &
                        "a.title AS Assignment, COALESCE(NULLIF(s.file_name, ''), s.file_path, '') AS FileName, " &
                        "s.submitted_at AS 'Submitted At', s.status AS Status, " &
                        "CASE WHEN s.grade IS NULL THEN '--' ELSE CONCAT(ROUND(s.grade / NULLIF(a.max_score, 0) * 100, 2), '%') END AS Grade, " &
                        "s.file_path AS 'File Path', s.content AS Content, " &
                        "s.remarks AS Remarks " &
                        "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                        "WHERE a.course_id = @course_id AND a.is_active = 1 AND s.user_id = @user_id AND s.is_active = 1 " &
                        "AND (s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late')) " &
                        "ORDER BY s.submitted_at DESC", user.UserId)
                End If

                LoadQuizzes(conn, user.UserId)
            End Using

            OnPropertyChanged(NameOf(Materials))
            OnPropertyChanged(NameOf(Announcements))
            OnPropertyChanged(NameOf(Activities))
            OnPropertyChanged(NameOf(Quizzes))
            OnPropertyChanged(NameOf(SelectedActivityAttachmentPath))
            OnPropertyChanged(NameOf(Submissions))
            OnPropertyChanged(NameOf(NoStudentSubmissionsVisibility))
            OnPropertyChanged(NameOf(Students))
            OnPropertyChanged(NameOf(InstructorChoices))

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
            ApplyStudentSort()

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

    Private Function StudentSubmissionIsComplete(submission As DataRow) As Boolean
        If submission Is Nothing Then Return False
        If Not submission.IsNull("Submitted At") Then Return True
        If submission.IsNull("Status") Then Return False

        Dim status = Convert.ToString(submission("Status"))
        Return status.Equals("submitted", StringComparison.OrdinalIgnoreCase) OrElse
               status.Equals("graded", StringComparison.OrdinalIgnoreCase) OrElse
               status.Equals("late", StringComparison.OrdinalIgnoreCase)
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
        OnPropertyChanged(NameOf(SelectedActivityAttachmentName))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionStatus))
        OnPropertyChanged(NameOf(SelectedActivityGrade))
        OnPropertyChanged(NameOf(SelectedActivitySubmittedAt))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionFilePath))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionFileName))
        OnPropertyChanged(NameOf(SelectedActivityHasSubmittedFile))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionContent))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionVisibility))
        OnPropertyChanged(NameOf(SubmitButtonVisibility))
        OpenSelectedSubmissionFileCommand.NotifyCanExecuteChanged()
    End Sub

    Private Sub UploadMaterial()
        Try
            EnsureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(MaterialTitle) OrElse
               String.IsNullOrWhiteSpace(MaterialPath) Then
                Throw New ArgumentException("Enter a title and select a material file.")
            End If

            If Not SelectedInstructorId.HasValue Then Throw New ArgumentException("Select an instructor.")
            If String.IsNullOrWhiteSpace(MaterialDescription) Then Throw New ArgumentException("Enter a material description.")

            Execute(
                "INSERT INTO learning_materials (course_id, uploaded_by, title, description, file_path, file_type, uploaded_at) " &
                "VALUES (@course_id, @user_id, @title, @description, @path, @type, NOW())",
                New MySqlParameter("@user_id", SelectedInstructorId.Value),
                New MySqlParameter("@title", MaterialTitle.Trim()),
                New MySqlParameter("@description", If(MaterialDescription, String.Empty).Trim()),
                New MySqlParameter("@path", MaterialPath.Trim()),
                New MySqlParameter("@type", IO.Path.GetExtension(MaterialPath.Trim())))

            ShowToast("Learning material added to this class.")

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

            ShowToast("Announcement posted to this class.")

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

            If Not ActivitySelectedDate.HasValue OrElse ActivitySelectedDate.Value.Date < DateTime.Today Then
                Throw New ArgumentException("Choose a due date that is today or later.")
            End If
            Dim hour As Integer
            Dim minute As Integer
            If Not Integer.TryParse(ActivityDueHour, hour) OrElse hour < 1 OrElse hour > 12 OrElse
               Not Integer.TryParse(ActivityDueMinute, minute) OrElse minute < 0 OrElse minute > 59 OrElse
               (ActivityDuePeriod <> "AM" AndAlso ActivityDuePeriod <> "PM") Then
                Throw New ArgumentException("Enter a valid due time.")
            End If
            If ActivityDuePeriod = "AM" Then
                If hour = 12 Then hour = 0
            ElseIf hour < 12 Then
                hour += 12
            End If
            dueDate = ActivitySelectedDate.Value.Date.AddHours(hour).AddMinutes(minute)

            If Not Decimal.TryParse(If(ActivityMaxScore, String.Empty).Trim(), maxScore) OrElse maxScore <= 0 OrElse maxScore > 100 Then
                Throw New ArgumentException("Maximum score must be between 1 and 100 percent.")
            End If
            If String.IsNullOrWhiteSpace(ActivityDescription) Then Throw New ArgumentException("Enter an assignment description.")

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

            ShowToast("Assignment added to this class.")

            ActivityTitle = String.Empty
            ActivityDescription = String.Empty
            ActivitySelectedDate = DateTime.Today
            ActivityDueHour = "11"
            ActivityDueMinute = "59"
            ActivityDuePeriod = "PM"
            ActivityMaxScore = "100"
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

    Private Sub OpenSelectedStudentSubmissionFile()
        Try
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse submission.IsNull("SubmissionId") Then
                Throw New InvalidOperationException("No submitted file is available for this assignment.")
            End If

            Dim fileName As String = String.Empty
            Dim filePath As String = String.Empty
            Dim fileData As Byte() = Nothing

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Using cmd As New MySqlCommand(
                    "SELECT s.file_name, s.file_data, s.file_path FROM submissions s " &
                    "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                    "WHERE s.submission_id = @submission_id AND s.user_id = @user_id " &
                    "AND a.course_id = @course_id", conn)
                    cmd.Parameters.AddWithValue("@submission_id", Convert.ToInt32(submission("SubmissionId")))
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    cmd.Parameters.AddWithValue("@course_id", _courseId)

                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then
                            Throw New InvalidOperationException("The submitted file is no longer available.")
                        End If

                        fileName = If(reader.IsDBNull(0), String.Empty, IO.Path.GetFileName(reader.GetString(0)))
                        fileData = If(reader.IsDBNull(1), Nothing, DirectCast(reader("file_data"), Byte()))
                        filePath = If(reader.IsDBNull(2), String.Empty, reader.GetString(2))
                    End Using
                End Using
            End Using

            If fileData Is Nothing OrElse fileData.Length = 0 Then
                If String.IsNullOrWhiteSpace(filePath) OrElse Not IO.File.Exists(filePath) Then
                    Throw New InvalidOperationException("The submitted file is no longer available.")
                End If

                Process.Start(New ProcessStartInfo(IO.Path.GetFullPath(filePath)) With {
                    .UseShellExecute = True
                })
            Else
                If String.IsNullOrWhiteSpace(fileName) Then fileName = "submission"

                Dim folder = IO.Path.Combine(IO.Path.GetTempPath(), "QCULearnspace", "Submissions")
                IO.Directory.CreateDirectory(folder)
                Dim tempPath = IO.Path.Combine(folder, Guid.NewGuid().ToString("N") & IO.Path.GetExtension(fileName))
                IO.File.WriteAllBytes(tempPath, fileData)
                Process.Start(New ProcessStartInfo(tempPath) With {
                    .UseShellExecute = True
                })
            End If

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

            Dim submittedFileBytes As Byte() = Nothing
            Dim submittedFileName As String = Nothing
            If Not String.IsNullOrWhiteSpace(SubmissionFilePath) Then
                Dim fullPath = IO.Path.GetFullPath(SubmissionFilePath.Trim())
                If Not IO.File.Exists(fullPath) Then
                    Throw New IO.FileNotFoundException("The selected submission file could not be found.", fullPath)
                End If

                submittedFileBytes = IO.File.ReadAllBytes(fullPath)
                submittedFileName = IO.Path.GetFileName(fullPath)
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
                    "INSERT INTO submissions (activity_id, user_id, file_path, file_name, file_data, content, submitted_at, status, is_submitted, is_active) " &
                    "VALUES (@activity_id, @user_id, @file_path, @file_name, @file_data, @content, NOW(), 'submitted', 1, 1) " &
                    "ON DUPLICATE KEY UPDATE file_path = @file_path, file_name = @file_name, file_data = @file_data, content = @content, " &
                    "submitted_at = NOW(), grade = NULL, status = 'submitted', is_submitted = 1, is_active = 1, remarks = NULL", conn)

                    cmd.Parameters.AddWithValue("@activity_id", SelectedActivityId.Value)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    cmd.Parameters.AddWithValue("@file_path", If(SubmissionFilePath, String.Empty).Trim())
                    cmd.Parameters.AddWithValue("@file_name", If(submittedFileName, CType(DBNull.Value, Object)))
                    cmd.Parameters.Add("@file_data", MySqlDbType.LongBlob).Value = If(submittedFileBytes Is Nothing, CType(DBNull.Value, Object), submittedFileBytes)
                    cmd.Parameters.AddWithValue("@content", If(SubmissionContent, String.Empty).Trim())

                    cmd.ExecuteNonQuery()
                End Using
            End Using

            ShowToast("Assignment submitted successfully.")

            SubmissionFilePath = String.Empty
            SubmissionContent = String.Empty

            LoadClass()
            ShowPopup(String.Empty)

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub OpenSubmissionFile(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()

            If row Is Nothing OrElse row.Row.IsNull("SubmissionId") Then
                Throw New ArgumentException("Select a submission first.")
            End If

            SetSubmissionPreviewDetails(row)
            ShowSubmissionPreview(Convert.ToInt32(row("SubmissionId")))

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub PreviewSubmissionFile(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()

            If row Is Nothing OrElse row.Row.IsNull("SubmissionId") Then
                Throw New ArgumentException("Select a submission first.")
            End If

            SetSubmissionPreviewDetails(row)
            ShowSubmissionPreview(Convert.ToInt32(row("SubmissionId")))
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub PreviewGradeSubmissionFile()
        ShowSubmissionPreview(_gradeSubmissionId)
    End Sub

    Private Sub SetSubmissionPreviewDetails(row As DataRowView)
        If row Is Nothing Then
            SubmissionPreviewDetails = String.Empty
            SubmissionPreviewComment = String.Empty
            Return
        End If

        Dim student = If(row.Row.IsNull("Student"), String.Empty, Convert.ToString(row("Student")))
        Dim assignment = If(row.Row.IsNull("Assignment"), String.Empty, Convert.ToString(row("Assignment")))
        Dim status = If(row.Row.IsNull("Status"), String.Empty, Convert.ToString(row("Status")))
        Dim submittedAt = String.Empty

        If Not row.Row.IsNull("Submitted At") Then
            submittedAt = Convert.ToDateTime(row("Submitted At")).ToString("MMM d, yyyy h:mm tt")
        End If

        SubmissionPreviewDetails = String.Join(" — ", {student, assignment, status, submittedAt}.Where(
            Function(value) Not String.IsNullOrWhiteSpace(value)))
        SubmissionPreviewComment = If(row.Row.IsNull("Content"), String.Empty, Convert.ToString(row("Content")))
        OnPropertyChanged(NameOf(SubmissionPreviewCommentVisibility))
    End Sub

    Private Sub ShowSubmissionPreview(submissionId As Integer)
        Try
            EnsureInstructorOwnsClass()
            If submissionId <= 0 Then Throw New ArgumentException("Select a submission first.")

            Dim submissionFile = LoadSubmissionFile(submissionId)
            _previewSubmissionId = submissionId
            SubmissionPreviewFileName = submissionFile.FileName
            SubmissionPreviewImage = Nothing
            SubmissionPreviewText = String.Empty
            SubmissionPreviewMessage = String.Empty

            _submissionPreviewHasFile = submissionFile.Data IsNot Nothing AndAlso submissionFile.Data.Length > 0
            OnPropertyChanged(NameOf(SubmissionPreviewHasFile))
            DownloadPreviewSubmissionFileCommand.NotifyCanExecuteChanged()

            If Not _submissionPreviewHasFile Then
                SubmissionPreviewFileName = If(submissionFile.FileName.Equals("submission", StringComparison.OrdinalIgnoreCase),
                                               "No file uploaded",
                                               submissionFile.FileName)
                SubmissionPreviewMessage = "The student comment is shown below. The submitted file is not available in storage."
                SubmissionPreviewVisibility = Visibility.Visible
                OnPropertyChanged(NameOf(AnyPopupVisibility))
                OnPropertyChanged(NameOf(SubmissionPreviewImageVisibility))
                OnPropertyChanged(NameOf(SubmissionPreviewTextVisibility))
                OnPropertyChanged(NameOf(SubmissionPreviewMessageVisibility))
                OnPropertyChanged(NameOf(SubmissionPreviewCommentVisibility))
                StatusMessage = String.Empty
                Return
            End If

            Dim extension = IO.Path.GetExtension(submissionFile.FileName).ToLowerInvariant()
            If {".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff"}.Contains(extension) Then
                SubmissionPreviewImage = LoadImageFromBytes(submissionFile.Data)
                If SubmissionPreviewImage Is Nothing Then
                    SubmissionPreviewMessage = "This image could not be previewed. Use Download to save it."
                End If
            ElseIf {".txt", ".csv", ".json", ".xml", ".md", ".sql", ".cs", ".vb", ".xaml",
                    ".py", ".js", ".ts", ".jsx", ".tsx", ".html", ".htm", ".css", ".scss", ".less",
                    ".java", ".c", ".h", ".cpp", ".hpp", ".go", ".rs", ".php", ".rb", ".swift",
                    ".kt", ".kts", ".sh", ".bash", ".ps1", ".psm1", ".bat", ".cmd", ".yml", ".yaml",
                    ".toml", ".ini", ".cfg", ".conf", ".config", ".properties", ".log", ".vue", ".svelte"}.Contains(extension) Then
                If submissionFile.Data.Length > 2 * 1024 * 1024 Then
                    SubmissionPreviewMessage = "This file is too large to preview. Use Download to save it."
                Else
                    Using stream As New MemoryStream(submissionFile.Data)
                        Using reader As New StreamReader(stream, True)
                            SubmissionPreviewText = reader.ReadToEnd()
                        End Using
                    End Using
                End If
            ElseIf {".ppt", ".pptx", ".pptm", ".pps", ".ppsx", ".ppsm"}.Contains(extension) Then
                OpenSubmissionFileInDefaultApp(submissionFile)
                SubmissionPreviewMessage = "Opened in Microsoft PowerPoint."
            ElseIf {".doc", ".docx", ".docm", ".dot", ".dotx", ".dotm", ".rtf"}.Contains(extension) Then
                OpenSubmissionFileInDefaultApp(submissionFile)
                SubmissionPreviewMessage = "Opened in Microsoft Word."
            Else
                SubmissionPreviewMessage = "Preview is not available for this file type. Use Download to save and open it."
            End If

            SubmissionPreviewVisibility = Visibility.Visible
            OnPropertyChanged(NameOf(AnyPopupVisibility))
            OnPropertyChanged(NameOf(SubmissionPreviewImageVisibility))
            OnPropertyChanged(NameOf(SubmissionPreviewTextVisibility))
            OnPropertyChanged(NameOf(SubmissionPreviewMessageVisibility))
            StatusMessage = String.Empty
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub OpenSubmissionFileInDefaultApp(submissionFile As SubmissionFileData)
        Dim folder = IO.Path.Combine(IO.Path.GetTempPath(), "QCULearnspace", "Submissions")
        IO.Directory.CreateDirectory(folder)
        Dim filePath = IO.Path.Combine(folder,
                                       Guid.NewGuid().ToString("N") & IO.Path.GetExtension(submissionFile.FileName))
        IO.File.WriteAllBytes(filePath, submissionFile.Data)
        Process.Start(New ProcessStartInfo(filePath) With {.UseShellExecute = True})
    End Sub

    Private Sub DownloadSubmissionFile(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("SubmissionId") Then
                Throw New ArgumentException("Select a submission first.")
            End If
            SaveSubmissionFile(Convert.ToInt32(row("SubmissionId")))
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub DownloadGradeSubmissionFile()
        SaveSubmissionFile(_gradeSubmissionId)
    End Sub

    Private Sub DownloadPreviewSubmissionFile()
        SaveSubmissionFile(_previewSubmissionId)
    End Sub

    Private Sub SaveSubmissionFile(submissionId As Integer)
        Try
            EnsureInstructorOwnsClass()
            If submissionId <= 0 Then Throw New ArgumentException("Select a submission first.")

            Dim submissionFile = LoadSubmissionFile(submissionId)
            If submissionFile.Data Is Nothing OrElse submissionFile.Data.Length = 0 Then
                Throw New InvalidOperationException("This submission has no stored file. Ask the student to submit it again.")
            End If

            Dim dialog As New SaveFileDialog With {
                .Title = "Download student submission",
                .FileName = submissionFile.FileName,
                .Filter = "All files (*.*)|*.*",
                .AddExtension = True
            }

            If dialog.ShowDialog() = True Then
                IO.File.WriteAllBytes(dialog.FileName, submissionFile.Data)
                ShowToast("Submission downloaded successfully.")
            End If
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Function LoadSubmissionFile(submissionId As Integer) As SubmissionFileData
        EnsureInstructorOwnsClass()

        Using conn = _connectionFactory.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(
                "SELECT s.file_name, s.file_data, s.file_path FROM submissions s " &
                "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                "WHERE s.submission_id = @submission_id AND a.course_id = @course_id", conn)
                cmd.Parameters.AddWithValue("@submission_id", submissionId)
                cmd.Parameters.AddWithValue("@course_id", _courseId)

                Dim fileName As String = String.Empty
                Dim filePath As String = String.Empty
                Dim fileData As Byte() = Nothing

                Using reader = cmd.ExecuteReader()
                    If Not reader.Read() Then Throw New InvalidOperationException("The submitted file is no longer available.")

                    fileName = If(reader.IsDBNull(0), String.Empty, IO.Path.GetFileName(reader.GetString(0)))
                    fileData = If(reader.IsDBNull(1), Nothing, DirectCast(reader("file_data"), Byte()))
                    filePath = If(reader.IsDBNull(2), String.Empty, reader.GetString(2))
                End Using

                If (fileData Is Nothing OrElse fileData.Length = 0) AndAlso
                   Not String.IsNullOrWhiteSpace(filePath) Then
                    Dim fullPath = IO.Path.GetFullPath(filePath.Trim())
                    If IO.File.Exists(fullPath) Then
                        fileData = IO.File.ReadAllBytes(fullPath)
                        If String.IsNullOrWhiteSpace(fileName) Then fileName = IO.Path.GetFileName(fullPath)
                    End If
                End If

                If String.IsNullOrWhiteSpace(fileName) Then fileName = "submission"

                Return New SubmissionFileData With {
                    .FileName = fileName,
                    .Data = fileData
                }
            End Using
        End Using
    End Function

    Private Sub CloseSubmissionPreview()
        SubmissionPreviewVisibility = Visibility.Collapsed
        OnPropertyChanged(NameOf(AnyPopupVisibility))
        _previewSubmissionId = 0
        _submissionPreviewHasFile = False
        SubmissionPreviewDetails = String.Empty
        SubmissionPreviewComment = String.Empty
        SubmissionPreviewImage = Nothing
        SubmissionPreviewText = String.Empty
        SubmissionPreviewMessage = String.Empty
        OnPropertyChanged(NameOf(SubmissionPreviewHasFile))
        DownloadPreviewSubmissionFileCommand.NotifyCanExecuteChanged()
        OnPropertyChanged(NameOf(SubmissionPreviewImageVisibility))
        OnPropertyChanged(NameOf(SubmissionPreviewTextVisibility))
        OnPropertyChanged(NameOf(SubmissionPreviewMessageVisibility))
        OnPropertyChanged(NameOf(SubmissionPreviewCommentVisibility))
    End Sub

    Private Sub CloseAllPopups()
        ShowPopup(String.Empty)
        CloseSubmissionPreview()
        CloseQuizScores()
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
            _gradeSubmissionId = Convert.ToInt32(row("SubmissionId"))
            SetSubmissionPreviewDetails(row)
            PreviewGradeSubmissionFileCommand.NotifyCanExecuteChanged()
            DownloadGradeSubmissionFileCommand.NotifyCanExecuteChanged()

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
        Dim filters As New List(Of String)()

        If search.Length > 0 Then
            If _canManageCourse Then
                filters.Add($"Convert([Student], 'System.String') LIKE '%{search}%'")
            Else
                filters.Add($"Convert([Assignment], 'System.String') LIKE '%{search}%'")
            End If
        End If

        _submissions.DefaultView.RowFilter = String.Join(" AND ", filters)
    End Sub

    Private Sub OpenActivitySubmissions(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("ID") Then Throw New ArgumentException("Select an assignment first.")
            If _submissions Is Nothing Then Throw New InvalidOperationException("Submissions could not be loaded.")

            _selectedSubmissionActivityId = Convert.ToInt32(row("ID"))
            AssignmentSubmissionTitle = Convert.ToString(row("Title"))
            Dim assignmentView As New DataView(_submissions)
            assignmentView.RowFilter = "ActivityId = " & _selectedSubmissionActivityId.Value.ToString()
            AssignmentSubmissions = assignmentView
            AssignmentSubmissionsVisibility = Visibility.Visible
            OnPropertyChanged(NameOf(AssignmentSubmissions))
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub CloseActivitySubmissions()
        AssignmentSubmissionsVisibility = Visibility.Collapsed
        _selectedSubmissionActivityId = Nothing
        AssignmentSubmissionTitle = String.Empty
        AssignmentSubmissions = Nothing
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
                If Not _isStudent AndAlso Not _canManageCourse Then
                    StatusMessage = "Only enrolled students and class instructors can view assignment details."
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

    Private Sub OpenCreateQuizPopup()
        If Not _canManageCourse Then Return

        QuizTitle = String.Empty
        QuizDueDate = Nothing
        QuizClass = CourseTitle
        QuizFilePath = String.Empty
        _quizQuestions.Clear()
        _quizQuestions.Add(New QuizQuestionDraft())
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

            If _quizQuestions.Count = 0 OrElse _quizQuestions.Count > 20 Then
                Throw New ArgumentException("A quiz must contain between 1 and 20 questions.")
            End If

            If _quizQuestions.Any(Function(question) String.IsNullOrWhiteSpace(question.QuestionText) OrElse
                                                 (question.CorrectAnswer <> "True" AndAlso question.CorrectAnswer <> "False")) Then
                Throw New ArgumentException("Enter every question and select its correct True/False answer.")
            End If

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using tx = conn.BeginTransaction()
                    Dim quizId As Long
                    Using quizCommand As New MySqlCommand(
                        "INSERT INTO quizzes (course_id, created_by, title, due_at, is_active, created_at) " &
                        "VALUES (@course_id, @created_by, @title, @due_at, 1, NOW())", conn, tx)
                        quizCommand.Parameters.AddWithValue("@course_id", _courseId)
                        quizCommand.Parameters.AddWithValue("@created_by", _session.CurrentUser.UserId)
                        quizCommand.Parameters.AddWithValue("@title", QuizTitle.Trim())
                        quizCommand.Parameters.AddWithValue("@due_at", If(QuizDueDate.HasValue,
                            CType(QuizDueDate.Value.Date.AddDays(1).AddSeconds(-1), Object), DBNull.Value))
                        quizCommand.ExecuteNonQuery()
                        quizId = quizCommand.LastInsertedId
                    End Using

                    For index = 0 To _quizQuestions.Count - 1
                        Using questionCommand As New MySqlCommand(
                            "INSERT INTO quiz_questions (quiz_id, question_text, correct_answer, question_order) " &
                            "VALUES (@quiz_id, @question_text, @correct_answer, @question_order)", conn, tx)
                            questionCommand.Parameters.AddWithValue("@quiz_id", quizId)
                            questionCommand.Parameters.AddWithValue("@question_text", _quizQuestions(index).QuestionText.Trim())
                            questionCommand.Parameters.AddWithValue("@correct_answer", If(_quizQuestions(index).CorrectAnswer = "True", 1, 0))
                            questionCommand.Parameters.AddWithValue("@question_order", index + 1)
                            questionCommand.ExecuteNonQuery()
                        End Using
                    Next

                    tx.Commit()
                End Using
            End Using

            ShowToast("Quiz created successfully.")
            ShowPopup(String.Empty)
            LoadClass()

        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub AddQuizQuestion()
        If _quizQuestions.Count < 20 Then _quizQuestions.Add(New QuizQuestionDraft())
    End Sub

    Private Sub ArchiveQuiz(quiz As QuizCard)
        Try
            EnsureInstructorOwnsClass()
            If quiz Is Nothing OrElse quiz.QuizId <= 0 Then Throw New ArgumentException("Select a quiz first.")

            Dim newState = If(quiz.IsActive, 0, 1)
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using cmd As New MySqlCommand(
                    "UPDATE quizzes SET is_active = @active WHERE quiz_id = @quiz_id AND course_id = @course_id", conn)
                    cmd.Parameters.AddWithValue("@active", newState)
                    cmd.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                    cmd.Parameters.AddWithValue("@course_id", _courseId)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The quiz was not found.")
                End Using
            End Using

            ShowToast(If(newState = 1, "Quiz restored.", "Quiz archived."))
            LoadClass()
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub LoadQuizScores(quiz As QuizCard)
        Try
            EnsureInstructorOwnsClass()
            If quiz Is Nothing OrElse quiz.QuizId <= 0 Then Throw New ArgumentException("Select a quiz first.")

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using cmd As New MySqlCommand(
                    "SELECT CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, " &
                    "u.last_name AS 'Last Name', " &
                    "qr.score AS Score, qr.max_score AS 'Max Score', qr.submitted_at AS 'Submitted At' " &
                    "FROM quiz_results qr INNER JOIN users u ON u.user_id = qr.user_id " &
                    "WHERE qr.quiz_id = @quiz_id AND qr.is_active = 1 " &
                    "ORDER BY u.last_name, u.first_name, u.middle_name", conn)
                    cmd.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                    Using adapter As New MySqlDataAdapter(cmd)
                        SelectedQuizScores = New DataTable()
                        adapter.Fill(SelectedQuizScores)
                    End Using
                End Using
            End Using

            ApplyQuizScoreSort()
            QuizScoresTitle = quiz.Title & " — Student Scores"
            QuizScoresVisibility = Visibility.Visible
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub ApplyQuizScoreSort()
        If SelectedQuizScores Is Nothing Then Return

        If String.Equals(SelectedQuizScoreSort, "Highest score", StringComparison.Ordinal) Then
            SelectedQuizScores.DefaultView.Sort = "[Score] DESC, [Last Name] ASC"
        Else
            SelectedQuizScores.DefaultView.Sort = "[Last Name] ASC, [Student] ASC"
        End If
    End Sub

    Private Sub CloseQuizScores()
        QuizScoresVisibility = Visibility.Collapsed
        SelectedQuizScores = Nothing
    End Sub

    Private Sub ArchiveCourseRecord(row As DataRowView)
        Try
            EnsureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("RecordId") Then Throw New ArgumentException("Select a record first.")

            Dim recordId = Convert.ToInt32(row("RecordId"))
            Dim recordType = Convert.ToString(row("RecordType"))
            Dim currentState = Convert.ToInt32(row("IsActive"))
            Dim newState = If(currentState = 1, 0, 1)
            Dim sql As String

            Select Case recordType
                Case "material"
                    sql = "UPDATE learning_materials SET is_active = @active WHERE material_id = @id AND course_id = @course_id"
                Case "activity"
                    sql = "UPDATE activities SET is_active = @active WHERE activity_id = @id AND course_id = @course_id"
                Case "submission"
                    sql = "UPDATE submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                          "SET s.is_active = @active WHERE s.submission_id = @id AND a.course_id = @course_id"
                Case Else
                    Throw New ArgumentException("This record cannot be archived.")
            End Select

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@active", newState)
                    cmd.Parameters.AddWithValue("@id", recordId)
                    cmd.Parameters.AddWithValue("@course_id", _courseId)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The record was not found.")
                End Using
            End Using

            ShowToast(If(newState = 1, "Record restored.", "Record archived."))
            LoadClass()
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub LoadQuizzes(conn As MySqlConnection, userId As Integer)
        _quizzes.Clear()
        Dim quizRows As New List(Of Tuple(Of Integer, String, Boolean, DateTime?))()
        Using quizCommand As New MySqlCommand(
            "SELECT quiz_id, title, is_active, due_at FROM quizzes WHERE course_id = @course_id AND is_active = " &
            If(_canManageCourse AndAlso ShowArchivedQuizzes, "0", "1") & " ORDER BY created_at DESC", conn)
            quizCommand.Parameters.AddWithValue("@course_id", _courseId)
            Using reader = quizCommand.ExecuteReader()
                While reader.Read()
                    Dim dueAt As DateTime? = If(reader.IsDBNull(3), CType(Nothing, DateTime?), reader.GetDateTime(3))
                    quizRows.Add(Tuple.Create(reader.GetInt32(0), reader.GetString(1), Convert.ToBoolean(reader.GetValue(2)), dueAt))
                End While
            End Using
        End Using

        For Each quizRow In quizRows
            Dim card As New QuizCard With {
                .QuizId = quizRow.Item1,
                .Title = quizRow.Item2,
                .IsActive = quizRow.Item3,
                .DueAt = quizRow.Item4
            }
            Dim questionRows As New List(Of Tuple(Of Integer, String))()
            Using questionCommand As New MySqlCommand(
                "SELECT question_id, question_text FROM quiz_questions WHERE quiz_id = @quiz_id ORDER BY question_order", conn)
                questionCommand.Parameters.AddWithValue("@quiz_id", card.QuizId)
                Using reader = questionCommand.ExecuteReader()
                    While reader.Read()
                        questionRows.Add(Tuple.Create(reader.GetInt32(0), reader.GetString(1)))
                    End While
                End Using
            End Using

            card.Details = questionRows.Count.ToString() & " True or False questions" &
                           If(card.DueAt.HasValue,
                              " · Due " & card.DueAt.Value.ToString("MMM d, yyyy h:mm tt"),
                              " · No deadline")
            If _isStudent AndAlso card.IsActive Then
                Using resultCommand As New MySqlCommand(
                    "SELECT score, max_score FROM quiz_results WHERE quiz_id = @quiz_id AND user_id = @user_id AND is_active = 1 LIMIT 1", conn)
                    resultCommand.Parameters.AddWithValue("@quiz_id", card.QuizId)
                    resultCommand.Parameters.AddWithValue("@user_id", userId)
                    Using reader = resultCommand.ExecuteReader()
                        If reader.Read() Then
                            card.HasResult = True
                            card.ResultText = "Score: " & reader.GetInt32(0).ToString() & " / " & reader.GetInt32(1).ToString()
                        End If
                    End Using
                End Using

                If Not card.HasResult Then
                    For Each questionRow In questionRows
                        card.Questions.Add(New QuizAnswerItem With {
                            .QuestionId = questionRow.Item1,
                            .QuestionText = questionRow.Item2
                        })
                    Next
                    card.ActionText = "Take quiz"
                Else
                    card.ActionText = "Completed"
                End If
            End If

            _quizzes.Add(card)
        Next
        OnPropertyChanged(NameOf(Quizzes))
    End Sub

    Private Sub SubmitQuiz(quiz As QuizCard)
        Try
            If Not _isStudent Then Throw New UnauthorizedAccessException("Only students can submit quizzes.")
            If quiz Is Nothing OrElse quiz.QuizId <= 0 Then Throw New ArgumentException("Select a quiz first.")
            If quiz.HasResult Then Throw New InvalidOperationException("This quiz has already been submitted.")
            If quiz.Questions.Count = 0 OrElse quiz.Questions.Any(Function(question) String.IsNullOrWhiteSpace(question.SelectedAnswer)) Then
                Throw New ArgumentException("Answer every question before submitting.")
            End If

            Dim finalScore As Integer
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using tx = conn.BeginTransaction()
                    Using deadlineCommand As New MySqlCommand(
                        "SELECT due_at FROM quizzes WHERE quiz_id = @quiz_id AND is_active = 1 FOR UPDATE", conn, tx)
                        deadlineCommand.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                        Using deadlineReader = deadlineCommand.ExecuteReader()
                            If Not deadlineReader.Read() Then Throw New InvalidOperationException("This quiz is no longer available.")
                            If Not deadlineReader.IsDBNull(0) AndAlso deadlineReader.GetDateTime(0) <= DateTime.Now Then
                                Throw New InvalidOperationException("The deadline for this quiz has passed.")
                            End If
                        End Using
                    End Using

                    Dim correctAnswers As New Dictionary(Of Integer, Boolean)()
                    Using answerKeyCommand As New MySqlCommand(
                        "SELECT question_id, correct_answer FROM quiz_questions WHERE quiz_id = @quiz_id ORDER BY question_order", conn, tx)
                        answerKeyCommand.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                        Using reader = answerKeyCommand.ExecuteReader()
                            While reader.Read()
                                correctAnswers(reader.GetInt32(0)) = Convert.ToBoolean(reader.GetValue(1))
                            End While
                        End Using
                    End Using

                    If correctAnswers.Count <> quiz.Questions.Count Then Throw New InvalidOperationException("The quiz questions changed. Reload the class and try again.")
                    finalScore = quiz.Questions.Where(Function(question) correctAnswers(question.QuestionId) = (question.SelectedAnswer = "True")).Count()
                    Dim resultId As Long
                    Using resultCommand As New MySqlCommand(
                        "INSERT INTO quiz_results (quiz_id, user_id, score, max_score, submitted_at, is_active) " &
                        "VALUES (@quiz_id, @user_id, @score, @max_score, NOW(), 1)", conn, tx)
                        resultCommand.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                        resultCommand.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                        resultCommand.Parameters.AddWithValue("@score", finalScore)
                        resultCommand.Parameters.AddWithValue("@max_score", quiz.Questions.Count)
                        resultCommand.ExecuteNonQuery()
                        resultId = resultCommand.LastInsertedId
                    End Using

                    For Each answer In quiz.Questions
                        Dim selectedAnswer = answer.SelectedAnswer = "True"
                        Using saveAnswerCommand As New MySqlCommand(
                            "INSERT INTO quiz_answers (result_id, question_id, selected_answer, is_correct) " &
                            "VALUES (@result_id, @question_id, @selected_answer, @is_correct)", conn, tx)
                            saveAnswerCommand.Parameters.AddWithValue("@result_id", resultId)
                            saveAnswerCommand.Parameters.AddWithValue("@question_id", answer.QuestionId)
                            saveAnswerCommand.Parameters.AddWithValue("@selected_answer", If(selectedAnswer, 1, 0))
                            saveAnswerCommand.Parameters.AddWithValue("@is_correct", If(correctAnswers(answer.QuestionId) = selectedAnswer, 1, 0))
                            saveAnswerCommand.ExecuteNonQuery()
                        End Using
                    Next
                    tx.Commit()
                End Using
            End Using

            ShowToast("Quiz submitted. Score: " & finalScore.ToString() & " / " & quiz.Questions.Count.ToString())
            LoadClass()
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

            ShowToast("Submission created successfully.")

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
        ApplyStudentSort()
    End Sub

    Private Sub ApplyStudentSort()
        If _students Is Nothing Then Return

        Dim sortColumn = If(StudentSortField = "First Name", "FirstName",
                            If(StudentSortField = "Middle Name", "MiddleName", "LastName"))
        _students.DefaultView.Sort = sortColumn & " ASC, FirstName ASC, MiddleName ASC, LastName ASC"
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
            If score < 0D OrElse score > 100D Then
                Throw New ArgumentException("Grade must be between 0 and 100 percent.")
            End If

            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Using cmd As New MySqlCommand(
                    "UPDATE submissions s " &
                    "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                    "SET s.grade = @grade, s.status = 'graded', s.is_submitted = 1, s.remarks = @remarks " &
                    "WHERE s.activity_id = @activity_id AND s.user_id = @user_id " &
                    "AND a.course_id = @course_id", conn)

                    cmd.Parameters.AddWithValue("@grade", score)
                    cmd.Parameters.AddWithValue("@remarks", If(String.IsNullOrWhiteSpace(SubmissionRemarks), CType(DBNull.Value, Object), SubmissionRemarks.Trim()))
                    cmd.Parameters.AddWithValue("@activity_id", activityId)
                    cmd.Parameters.AddWithValue("@user_id", userId)
                    cmd.Parameters.AddWithValue("@course_id", _courseId)

                    If cmd.ExecuteNonQuery() = 0 Then
                        Throw New InvalidOperationException("The selected submission was not found in this class.")
                    End If
                End Using
            End Using

            ShowToast("Submission graded.")
            GradeScore = String.Empty
            SubmissionRemarks = String.Empty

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
                "Only an instructor assigned to this class can manage it.")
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
            ShowToast("Invite code copied.")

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
                    "WHERE course_id = @course_id AND (instructor_id = @user_id OR EXISTS (" &
                    "SELECT 1 FROM course_members cm WHERE cm.course_id = courses.course_id " &
                    "AND cm.user_id = @user_id AND cm.role_in_course = 'instructor'))", conn)

                    cmd.Parameters.Add("@image", MySqlDbType.MediumBlob).Value = imageBytes
                    cmd.Parameters.AddWithValue("@course_id", _courseId)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)

                    If cmd.ExecuteNonQuery() = 0 Then
                        Throw New InvalidOperationException("Unable to save the course photo.")
                    End If
                End Using
            End Using

            CourseIcon = LoadImageFromBytes(imageBytes)
            ShowToast("Course photo saved successfully.")

        Catch ex As Exception
            StatusMessage = "Unable to change the course photo: " & ex.Message
        End Try
    End Sub

    Private NotInheritable Class SubmissionFileData
        Public Property FileName As String
        Public Property Data As Byte()
    End Class

    Public Class QuizQuestionDraft
        Public Property QuestionText As String
        Public Property CorrectAnswer As String = "True"
    End Class

    Public Class QuizAnswerItem
        Inherits ObservableObject

        Private _selectedAnswer As String

        Public Property QuestionId As Integer
        Public Property QuestionText As String

        Public Property SelectedAnswer As String
            Get
                Return _selectedAnswer
            End Get
            Set(value As String)
                SetProperty(_selectedAnswer, value)
            End Set
        End Property
    End Class

    Public Class QuizCard
        Inherits ObservableObject

        Private _isExpanded As Boolean
        Private _canSubmit As Boolean

        Public Sub New()
            Questions = New ObservableCollection(Of QuizAnswerItem)()
            ButtonBackground = Brushes.LightBlue
            ButtonForeground = Brushes.DarkBlue
            AddHandler Questions.CollectionChanged, AddressOf Questions_CollectionChanged
        End Sub

        Public Property QuizId As Integer
        Public Property Title As String
        Public Property Details As String
        Public Property DueAt As DateTime?
        Public Property ActionText As String
        Public Property ResultText As String
        Public Property HasResult As Boolean
        Public Property IsActive As Boolean
        Public ReadOnly Property ArchiveAction As String
            Get
                Return If(IsActive, "Archive", "Restore")
            End Get
        End Property
        Public Property ButtonBackground As Brush
        Public Property ButtonForeground As Brush
        Public Property Questions As ObservableCollection(Of QuizAnswerItem)

        Public Property IsExpanded As Boolean
            Get
                Return _isExpanded
            End Get
            Set(value As Boolean)
                SetProperty(_isExpanded, value)
            End Set
        End Property

        Public Property CanSubmit As Boolean
            Get
                Return _canSubmit
            End Get
            Private Set(value As Boolean)
                If SetProperty(_canSubmit, value) Then OnPropertyChanged(NameOf(SubmitVisibility))
            End Set
        End Property

        Public ReadOnly Property SubmitVisibility As Visibility
            Get
                Return If(CanSubmit, Visibility.Visible, Visibility.Collapsed)
            End Get
        End Property

        Private Sub Questions_CollectionChanged(sender As Object, e As Specialized.NotifyCollectionChangedEventArgs)
            If e.OldItems IsNot Nothing Then
                For Each question As QuizAnswerItem In e.OldItems
                    RemoveHandler question.PropertyChanged, AddressOf Question_PropertyChanged
                Next
            End If
            If e.NewItems IsNot Nothing Then
                For Each question As QuizAnswerItem In e.NewItems
                    AddHandler question.PropertyChanged, AddressOf Question_PropertyChanged
                Next
            End If
            RefreshCanSubmit()
        End Sub

        Private Sub Question_PropertyChanged(sender As Object, e As ComponentModel.PropertyChangedEventArgs)
            If e.PropertyName = NameOf(QuizAnswerItem.SelectedAnswer) Then RefreshCanSubmit()
        End Sub

        Private Sub RefreshCanSubmit()
            CanSubmit = Not HasResult AndAlso Questions.Count > 0 AndAlso
                        Questions.All(Function(question) Not String.IsNullOrWhiteSpace(question.SelectedAnswer))
        End Sub
    End Class

End Class