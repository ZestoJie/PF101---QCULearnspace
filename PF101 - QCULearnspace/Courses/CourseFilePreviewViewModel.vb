Imports System.IO
Imports System.Data
Imports System.Windows
Imports System.Windows.Media
Imports Microsoft.Win32

Public Class CourseFilePreviewViewModel
    Inherits ViewModelBase

    Private ReadOnly _filePreviewService As IFilePreviewService
    Private ReadOnly _showToast As Action(Of String)
    Private ReadOnly _setStatusMessage As Action(Of String)
    Private _previewPath As String
    Private _visibility As Visibility = Visibility.Collapsed
    Private _fileName As String
    Private _image As ImageSource
    Private _text As String
    Private _message As String

    Public Sub New(filePreviewService As IFilePreviewService,
                   showToast As Action(Of String),
                   setStatusMessage As Action(Of String))
        If filePreviewService Is Nothing Then Throw New ArgumentNullException(NameOf(filePreviewService))
        If showToast Is Nothing Then Throw New ArgumentNullException(NameOf(showToast))
        If setStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(setStatusMessage))

        _filePreviewService = filePreviewService
        _showToast = showToast
        _setStatusMessage = setStatusMessage
        CloseCourseFilePreviewCommand = New RelayCommand(Sub(parameter) ClosePreview())
        DownloadCoursePreviewFileCommand = New RelayCommand(
            Sub(parameter) DownloadPreview(),
            Function(parameter) Not String.IsNullOrWhiteSpace(_previewPath) AndAlso IO.File.Exists(_previewPath))
    End Sub

    Public Sub PreviewRecord(row As DataRowView)
        Try
            If row Is Nothing Then Throw New ArgumentException("Select a file to preview.")
            Dim pathColumn = If(Convert.ToString(row("RecordType")) = "material", "FilePath", "AttachmentPath")
            Preview(If(row.Row.IsNull(pathColumn), String.Empty, Convert.ToString(row(pathColumn))))
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub OpenFile(path As String)
        Try
            If String.IsNullOrWhiteSpace(path) Then
                Throw New ArgumentException("No attachment is available for this assignment.")
            End If

            Dim fullPath = IO.Path.GetFullPath(path.Trim())
            If Not File.Exists(fullPath) Then
                Throw New FileNotFoundException("The assignment attachment could not be found on this device.", fullPath)
            End If

            Global.System.Diagnostics.Process.Start(
                New Global.System.Diagnostics.ProcessStartInfo(fullPath) With {.UseShellExecute = True})
            _setStatusMessage(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public ReadOnly Property CloseCourseFilePreviewCommand As RelayCommand
    Public ReadOnly Property DownloadCoursePreviewFileCommand As RelayCommand

    Public Property CourseFilePreviewVisibility As Visibility
        Get
            Return _visibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_visibility, value)
        End Set
    End Property

    Public Property CourseFilePreviewFileName As String
        Get
            Return _fileName
        End Get
        Private Set(value As String)
            SetProperty(_fileName, value)
        End Set
    End Property

    Public Property CourseFilePreviewImage As ImageSource
        Get
            Return _image
        End Get
        Private Set(value As ImageSource)
            If SetProperty(_image, value) Then OnPropertyChanged(NameOf(CourseFilePreviewImageVisibility))
        End Set
    End Property

    Public Property CourseFilePreviewText As String
        Get
            Return _text
        End Get
        Private Set(value As String)
            If SetProperty(_text, value) Then OnPropertyChanged(NameOf(CourseFilePreviewTextVisibility))
        End Set
    End Property

    Public Property CourseFilePreviewMessage As String
        Get
            Return _message
        End Get
        Private Set(value As String)
            If SetProperty(_message, value) Then OnPropertyChanged(NameOf(CourseFilePreviewMessageVisibility))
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

    Public Sub Preview(path As String)
        Try
            _previewPath = path
            DownloadCoursePreviewFileCommand.NotifyCanExecuteChanged()
            Dim preview = _filePreviewService.PreviewCourseFile(path)
            CourseFilePreviewFileName = preview.FileName
            CourseFilePreviewImage = preview.Image
            CourseFilePreviewText = preview.Text
            CourseFilePreviewMessage = preview.Message
            CourseFilePreviewVisibility = Visibility.Visible
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub Download(path As String)
        Try
            If String.IsNullOrWhiteSpace(path) OrElse Not File.Exists(path) Then
                Throw New FileNotFoundException("The file could not be found on this device.", path)
            End If

            Dim dialog As New SaveFileDialog With {
                .Title = "Download class file",
                .FileName = IO.Path.GetFileName(path),
                .Filter = "All files (*.*)|*.*",
                .AddExtension = True
            }
            If dialog.ShowDialog() = True Then
                File.Copy(path, dialog.FileName, True)
                _showToast("File downloaded successfully.")
            End If
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub DownloadRecord(row As DataRowView)
        Try
            If row Is Nothing Then Throw New ArgumentException("Select a file to download.")
            Dim pathColumn = If(Convert.ToString(row("RecordType")) = "material", "FilePath", "AttachmentPath")
            Download(If(row.Row.IsNull(pathColumn), String.Empty, Convert.ToString(row(pathColumn))))
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub DownloadPreview()
        Download(_previewPath)
    End Sub

    Public Sub ClosePreview()
        CourseFilePreviewVisibility = Visibility.Collapsed
        CourseFilePreviewImage = Nothing
        CourseFilePreviewText = String.Empty
        CourseFilePreviewMessage = String.Empty
        _previewPath = String.Empty
        DownloadCoursePreviewFileCommand.NotifyCanExecuteChanged()
    End Sub
End Class
