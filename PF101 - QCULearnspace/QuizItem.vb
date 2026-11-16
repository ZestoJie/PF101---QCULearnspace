
Public Class QuizItem

    Public Property ID As Integer
    Public Property Title As String
    Public Property ItemCount As Integer
    Public Property DurationMinutes As Integer
    Public Property DueDate As DateTime
    Public Property IsAvailable As Boolean

    Public ReadOnly Property AvailabilityLabel As String
        Get
            If IsAvailable Then
                Return "Start Quiz"
            Else
                Return "Not Available"
            End If
        End Get
    End Property

End Class
