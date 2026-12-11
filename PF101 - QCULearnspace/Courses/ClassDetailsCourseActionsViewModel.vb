Imports System.Data
Imports System.IO
Imports System.Windows
Imports System.Windows.Media
Imports Microsoft.Win32

Public Class ClassDetailsCourseActionsViewModel
    Inherits ViewModelBase

    Private ReadOnly _courseId As Integer
    Private ReadOnly _session As SessionService
    Private ReadOnly _repository As IClassDetailsRepository
    Private ReadOnly _filePreviewService As IFilePreviewService
    Private ReadOnly _editor As ClassDetailsEditorViewModel
    Private ReadOnly _getSelectedInstructorId As Func(Of Integer?)
    Private ReadOnly _getInviteCode As Func(Of String)
    Private ReadOnly _ensureInstructorOwnsClass As Action
    Private ReadOnly _reloadClass As Action
    Private ReadOnly _showPopup As Action(Of String)
    Private ReadOnly _showToast As Action(Of String)
    Private ReadOnly _setStatusMessage As Action(Of String)
    Private ReadOnly _setCourseIcon As Action(Of ImageSource)

    Public Sub New(courseId As Integer,
                   session As SessionService,
                   repository As IClassDetailsRepository,
                   filePreviewService As IFilePreviewService,
                   editor As ClassDetailsEditorViewModel,
                   getSelectedInstructorId As Func(Of Integer?),
                   getInviteCode As Func(Of String),
                   ensureInstructorOwnsClass As Action,
                   reloadClass As Action,
                   showPopup As Action(Of String),
                   showToast As Action(Of String),
                   setStatusMessage As Action(Of String),
                   setCourseIcon As Action(Of ImageSource))
        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If repository Is Nothing Then Throw New ArgumentNullException(NameOf(repository))
        If filePreviewService Is Nothing Then Throw New ArgumentNullException(NameOf(filePreviewService))
        If editor Is Nothing Then Throw New ArgumentNullException(NameOf(editor))
        If getSelectedInstructorId Is Nothing Then Throw New ArgumentNullException(NameOf(getSelectedInstructorId))
        If getInviteCode Is Nothing Then Throw New ArgumentNullException(NameOf(getInviteCode))
        If ensureInstructorOwnsClass Is Nothing Then Throw New ArgumentNullException(NameOf(ensureInstructorOwnsClass))
        If reloadClass Is Nothing Then Throw New ArgumentNullException(NameOf(reloadClass))
        If showPopup Is Nothing Then Throw New ArgumentNullException(NameOf(showPopup))
        If showToast Is Nothing Then Throw New ArgumentNullException(NameOf(showToast))
        If setStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(setStatusMessage))
        If setCourseIcon Is Nothing Then Throw New ArgumentNullException(NameOf(setCourseIcon))

        _courseId = courseId
        _session = session
        _repository = repository
        _filePreviewService = filePreviewService
        _editor = editor
        _getSelectedInstructorId = getSelectedInstructorId
        _getInviteCode = getInviteCode
        _ensureInstructorOwnsClass = ensureInstructorOwnsClass
        _reloadClass = reloadClass
        _showPopup = showPopup
        _showToast = showToast
        _setStatusMessage = setStatusMessage
        _setCourseIcon = setCourseIcon
    End Sub

    Public Sub UploadMaterial()
        Try
            _ensureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(_editor.MaterialTitle) OrElse
               _editor.MaterialFileData Is Nothing OrElse
               String.IsNullOrWhiteSpace(_editor.MaterialFileName) Then
                Throw New ArgumentException("Enter a title and select a material file.")
            End If

            Dim instructorId = _getSelectedInstructorId()
            If Not instructorId.HasValue Then Throw New ArgumentException("Select an instructor.")
            If String.IsNullOrWhiteSpace(_editor.MaterialDescription) Then Throw New ArgumentException("Enter a material description.")

            _repository.AddMaterial(
                _courseId,
                instructorId.Value,
                _editor.MaterialTitle.Trim(),
                If(_editor.MaterialDescription, String.Empty).Trim(),
                _editor.MaterialFileName,
                _editor.MaterialFileData)

            _showToast("Learning material added to this class.")
            _editor.MaterialTitle = String.Empty
            _editor.MaterialDescription = String.Empty
            _editor.ClearMaterialFile()
            _reloadClass()
            _showPopup(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub PostAnnouncement()
        Try
            _ensureInstructorOwnsClass()

            If String.IsNullOrWhiteSpace(_editor.AnnouncementTitle) OrElse
               String.IsNullOrWhiteSpace(_editor.AnnouncementContent) Then
                Throw New ArgumentException("Enter an announcement title and message.")
            End If

            _repository.PostAnnouncement(
                _courseId,
                _session.CurrentUser.UserId,
                _editor.AnnouncementTitle.Trim(),
                _editor.AnnouncementContent.Trim())

            _showToast("Announcement posted to this class.")
            _editor.AnnouncementTitle = String.Empty
            _editor.AnnouncementContent = String.Empty
            _reloadClass()
            _showPopup(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub CreateActivity()
        Try
            _ensureInstructorOwnsClass()

            Dim dueDate As DateTime
            Dim maxScore As Decimal
            If String.IsNullOrWhiteSpace(_editor.ActivityTitle) Then
                Throw New ArgumentException("Enter an assignment title.")
            End If

            If Not _editor.ActivitySelectedDate.HasValue OrElse _editor.ActivitySelectedDate.Value.Date < DateTime.Today Then
                Throw New ArgumentException("Choose a due date that is today or later.")
            End If

            Dim hour As Integer
            Dim minute As Integer
            If Not Integer.TryParse(_editor.ActivityDueHour, hour) OrElse hour < 1 OrElse hour > 12 OrElse
               Not Integer.TryParse(_editor.ActivityDueMinute, minute) OrElse minute < 0 OrElse minute > 59 OrElse
               (_editor.ActivityDuePeriod <> "AM" AndAlso _editor.ActivityDuePeriod <> "PM") Then
                Throw New ArgumentException("Enter a valid due time.")
            End If
            If _editor.ActivityDuePeriod = "AM" Then
                If hour = 12 Then hour = 0
            ElseIf hour < 12 Then
                hour += 12
            End If
            dueDate = _editor.ActivitySelectedDate.Value.Date.AddHours(hour).AddMinutes(minute)

            If Not Decimal.TryParse(If(_editor.ActivityMaxScore, String.Empty).Trim(), maxScore) OrElse maxScore <= 0 OrElse maxScore > 100 Then
                Throw New ArgumentException("Maximum score must be between 1 and 100 percent.")
            End If
            If String.IsNullOrWhiteSpace(_editor.ActivityDescription) Then Throw New ArgumentException("Enter an assignment description.")

            _repository.CreateActivity(
                _courseId,
                _session.CurrentUser.UserId,
                _editor.ActivityTitle.Trim(),
                If(_editor.ActivityDescription, String.Empty).Trim(),
                If(String.IsNullOrWhiteSpace(_editor.ActivityType), "assignment", _editor.ActivityType.Trim()),
                dueDate,
                maxScore,
                _editor.ActivityAttachmentName,
                _editor.ActivityAttachmentData)

            _showToast("Assignment added to this class.")
            _editor.ActivityTitle = String.Empty
            _editor.ActivityDescription = String.Empty
            _editor.ActivitySelectedDate = DateTime.Today
            _editor.ActivityDueHour = "11"
            _editor.ActivityDueMinute = "59"
            _editor.ActivityDuePeriod = "PM"
            _editor.ActivityMaxScore = "100"
            _editor.ClearActivityAttachment()
            _reloadClass()
            _showPopup(String.Empty)
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub ArchiveCourseRecord(row As DataRowView)
        Try
            _ensureInstructorOwnsClass()
            If row Is Nothing OrElse row.Row.IsNull("RecordId") Then Throw New ArgumentException("Select a record first.")

            Dim recordId = Convert.ToInt32(row("RecordId"))
            Dim recordType = Convert.ToString(row("RecordType"))
            Dim currentState = Convert.ToInt32(row("IsActive"))
            Dim newState = If(currentState = 1, 0, 1)
            _repository.ArchiveCourseRecord(_courseId, recordId, recordType, currentState = 1)
            _showToast(If(newState = 1, "Record restored.", "Record archived."))
            _reloadClass()
        Catch ex As Exception
            _setStatusMessage(ex.Message)
        End Try
    End Sub

    Public Sub CopyInviteCode()
        Try
            _ensureInstructorOwnsClass()
            Dim inviteCode = _getInviteCode()
            If String.IsNullOrWhiteSpace(inviteCode) Then
                _setStatusMessage("No invite code is available to copy.")
                Return
            End If

            Clipboard.SetText(inviteCode)
            _showToast("Invite code copied.")
        Catch ex As Exception
            _setStatusMessage("Unable to copy the invite code: " & ex.Message)
        End Try
    End Sub

    Public Sub ChangeCourseIcon()
        Try
            _ensureInstructorOwnsClass()
            Dim dialog As New OpenFileDialog With {
                .Title = "Choose a course photo",
                .Filter = "Image files|*.png;*.jpg;*.jpeg;*.jpe;*.bmp"
            }
            If dialog.ShowDialog() <> True Then Return

            Dim imageBytes As Byte() = File.ReadAllBytes(dialog.FileName)
            _repository.UpdateCourseImage(_courseId, _session.CurrentUser.UserId, imageBytes)
            _setCourseIcon(_filePreviewService.CreateImage(imageBytes))
            _showToast("Course photo saved successfully.")
        Catch ex As Exception
            _setStatusMessage("Unable to change the course photo: " & ex.Message)
        End Try
    End Sub
End Class
