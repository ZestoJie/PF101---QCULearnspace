Imports System.Collections.ObjectModel
Imports System.Data

Public Interface IQuizService
    Sub CreateQuiz(courseId As Integer, userId As Integer, title As String, dueDate As DateTime?, questions As IEnumerable(Of QuizQuestionDraft))
    Sub ArchiveQuiz(courseId As Integer, quizId As Integer, isActive As Boolean)
    Function LoadScores(quizId As Integer) As DataTable
    Function LoadQuizzes(courseId As Integer, userId As Integer, canManageCourse As Boolean, isStudent As Boolean, showArchived As Boolean) As ObservableCollection(Of QuizCard)
    Function SubmitQuiz(userId As Integer, quiz As QuizCard) As Integer
End Interface
