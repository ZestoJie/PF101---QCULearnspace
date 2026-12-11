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
Imports System.Collections.Generic


Public Class ClassDetailsViewModels
    Inherits ViewModelBase

    Private ReadOnly _session As SessionService
    Private ReadOnly _classDetailsRepository As IClassDetailsRepository
    Private ReadOnly _submissionFileService As ISubmissionFileService
    Private ReadOnly _filePreviewService As IFilePreviewService
    Private ReadOnly _courseId As Integer
    Private _selectedTabIndex As Integer

    Public ReadOnly Property EditorViewModel As ClassDetailsEditorViewModel
    Public ReadOnly Property ActivityDetailsViewModel As ClassDetailsActivityViewModel
    Public ReadOnly Property CourseDataViewModel As ClassDetailsCourseDataViewModel
    Public ReadOnly Property ToastViewModel As ClassDetailsToastViewModel
    Public ReadOnly Property FiltersViewModel As ClassDetailsFiltersViewModel
    Public ReadOnly Property CourseFilePreviewViewModel As CourseFilePreviewViewModel
    Public ReadOnly Property SubmissionPreviewViewModel As SubmissionPreviewViewModel
    Public ReadOnly Property CourseActionsViewModel As ClassDetailsCourseActionsViewModel
    Public ReadOnly Property SubmissionActionsViewModel As ClassDetailsSubmissionActionsViewModel
    Public ReadOnly Property InstructorSubmissionsViewModel As ClassDetailsInstructorSubmissionsViewModel
    Public ReadOnly Property PopupViewModel As ClassDetailsPopupViewModel
    Public ReadOnly Property SubmissionReviewViewModel As ClassDetailsSubmissionReviewViewModel
    Public ReadOnly Property QuizViewModel As QuizViewModel

    Private _selectedInstructorId As Integer?
    Private _canManageCourse As Boolean
    Private _isStudent As Boolean
    Private _showArchivedRecords As Boolean

    Public Sub New(courseId As Integer,
                   session As SessionService,
                   classDetailsRepository As IClassDetailsRepository,
                   submissionFileService As ISubmissionFileService,
                   quizService As IQuizService,
                   filePreviewService As IFilePreviewService,
                   filterService As IClassDetailsFilterService,
                   Optional selectedActivityId As Integer? = Nothing,
                   Optional initialTabIndex As Integer? = Nothing)

        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If classDetailsRepository Is Nothing Then Throw New ArgumentNullException(NameOf(classDetailsRepository))
        If submissionFileService Is Nothing Then Throw New ArgumentNullException(NameOf(submissionFileService))
        If filePreviewService Is Nothing Then Throw New ArgumentNullException(NameOf(filePreviewService))
        If filterService Is Nothing Then Throw New ArgumentNullException(NameOf(filterService))

        _courseId = courseId
        _session = session
        _classDetailsRepository = classDetailsRepository
        _submissionFileService = submissionFileService
        _filePreviewService = filePreviewService
        EditorViewModel = New ClassDetailsEditorViewModel()
        AddHandler EditorViewModel.PropertyChanged,
            Sub(sender, args) OnPropertyChanged(args.PropertyName)
        ActivityDetailsViewModel = New ClassDetailsActivityViewModel()
        ActivityDetailsViewModel.SelectedActivityId = selectedActivityId
        AddHandler ActivityDetailsViewModel.PropertyChanged,
            Sub(sender, args) OnPropertyChanged(args.PropertyName)
        CourseDataViewModel = New ClassDetailsCourseDataViewModel(
            _courseId,
            _session,
            _classDetailsRepository,
            _filePreviewService)
        AddHandler CourseDataViewModel.PropertyChanged,
            Sub(sender, args) OnPropertyChanged(args.PropertyName)
        ToastViewModel = New ClassDetailsToastViewModel(Sub(message) StatusMessage = message)
        AddHandler ToastViewModel.PropertyChanged,
            Sub(sender, args) OnPropertyChanged(args.PropertyName)
        FiltersViewModel = New ClassDetailsFiltersViewModel(filterService)
        AddHandler FiltersViewModel.PropertyChanged,
            Sub(sender, args) OnPropertyChanged(args.PropertyName)
        InstructorSubmissionsViewModel = New ClassDetailsInstructorSubmissionsViewModel(
            AddressOf EnsureInstructorOwnsClass,
            Sub(message) StatusMessage = message)
        AddHandler InstructorSubmissionsViewModel.PropertyChanged,
            Sub(sender, args)
                OnPropertyChanged(args.PropertyName)
                If args.PropertyName = NameOf(InstructorSubmissionsViewModel.AssignmentSubmissionsVisibility) Then
                    OnPropertyChanged(NameOf(AnyPopupVisibility))
                End If
            End Sub
        PopupViewModel = New ClassDetailsPopupViewModel()
        AddHandler PopupViewModel.PropertyChanged,
            Sub(sender, args) OnPropertyChanged(args.PropertyName)
        QuizViewModel = New QuizViewModel(_courseId, _session, quizService)
        CourseFilePreviewViewModel = New CourseFilePreviewViewModel(
            _filePreviewService,
            AddressOf ShowToast,
            Sub(message) StatusMessage = message)
        SubmissionPreviewViewModel = New SubmissionPreviewViewModel(
            _submissionFileService,
            _filePreviewService,
            AddressOf EnsureInstructorOwnsClass,
            AddressOf ShowToast,
            Sub(message) StatusMessage = message)
        SubmissionReviewViewModel = New ClassDetailsSubmissionReviewViewModel(
            _courseId,
            AddressOf EnsureInstructorOwnsClass,
            InstructorSubmissionsViewModel,
            SubmissionPreviewViewModel,
            Sub(message) StatusMessage = message,
            Sub(score) GradeScore = score,
            Sub()
                PreviewGradeSubmissionFileCommand.NotifyCanExecuteChanged()
                DownloadGradeSubmissionFileCommand.NotifyCanExecuteChanged()
            End Sub,
            AddressOf ShowPopup,
            Sub() OnPropertyChanged(NameOf(AnyPopupVisibility)))
        AddHandler CourseFilePreviewViewModel.PropertyChanged,
            Sub(sender, args)
                OnPropertyChanged(args.PropertyName)
                If args.PropertyName = NameOf(CourseFilePreviewViewModel.CourseFilePreviewVisibility) Then
                    OnPropertyChanged(NameOf(AnyPopupVisibility))
                End If
            End Sub
        AddHandler SubmissionPreviewViewModel.PropertyChanged,
            Sub(sender, args)
                OnPropertyChanged(args.PropertyName)
                If args.PropertyName = NameOf(SubmissionPreviewViewModel.SubmissionPreviewVisibility) Then
                    OnPropertyChanged(NameOf(AnyPopupVisibility))
                End If
            End Sub
        CourseActionsViewModel = New ClassDetailsCourseActionsViewModel(
            _courseId,
            _session,
            _classDetailsRepository,
            _filePreviewService,
            EditorViewModel,
            Function() SelectedInstructorId,
            Function() InviteCode,
            AddressOf EnsureInstructorOwnsClass,
            AddressOf LoadClass,
            AddressOf ShowPopup,
            AddressOf ShowToast,
            Sub(message) StatusMessage = message,
            Sub(image) CourseIcon = image)
        SubmissionActionsViewModel = New ClassDetailsSubmissionActionsViewModel(
            _courseId,
            _session,
            _classDetailsRepository,
            _submissionFileService,
            EditorViewModel,
            Function() _isStudent,
            Function() ActivityDetailsViewModel.SelectedActivityId,
            AddressOf ActivityDetailsViewModel.GetSelectedStudentSubmissionRow,
            AddressOf EnsureInstructorOwnsClass,
            AddressOf LoadClass,
            AddressOf ShowPopup,
            AddressOf ShowToast,
            Sub(message) StatusMessage = message)
        AddHandler QuizViewModel.RefreshRequested, AddressOf QuizViewModel_RefreshRequested
        AddHandler QuizViewModel.ToastRequested, Sub(message) ShowToast(message)
        AddHandler QuizViewModel.PopupRequested, Sub(kind) ShowPopup(kind)
        AddHandler QuizViewModel.PropertyChanged,
            Sub(sender, args)
                If args.PropertyName = NameOf(QuizViewModel.QuizScoresVisibility) OrElse
                   args.PropertyName = NameOf(QuizViewModel.CreateQuizPopupVisibility) Then
                    OnPropertyChanged(NameOf(AnyPopupVisibility))
                End If
            End Sub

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
            Sub(parameter) InstructorSubmissionsViewModel.OpenActivitySubmissions(
                TryCast(parameter, DataRowView),
                CourseDataViewModel.SubmissionsTable),
            Function(parameter) _canManageCourse AndAlso TypeOf parameter Is DataRowView)

        CloseActivitySubmissionsCommand = New RelayCommand(
            Sub(parameter) InstructorSubmissionsViewModel.CloseActivitySubmissions())

        SubmitAssignmentCommand = New RelayCommand(
            Sub(parameter) SubmitAssignment())

        GradeSubmissionCommand = New RelayCommand(
            Sub(parameter) GradeSubmission(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse)

        OpenActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) CourseFilePreviewViewModel.OpenFile(TryCast(parameter, String)))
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
            Sub(parameter) CourseFilePreviewViewModel.ClosePreview())
        DownloadCoursePreviewFileCommand = New RelayCommand(
            Sub(parameter) CourseFilePreviewViewModel.DownloadPreview(),
            Function(parameter) Not String.IsNullOrWhiteSpace(CourseFilePreviewViewModel.CourseFilePreviewFileName))

        OpenSubmissionFileCommand = New RelayCommand(
            Sub(parameter) SubmissionReviewViewModel.OpenSubmissionFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)

        PreviewSubmissionFileCommand = New RelayCommand(
            Sub(parameter) SubmissionReviewViewModel.PreviewSubmissionFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)

        DownloadSubmissionFileCommand = New RelayCommand(
            Sub(parameter) SubmissionReviewViewModel.DownloadSubmissionFile(TryCast(parameter, DataRowView)),
            Function(parameter) TypeOf parameter Is DataRowView)

        PreviewGradeSubmissionFileCommand = New RelayCommand(
            Sub(parameter) SubmissionReviewViewModel.PreviewGradeSubmissionFile(),
            Function(parameter) InstructorSubmissionsViewModel.GradeSubmissionId > 0)

        DownloadGradeSubmissionFileCommand = New RelayCommand(
            Sub(parameter) SubmissionReviewViewModel.DownloadGradeSubmissionFile(),
            Function(parameter) InstructorSubmissionsViewModel.GradeSubmissionId > 0)

        DownloadPreviewSubmissionFileCommand = New RelayCommand(
            Sub(parameter) SubmissionPreviewViewModel.DownloadPreview(_courseId),
            Function(parameter) SubmissionPreviewViewModel.SubmissionPreviewHasFile)

        CloseSubmissionPreviewCommand = New RelayCommand(
            Sub(parameter) SubmissionPreviewViewModel.ClosePreview())

        OpenSelectedActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) CourseFilePreviewViewModel.OpenFile(SelectedActivityAttachmentPath),
            Function(parameter) Not String.IsNullOrWhiteSpace(SelectedActivityAttachmentPath))
        PreviewSelectedActivityAttachmentCommand = New RelayCommand(
            Sub(parameter) CourseFilePreviewViewModel.Preview(SelectedActivityAttachmentPath),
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

        BeginResubmissionCommand = New RelayCommand(Sub(parameter) BeginResubmission())

        OpenGradePopupCommand = New RelayCommand(
            Sub(parameter) SubmissionReviewViewModel.OpenGradePopup(TryCast(parameter, DataRowView)),
            Function(parameter) _canManageCourse)

        ClosePopupCommand = New RelayCommand(
            Sub(parameter) CloseAllPopups())

        LoadClass()

        If _isStudent AndAlso selectedActivityId.HasValue Then
            ShowPopup("submit")
        End If
    End Sub

    Private Sub OpenActivityDetails(row As DataRowView)
        Try
            If row Is Nothing OrElse row.Row.IsNull("ID") Then
                Throw New ArgumentException("Select an assignment first.")
            End If

            SelectedActivityId = Convert.ToInt32(row("ID"))
            ActivityDetailsViewModel.ResetResubmission()
            ShowPopup("submit")
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Public ReadOnly Property RosterVisibility As Visibility
        Get
            Return InstructorVisibility
        End Get
    End Property

    Public Property MaterialTitle As String
        Get
            Return EditorViewModel.MaterialTitle
        End Get
        Set(value As String)
            EditorViewModel.MaterialTitle = value
        End Set
    End Property

    Public Property MaterialDescription As String
        Get
            Return EditorViewModel.MaterialDescription
        End Get
        Set(value As String)
            EditorViewModel.MaterialDescription = value
        End Set
    End Property

    Public Property MaterialPath As String
        Get
            Return EditorViewModel.MaterialPath
        End Get
        Set(value As String)
            EditorViewModel.MaterialPath = value
        End Set
    End Property

    Public ReadOnly Property MaterialFileName As String
        Get
            Return EditorViewModel.MaterialFileName
        End Get
    End Property

    Public Property AnnouncementTitle As String
        Get
            Return EditorViewModel.AnnouncementTitle
        End Get
        Set(value As String)
            EditorViewModel.AnnouncementTitle = value
        End Set
    End Property

    Public Property AnnouncementContent As String
        Get
            Return EditorViewModel.AnnouncementContent
        End Get
        Set(value As String)
            EditorViewModel.AnnouncementContent = value
        End Set
    End Property

    Public Property ActivityTitle As String
        Get
            Return EditorViewModel.ActivityTitle
        End Get
        Set(value As String)
            EditorViewModel.ActivityTitle = value
        End Set
    End Property

    Public Property ActivityDescription As String
        Get
            Return EditorViewModel.ActivityDescription
        End Get
        Set(value As String)
            EditorViewModel.ActivityDescription = value
        End Set
    End Property

    Public Property ActivityType As String
        Get
            Return EditorViewModel.ActivityType
        End Get
        Set(value As String)
            EditorViewModel.ActivityType = value
        End Set
    End Property

    Public Property ActivityDueDate As String
        Get
            Return EditorViewModel.ActivityDueDate
        End Get
        Set(value As String)
            EditorViewModel.ActivityDueDate = value
        End Set
    End Property

    Public Property ActivityMaxScore As String
        Get
            Return EditorViewModel.ActivityMaxScore
        End Get
        Set(value As String)
            EditorViewModel.ActivityMaxScore = value
        End Set
    End Property

    Public Property SelectedActivityId As Integer?
        Get
            Return ActivityDetailsViewModel.SelectedActivityId
        End Get
        Set(value As Integer?)
            ActivityDetailsViewModel.SelectActivity(value, Sub()
                                                               RefreshRoleCommands()
                                                               OnPropertyChanged(NameOf(SubmitButtonVisibility))
                                                               OpenSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
                                                               PreviewSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
                                                               OpenSelectedSubmissionFileCommand.NotifyCanExecuteChanged()

                                                               If ActivityDetailsViewModel.IsStudentContext() AndAlso value.HasValue Then
                                                                   EditorViewModel.SubmissionFilePath = String.Empty
                                                                   EditorViewModel.SubmissionContent = String.Empty
                                                                   ShowPopup("submit")
                                                               End If
                                                           End Sub)
        End Set
    End Property

    Public ReadOnly Property SelectedActivityAttachmentPath As String
        Get
            Return ActivityDetailsViewModel.SelectedActivityAttachmentPath
        End Get
    End Property

    Public ReadOnly Property SelectedActivityAttachmentName As String
        Get
            Return ActivityDetailsViewModel.SelectedActivityAttachmentName
        End Get
    End Property

    Public ReadOnly Property SelectedActivityNeedsSubmission As Boolean
        Get
            Return ActivityDetailsViewModel.SelectedActivityNeedsSubmission
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionStatus As String
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmissionStatus
        End Get
    End Property

    Public ReadOnly Property SelectedActivityGrade As String
        Get
            Return ActivityDetailsViewModel.SelectedActivityGrade
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmittedAt As String
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmittedAt
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFilePath As String
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmissionFilePath
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFileName As String
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmissionFileName
        End Get
    End Property

    Public ReadOnly Property SelectedActivityHasSubmittedFile As Boolean
        Get
            Return ActivityDetailsViewModel.SelectedActivityHasSubmittedFile
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionContent As String
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmissionContent
        End Get
    End Property

    Public Property SubmissionFilePath As String
        Get
            Return EditorViewModel.SubmissionFilePath
        End Get
        Set(value As String)
            EditorViewModel.SubmissionFilePath = value
        End Set
    End Property

    Public Property SubmissionContent As String
        Get
            Return EditorViewModel.SubmissionContent
        End Get
        Set(value As String)
            EditorViewModel.SubmissionContent = value
        End Set
    End Property

    Public Property StudentSearchText As String
        Get
            Return FiltersViewModel.StudentSearchText
        End Get
        Set(value As String)
            FiltersViewModel.StudentSearchText = value
        End Set
    End Property

    Public Property GradeTarget As String
        Get
            Return InstructorSubmissionsViewModel.GradeTarget
        End Get
        Private Set(value As String)
            InstructorSubmissionsViewModel.GradeTarget = value
        End Set
    End Property

    Public ReadOnly Property AnyPopupVisibility As Visibility
        Get
            Return If(Not String.IsNullOrEmpty(PopupViewModel.ActivePopup) OrElse
                       QuizViewModel.CreateQuizPopupVisibility = Visibility.Visible OrElse
                       SubmissionPreviewViewModel.SubmissionPreviewVisibility = Visibility.Visible OrElse
                       CourseFilePreviewViewModel.CourseFilePreviewVisibility = Visibility.Visible OrElse
                       QuizViewModel.QuizScoresVisibility = Visibility.Visible OrElse
                       InstructorSubmissionsViewModel.AssignmentSubmissionsVisibility = Visibility.Visible,
                      Visibility.Visible,
                      Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property MaterialPopupVisibility As Visibility
        Get
            Return PopupViewModel.MaterialPopupVisibility
        End Get
    End Property

    Public ReadOnly Property AnnouncementPopupVisibility As Visibility
        Get
            Return PopupViewModel.AnnouncementPopupVisibility
        End Get
    End Property

    Public ReadOnly Property AssignmentPopupVisibility As Visibility
        Get
            Return PopupViewModel.AssignmentPopupVisibility
        End Get
    End Property

    Public ReadOnly Property SubmitPopupVisibility As Visibility
        Get
            Return PopupViewModel.SubmitPopupVisibility
        End Get
    End Property

    Public ReadOnly Property SelectedActivityPopupTitle As String
        Get
            Return If(_isStudent, "Submit Assignment", "Assignment Details")
        End Get
    End Property

    Public ReadOnly Property CreateSubmissionPopupVisibility As Visibility
        Get
            Return PopupViewModel.CreateSubmissionPopupVisibility
        End Get
    End Property

    Public ReadOnly Property CopyInviteCodeCommand As RelayCommand
    Public ReadOnly Property ChangeCourseIconCommand As RelayCommand
    Public ReadOnly Property UploadMaterialCommand As RelayCommand
    Public ReadOnly Property ArchiveCourseRecordCommand As RelayCommand
    Public ReadOnly Property PostAnnouncementCommand As RelayCommand
    Public ReadOnly Property CreateActivityCommand As RelayCommand
    Public ReadOnly Property SubmitAssignmentCommand As RelayCommand

    Public ReadOnly Property ToastMessage As String
        Get
            Return ToastViewModel.ToastMessage
        End Get
    End Property

    Private Sub ShowToast(message As String)
        ToastViewModel.ShowToast(message)
    End Sub

    Public ReadOnly Property ToastVisibility As Visibility
        Get
            Return ToastViewModel.ToastVisibility
        End Get
    End Property

    Public ReadOnly Property ToastOpacity As Double
        Get
            Return ToastViewModel.ToastOpacity
        End Get
    End Property

    Public Property ShowArchivedRecords As Boolean
        Get
            Return _showArchivedRecords
        End Get
        Set(value As Boolean)
            If SetProperty(_showArchivedRecords, value) AndAlso _canManageCourse Then LoadClass()
        End Set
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
    Public ReadOnly Property BeginResubmissionCommand As RelayCommand
    Public ReadOnly Property OpenGradePopupCommand As RelayCommand
    Public ReadOnly Property OpenActivitySubmissionsCommand As RelayCommand
    Public ReadOnly Property CloseActivitySubmissionsCommand As RelayCommand
    Public ReadOnly Property ClosePopupCommand As RelayCommand

    Public Event CopyInviteCodeRequested As EventHandler

    Private Sub UploadMaterial()
        CourseActionsViewModel.UploadMaterial()
    End Sub

    Private Sub PostAnnouncement()
        CourseActionsViewModel.PostAnnouncement()
    End Sub

    Private Sub CreateActivity()
        CourseActionsViewModel.CreateActivity()
    End Sub

    Private Sub OpenSelectedStudentSubmissionFile()
        SubmissionActionsViewModel.OpenSelectedStudentSubmissionFile()
    End Sub

    Private Sub SubmitAssignment()
        SubmissionActionsViewModel.SubmitAssignment()
    End Sub

    Private Sub BeginResubmission()
        If Not _isStudent OrElse SelectedActivitySubmissionVisibility <> Visibility.Visible Then Return

        EditorViewModel.SubmissionFilePath = String.Empty
        EditorViewModel.SubmissionContent = String.Empty
        ActivityDetailsViewModel.BeginResubmission()
        StatusMessage = String.Empty
    End Sub

    Private Sub LoadClass()
        Try
            If Not CourseDataViewModel.LoadClass(ShowArchivedRecords) Then
                ErrorMessage = CourseDataViewModel.ErrorMessage
                Return
            End If

            Dim user = _session.CurrentUser
            _isStudent = CourseDataViewModel.IsStudent
            _canManageCourse = CourseDataViewModel.CanManageCourse
            SelectedInstructorId = CourseDataViewModel.CourseInstructorId
            ActivityDetailsViewModel.UpdateContext(
                CourseDataViewModel.ActivitiesTable,
                CourseDataViewModel.SubmissionsTable,
                _isStudent)
            FiltersViewModel.UpdateContext(
                CourseDataViewModel.MaterialsTable,
                CourseDataViewModel.ActivitiesTable,
                CourseDataViewModel.StudentsTable,
                CourseDataViewModel.SubmissionsTable,
                InstructorSubmissionsViewModel.Grades,
                _canManageCourse)

            QuizViewModel.UpdateContext(user.UserId, CourseTitle, _canManageCourse, _isStudent)
            QuizViewModel.LoadQuizzes()

            OnPropertyChanged(NameOf(NoStudentSubmissionsVisibility))
            OnPropertyChanged(NameOf(InstructorVisibility))
            OnPropertyChanged(NameOf(StudentVisibility))
            OnPropertyChanged(NameOf(CopyInviteVisibility))
            OnPropertyChanged(NameOf(RosterVisibility))

            OpenSelectedActivityAttachmentCommand.NotifyCanExecuteChanged()
            OpenSelectedSubmissionFileCommand.NotifyCanExecuteChanged()

            RefreshRoleCommands()
            CopyInviteCodeCommand.NotifyCanExecuteChanged()

            ErrorMessage = String.Empty

        Catch ex As Exception
            ErrorMessage = ex.Message
        End Try
    End Sub

    Private Sub QuizViewModel_RefreshRequested(sender As Object, e As EventArgs)
        LoadClass()
    End Sub

    Private Sub RefreshRoleCommands()
        ChangeCourseIconCommand.NotifyCanExecuteChanged()
        UploadMaterialCommand.NotifyCanExecuteChanged()
        PostAnnouncementCommand.NotifyCanExecuteChanged()
        CreateActivityCommand.NotifyCanExecuteChanged()
        SubmitAssignmentCommand.NotifyCanExecuteChanged()
        QuizViewModel.UpdateContext(If(_session.CurrentUser Is Nothing, 0, _session.CurrentUser.UserId), CourseTitle, _canManageCourse, _isStudent)
        OpenCreateSubmissionPopupCommand.NotifyCanExecuteChanged()
        CreateSubmissionCommand.NotifyCanExecuteChanged()
        OpenMaterialPopupCommand.NotifyCanExecuteChanged()
        OpenAnnouncementPopupCommand.NotifyCanExecuteChanged()
        OpenAssignmentPopupCommand.NotifyCanExecuteChanged()
        OpenSubmitPopupCommand.NotifyCanExecuteChanged()
        OpenGradePopupCommand.NotifyCanExecuteChanged()
        GradeSubmissionCommand.NotifyCanExecuteChanged()
    End Sub

    Private Sub PreviewCourseFile(row As DataRowView)
        CourseFilePreviewViewModel.PreviewRecord(row)
    End Sub

    Private Sub DownloadCourseFile(row As DataRowView)
        CourseFilePreviewViewModel.DownloadRecord(row)
    End Sub

    Public ReadOnly Property CourseTitle As String
        Get
            Return CourseDataViewModel.CourseTitle
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionRemarks As String
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmissionRemarks
        End Get
    End Property

    Public ReadOnly Property SelectedActivityInstructorRemarksVisibility As Visibility
        Get
            Return ActivityDetailsViewModel.SelectedActivityInstructorRemarksVisibility
        End Get
    End Property

    Public ReadOnly Property InstructorChoices As DataView
        Get
            Return CourseDataViewModel.InstructorChoices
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
            Return EditorViewModel.SubmissionRemarks
        End Get
        Set(value As String)
            EditorViewModel.SubmissionRemarks = value
        End Set
    End Property

    Public Property ActivitySelectedDate As DateTime?
        Get
            Return EditorViewModel.ActivitySelectedDate
        End Get
        Set(value As DateTime?)
            EditorViewModel.ActivitySelectedDate = value
        End Set
    End Property

    Public ReadOnly Property ActivityDueHours As IEnumerable(Of String)
        Get
            Return EditorViewModel.ActivityDueHours
        End Get
    End Property

    Public ReadOnly Property ActivityDueMinutes As IEnumerable(Of String)
        Get
            Return EditorViewModel.ActivityDueMinutes
        End Get
    End Property

    Public ReadOnly Property ActivityDuePeriods As IEnumerable(Of String)
        Get
            Return EditorViewModel.ActivityDuePeriods
        End Get
    End Property

    Public Property ActivityDueHour As String
        Get
            Return EditorViewModel.ActivityDueHour
        End Get
        Set(value As String)
            EditorViewModel.ActivityDueHour = value
        End Set
    End Property

    Public Property ActivityDueMinute As String
        Get
            Return EditorViewModel.ActivityDueMinute
        End Get
        Set(value As String)
            EditorViewModel.ActivityDueMinute = value
        End Set
    End Property

    Public Property ActivityDuePeriod As String
        Get
            Return EditorViewModel.ActivityDuePeriod
        End Get
        Set(value As String)
            EditorViewModel.ActivityDuePeriod = value
        End Set
    End Property

    Public ReadOnly Property EarliestActivityDate As DateTime
        Get
            Return EditorViewModel.EarliestActivityDate
        End Get
    End Property

    Public Property StudentSortField As String
        Get
            Return FiltersViewModel.StudentSortField
        End Get
        Set(value As String)
            FiltersViewModel.StudentSortField = value
        End Set
    End Property

    Public Property SubmissionTitle As String
        Get
            Return EditorViewModel.SubmissionTitle
        End Get
        Set(value As String)
            EditorViewModel.SubmissionTitle = value
        End Set
    End Property

    Public Property ActivityAttachmentPath As String
        Get
            Return EditorViewModel.ActivityAttachmentPath
        End Get
        Set(value As String)
            EditorViewModel.ActivityAttachmentPath = value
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
            Return InstructorSubmissionsViewModel.AssignmentSubmissionTitle
        End Get
        Private Set(value As String)
            InstructorSubmissionsViewModel.AssignmentSubmissionTitle = value
        End Set
    End Property

    Public Property AssignmentSubmissionsVisibility As Visibility
        Get
            Return InstructorSubmissionsViewModel.AssignmentSubmissionsVisibility
        End Get
        Private Set(value As Visibility)
            InstructorSubmissionsViewModel.AssignmentSubmissionsVisibility = value
        End Set
    End Property

    Public ReadOnly Property CourseMeta As String
        Get
            Return CourseDataViewModel.CourseMeta
        End Get
    End Property

    Public ReadOnly Property Description As String
        Get
            Return CourseDataViewModel.Description
        End Get
    End Property

    Public ReadOnly Property Instructor As String
        Get
            Return CourseDataViewModel.Instructor
        End Get
    End Property

    Public ReadOnly Property InviteCode As String
        Get
            Return CourseDataViewModel.InviteCode
        End Get
    End Property

    Public ReadOnly Property Materials As DataView
        Get
            Return CourseDataViewModel.Materials
        End Get
    End Property

    Public ReadOnly Property Announcements As DataView
        Get
            Return CourseDataViewModel.Announcements
        End Get
    End Property

    Public ReadOnly Property Activities As DataView
        Get
            Return CourseDataViewModel.Activities
        End Get
    End Property

    Public Property MaterialSearchText As String
        Get
            Return FiltersViewModel.MaterialSearchText
        End Get
        Set(value As String)
            FiltersViewModel.MaterialSearchText = value
        End Set
    End Property

    Public Property ActivitySearchText As String
        Get
            Return FiltersViewModel.ActivitySearchText
        End Get
        Set(value As String)
            FiltersViewModel.ActivitySearchText = value
        End Set
    End Property

    Public ReadOnly Property Submissions As DataView
        Get
            Return CourseDataViewModel.Submissions
        End Get
    End Property

    Public Property AssignmentSubmissions As DataView
        Get
            Return InstructorSubmissionsViewModel.AssignmentSubmissions
        End Get
        Private Set(value As DataView)
            InstructorSubmissionsViewModel.AssignmentSubmissions = value
        End Set
    End Property

    Public ReadOnly Property NoStudentSubmissionsVisibility As Visibility
        Get
            Return If(CourseDataViewModel.SubmissionsTable Is Nothing OrElse CourseDataViewModel.SubmissionsTable.Rows.Count = 0,
                      Visibility.Visible,
                      Visibility.Collapsed)
        End Get
    End Property

    Public Property SubmissionSearchText As String
        Get
            Return FiltersViewModel.SubmissionSearchText
        End Get
        Set(value As String)
            FiltersViewModel.SubmissionSearchText = value
        End Set
    End Property

    Public Property SelectedSubmissionAssignmentId As Integer
        Get
            Return FiltersViewModel.SelectedSubmissionAssignmentId
        End Get
        Set(value As Integer)
            FiltersViewModel.SelectedSubmissionAssignmentId = value
        End Set
    End Property

    Public Property ShowUngradedSubmissions As Boolean
        Get
            Return FiltersViewModel.ShowUngradedSubmissions
        End Get
        Set(value As Boolean)
            FiltersViewModel.ShowUngradedSubmissions = value
        End Set
    End Property

    Public Property ShowGradedSubmissions As Boolean
        Get
            Return FiltersViewModel.ShowGradedSubmissions
        End Get
        Set(value As Boolean)
            FiltersViewModel.ShowGradedSubmissions = value
        End Set
    End Property

    Public ReadOnly Property SubmissionAssignmentChoices As DataView
        Get
            Return CourseDataViewModel.SubmissionAssignmentChoices
        End Get
    End Property

    Public Property SubmissionClass As String
        Get
            Return EditorViewModel.SubmissionClass
        End Get
        Set(value As String)
            EditorViewModel.SubmissionClass = value
        End Set
    End Property

    Public ReadOnly Property Students As DataView
        Get
            Return CourseDataViewModel.Students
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
            Return ActivityDetailsViewModel.SelectedActivitySubmissionVisibility
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFormVisibility As Visibility
        Get
            Return ActivityDetailsViewModel.SelectedActivitySubmissionFormVisibility
        End Get
    End Property

    Public ReadOnly Property SelectedActivityResubmitVisibility As Visibility
        Get
            Return ActivityDetailsViewModel.SelectedActivityResubmitVisibility
        End Get
    End Property

    Public Property CourseIcon As ImageSource
        Get
            Return CourseDataViewModel.CourseIcon
        End Get
        Set(value As ImageSource)
            CourseDataViewModel.CourseIcon = value
        End Set
    End Property

    Public ReadOnly Property CopyInviteVisibility As Visibility
        Get
            Return If(_canManageCourse, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SelectedActivityTitle As String
        Get
            Return ActivityDetailsViewModel.SelectedActivityTitle
        End Get
    End Property

    Public ReadOnly Property SelectedActivityDescription As String
        Get
            Return ActivityDetailsViewModel.SelectedActivityDescription
        End Get
    End Property

    Public ReadOnly Property SelectedActivityDueDate As String
        Get
            Return ActivityDetailsViewModel.SelectedActivityDueDate
        End Get
    End Property

    Private Sub SetActivityStatusFilter(status As String)
        FiltersViewModel.SetActivityStatusFilter(status)
    End Sub

    Public ReadOnly Property GradePopupVisibility As Visibility
        Get
            Return PopupViewModel.GradePopupVisibility
        End Get
    End Property

    Public Property GradeScore As String
        Get
            Return EditorViewModel.GradeScore
        End Get
        Set(value As String)
            EditorViewModel.GradeScore = value
        End Set
    End Property

    Public Property GradeSearchText As String
        Get
            Return FiltersViewModel.GradeSearchText
        End Get
        Set(value As String)
            FiltersViewModel.GradeSearchText = value
        End Set
    End Property

    Public Property Grades As DataTable
        Get
            Return InstructorSubmissionsViewModel.Grades
        End Get
        Set(value As DataTable)
            InstructorSubmissionsViewModel.Grades = value
            FiltersViewModel.SetGrades(value)
            OnPropertyChanged(NameOf(GradeSearchText))
        End Set
    End Property

    Private Sub ArchiveCourseRecord(row As DataRowView)
        CourseActionsViewModel.ArchiveCourseRecord(row)
    End Sub

    Private Sub EnsureInstructorOwnsClass()
        If Not _canManageCourse OrElse _session.CurrentUser Is Nothing Then
            Throw New UnauthorizedAccessException(
                "Only an instructor assigned to this class can manage it.")
        End If
    End Sub

    Private Sub CopyInviteCode()
        CourseActionsViewModel.CopyInviteCode()
    End Sub

    Private Sub ChangeCourseIcon()
        CourseActionsViewModel.ChangeCourseIcon()
    End Sub

    Private Sub CreateSubmission()
        SubmissionActionsViewModel.CreateSubmission()
    End Sub

    Private Sub GradeSubmission(row As DataRowView)
        SubmissionActionsViewModel.GradeSubmission(
            row,
            InstructorSubmissionsViewModel.GradeActivityId,
            InstructorSubmissionsViewModel.GradeUserId)
    End Sub

    Private Sub CloseSubmissionPreview()
        SubmissionPreviewViewModel.ClosePreview()
    End Sub

    Private Sub CloseAllPopups()
        SubmissionReviewViewModel.CloseAllPopups(
            QuizViewModel,
            AddressOf CloseSubmissionPreview)
    End Sub

    Private Sub ShowPopup(kind As String)
        PopupViewModel.ShowPopup(
            kind,
            _canManageCourse,
            _isStudent,
            Sub() QuizViewModel.SetCreateQuizPopupVisibility(False),
            Sub(message) StatusMessage = message,
            Sub() OnPropertyChanged(NameOf(AnyPopupVisibility)))
    End Sub
End Class
