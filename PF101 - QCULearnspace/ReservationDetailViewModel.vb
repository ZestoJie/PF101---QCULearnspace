Imports System.Data
Imports System.Globalization
Imports System.Windows
Imports MySql.Data.MySqlClient

Public Class ReservationDetailViewModel
    Inherits ViewModelBase

    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private _reservationId As Integer
    Private _reservations As DataTable
    Private _selectedTabIndex As Integer
    Private _isDetailsVisible As Boolean = True
    Private _facilityName As String
    Private _typeText As String
    Private _capacityText As String
    Private _locationText As String
    Private _dateText As String
    Private _timeText As String
    Private _purposeText As String
    Private _bookedByText As String
    Private _scheduleText As String
    Private _reservationStatus As String = String.Empty

    Public Sub New(reservationId As Integer,
                   connectionFactory As IDbConnectionFactory,
                   session As SessionService,
                   navigation As INavigationService)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _reservationId = reservationId
        _connectionFactory = connectionFactory
        _session = session
        _navigation = navigation

        ViewReservationCommand = New RelayCommand(Sub(parameter) ViewReservation(TryCast(parameter, DataRowView)))
        CancelReservationCommand = New RelayCommand(Sub(parameter) CancelReservation())
        BackCommand = New RelayCommand(Sub(parameter) ShowList())
        CloseCommand = New RelayCommand(Sub(parameter) RaiseEvent CloseRequested(Me, EventArgs.Empty))
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                             RaiseEvent CloseRequested(Me, EventArgs.Empty)
                                         End Sub)
        LoadReservations()
        LoadReservation()
    End Sub

    Public ReadOnly Property Reservations As DataView
        Get
            Return If(_reservations Is Nothing, Nothing, _reservations.DefaultView)
        End Get
    End Property

    Public ReadOnly Property ViewReservationCommand As RelayCommand
    Public ReadOnly Property CancelReservationCommand As RelayCommand
    Public ReadOnly Property BackCommand As RelayCommand
    Public ReadOnly Property CloseCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand

    Public Event CloseRequested As EventHandler

    Public Property SelectedTabIndex As Integer
        Get
            Return _selectedTabIndex
        End Get
        Set(value As Integer)
            If SetProperty(_selectedTabIndex, value) Then ApplyReservationTabFilter()
        End Set
    End Property

    Public ReadOnly Property ListVisibility As Visibility
        Get
            Return If(_isDetailsVisible, Visibility.Collapsed, Visibility.Visible)
        End Get
    End Property

    Public ReadOnly Property DetailsVisibility As Visibility
        Get
            Return If(_isDetailsVisible, Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public ReadOnly Property CancelVisibility As Visibility
        Get
            Return If(_reservationStatus.Equals("pending", StringComparison.OrdinalIgnoreCase) OrElse _reservationStatus.Equals("approved", StringComparison.OrdinalIgnoreCase), Visibility.Visible, Visibility.Collapsed)
        End Get
    End Property

    Public Property FacilityName As String
        Get
            Return _facilityName
        End Get
        Private Set(value As String)
            SetProperty(_facilityName, value)
        End Set
    End Property

    Public Property TypeText As String
        Get
            Return _typeText
        End Get
        Private Set(value As String)
            SetProperty(_typeText, value)
        End Set
    End Property

    Public Property CapacityText As String
        Get
            Return _capacityText
        End Get
        Private Set(value As String)
            SetProperty(_capacityText, value)
        End Set
    End Property

    Public Property LocationText As String
        Get
            Return _locationText
        End Get
        Private Set(value As String)
            SetProperty(_locationText, value)
        End Set
    End Property

    Public Property DateText As String
        Get
            Return _dateText
        End Get
        Private Set(value As String)
            SetProperty(_dateText, value)
        End Set
    End Property

    Public Property TimeText As String
        Get
            Return _timeText
        End Get
        Private Set(value As String)
            SetProperty(_timeText, value)
        End Set
    End Property

    Public Property PurposeText As String
        Get
            Return _purposeText
        End Get
        Private Set(value As String)
            SetProperty(_purposeText, value)
        End Set
    End Property

    Public Property BookedByText As String
        Get
            Return _bookedByText
        End Get
        Private Set(value As String)
            SetProperty(_bookedByText, value)
        End Set
    End Property

    Public Property ScheduleText As String
        Get
            Return _scheduleText
        End Get
        Private Set(value As String)
            SetProperty(_scheduleText, value)
        End Set
    End Property

    Public Property ReservationStatus As String
        Get
            Return _reservationStatus
        End Get
        Private Set(value As String)
            If SetProperty(_reservationStatus, value) Then OnPropertyChanged(NameOf(CancelVisibility))
        End Set
    End Property

    Private Sub LoadReservations()
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Const sql As String = "SELECT r.reservation_id AS ID, f.name AS Facility, r.reservation_date AS ReservationDate, " &
                                      "CONCAT(DATE_FORMAT(r.reservation_date, '%b %e, %Y'), ' ', TIME_FORMAT(r.start_time, '%h:%i %p'), ' - ', TIME_FORMAT(r.end_time, '%h:%i %p')) AS DateTimeText, " &
                                      "r.purpose AS Purpose, r.status AS Status FROM reservations r " &
                                      "INNER JOIN facilities f ON f.facility_id = r.facility_id WHERE r.user_id = @user_id " &
                                      "ORDER BY r.reservation_date DESC, r.start_time DESC"
                Using adapter As New MySqlDataAdapter(sql, conn)
                    _reservations = New DataTable()
                    adapter.SelectCommand.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    adapter.Fill(_reservations)
                End Using
            End Using
            OnPropertyChanged(NameOf(Reservations))
            ApplyReservationTabFilter()
        Catch ex As Exception
            ReservationStatus = "Unable to load your reservations: " & ex.Message
        End Try
    End Sub

    Private Sub ApplyReservationTabFilter()
        If _reservations Is Nothing Then Return

        Dim today = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        Select Case SelectedTabIndex
            Case 0
                _reservations.DefaultView.RowFilter = "ReservationDate >= #" & today & "#"
            Case 1
                _reservations.DefaultView.RowFilter = "ReservationDate < #" & today & "#"
            Case Else
                _reservations.DefaultView.RowFilter = String.Empty
        End Select
    End Sub

    Private Sub LoadReservation()
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Const sql As String = "SELECT f.name, f.type, f.capacity, f.location, r.reservation_date, r.start_time, r.end_time, r.purpose, r.status, u.full_name FROM reservations r " &
                                      "INNER JOIN facilities f ON f.facility_id = r.facility_id INNER JOIN users u ON u.user_id = r.user_id " &
                                      "WHERE r.reservation_id = @id AND r.user_id = @user_id"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@id", _reservationId)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("Reservation was not found.")
                        Dim reservationDate = reader.GetDateTime(4)
                        Dim timeText = Convert.ToDateTime(reader.GetValue(5)).ToString("h:mm tt") & " - " & Convert.ToDateTime(reader.GetValue(6)).ToString("h:mm tt")
                        FacilityName = reader.GetString(0)
                        TypeText = "Type: " & reader.GetString(1)
                        CapacityText = "Capacity: " & reader.GetValue(2).ToString()
                        LocationText = "Location: " & reader.GetString(3)
                        DateText = "Date: " & reservationDate.ToString("MMMM d, yyyy")
                        timeText = "Time: " & timeText
                        PurposeText = "Purpose: " & reader.GetString(7)
                        ReservationStatus = reader.GetString(8)
                        BookedByText = "Booked by: " & reader.GetString(9)
                        ScheduleText = "Schedule: " & reservationDate.ToString("MMMM d, yyyy") & " | " & timeText
                        ErrorMessage = String.Empty
                    End Using
                End Using
            End Using
        Catch ex As Exception
            ReservationStatus = ex.Message
        End Try
    End Sub

    Private Sub CancelReservation()
        Try
            Using conn = _connectionFactory.CreateConnection()
                conn.Open()
                Using cmd As New MySqlCommand("UPDATE reservations SET status = 'cancelled', updated_at = NOW() WHERE reservation_id = @id AND user_id = @user_id AND status IN ('pending', 'approved')", conn)
                    cmd.Parameters.AddWithValue("@id", _reservationId)
                    cmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("Only pending or approved reservations can be cancelled.")
                End Using
            End Using
            LoadReservation()
            LoadReservations()
        Catch ex As Exception
            ReservationStatus = ex.Message
        End Try
    End Sub

    Private Sub ViewReservation(row As DataRowView)
        If row Is Nothing OrElse Not row.Row.Table.Columns.Contains("ID") Then Return
        _reservationId = Convert.ToInt32(row("ID"))
        _isDetailsVisible = True
        OnPropertyChanged(NameOf(ListVisibility))
        OnPropertyChanged(NameOf(DetailsVisibility))
        LoadReservation()
    End Sub

    Private Sub ShowList()
        _isDetailsVisible = False
        OnPropertyChanged(NameOf(ListVisibility))
        OnPropertyChanged(NameOf(DetailsVisibility))
        LoadReservations()
    End Sub
End Class
