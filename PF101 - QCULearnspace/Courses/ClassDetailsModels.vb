Imports System.Linq
Imports System.Collections.ObjectModel
Imports System.Windows.Media
Imports System.Windows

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
    Public ReadOnly Property ResultVisibility As Visibility
        Get
            Return If(HasResult, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property
    Public ReadOnly Property TakeQuizVisibility As Visibility
        Get
            Return If(HasResult, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property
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
