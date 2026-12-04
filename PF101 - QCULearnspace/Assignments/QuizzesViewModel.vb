Imports System.Collections.ObjectModel
Imports MySql.Data.MySqlClient

Public Class QuizzesViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _selectedCategory As String = "Upcoming"
    Private ReadOnly _filteredQuizzes As ObservableCollection(Of StudentQuiz)

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))

        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation

        Quizzes = New ObservableCollection(Of StudentQuiz)()
        _filteredQuizzes = New ObservableCollection(Of StudentQuiz)()

        SelectCategoryCommand = New RelayCommand(Sub(parameter) SelectCategory(TryCast(parameter, String)))
        OpenQuizCommand = New RelayCommand(
            Sub(parameter) OpenQuiz(TryCast(parameter, StudentQuiz)),
            Function(parameter) TypeOf parameter Is StudentQuiz)

        LoadQuizzes()
    End Sub

    Public ReadOnly Property Quizzes As ObservableCollection(Of StudentQuiz)
    Public ReadOnly Property SelectCategoryCommand As RelayCommand
    Public ReadOnly Property OpenQuizCommand As RelayCommand
    Public ReadOnly Property FilteredQuizzes As ObservableCollection(Of StudentQuiz)
        Get
            Return _filteredQuizzes
        End Get
    End Property

    Public Property SelectedCategory As String
        Get
            Return _selectedCategory
        End Get
        Private Set(value As String)
            If SetProperty(_selectedCategory, value) Then
                RefreshFilteredQuizzes()
            End If
        End Set
    End Property

    Public ReadOnly Property NoQuizzesVisibility As System.Windows.Visibility
        Get
            Return If(FilteredQuizzes.Count = 0,
                      System.Windows.Visibility.Visible,
                      System.Windows.Visibility.Collapsed)
        End Get
    End Property

    Private Sub SelectCategory(category As String)
        If category = "Upcoming" OrElse
           category = "Past Due" OrElse
           category = "Completed" Then
            SelectedCategory = category
        End If
    End Sub

    Private Sub LoadQuizzes()
        Quizzes.Clear()
        Dim user = _session.CurrentUser

        If user Is Nothing OrElse
           Not user.Role.Equals("student", StringComparison.OrdinalIgnoreCase) Then
            ErrorMessage = "Sign in as a student to view quizzes."
            RefreshFilteredQuizzes()
            Return
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Const sql As String =
                    "SELECT q.quiz_id, q.course_id, q.title, q.due_at, c.course_name, c.course_code, " &
                    "qr.result_id, qr.submitted_at, qr.score, qr.max_score " &
                    "FROM quizzes q " &
                    "INNER JOIN courses c ON c.course_id = q.course_id " &
                    "INNER JOIN course_members cm ON cm.course_id = q.course_id " &
                    "AND cm.user_id = @user_id AND cm.role_in_course = 'student' " &
                    "LEFT JOIN quiz_results qr ON qr.quiz_id = q.quiz_id " &
                    "AND qr.user_id = @user_id AND qr.is_active = 1 " &
                    "WHERE q.is_active = 1 " &
                    "ORDER BY q.due_at, q.title"

                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)

                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            Dim dueDate As DateTime? =
                                If(reader.IsDBNull(3),
                                   CType(Nothing, DateTime?),
                                   reader.GetDateTime(3))
                            Dim hasResult = Not reader.IsDBNull(6)
                            Dim category =
                                If(hasResult,
                                   "Completed",
                                   If(dueDate.HasValue AndAlso dueDate.Value < DateTime.Now,
                                      "Past Due",
                                      "Upcoming"))
                            Dim courseCode = If(reader.IsDBNull(5), String.Empty, reader.GetString(5))
                            Dim submittedAt = If(reader.IsDBNull(7),
                                                 String.Empty,
                                                 reader.GetDateTime(7).ToString("MMM d, yyyy h:mm tt"))
                            Dim score = If(hasResult,
                                           reader.GetInt32(8).ToString() & " / " & reader.GetInt32(9).ToString(),
                                           String.Empty)

                            Quizzes.Add(New StudentQuiz With {
                                .QuizId = reader.GetInt32(0),
                                .CourseId = reader.GetInt32(1),
                                .Title = reader.GetString(2),
                                .DueDateText = If(dueDate.HasValue,
                                                  dueDate.Value.ToString("MMM d, yyyy h:mm tt"),
                                                  "No due date"),
                                .CourseName = reader.GetString(4) & If(String.IsNullOrWhiteSpace(courseCode), String.Empty, " (" & courseCode & ")"),
                                .Status = category,
                                .SubmittedAt = submittedAt,
                                .Score = score,
                                .Category = category
                            })
                        End While
                    End Using
                End Using
            End Using

            ErrorMessage = String.Empty
        Catch ex As Exception
            ErrorMessage = "Unable to load quizzes. " & ex.Message
        End Try

        RefreshFilteredQuizzes()
    End Sub

    Private Sub RefreshFilteredQuizzes()
        _filteredQuizzes.Clear()

        For Each quiz In Quizzes
            If quiz.Category = SelectedCategory Then
                _filteredQuizzes.Add(quiz)
            End If
        Next

        OnPropertyChanged(NameOf(NoQuizzesVisibility))
    End Sub

    Private Sub OpenQuiz(quiz As StudentQuiz)
        If quiz Is Nothing Then Return

        _navigation.Navigate(New ClassDetailsWindow(quiz.CourseId, initialTabIndex:=4))
    End Sub
End Class

Public Class StudentQuiz
    Public Property QuizId As Integer
    Public Property CourseId As Integer
    Public Property Title As String
    Public Property CourseName As String
    Public Property DueDateText As String
    Public Property Status As String
    Public Property SubmittedAt As String
    Public Property Score As String
    Public Property Category As String
End Class
