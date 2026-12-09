Imports System.Collections.ObjectModel
Imports System.Data
Imports System.Linq
Imports MySql.Data.MySqlClient

Public NotInheritable Class QuizService
    Implements IQuizService

    Private ReadOnly _connectionFactory As IDbConnectionFactory

    Public Sub New(connectionFactory As IDbConnectionFactory)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        _connectionFactory = connectionFactory
    End Sub

    Public Sub CreateQuiz(courseId As Integer, userId As Integer, title As String, dueDate As DateTime?, questions As IEnumerable(Of QuizQuestionDraft)) _
        Implements IQuizService.CreateQuiz
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using transaction = connection.BeginTransaction()
                Dim quizId As Long
                Using command As New MySqlCommand(
                    "INSERT INTO quizzes (course_id, created_by, title, due_at, is_active, created_at) " &
                    "VALUES (@course_id, @created_by, @title, @due_at, 1, NOW())", connection, transaction)
                    command.Parameters.AddWithValue("@course_id", courseId)
                    command.Parameters.AddWithValue("@created_by", userId)
                    command.Parameters.AddWithValue("@title", title.Trim())
                    command.Parameters.AddWithValue("@due_at", If(dueDate.HasValue, CType(dueDate.Value.Date.AddDays(1).AddSeconds(-1), Object), DBNull.Value))
                    command.ExecuteNonQuery()
                    quizId = command.LastInsertedId
                End Using

                Dim questionOrder = 0
                For Each question In questions
                    questionOrder += 1
                    Using command As New MySqlCommand(
                        "INSERT INTO quiz_questions (quiz_id, question_text, correct_answer, question_order) " &
                        "VALUES (@quiz_id, @question_text, @correct_answer, @question_order)", connection, transaction)
                        command.Parameters.AddWithValue("@quiz_id", quizId)
                        command.Parameters.AddWithValue("@question_text", question.QuestionText.Trim())
                        command.Parameters.AddWithValue("@correct_answer", If(question.CorrectAnswer = "True", 1, 0))
                        command.Parameters.AddWithValue("@question_order", questionOrder)
                        command.ExecuteNonQuery()
                    End Using
                Next
                transaction.Commit()
            End Using
        End Using
    End Sub

    Public Sub ArchiveQuiz(courseId As Integer, quizId As Integer, isActive As Boolean) _
        Implements IQuizService.ArchiveQuiz
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "UPDATE quizzes SET is_active = @active WHERE quiz_id = @quiz_id AND course_id = @course_id", connection)
                command.Parameters.AddWithValue("@active", If(isActive, 0, 1))
                command.Parameters.AddWithValue("@quiz_id", quizId)
                command.Parameters.AddWithValue("@course_id", courseId)
                If command.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The quiz was not found.")
            End Using
        End Using
    End Sub

    Public Function LoadScores(quizId As Integer) As DataTable Implements IQuizService.LoadScores
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "SELECT CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, " &
                "u.last_name AS 'Last Name', qr.score AS Score, qr.max_score AS 'Max Score', qr.submitted_at AS 'Submitted At' " &
                "FROM quiz_results qr INNER JOIN users u ON u.user_id = qr.user_id " &
                "WHERE qr.quiz_id = @quiz_id AND qr.is_active = 1 " &
                "ORDER BY u.last_name, u.first_name, u.middle_name", connection)
                command.Parameters.AddWithValue("@quiz_id", quizId)
                Using adapter As New MySqlDataAdapter(command)
                    Dim result As New DataTable()
                    adapter.Fill(result)
                    Return result
                End Using
            End Using
        End Using
    End Function

    Public Function LoadQuizzes(courseId As Integer, userId As Integer, canManageCourse As Boolean, isStudent As Boolean, showArchived As Boolean) As ObservableCollection(Of QuizCard) _
        Implements IQuizService.LoadQuizzes
        Dim quizzes As New ObservableCollection(Of QuizCard)()
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Dim quizRows As New List(Of Tuple(Of Integer, String, Boolean, DateTime?))()
            Using command As New MySqlCommand(
                "SELECT quiz_id, title, is_active, due_at FROM quizzes WHERE course_id = @course_id AND is_active = " &
                If(canManageCourse AndAlso showArchived, "0", "1") & " ORDER BY created_at DESC", connection)
                command.Parameters.AddWithValue("@course_id", courseId)
                Using reader = command.ExecuteReader()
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
                Using command As New MySqlCommand(
                    "SELECT question_id, question_text FROM quiz_questions WHERE quiz_id = @quiz_id ORDER BY question_order", connection)
                    command.Parameters.AddWithValue("@quiz_id", card.QuizId)
                    Using reader = command.ExecuteReader()
                        While reader.Read()
                            questionRows.Add(Tuple.Create(reader.GetInt32(0), reader.GetString(1)))
                        End While
                    End Using
                End Using

                card.Details = questionRows.Count.ToString() & " True or False questions" &
                               If(card.DueAt.HasValue, " · Due " & card.DueAt.Value.ToString("MMM d, yyyy h:mm tt"), " · No deadline")
                If isStudent AndAlso card.IsActive Then
                    Using command As New MySqlCommand(
                        "SELECT score, max_score FROM quiz_results WHERE quiz_id = @quiz_id AND user_id = @user_id AND is_active = 1 LIMIT 1", connection)
                        command.Parameters.AddWithValue("@quiz_id", card.QuizId)
                        command.Parameters.AddWithValue("@user_id", userId)
                        Using reader = command.ExecuteReader()
                            If reader.Read() Then
                                card.HasResult = True
                                card.ResultText = "Score: " & reader.GetInt32(0).ToString() & " / " & reader.GetInt32(1).ToString()
                            End If
                        End Using
                    End Using

                    If Not card.HasResult Then
                        For Each question In questionRows
                            card.Questions.Add(New QuizAnswerItem With {.QuestionId = question.Item1, .QuestionText = question.Item2})
                        Next
                        card.ActionText = "Take quiz"
                    Else
                        card.ActionText = "Completed"
                    End If
                End If
                quizzes.Add(card)
            Next
        End Using
        Return quizzes
    End Function

    Public Function SubmitQuiz(userId As Integer, quiz As QuizCard) As Integer Implements IQuizService.SubmitQuiz
        Dim finalScore As Integer
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using transaction = connection.BeginTransaction()
                Using command As New MySqlCommand(
                    "SELECT due_at FROM quizzes WHERE quiz_id = @quiz_id AND is_active = 1 FOR UPDATE", connection, transaction)
                    command.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                    Using reader = command.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("This quiz is no longer available.")
                        If Not reader.IsDBNull(0) AndAlso reader.GetDateTime(0) <= DateTime.Now Then
                            Throw New InvalidOperationException("The deadline for this quiz has passed.")
                        End If
                    End Using
                End Using

                Dim correctAnswers As New Dictionary(Of Integer, Boolean)()
                Using command As New MySqlCommand(
                    "SELECT question_id, correct_answer FROM quiz_questions WHERE quiz_id = @quiz_id ORDER BY question_order", connection, transaction)
                    command.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                    Using reader = command.ExecuteReader()
                        While reader.Read()
                            correctAnswers(reader.GetInt32(0)) = Convert.ToBoolean(reader.GetValue(1))
                        End While
                    End Using
                End Using

                If correctAnswers.Count <> quiz.Questions.Count Then Throw New InvalidOperationException("The quiz questions changed. Reload the class and try again.")
                finalScore = quiz.Questions.Where(Function(question) correctAnswers(question.QuestionId) = (question.SelectedAnswer = "True")).Count()
                Dim resultId As Long
                Using command As New MySqlCommand(
                    "INSERT INTO quiz_results (quiz_id, user_id, score, max_score, submitted_at, is_active) " &
                    "VALUES (@quiz_id, @user_id, @score, @max_score, NOW(), 1)", connection, transaction)
                    command.Parameters.AddWithValue("@quiz_id", quiz.QuizId)
                    command.Parameters.AddWithValue("@user_id", userId)
                    command.Parameters.AddWithValue("@score", finalScore)
                    command.Parameters.AddWithValue("@max_score", quiz.Questions.Count)
                    command.ExecuteNonQuery()
                    resultId = command.LastInsertedId
                End Using

                For Each answer In quiz.Questions
                    Dim selectedAnswer = answer.SelectedAnswer = "True"
                    Using command As New MySqlCommand(
                        "INSERT INTO quiz_answers (result_id, question_id, selected_answer, is_correct) " &
                        "VALUES (@result_id, @question_id, @selected_answer, @is_correct)", connection, transaction)
                        command.Parameters.AddWithValue("@result_id", resultId)
                        command.Parameters.AddWithValue("@question_id", answer.QuestionId)
                        command.Parameters.AddWithValue("@selected_answer", If(selectedAnswer, 1, 0))
                        command.Parameters.AddWithValue("@is_correct", If(correctAnswers(answer.QuestionId) = selectedAnswer, 1, 0))
                        command.ExecuteNonQuery()
                    End Using
                Next
                transaction.Commit()
            End Using
        End Using
        Return finalScore
    End Function
End Class
