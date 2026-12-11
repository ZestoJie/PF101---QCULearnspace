Imports System.Collections.ObjectModel
Imports System.Data
Imports System.Linq
Imports System.Windows

Public Class QuizViewModel
    Inherits ViewModelBase

    Private ReadOnly _courseId As Integer
    Private ReadOnly _session As SessionService
    Private ReadOnly _quizService As IQuizService
    Private ReadOnly _quizQuestions As ObservableCollection(Of QuizQuestionDraft)
    Private ReadOnly _quizzes As ObservableCollection(Of QuizCard)
    Private _userId As Integer
    Private _canManageCourse As Boolean
    Private _isStudent As Boolean
    Private _courseTitle As String
    Private _showArchivedQuizzes As Boolean
    Private _selectedQuizScores As DataTable
    Private _selectedQuizScoreSort As String = "Last name (A-Z)"
    Private _quizScoresVisibility As Visibility = Visibility.Collapsed
    Private _quizScoresTitle As String
    Private _quizTitle As String
    Private _quizDueDate As DateTime?
    Private _quizClass As String
    Private _quizFilePath As String
    Private _createQuizPopupVisibility As Visibility = Visibility.Collapsed
    Private _quizSearchText As String

    Public Sub New(courseId As Integer, session As SessionService, quizService As IQuizService)
        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If quizService Is Nothing Then Throw New ArgumentNullException(NameOf(quizService))

        _courseId = courseId
        _session = session
        _quizService = quizService
        _quizQuestions = New ObservableCollection(Of QuizQuestionDraft)()
        _quizzes = New ObservableCollection(Of QuizCard)()

        AddHandler _quizQuestions.CollectionChanged, Sub(sender, args) AddQuizQuestionCommand.NotifyCanExecuteChanged()
        AddHandler _quizzes.CollectionChanged, Sub(sender, args) OnPropertyChanged(NameOf(NoQuizzesVisibility))

        OpenCreateQuizPopupCommand = New RelayCommand(Sub(parameter) OpenCreateQuizPopup(), Function(parameter) _canManageCourse)
        CloseCreateQuizPopupCommand = New RelayCommand(Sub(parameter) CloseCreateQuizPopup())
        CreateQuizCommand = New RelayCommand(Sub(parameter) CreateQuiz(), Function(parameter) _canManageCourse)
        AddQuizQuestionCommand = New RelayCommand(Sub(parameter) AddQuizQuestion(), Function(parameter) _quizQuestions.Count < 20)
        SubmitQuizCommand = New RelayCommand(Sub(parameter) SubmitQuiz(TryCast(parameter, QuizCard)), Function(parameter) TypeOf parameter Is QuizCard)
        ArchiveQuizCommand = New RelayCommand(Sub(parameter) ArchiveQuiz(TryCast(parameter, QuizCard)), Function(parameter) _canManageCourse AndAlso TypeOf parameter Is QuizCard)
        ShowQuizScoresCommand = New RelayCommand(Sub(parameter) LoadQuizScores(TryCast(parameter, QuizCard)), Function(parameter) _canManageCourse AndAlso TypeOf parameter Is QuizCard)
        CloseQuizScoresCommand = New RelayCommand(Sub(parameter) CloseQuizScores())
    End Sub

    Public Event RefreshRequested As EventHandler
    Public Event ToastRequested As Action(Of String)
    Public Event PopupRequested As Action(Of String)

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

    Public ReadOnly Property Quizzes As ObservableCollection(Of QuizCard)
        Get
            Return _quizzes
        End Get
    End Property

    Public Property QuizSearchText As String
        Get
            Return _quizSearchText
        End Get
        Set(value As String)
            SetProperty(_quizSearchText, value)
        End Set
    End Property

    Public Property ShowArchivedQuizzes As Boolean
        Get
            Return _showArchivedQuizzes
        End Get
        Set(value As Boolean)
            If SetProperty(_showArchivedQuizzes, value) AndAlso _canManageCourse Then RaiseEvent RefreshRequested(Me, EventArgs.Empty)
        End Set
    End Property

    Public Property QuizTitle As String
        Get
            Return _quizTitle
        End Get
        Set(value As String)
            SetProperty(_quizTitle, value)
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

    Public ReadOnly Property CreateQuizPopupVisibility As Visibility
        Get
            Return _createQuizPopupVisibility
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

    Public ReadOnly Property NoQuizzesVisibility As Visibility
        Get
            Return If(_quizzes.Count = 0, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public Property SelectedQuizScores As DataTable
        Get
            Return _selectedQuizScores
        End Get
        Private Set(value As DataTable)
            SetProperty(_selectedQuizScores, value)
        End Set
    End Property

    Public Property SelectedQuizScoreSort As String
        Get
            Return _selectedQuizScoreSort
        End Get
        Set(value As String)
            If SetProperty(_selectedQuizScoreSort, value) Then ApplyQuizScoreSort()
        End Set
    End Property

    Public ReadOnly Property QuizScoreSortOptions As String()
        Get
            Return {"Last name (A-Z)", "Highest score"}
        End Get
    End Property

    Public Property QuizScoresVisibility As Visibility
        Get
            Return _quizScoresVisibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_quizScoresVisibility, value)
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

    Public Sub UpdateContext(userId As Integer, courseTitle As String, canManageCourse As Boolean, isStudent As Boolean)
        Dim roleChanged = _canManageCourse <> canManageCourse OrElse _isStudent <> isStudent
        _userId = userId
        _courseTitle = courseTitle
        _canManageCourse = canManageCourse
        _isStudent = isStudent
        If roleChanged Then
            OnPropertyChanged(NameOf(InstructorVisibility))
            OnPropertyChanged(NameOf(StudentVisibility))
        End If
        OpenCreateQuizPopupCommand.NotifyCanExecuteChanged()
        CreateQuizCommand.NotifyCanExecuteChanged()
        ArchiveQuizCommand.NotifyCanExecuteChanged()
        ShowQuizScoresCommand.NotifyCanExecuteChanged()
    End Sub

    Public Sub LoadQuizzes()
        _quizzes.Clear()
        For Each card In _quizService.LoadQuizzes(_courseId, _userId, _canManageCourse, _isStudent, ShowArchivedQuizzes)
            _quizzes.Add(card)
        Next
        OnPropertyChanged(NameOf(Quizzes))
        OnPropertyChanged(NameOf(NoQuizzesVisibility))
    End Sub

    Public Sub SetCreateQuizPopupVisibility(isVisible As Boolean)
        Dim popupVisibility As System.Windows.Visibility = If(isVisible, System.Windows.Visibility.Visible, System.Windows.Visibility.Collapsed)
        If SetProperty(_createQuizPopupVisibility, popupVisibility, NameOf(CreateQuizPopupVisibility)) AndAlso isVisible Then
            StatusMessage = String.Empty
        End If
    End Sub

    Public Sub ClearStatusMessage()
        StatusMessage = String.Empty
    End Sub

    Private Sub OpenCreateQuizPopup()
        If Not _canManageCourse Then Return

        QuizTitle = String.Empty
        QuizDueDate = Nothing
        QuizClass = _courseTitle
        QuizFilePath = String.Empty
        _quizQuestions.Clear()
        _quizQuestions.Add(New QuizQuestionDraft())
        SetCreateQuizPopupVisibility(True)
        RaiseEvent PopupRequested("quiz")
    End Sub

    Private Sub CloseCreateQuizPopup()
        SetCreateQuizPopupVisibility(False)
        RaiseEvent PopupRequested(String.Empty)
    End Sub

    Private Sub CreateQuiz()
        Try
            EnsureInstructorOwnsClass()
            If String.IsNullOrWhiteSpace(QuizTitle) Then Throw New ArgumentException("Enter a quiz title.")
            If _quizQuestions.Count = 0 OrElse _quizQuestions.Count > 20 Then
                Throw New ArgumentException("A quiz must contain between 1 and 20 questions.")
            End If
            If _quizQuestions.Any(Function(question) String.IsNullOrWhiteSpace(question.QuestionText) OrElse
                                                   (question.CorrectAnswer <> "True" AndAlso question.CorrectAnswer <> "False")) Then
                Throw New ArgumentException("Enter every question and select its correct True/False answer.")
            End If

            _quizService.CreateQuiz(_courseId, _session.CurrentUser.UserId, QuizTitle, QuizDueDate, _quizQuestions)
            RaiseEvent ToastRequested("Quiz created successfully.")
            RaiseEvent PopupRequested(String.Empty)
            RaiseEvent RefreshRequested(Me, EventArgs.Empty)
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

            Dim isRestoring = Not quiz.IsActive
            _quizService.ArchiveQuiz(_courseId, quiz.QuizId, quiz.IsActive)
            RaiseEvent ToastRequested(If(isRestoring, "Quiz restored.", "Quiz archived."))
            RaiseEvent RefreshRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub LoadQuizScores(quiz As QuizCard)
        Try
            EnsureInstructorOwnsClass()
            If quiz Is Nothing OrElse quiz.QuizId <= 0 Then Throw New ArgumentException("Select a quiz first.")

            SelectedQuizScores = _quizService.LoadScores(quiz.QuizId)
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

    Private Sub SubmitQuiz(quiz As QuizCard)
        Try
            If Not _isStudent Then Throw New UnauthorizedAccessException("Only students can submit quizzes.")
            If quiz Is Nothing OrElse quiz.QuizId <= 0 Then Throw New ArgumentException("Select a quiz first.")
            If quiz.HasResult Then Throw New InvalidOperationException("This quiz has already been submitted.")
            If quiz.Questions.Count = 0 OrElse quiz.Questions.Any(Function(question) String.IsNullOrWhiteSpace(question.SelectedAnswer)) Then
                Throw New ArgumentException("Answer every question before submitting.")
            End If

            _quizService.SubmitQuiz(_session.CurrentUser.UserId, quiz)
            RaiseEvent ToastRequested("Quiz submitted.")
            RaiseEvent RefreshRequested(Me, EventArgs.Empty)
        Catch ex As Exception
            StatusMessage = ex.Message
        End Try
    End Sub

    Private Sub EnsureInstructorOwnsClass()
        If Not _canManageCourse OrElse _session.CurrentUser Is Nothing Then
            Throw New UnauthorizedAccessException("Only an instructor assigned to this class can manage it.")
        End If
    End Sub
End Class
