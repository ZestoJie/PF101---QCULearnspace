Imports System.Data
Imports System.IO
Imports System.Linq
Imports System.Windows
Imports System.Windows.Media
Imports Microsoft.Win32

Public Class SubmissionPreviewViewModel
    Inherits ViewModelBase

    Private ReadOnly _submissionFileService As ISubmissionFileService
    Private ReadOnly _filePreviewService As IFilePreviewService
    Private ReadOnly _ensureInstructorOwnsClass As Action
    Private ReadOnly _showToast As Action(Of String)
    Private ReadOnly _setStatusMessage As Action(Of String)
    Private _visibility As Visibility = Visibility.Collapsed
    Private _fileName As String
    Private _details As String
    Private _comment As String
    Private _hasFile As Boolean
    Private _image As ImageSource
    Private _text As String
    Private _message As String
    Private _submissionId As Integer

    Public Sub New(submissionFileService As ISubmissionFileService,
                   filePreviewService As IFilePreviewService,
                   ensureInstructorOwnsClass As Action,
                   showToast As Action(Of String),
                   setStatusMessage As Action(Of String))
        If submissionFileService Is Nothing Then Throw New ArgumentNullException(NameOf(submissionFileService))
        If filePreviewService Is Nothing Then Throw New ArgumentNullException(NameOf(filePreviewService))
        If ensureInstructorOwnsClass Is Nothing Then Throw New ArgumentNullException(NameOf(ensureInstructorOwnsClass))
        If showToast Is Nothing Then Throw New ArgumentNullException(NameOf(showToast))
        If setStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(setStatusMessage))

        _submissionFileService = submissionFileService
        _filePreviewService = filePreviewService
        _ensureInstructorOwnsClass = ensureInstructorOwnsClass
        _showToast = showToast
        _setStatusMessage = setStatusMessage
        DownloadPreviewSubmissionFileCommand = New RelayCommand(
            Sub(parameter) DownloadPreview(_courseId),
            Function(parameter) _submissionId > 0 AndAlso SubmissionPreviewHasFile)
        CloseSubmissionPreviewCommand = New RelayCommand(Sub(parameter) ClosePreview())
    End Sub

    Private _courseId As Integer

    Public ReadOnly Property DownloadPreviewSubmissionFileCommand As RelayCommand
    Public ReadOnly Property CloseSubmissionPreviewCommand As RelayCommand

    Public Property SubmissionPreviewVisibility As Visibility
        Get
            Return _visibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_visibility, value)
        End Set
    End Property

    Public Property SubmissionPreviewFileName As String
        Get
            Return _fileName
        End Get
        Private Set(value As String)
            SetProperty(_fileName, value)
        End Set
    End Property

    Public Property SubmissionPreviewDetails As String
        Get
            Return _details
        End Get
        Private Set(value As String)
            SetProperty(_details, value)
        End Set
    End Property

    Public Property SubmissionPreviewComment As String
        Get
            Return _comment
        End Get
        Private Set(value As String)
            If SetProperty(_comment, value) Then OnPropertyChanged(NameOf(SubmissionPreviewCommentVisibility))
        End Set
    End Property

    Public Property SubmissionPreviewHasFile As Boolean
        Get
            Return _hasFile
        End Get
        Private Set(value As Boolean)
            SetProperty(_hasFile, value)
        End Set
    End Property

    Public Property SubmissionPreviewImage As ImageSource
        Get
            Return _image
        End Get
        Private Set(value As ImageSource)
            If SetProperty(_image, value) Then OnPropertyChanged(NameOf(SubmissionPreviewImageVisibility))
        End Set
    End Property

    Public Property SubmissionPreviewText As String
        Get
            Return _text
        End Get
        Private Set(value As String)
            If SetProperty(_text, value) Then OnPropertyChanged(NameOf(SubmissionPreviewTextVisibility))
        End Set
    End Property

    Public Property SubmissionPreviewMessage As String
        Get
            Return _message
        End Get
        Private Set(value As String)
            If SetProperty(_message, value) Then OnPropertyChanged(NameOf(SubmissionPreviewMessageVisibility))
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

    Public Sub SetDetails(row As DataRowView)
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
    End Sub

    Public Sub Show(courseId As Integer, submissionId As Integer)
        Try
            _ensureInstructorOwnsClass()
            If submissionId <= 0 Then Throw New ArgumentException("Select a submission first.")

            Dim submissionFile = _submissionFileService.LoadForInstructor(courseId, submissionId)
            _courseId = courseId
            _submissionId = submissionId
            SubmissionPreviewFileName = submissionFile.FileName
            SubmissionPreviewImage = Nothing
            SubmissionPreviewText = String.Empty
            SubmissionPreviewMessage = String.Empty
            SubmissionPreviewHasFile = submissionFile.Data IsNot Nothing AndAlso submissionFile.Data.Length > 0
            DownloadPreviewSubmissionFileCommand.NotifyCanExecuteChanged()

            If Not SubmissionPreviewHasFile Then
                SubmissionPreviewFileName = If(submissionFile.FileName.Equals("submission", StringComparison.OrdinalIgnoreCase),
                                               "No file uploaded",
                                               submissionFile.FileName)
                SubmissionPreviewMessage = "The student comment is shown below. The submitted file is not available in storage."
                SubmissionPreviewVisibility = Visibility.Visible
                _setStatusMessage(String.Empty)
                Return
            End If

            Dim preview = _filePreviewService.PreviewSubmissionFile(submissionFile)
            If preview.RequiresExternalApp Then _submissionFileService.OpenInDefaultApplication(submissionFile)
            SubmissionPreviewImage = preview.Image
            SubmissionPreviewText = preview.Text
            SubmissionPreviewMessage = preview.Message
            SubmissionPreviewVisibility = Visibility.Visible
            _setStatusMessage(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub Download(courseId As Integer, submissionId As Integer)
        Try
            _ensureInstructorOwnsClass()
            If submissionId <= 0 Then Throw New ArgumentException("Select a submission first.")

            Dim submissionFile = _submissionFileService.LoadForInstructor(courseId, submissionId)
            Dim dialog As New SaveFileDialog With {
                .Title = "Download student submission",
                .FileName = submissionFile.FileName,
                .Filter = "All files (*.*)|*.*",
                .AddExtension = True
            }

            If dialog.ShowDialog() = True Then
                _submissionFileService.SaveTo(submissionFile, dialog.FileName)
                _showToast("Submission downloaded successfully.")
            End If
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub DownloadPreview(courseId As Integer)
        Download(courseId, _submissionId)
    End Sub

    Public Sub ClosePreview()
        SubmissionPreviewVisibility = Visibility.Collapsed
        _submissionId = 0
        SubmissionPreviewHasFile = False
        DownloadPreviewSubmissionFileCommand.NotifyCanExecuteChanged()
        SubmissionPreviewDetails = String.Empty
        SubmissionPreviewComment = String.Empty
        SubmissionPreviewImage = Nothing
        SubmissionPreviewText = String.Empty
        SubmissionPreviewMessage = String.Empty
    End Sub
End Class
