Imports System.Collections.ObjectModel
Imports System.Linq
Imports MySql.Data.MySqlClient

Public Class CalendarViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _currentMonth As DateTime
    Private _monthTitle As String
    Private _selectedActivity As CalendarActivity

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
        OpenSelectedActivityCommand = New RelayCommand(Sub(parameter) OpenSelectedActivity(), Function(parameter) SelectedActivity IsNot Nothing)

        Activities = New ObservableCollection(Of CalendarActivity)()
        Days = New ObservableCollection(Of CalendarDay)()
        LoadActivities()
        RefreshCalendar()
    End Sub

    Public ReadOnly Property PreviousMonthCommand As RelayCommand
    Public ReadOnly Property NextMonthCommand As RelayCommand
    Public ReadOnly Property TodayCommand As RelayCommand
    Public ReadOnly Property SelectActivityCommand As RelayCommand
    Public ReadOnly Property OpenSelectedActivityCommand As RelayCommand
    Public ReadOnly Property Activities As ObservableCollection(Of CalendarActivity)
    Public ReadOnly Property Days As ObservableCollection(Of CalendarDay)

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
                Const sql As String = "SELECT a.activity_id, a.course_id, a.title, a.description, a.type, a.due_date, c.course_name " &
                                      "FROM activities a INNER JOIN courses c ON c.course_id = a.course_id " &
                                      "WHERE a.due_date IS NOT NULL AND ((@is_instructor = 1 AND c.instructor_id = @user_id) OR " &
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
                                .CourseName = reader.GetString(6)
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

        Dim firstDay = _currentMonth.AddDays(-CInt(_currentMonth.DayOfWeek))
        For offset = 0 To 41
            Dim currentDate = firstDay.AddDays(offset)
            Dim day As New CalendarDay With {
                .DayDate = currentDate,
                .DayNumber = currentDate.Day.ToString(),
                .IsCurrentMonth = currentDate.Month = _currentMonth.Month,
                .IsToday = currentDate.Date = DateTime.Today
            }

            For Each activity In Activities.Where(Function(item) item.DueDate.Date = currentDate.Date)
                day.Events.Add(activity)
            Next
            Days.Add(day)
        Next
    End Sub

    Private Sub ChangeMonth(monthDelta As Integer)
        _currentMonth = _currentMonth.AddMonths(monthDelta)
        RefreshCalendar()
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

    Private Sub OpenSelectedActivity()
        If SelectedActivity Is Nothing Then Return
        _navigation.Navigate(New ClassDetailsWindow(SelectedActivity.CourseId, SelectedActivity.ActivityId))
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