Imports System.Data
Imports System.IO

Public Class ClassDetailsActivityViewModel
    Inherits ViewModelBase

    Private _activities As DataTable
    Private _submissions As DataTable
    Private _isStudent As Boolean
    Private _selectedActivityId As Integer?
    Private _isResubmitting As Boolean

    Public Property SelectedActivityId As Integer?
        Get
            Return _selectedActivityId
        End Get
        Set(value As Integer?)
            If SetProperty(_selectedActivityId, value) Then
                _isResubmitting = False
                NotifySelectionProperties()
            End If
        End Set
    End Property

    Public Function SelectActivity(value As Integer?, onSelectionChanged As Action) As Boolean
        If SelectedActivityId = value Then Return False
        SelectedActivityId = value
        If onSelectionChanged IsNot Nothing Then onSelectionChanged()
        Return True
    End Function

    Public Function IsStudentContext() As Boolean
        Return _isStudent
    End Function

    Public Sub UpdateContext(activities As DataTable, submissions As DataTable, isStudent As Boolean)
        _activities = activities
        _submissions = submissions
        _isStudent = isStudent
        _isResubmitting = False
        NotifySelectionProperties()
    End Sub

    Public Sub BeginResubmission()
        If Not _isStudent OrElse Not StudentSubmissionIsComplete(SelectedStudentSubmissionRow()) Then Return
        _isResubmitting = True
        NotifySelectionProperties()
    End Sub

    Public Sub ResetResubmission()
        If Not _isResubmitting Then Return
        _isResubmitting = False
        NotifySelectionProperties()
    End Sub

    Public Function GetSelectedStudentSubmissionRow() As DataRow
        Return SelectedStudentSubmissionRow()
    End Function

    Public ReadOnly Property SelectedActivityAttachmentPath As String
        Get
            If Not SelectedActivityId.HasValue OrElse _activities Is Nothing Then Return String.Empty
            For Each row As DataRow In _activities.Rows
                If Not row.IsNull("ID") AndAlso Convert.ToInt32(row("ID")) = SelectedActivityId.Value Then
                    Return If(row.IsNull("AttachmentPath"), String.Empty, Convert.ToString(row("AttachmentPath")))
                End If
            Next
            Return String.Empty
        End Get
    End Property

    Public ReadOnly Property SelectedActivityAttachmentName As String
        Get
            Dim path = SelectedActivityAttachmentPath
            Return If(String.IsNullOrWhiteSpace(path), "No attachment provided", IO.Path.GetFileName(path))
        End Get
    End Property

    Public ReadOnly Property SelectedActivityNeedsSubmission As Boolean
        Get
            Return _isStudent AndAlso SelectedActivityId.HasValue AndAlso
                   Not StudentSubmissionIsComplete(SelectedStudentSubmissionRow())
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionStatus As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If Not StudentSubmissionIsComplete(submission) Then
                If Not SelectedActivityNeedsSubmission Then Return "Select an assignment"
                Dim dueDate As DateTime
                If DateTime.TryParse(SelectedActivityValue("Due Date"), dueDate) AndAlso dueDate < DateTime.Now Then
                    Return "Missed — not submitted"
                End If
                Return "Not submitted"
            End If

            If Not submission.IsNull("Status") AndAlso
               Convert.ToString(submission("Status")).Equals("graded", StringComparison.OrdinalIgnoreCase) Then
                Return "Graded"
            End If
            Return "Submitted — awaiting grade"
        End Get
    End Property

    Public ReadOnly Property SelectedActivityGrade As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse submission.IsNull("Status") OrElse
               Not Convert.ToString(submission("Status")).Equals("graded", StringComparison.OrdinalIgnoreCase) Then
                Return "Not graded"
            End If
            Return Convert.ToString(submission("Grade"))
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmittedAt As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse submission.IsNull("Submitted At") Then Return String.Empty
            Return Convert.ToDateTime(submission("Submitted At")).ToString("MMM d, yyyy h:mm tt")
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFilePath As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse submission.IsNull("File Path") Then Return String.Empty
            Return Convert.ToString(submission("File Path"))
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFileName As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing Then Return "No file attached"
            If Not submission.IsNull("FileName") AndAlso
               Not String.IsNullOrWhiteSpace(Convert.ToString(submission("FileName"))) Then
                Return Path.GetFileName(Convert.ToString(submission("FileName")))
            End If
            Dim filePath = SelectedActivitySubmissionFilePath
            Return If(String.IsNullOrWhiteSpace(filePath), "No file attached", Path.GetFileName(filePath))
        End Get
    End Property

    Public ReadOnly Property SelectedActivityHasSubmittedFile As Boolean
        Get
            Return StudentSubmissionIsComplete(SelectedStudentSubmissionRow()) AndAlso
                   Not String.Equals(SelectedActivitySubmissionFileName, "No file attached", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionContent As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse submission.IsNull("Content") Then Return String.Empty
            Return Convert.ToString(submission("Content"))
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionRemarks As String
        Get
            Dim submission = SelectedStudentSubmissionRow()
            If submission Is Nothing OrElse Not submission.Table.Columns.Contains("Remarks") OrElse submission.IsNull("Remarks") Then
                Return String.Empty
            End If
            Return Convert.ToString(submission("Remarks"))
        End Get
    End Property

    Public ReadOnly Property SelectedActivityInstructorRemarksVisibility As Visibility
        Get
            Return If(String.IsNullOrWhiteSpace(SelectedActivitySubmissionRemarks), Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionVisibility As Visibility
        Get
            Return If(StudentSubmissionIsComplete(SelectedStudentSubmissionRow()) AndAlso Not _isResubmitting,
                      Visibility.Visible,
                      Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SelectedActivitySubmissionFormVisibility As Visibility
        Get
            Dim hasSubmission = StudentSubmissionIsComplete(SelectedStudentSubmissionRow())
            Return If(_isStudent AndAlso SelectedActivityId.HasValue AndAlso (Not hasSubmission OrElse _isResubmitting),
                      Visibility.Visible,
                      Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SelectedActivityResubmitVisibility As Visibility
        Get
            Return If(_isStudent AndAlso StudentSubmissionIsComplete(SelectedStudentSubmissionRow()) AndAlso Not _isResubmitting,
                      Visibility.Visible,
                      Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property SelectedActivityTitle As String
        Get
            Return SelectedActivityValue("Title")
        End Get
    End Property

    Public ReadOnly Property SelectedActivityDescription As String
        Get
            Return SelectedActivityValue("Description")
        End Get
    End Property

    Public ReadOnly Property SelectedActivityDueDate As String
        Get
            Dim value = SelectedActivityValue("Due Date")
            Dim dueDate As DateTime
            If Not DateTime.TryParse(value, dueDate) Then Return "No due date"
            Return dueDate.ToString("MMM d, yyyy h:mm tt")
        End Get
    End Property

    Private Function SelectedStudentSubmissionRow() As DataRow
        If Not _isStudent OrElse Not SelectedActivityId.HasValue OrElse _submissions Is Nothing Then Return Nothing
        For Each row As DataRow In _submissions.Rows
            If Not row.IsNull("ActivityId") AndAlso Convert.ToInt32(row("ActivityId")) = SelectedActivityId.Value Then
                Return row
            End If
        Next
        Return Nothing
    End Function

    Private Shared Function StudentSubmissionIsComplete(submission As DataRow) As Boolean
        If submission Is Nothing Then Return False
        If Not submission.IsNull("Submitted At") Then Return True
        If submission.IsNull("Status") Then Return False
        Dim status = Convert.ToString(submission("Status"))
        Return status.Equals("submitted", StringComparison.OrdinalIgnoreCase) OrElse
               status.Equals("graded", StringComparison.OrdinalIgnoreCase) OrElse
               status.Equals("late", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Function SelectedActivityValue(columnName As String) As String
        If Not SelectedActivityId.HasValue OrElse _activities Is Nothing Then Return String.Empty
        For Each row As DataRow In _activities.Rows
            If Not row.IsNull("ID") AndAlso Convert.ToInt32(row("ID")) = SelectedActivityId.Value Then
                Return If(row.IsNull(columnName), String.Empty, Convert.ToString(row(columnName)))
            End If
        Next
        Return String.Empty
    End Function

    Private Sub NotifySelectionProperties()
        OnPropertyChanged(NameOf(SelectedActivityAttachmentPath))
        OnPropertyChanged(NameOf(SelectedActivityAttachmentName))
        OnPropertyChanged(NameOf(SelectedActivityNeedsSubmission))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionStatus))
        OnPropertyChanged(NameOf(SelectedActivityGrade))
        OnPropertyChanged(NameOf(SelectedActivitySubmittedAt))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionFilePath))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionFileName))
        OnPropertyChanged(NameOf(SelectedActivityHasSubmittedFile))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionContent))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionRemarks))
        OnPropertyChanged(NameOf(SelectedActivityInstructorRemarksVisibility))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionVisibility))
        OnPropertyChanged(NameOf(SelectedActivitySubmissionFormVisibility))
        OnPropertyChanged(NameOf(SelectedActivityResubmitVisibility))
        OnPropertyChanged(NameOf(SelectedActivityTitle))
        OnPropertyChanged(NameOf(SelectedActivityDescription))
        OnPropertyChanged(NameOf(SelectedActivityDueDate))
    End Sub
End Class
