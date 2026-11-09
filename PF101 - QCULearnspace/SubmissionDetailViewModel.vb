Public Class SubmissionDetailViewModel
    Inherits ViewModelBase

    Private ReadOnly _submissionId As Integer
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _score As String = "95"
    Private _feedback As String

    Public Sub New(submissionId As Integer, session As SessionService, navigation As INavigationService)
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _submissionId = submissionId
        _session = session
        _navigation = navigation
        DownloadCommand = New RelayCommand(Sub(parameter) StatusMessage = "Wala pang naka-connect na submission file.")
        SubmitGradeCommand = New RelayCommand(Sub(parameter) SubmitGrade())
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                             RaiseEvent CloseRequested(Me, EventArgs.Empty)
                                         End Sub)
        If _submissionId > 0 Then LoadSubmission()
    End Sub

    Public ReadOnly Property DownloadCommand As RelayCommand
    Public ReadOnly Property SubmitGradeCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand
    Public Event CloseRequested As EventHandler

    Public ReadOnly Property StudentName As String = "Dela Cruz, Juan"
    Public ReadOnly Property SubmissionStatus As String = "On Time"
    Public ReadOnly Property ActivityName As String = "PA 1 - DSA"
    Public ReadOnly Property Instructions As String = "Implement a linked list with the following operations"
    Public ReadOnly Property FileName As String = "Dela Cruz_Juan_BSCS2B.pdf"
    Public ReadOnly Property FileSize As String = "2.4 mb"

    Public Property Score As String
        Get
            Return _score
        End Get
        Set(value As String)
            SetProperty(_score, value)
        End Set
    End Property

    Public Property Feedback As String
        Get
            Return _feedback
        End Get
        Set(value As String)
            SetProperty(_feedback, value)
        End Set
    End Property

    Private Sub LoadSubmission()
        StatusMessage = "Submission details are not connected to the database yet."
    End Sub

    Private Sub SubmitGrade()
        Dim scoreValue As Integer
        If Not Integer.TryParse(Score, scoreValue) Then
            StatusMessage = "Enter a valid score from 0 to 100."
            Return
        End If

        If scoreValue < 0 OrElse scoreValue > 100 Then
            StatusMessage = "The score must be between 0 and 100."
            Return
        End If

        StatusMessage = "Grade submitted." & Environment.NewLine &
                        "Score: " & scoreValue.ToString() & "/100" & Environment.NewLine &
                        "Feedback: " & If(Feedback, String.Empty)
    End Sub
End Class
