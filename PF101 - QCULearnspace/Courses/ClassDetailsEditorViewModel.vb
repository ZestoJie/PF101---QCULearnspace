Imports System.IO
Imports System.Linq

Public Class ClassDetailsEditorViewModel
    Inherits ViewModelBase

    Private _materialTitle As String
    Private _materialDescription As String
    Private _materialFileName As String
    Private _materialFileData As Byte()
    Private _announcementTitle As String
    Private _announcementContent As String
    Private _activityTitle As String
    Private _activityDescription As String
    Private _activityType As String
    Private _activityDueDate As String
    Private _activitySelectedDate As DateTime? = DateTime.Today
    Private _activityDueHour As String = "11"
    Private _activityDueMinute As String = "59"
    Private _activityDuePeriod As String = "PM"
    Private _activityMaxScore As String = "100"
    Private _activityAttachmentName As String
    Private _activityAttachmentData As Byte()
    Private _submissionTitle As String
    Private _submissionClass As String
    Private _submissionFileName As String
    Private _submissionFileData As Byte()
    Private _submissionContent As String
    Private _gradeScore As String
    Private _submissionRemarks As String

    Public Property MaterialTitle As String
        Get
            Return _materialTitle
        End Get
        Set(value As String)
            SetProperty(_materialTitle, value)
        End Set
    End Property

    Public Property MaterialDescription As String
        Get
            Return _materialDescription
        End Get
        Set(value As String)
            SetProperty(_materialDescription, value)
        End Set
    End Property

    Public ReadOnly Property MaterialFileName As String
        Get
            Return If(_materialFileName, String.Empty)
        End Get
    End Property

    Public ReadOnly Property MaterialFileData As Byte()
        Get
            Return _materialFileData
        End Get
    End Property

    Public Sub SelectMaterialFile(path As String)
        _materialFileData = File.ReadAllBytes(path)
        _materialFileName = IO.Path.GetFileName(path)
        OnPropertyChanged(NameOf(MaterialFileName))
    End Sub

    Public Sub ClearMaterialFile()
        _materialFileData = Nothing
        _materialFileName = String.Empty
        OnPropertyChanged(NameOf(MaterialFileName))
    End Sub

    Public Property AnnouncementTitle As String
        Get
            Return _announcementTitle
        End Get
        Set(value As String)
            SetProperty(_announcementTitle, value)
        End Set
    End Property

    Public Property AnnouncementContent As String
        Get
            Return _announcementContent
        End Get
        Set(value As String)
            SetProperty(_announcementContent, value)
        End Set
    End Property

    Public Property ActivityTitle As String
        Get
            Return _activityTitle
        End Get
        Set(value As String)
            SetProperty(_activityTitle, value)
        End Set
    End Property

    Public Property ActivityDescription As String
        Get
            Return _activityDescription
        End Get
        Set(value As String)
            SetProperty(_activityDescription, value)
        End Set
    End Property

    Public Property ActivityType As String
        Get
            Return _activityType
        End Get
        Set(value As String)
            SetProperty(_activityType, value)
        End Set
    End Property

    Public Property ActivityDueDate As String
        Get
            Return _activityDueDate
        End Get
        Set(value As String)
            SetProperty(_activityDueDate, value)
        End Set
    End Property

    Public Property ActivitySelectedDate As DateTime?
        Get
            Return _activitySelectedDate
        End Get
        Set(value As DateTime?)
            SetProperty(_activitySelectedDate, value)
        End Set
    End Property

    Public Property ActivityDueHour As String
        Get
            Return _activityDueHour
        End Get
        Set(value As String)
            SetProperty(_activityDueHour, value)
        End Set
    End Property

    Public Property ActivityDueMinute As String
        Get
            Return _activityDueMinute
        End Get
        Set(value As String)
            SetProperty(_activityDueMinute, value)
        End Set
    End Property

    Public Property ActivityDuePeriod As String
        Get
            Return _activityDuePeriod
        End Get
        Set(value As String)
            SetProperty(_activityDuePeriod, value)
        End Set
    End Property

    Public Property ActivityMaxScore As String
        Get
            Return _activityMaxScore
        End Get
        Set(value As String)
            SetProperty(_activityMaxScore, value)
        End Set
    End Property

    Public ReadOnly Property ActivityAttachmentName As String
        Get
            Return If(_activityAttachmentName, String.Empty)
        End Get
    End Property

    Public ReadOnly Property ActivityAttachmentData As Byte()
        Get
            Return _activityAttachmentData
        End Get
    End Property

    Public Sub SelectActivityAttachment(path As String)
        Dim fileData = File.ReadAllBytes(path)
        If fileData.LongLength > 16 * 1024 * 1024 - 1 Then
            Throw New ArgumentException("Activity attachments must be smaller than 16 MB.")
        End If

        _activityAttachmentData = fileData
        _activityAttachmentName = IO.Path.GetFileName(path)
        OnPropertyChanged(NameOf(ActivityAttachmentName))
    End Sub

    Public Sub ClearActivityAttachment()
        _activityAttachmentData = Nothing
        _activityAttachmentName = String.Empty
        OnPropertyChanged(NameOf(ActivityAttachmentName))
    End Sub

    Public ReadOnly Property ActivityDueHours As IEnumerable(Of String)
        Get
            Return Enumerable.Range(1, 12).Select(Function(hour) hour.ToString("00"))
        End Get
    End Property

    Public ReadOnly Property ActivityDueMinutes As IEnumerable(Of String)
        Get
            Return Enumerable.Range(0, 60).Select(Function(minute) minute.ToString("00"))
        End Get
    End Property

    Public ReadOnly Property ActivityDuePeriods As IEnumerable(Of String)
        Get
            Return {"AM", "PM"}
        End Get
    End Property

    Public ReadOnly Property EarliestActivityDate As DateTime
        Get
            Return DateTime.Today
        End Get
    End Property

    Public Property SubmissionTitle As String
        Get
            Return _submissionTitle
        End Get
        Set(value As String)
            SetProperty(_submissionTitle, value)
        End Set
    End Property

    Public Property SubmissionClass As String
        Get
            Return _submissionClass
        End Get
        Set(value As String)
            SetProperty(_submissionClass, value)
        End Set
    End Property

    Public ReadOnly Property SubmissionFileName As String
        Get
            Return If(_submissionFileName, String.Empty)
        End Get
    End Property

    Public ReadOnly Property SubmissionFileData As Byte()
        Get
            Return _submissionFileData
        End Get
    End Property

    Public Sub SelectSubmissionFile(path As String)
        _submissionFileData = File.ReadAllBytes(path)
        _submissionFileName = IO.Path.GetFileName(path)
        OnPropertyChanged(NameOf(SubmissionFileName))
    End Sub

    Public Sub ClearSubmissionFile()
        _submissionFileData = Nothing
        _submissionFileName = String.Empty
        OnPropertyChanged(NameOf(SubmissionFileName))
    End Sub

    Public Property SubmissionContent As String
        Get
            Return _submissionContent
        End Get
        Set(value As String)
            SetProperty(_submissionContent, value)
        End Set
    End Property

    Public Property GradeScore As String
        Get
            Return _gradeScore
        End Get
        Set(value As String)
            SetProperty(_gradeScore, value)
        End Set
    End Property

    Public Property SubmissionRemarks As String
        Get
            Return _submissionRemarks
        End Get
        Set(value As String)
            SetProperty(_submissionRemarks, value)
        End Set
    End Property
End Class
