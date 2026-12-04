
Imports System.Collections.ObjectModel
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class AssignmentsViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _selectedCategory As String = "Upcoming"
    Private _selectedAssignment As StudentAssignment
    Private _assignmentDetailsVisibility As Visibility = Visibility.Collapsed
    Private ReadOnly _filteredAssignments As ObservableCollection(Of StudentAssignment)

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)

        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation

        Assignments = New ObservableCollection(Of StudentAssignment)()
        _filteredAssignments = New ObservableCollection(Of StudentAssignment)()

        SelectCategoryCommand = New RelayCommand(Sub(parameter) SelectCategory(TryCast(parameter, String)))
        OpenSelectedAssignmentCommand = New RelayCommand(
            Sub(parameter) OpenSelectedAssignment(),
            Function(parameter) SelectedAssignment IsNot Nothing)
        OpenAssignmentDetailsCommand = New RelayCommand(
            Sub(parameter) OpenAssignmentDetails(TryCast(parameter, StudentAssignment)),
            Function(parameter) TypeOf parameter Is StudentAssignment)
        CloseAssignmentDetailsCommand = New RelayCommand(
            Sub(parameter) AssignmentDetailsVisibility = Visibility.Collapsed)

        LoadAssignments()
    End Sub

    Public ReadOnly Property Assignments As ObservableCollection(Of StudentAssignment)
    Public ReadOnly Property SelectCategoryCommand As RelayCommand
    Public ReadOnly Property OpenSelectedAssignmentCommand As RelayCommand
    Public ReadOnly Property OpenAssignmentDetailsCommand As RelayCommand
    Public ReadOnly Property CloseAssignmentDetailsCommand As RelayCommand

    Public Property AssignmentDetailsVisibility As Visibility
        Get
            Return _assignmentDetailsVisibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_assignmentDetailsVisibility, value)
        End Set
    End Property

    Public ReadOnly Property FilteredAssignments As ObservableCollection(Of StudentAssignment)
        Get
            Return _filteredAssignments
        End Get
    End Property

    Public Property SelectedCategory As String
        Get
            Return _selectedCategory
        End Get
        Private Set(value As String)
            If SetProperty(_selectedCategory, value) Then
                SelectedAssignment = Nothing
                RefreshFilteredAssignments()
            End If
        End Set
    End Property

    Public Property SelectedAssignment As StudentAssignment
        Get
            Return _selectedAssignment
        End Get
        Set(value As StudentAssignment)
            If SetProperty(_selectedAssignment, value) Then
                OnPropertyChanged(NameOf(SelectedAssignmentActionLabel))
                OpenSelectedAssignmentCommand.NotifyCanExecuteChanged()
            End If
        End Set
    End Property

    Public ReadOnly Property SelectedAssignmentActionLabel As String
        Get
            If SelectedAssignment Is Nothing Then Return "Select an assignment"

            Return If(SelectedAssignment.Category.Equals("Completed", StringComparison.OrdinalIgnoreCase),
                      "View submission",
                      "Submit assignment")
        End Get
    End Property

    Private Sub SelectCategory(category As String)
        If category = "Upcoming" OrElse
           category = "Past Due" OrElse
           category = "Completed" Then

            AssignmentDetailsVisibility = Visibility.Collapsed
            SelectedCategory = category
        End If
    End Sub

    Private Sub OpenAssignmentDetails(assignment As StudentAssignment)
        If assignment Is Nothing Then Return

        SelectedAssignment = assignment
        AssignmentDetailsVisibility = Visibility.Visible
    End Sub

    Private Sub LoadAssignments()
        Assignments.Clear()

        Dim user = _session.CurrentUser

        If user Is Nothing OrElse
           Not user.Role.Equals("student", StringComparison.OrdinalIgnoreCase) Then

            ErrorMessage = "Sign in as a student to view assignments."
            RefreshFilteredAssignments()
            Return
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()

                Const sql As String =
                    "SELECT a.activity_id, a.course_id, a.title, a.description, " &
                    "a.type, a.due_date, a.max_score, c.course_name, " &
                    "s.status, s.grade, s.file_path, s.file_name, s.content, s.submitted_at, " &
                    "s.is_submitted, c.course_code " &
                    "FROM activities a " &
                    "INNER JOIN courses c ON c.course_id = a.course_id " &
                    "INNER JOIN course_members cm ON cm.course_id = c.course_id " &
                    "AND cm.user_id = @user_id AND cm.role_in_course = 'student' " &
                    "LEFT JOIN submissions s ON s.activity_id = a.activity_id " &
                    "AND s.user_id = @user_id " &
                    "AND s.is_active = 1 " &
                    "WHERE a.is_active = 1 " &
                    "ORDER BY a.due_date, a.title"

                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)

                    Using reader = cmd.ExecuteReader()
                        While reader.Read()

                            Dim submissionStatus =
                                If(reader.IsDBNull(8), String.Empty, reader.GetString(8))

                            Dim isSubmitted =
                                (Not reader.IsDBNull(14) AndAlso Convert.ToBoolean(reader.GetValue(14))) OrElse
                                Not reader.IsDBNull(13) OrElse
                                submissionStatus.Equals("submitted", StringComparison.OrdinalIgnoreCase) OrElse
                                submissionStatus.Equals("graded", StringComparison.OrdinalIgnoreCase) OrElse
                                submissionStatus.Equals("late", StringComparison.OrdinalIgnoreCase)

                            Dim isGraded =
                                (Not reader.IsDBNull(9) AndAlso Not reader.GetValue(9).ToString().Equals("--", StringComparison.Ordinal)) OrElse
                                submissionStatus.Equals("graded", StringComparison.OrdinalIgnoreCase)

                            Dim dueDate As DateTime? =
                                If(reader.IsDBNull(5),
                                   CType(Nothing, DateTime?),
                                   reader.GetDateTime(5))

                            Dim category =
                                If(isSubmitted,
                                   "Completed",
                                    If(dueDate.HasValue AndAlso dueDate.Value < DateTime.Now,
                                       "Past Due",
                                       "Upcoming"))

                            Dim status =
                                If(isGraded,
                                   "Graded",
                                   If(isSubmitted,
                                      "Submitted — awaiting grade",
                                       If(category = "Past Due", "Past Due", "Upcoming")))

                            Dim submittedAtText As String = String.Empty

                            If Not reader.IsDBNull(13) Then
                                submittedAtText =
                                    reader.GetDateTime(13).ToString("MMM d, yyyy h:mm tt")
                            End If

                            Dim gradeText As String = String.Empty
                            If isGraded AndAlso Not reader.IsDBNull(9) Then
                                Dim score = Convert.ToDecimal(reader.GetValue(9))
                                Dim maxScore = If(reader.IsDBNull(6), 100D, Convert.ToDecimal(reader.GetValue(6)))
                                gradeText = If(maxScore > 0D, (score / maxScore * 100D).ToString("0.##") & "%", String.Empty)
                            End If

                            Assignments.Add(New StudentAssignment With {
                                .ActivityId = reader.GetInt32(0),
                                .CourseId = reader.GetInt32(1),
                                .Title = reader.GetString(2),
                                .Description = If(reader.IsDBNull(3), String.Empty, reader.GetString(3)),
                                .ActivityType = If(reader.IsDBNull(4), String.Empty, reader.GetString(4)),
                                .DueDate = dueDate,
                                .DueDateText = If(dueDate.HasValue,
                                                  dueDate.Value.ToString("MMM d, yyyy h:mm tt"),
                                                  "No due date"),
                                .MaxScore = If(reader.IsDBNull(6), String.Empty, Convert.ToDecimal(reader.GetValue(6)).ToString("0.##") & "%"),
                                .AttachmentPath = String.Empty,
                                .CourseName = reader.GetString(7) & " (" & If(reader.IsDBNull(15), String.Empty, reader.GetString(15)) & ")",
                                .Status = status,
                                .Grade = gradeText,
                                .SubmissionFilePath = If(reader.IsDBNull(10), String.Empty, reader.GetString(10)),
                                .SubmissionFileName = If(reader.IsDBNull(11), String.Empty, IO.Path.GetFileName(reader.GetString(11))),
                                .SubmissionContent = If(reader.IsDBNull(12), String.Empty, reader.GetString(12)),
                                .SubmittedAt = submittedAtText,
                                .Category = category
                            })

                        End While
                    End Using
                End Using
            End Using

            RefreshFilteredAssignments()
            ErrorMessage = String.Empty

        Catch ex As Exception
            ErrorMessage = "Unable to load assignments. " & ex.Message
        End Try
    End Sub

    Private Sub RefreshFilteredAssignments()
        _filteredAssignments.Clear()

        For Each assignment In Assignments
            If assignment.Category = SelectedCategory Then
                _filteredAssignments.Add(assignment)
            End If
        Next
    End Sub

    Private Sub OpenSelectedAssignment()
        If SelectedAssignment Is Nothing Then Return

        _navigation.Navigate(
            New ClassDetailsWindow(
                SelectedAssignment.CourseId,
                SelectedAssignment.ActivityId))
    End Sub

End Class

Public Class StudentAssignment
    Public Property ActivityId As Integer
    Public Property CourseId As Integer
    Public Property Title As String
    Public Property Description As String
    Public Property ActivityType As String
    Public Property DueDate As DateTime?
    Public Property DueDateText As String
    Public Property MaxScore As String
    Public Property AttachmentPath As String
    Public Property CourseName As String
    Public Property Status As String
    Public Property Grade As String
    Public Property SubmissionFilePath As String
    Public Property SubmissionFileName As String
    Public Property SubmissionContent As String
    Public Property SubmittedAt As String
    Public Property Category As String
End Class
