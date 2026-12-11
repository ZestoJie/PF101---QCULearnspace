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
    Private _previewFileName As String
    Private _previewBytes As Byte()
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
            Function(parameter) _previewBytes IsNot Nothing AndAlso _previewBytes.Length > 0)
    End Sub

    Public Sub PreviewRecord(row As DataRowView)
        Try
            If row Is Nothing Then Throw New ArgumentException("Select a file to preview.")
            Dim isMaterial = String.Equals(Convert.ToString(row("RecordType")), "material", StringComparison.OrdinalIgnoreCase)
            Dim fileName = Convert.ToString(row(If(isMaterial, "FileName", "AttachmentName")))
            Dim fileBytes = GetRowBytes(row, If(isMaterial, "FileData", "AttachmentData"))
            If fileBytes IsNot Nothing AndAlso fileBytes.Length > 0 Then
                Preview(fileName, fileBytes)
                Return
            End If

            Throw New InvalidOperationException("The file content is not available.")
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub OpenFile(fileName As String, fileBytes As Byte())
        Try
            If fileBytes Is Nothing OrElse fileBytes.Length = 0 Then
                Throw New InvalidOperationException("The attachment content is not available.")
            End If

            Dim extension = IO.Path.GetExtension(IO.Path.GetFileName(fileName))
            Dim folder = IO.Path.Combine(IO.Path.GetTempPath(), "QCULearnspace", "ClassFiles")
            IO.Directory.CreateDirectory(folder)
            Dim tempPath = IO.Path.Combine(folder, Guid.NewGuid().ToString("N") & extension)
            IO.File.WriteAllBytes(tempPath, fileBytes)
            Global.System.Diagnostics.Process.Start(
                New Global.System.Diagnostics.ProcessStartInfo(tempPath) With {.UseShellExecute = True})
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

    Public Sub Preview(fileName As String, fileBytes As Byte())
        Try
            _previewFileName = IO.Path.GetFileName(fileName)
            _previewBytes = fileBytes
            DownloadCoursePreviewFileCommand.NotifyCanExecuteChanged()
            Dim preview = _filePreviewService.PreviewCourseFile(_previewFileName, fileBytes)
            CourseFilePreviewFileName = preview.FileName
            CourseFilePreviewImage = preview.Image
            CourseFilePreviewText = preview.Text
            CourseFilePreviewMessage = preview.Message
            CourseFilePreviewVisibility = Visibility.Visible
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub Download(fileName As String, fileBytes As Byte())
        Try
            If fileBytes Is Nothing OrElse fileBytes.Length = 0 Then
                Throw New InvalidOperationException("The file content is not available.")
            End If

            Dim dialog As New SaveFileDialog With {
                .Title = "Download class file",
                .FileName = IO.Path.GetFileName(fileName),
                .Filter = "All files (*.*)|*.*",
                .AddExtension = True
            }
            If dialog.ShowDialog() = True Then
                File.WriteAllBytes(dialog.FileName, fileBytes)
                _showToast("File downloaded successfully.")
            End If
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub DownloadRecord(row As DataRowView)
        Try
            If row Is Nothing Then Throw New ArgumentException("Select a file to download.")
            Dim isMaterial = String.Equals(Convert.ToString(row("RecordType")), "material", StringComparison.OrdinalIgnoreCase)
            Dim fileName = Convert.ToString(row(If(isMaterial, "FileName", "AttachmentName")))
            Dim fileBytes = GetRowBytes(row, If(isMaterial, "FileData", "AttachmentData"))
            If fileBytes IsNot Nothing AndAlso fileBytes.Length > 0 Then
                Download(fileName, fileBytes)
                Return
            End If

            Throw New InvalidOperationException("The file content is not available.")
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub DownloadPreview()
        Download(_previewFileName, _previewBytes)
    End Sub

    Public Sub ClosePreview()
        CourseFilePreviewVisibility = Visibility.Collapsed
        CourseFilePreviewImage = Nothing
        CourseFilePreviewText = String.Empty
        CourseFilePreviewMessage = String.Empty
        _previewFileName = String.Empty
        _previewBytes = Nothing
        DownloadCoursePreviewFileCommand.NotifyCanExecuteChanged()
    End Sub

    Private Shared Function GetRowBytes(row As DataRowView, columnName As String) As Byte()
        If Not row.Row.Table.Columns.Contains(columnName) OrElse row.Row.IsNull(columnName) Then Return Nothing
        Return DirectCast(row(columnName), Byte())
    End Function
End Class
