Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class CalendarViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _currentMonth As DateTime
    Private _monthTitle As String
    Private _selectedActivity As CalendarActivity
    Private _searchText As String
    Private _selectedEventFilter As String = "All Events"

    Public Sub New(connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))

        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation
        _currentMonth = New DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)

        PreviousMonthCommand = New RelayCommand(Sub(parameter) ChangeMonth(-1))
        NextMonthCommand = New RelayCommand(Sub(parameter) ChangeMonth(1))
        TodayCommand = New RelayCommand(Sub(parameter) ShowCurrentMonth())
        SelectActivityCommand = New RelayCommand(Sub(parameter) SelectActivity(TryCast(parameter, CalendarActivity)))
        NavigateToActivityCommand = New RelayCommand(Sub(parameter) NavigateToActivity(TryCast(parameter, CalendarActivity)), Function(parameter) TypeOf parameter Is CalendarActivity)
        OpenActivityClassCommand = New RelayCommand(Sub(parameter) OpenActivityClass(TryCast(parameter, CalendarActivity)), Function(parameter) TypeOf parameter Is CalendarActivity)
        SearchEventsCommand = New RelayCommand(Sub(parameter) NavigateToFirstSearchResult(), Function(parameter) FilteredActivities IsNot Nothing AndAlso FilteredActivities.Count > 0)
        OpenSelectedActivityCommand = New RelayCommand(Sub(parameter) OpenSelectedActivity(), Function(parameter) SelectedActivity IsNot Nothing)
        ToggleQuizzesFilterCommand = New RelayCommand(Sub(parameter) ToggleQuizzesFilter())

        Activities = New ObservableCollection(Of CalendarActivity)()
        FilteredActivities = New ObservableCollection(Of CalendarActivity)()
        Days = New ObservableCollection(Of CalendarDay)()
        LoadActivities()
        RefreshCalendar()
    End Sub

    Public ReadOnly Property PreviousMonthCommand As RelayCommand
    Public ReadOnly Property NextMonthCommand As RelayCommand
    Public ReadOnly Property TodayCommand As RelayCommand
    Public ReadOnly Property SelectActivityCommand As RelayCommand
    Public ReadOnly Property NavigateToActivityCommand As RelayCommand
    Public ReadOnly Property OpenActivityClassCommand As RelayCommand
    Public ReadOnly Property SearchEventsCommand As RelayCommand
    Public ReadOnly Property OpenSelectedActivityCommand As RelayCommand
    Public ReadOnly Property ToggleQuizzesFilterCommand As RelayCommand
    Public ReadOnly Property Activities As ObservableCollection(Of CalendarActivity)
    Public ReadOnly Property Days As ObservableCollection(Of CalendarDay)
    Public ReadOnly Property FilteredActivities As ObservableCollection(Of CalendarActivity)

    Public ReadOnly Property EventFilters As String()
        Get
            Return {"All Events", "Announcements", "Upcoming", "Late", "Completed", "Quizzes"}
        End Get
    End Property

    Public Property SearchText As String
        Get
            Return _searchText
        End Get
        Set(value As String)
            If SetProperty(_searchText, value) Then RefreshCalendar()
        End Set
    End Property

    Private Sub ToggleQuizzesFilter()
        SelectedEventFilter = If(SelectedEventFilter = "Quizzes", "All Events", "Quizzes")
    End Sub

    Public Property SelectedEventFilter As String
        Get
            Return _selectedEventFilter
        End Get
        Set(value As String)
            If SetProperty(_selectedEventFilter, value) Then RefreshCalendar()
        End Set
    End Property

    Public Property MonthTitle As String
        Get
            Return _monthTitle
        End Get
        Private Set(value As String)
            SetProperty(_monthTitle, value)
        End Set
    End Property

    Public Property SelectedActivity As CalendarActivity
        Get
            Return _selectedActivity
        End Get
        Private Set(value As CalendarActivity)
            If SetProperty(_selectedActivity, value) Then
                OnPropertyChanged(NameOf(SelectedActivityVisibility))
                OnPropertyChanged(NameOf(NoSelectedActivityVisibility))
                OpenSelectedActivityCommand.NotifyCanExecuteChanged()
            End If
        End Set
    End Property

    Public ReadOnly Property SelectedActivityVisibility As Visibility
        Get
            Return If(SelectedActivity Is Nothing, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property NoSelectedActivityVisibility As Visibility
        Get
            Return If(SelectedActivity Is Nothing, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Private Sub LoadActivities()
        Activities.Clear()
        Dim user = _session.CurrentUser
        If user Is Nothing Then
            ErrorMessage = "Sign in to view activity deadlines."
            Return
        End If

        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Const sql As String = "SELECT a.activity_id, a.course_id, a.title, a.description, a.type, a.due_date, c.course_name, " &
                                      "EXISTS(SELECT 1 FROM submissions s WHERE s.activity_id = a.activity_id AND s.user_id = @user_id AND s.is_active = 1 " &
                                      "AND (s.is_submitted = 1 OR s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late'))) AS IsCompleted " &
                                      "FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
                                      "WHERE a.is_active = 1 AND a.due_date IS NOT NULL AND ((@is_instructor = 1 AND (c.instructor_id = @user_id OR EXISTS (SELECT 1 FROM course_members im WHERE im.course_id = c.course_id AND im.user_id = @user_id AND im.role_in_course = 'instructor'))) OR " &
                                      "(@is_instructor = 0 AND EXISTS (SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student'))) " &
                                      "ORDER BY a.due_date"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    cmd.Parameters.AddWithValue("@is_instructor", If(user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase), 1, 0))
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            Dim dueDate = reader.GetDateTime(5)
                            Activities.Add(New CalendarActivity With {
                                .ActivityId = reader.GetInt32(0),
                                .CourseId = reader.GetInt32(1),
                                .Title = reader.GetString(2),
                                .Description = If(reader.IsDBNull(3), String.Empty, reader.GetString(3)),
                                .ActivityType = If(reader.IsDBNull(4), String.Empty, reader.GetString(4)),
                                .DueDate = dueDate,
                                .DueDateText = dueDate.ToString("dddd, MMMM d, yyyy h:mm tt"),
                                .TimeText = dueDate.ToString("h:mm tt"),
                                .CourseName = reader.GetString(6),
                                .IsCompleted = Convert.ToBoolean(reader.GetValue(7))
                            })
                        End While
                    End Using
                End Using

                Const quizSql As String = "SELECT q.quiz_id, q.course_id, q.title, q.due_at, c.course_name, " &
                                          "CASE WHEN @is_instructor = 1 THEN 0 ELSE EXISTS(SELECT 1 FROM quiz_results qr " &
                                          "WHERE qr.quiz_id = q.quiz_id AND qr.user_id = @user_id AND qr.is_active = 1) END AS IsCompleted " &
                                          "FROM quizzes q INNER JOIN courses c ON c.course_id = q.course_id " &
                                          "WHERE q.is_active = 1 AND q.due_at IS NOT NULL AND ((@is_instructor = 1 AND (c.instructor_id = @user_id OR EXISTS (SELECT 1 FROM course_members im WHERE im.course_id = c.course_id AND im.user_id = @user_id AND im.role_in_course = 'instructor'))) OR " &
                                          "(@is_instructor = 0 AND EXISTS (SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student'))) " &
                                          "ORDER BY q.due_at"
                Using cmd As New MySqlCommand(quizSql, conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    cmd.Parameters.AddWithValue("@is_instructor", If(user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase), 1, 0))
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            Dim dueDate = reader.GetDateTime(3)
                            Activities.Add(New CalendarActivity With {
                                .ActivityId = reader.GetInt32(0),
                                .CourseId = reader.GetInt32(1),
                                .Title = reader.GetString(2),
                                .ActivityType = "Quiz",
                                .DueDate = dueDate,
                                .DueDateText = dueDate.ToString("dddd, MMMM d, yyyy h:mm tt"),
                                .TimeText = dueDate.ToString("h:mm tt"),
                                .CourseName = reader.GetString(4),
                                .IsCompleted = Convert.ToBoolean(reader.GetValue(5)),
                                .IsQuiz = True
                            })
                        End While
                    End Using
                End Using

                Const announcementSql As String = "SELECT an.announcement_id, an.course_id, an.title, an.content, an.created_at, c.course_name " &
                                                  "FROM announcements an INNER JOIN courses c ON c.course_id = an.course_id " &
                                                  "WHERE an.is_active = 1 AND ((@is_instructor = 1 AND (c.instructor_id = @user_id OR EXISTS (SELECT 1 FROM course_members im WHERE im.course_id = c.course_id AND im.user_id = @user_id AND im.role_in_course = 'instructor'))) OR " &
                                                  "(@is_instructor = 0 AND EXISTS (SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id AND cm.user_id = @user_id AND cm.role_in_course = 'student'))) " &
                                                  "ORDER BY an.created_at DESC"
                Using cmd As New MySqlCommand(announcementSql, conn)
                    cmd.Parameters.AddWithValue("@user_id", user.UserId)
                    cmd.Parameters.AddWithValue("@is_instructor", If(user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase), 1, 0))
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            Dim createdAt = reader.GetDateTime(4)
                            Activities.Add(New CalendarActivity With {
                                .ActivityId = 0,
                                .CourseId = reader.GetInt32(1),
                                .Title = reader.GetString(2),
                                .Description = If(reader.IsDBNull(3), String.Empty, reader.GetString(3)),
                                .ActivityType = "Announcement",
                                .DueDate = createdAt,
                                .DueDateText = createdAt.ToString("dddd, MMMM d, yyyy h:mm tt"),
                                .TimeText = createdAt.ToString("h:mm tt"),
                                .CourseName = reader.GetString(5),
                                .IsAnnouncement = True
                            })
                        End While
                    End Using
                End Using
            End Using
            ErrorMessage = String.Empty
        Catch ex As Exception
            ErrorMessage = "Unable to load activity deadlines. " & ex.Message
        End Try
    End Sub

    Private Sub RefreshCalendar()
        MonthTitle = _currentMonth.ToString("MMMM yyyy")
        Days.Clear()
        FilteredActivities.Clear()

        Dim search = If(SearchText, String.Empty).Trim()
        Dim visibleEvents = Activities.Where(Function(item) String.IsNullOrWhiteSpace(search) OrElse
            If(item.Title, String.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            If(item.Description, String.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            If(item.CourseName, String.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            If(item.ActivityType, String.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).ToList()
        Dim filteredEvents = visibleEvents.Where(Function(item)
            Select Case SelectedEventFilter
                Case "Announcements"
                    Return item.IsAnnouncement
                Case "Quizzes"
                    Return item.IsQuiz
                Case "Upcoming"
                    Return Not item.IsAnnouncement AndAlso Not item.IsCompleted AndAlso item.DueDate >= DateTime.Now
                Case "Late"
                    Return Not item.IsAnnouncement AndAlso Not item.IsCompleted AndAlso item.DueDate < DateTime.Now
                Case "Completed"
                    Return Not item.IsAnnouncement AndAlso item.IsCompleted
                Case Else
                    Return True
            End Select
        End Function).ToList()
        For Each item In filteredEvents.OrderBy(Function(eventItem) eventItem.DueDate)
            FilteredActivities.Add(item)
        Next
        SearchEventsCommand.NotifyCanExecuteChanged()

        Dim firstDay = _currentMonth.AddDays(-CInt(_currentMonth.DayOfWeek))
        For offset = 0 To 41
            Dim currentDate = firstDay.AddDays(offset)
            Dim day As New CalendarDay With {
                .DayDate = currentDate,
                .DayNumber = currentDate.Day.ToString(),
                .IsCurrentMonth = currentDate.Month = _currentMonth.Month,
                .IsToday = currentDate.Date = DateTime.Today
            }

            For Each activity In filteredEvents.Where(Function(item) item.DueDate.Date = currentDate.Date)
                day.Events.Add(activity)
            Next
            Days.Add(day)
        Next
    End Sub

    Private Sub ChangeMonth(monthDelta As Integer)
        _currentMonth = _currentMonth.AddMonths(monthDelta)
        RefreshCalendar()
    End Sub

    Private Sub OpenActivityClass(activity As CalendarActivity)
        If activity Is Nothing Then Return

        If activity.IsAnnouncement Then
            _navigation.Navigate(New ClassDetailsWindow(activity.CourseId, Nothing, 2))
        ElseIf activity.IsQuiz Then
            _navigation.Navigate(New ClassDetailsWindow(activity.CourseId, initialTabIndex:=4))
        Else
            _navigation.Navigate(New ClassDetailsWindow(activity.CourseId, activity.ActivityId, 3))
        End If
    End Sub

    Private Sub ShowCurrentMonth()
        _currentMonth = New DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
        RefreshCalendar()
    End Sub

    Private Sub SelectActivity(activity As CalendarActivity)
        If SelectedActivity IsNot Nothing Then SelectedActivity.IsSelected = False
        SelectedActivity = activity
        If SelectedActivity IsNot Nothing Then SelectedActivity.IsSelected = True
    End Sub

    Private Sub NavigateToActivity(activity As CalendarActivity)
        If activity Is Nothing Then Return

        _currentMonth = New DateTime(activity.DueDate.Year, activity.DueDate.Month, 1)
        SelectActivity(activity)
        RefreshCalendar()
    End Sub

    Private Sub NavigateToFirstSearchResult()
        If FilteredActivities.Count = 0 Then Return
        NavigateToActivity(FilteredActivities(0))
    End Sub

    Private Sub OpenSelectedActivity()
        If SelectedActivity Is Nothing Then Return
        If SelectedActivity.IsAnnouncement Then
            _navigation.Navigate(New ClassDetailsWindow(SelectedActivity.CourseId))
        ElseIf SelectedActivity.IsQuiz Then
            _navigation.Navigate(New ClassDetailsWindow(SelectedActivity.CourseId, initialTabIndex:=4))
        Else
            _navigation.Navigate(New ClassDetailsWindow(SelectedActivity.CourseId, SelectedActivity.ActivityId))
        End If
    End Sub
End Class

Public Class CalendarActivity
    Inherits ObservableObject

    Private _isSelected As Boolean

    Public Property ActivityId As Integer
    Public Property CourseId As Integer
    Public Property Title As String
    Public Property Description As String
    Public Property ActivityType As String
    Public Property DueDate As DateTime
    Public Property DueDateText As String
    Public Property TimeText As String
    Public Property CourseName As String
    Public Property IsAnnouncement As Boolean
    Public Property IsQuiz As Boolean
    Public Property IsCompleted As Boolean

    Public Property IsSelected As Boolean
        Get
            Return _isSelected
        End Get
        Set(value As Boolean)
            SetProperty(_isSelected, value)
        End Set
    End Property
End Class

Public Class CalendarDay
    Public Sub New()
        Events = New ObservableCollection(Of CalendarActivity)()
    End Sub

    Public Property DayDate As DateTime
    Public Property DayNumber As String
    Public Property IsCurrentMonth As Boolean
    Public Property IsToday As Boolean
    Public Property Events As ObservableCollection(Of CalendarActivity)
End Class