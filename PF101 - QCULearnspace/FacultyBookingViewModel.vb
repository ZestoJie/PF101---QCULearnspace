Imports System.Collections.ObjectModel
Imports System.Linq
Imports MySql.Data.MySqlClient

Public Class FacultyBookingViewModel
    Inherits ViewModelBase

    Private ReadOnly _database As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService
    Private ReadOnly _allFacilities As New ObservableCollection(Of Facility)
    Private ReadOnly _facilities As New ObservableCollection(Of Facility)
    Private _selectedFacility As Facility
    Private _searchText As String
    Private _selectedType As String = "All Types"
    Private _bookingDate As Date? = Date.Today
    Private _startTime As String = "08:00 AM"
    Private _endTime As String = "10:00 AM"
    Private _purpose As String

    Public Sub New(database As IDbConnectionFactory, session As SessionService, navigation As INavigationService)
        If database Is Nothing Then Throw New ArgumentNullException(NameOf(database))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _database = database
        _session = session
        _navigation = navigation
        SelectFacilityCommand = New RelayCommand(Sub(parameter) SelectedFacility = TryCast(parameter, Facility))
        CheckAvailabilityCommand = New RelayCommand(Sub(parameter) CheckAvailability())
        ReserveCommand = New RelayCommand(Sub(parameter) Reserve())
        LogoutCommand = New RelayCommand(Sub(parameter)
                                             _session.CurrentUser = Nothing
                                             _navigation.NavigateToLogin()
                                             RaiseEvent CloseRequested(Me, EventArgs.Empty)
                                         End Sub)
        LoadActiveFacilities()
    End Sub

    Public ReadOnly Property Facilities As ObservableCollection(Of Facility)
        Get
            Return _facilities
        End Get
    End Property

    Public ReadOnly Property SelectFacilityCommand As RelayCommand
    Public ReadOnly Property CheckAvailabilityCommand As RelayCommand
    Public ReadOnly Property ReserveCommand As RelayCommand
    Public ReadOnly Property LogoutCommand As RelayCommand
    Public Event CloseRequested As EventHandler

    Public Property SelectedFacility As Facility
        Get
            Return _selectedFacility
        End Get
        Set(value As Facility)
            If SetProperty(_selectedFacility, value) Then OnPropertyChanged(NameOf(DetailName))
            If _selectedFacility IsNot Nothing Then StatusMessage = String.Empty
        End Set
    End Property

    Public Property SearchText As String
        Get
            Return _searchText
        End Get
        Set(value As String)
            If SetProperty(_searchText, value) Then RefreshFacilities()
        End Set
    End Property

    Public Property SelectedType As String
        Get
            Return _selectedType
        End Get
        Set(value As String)
            If SetProperty(_selectedType, value) Then RefreshFacilities()
        End Set
    End Property

    Public Property BookingDate As Date?
        Get
            Return _bookingDate
        End Get
        Set(value As Date?)
            SetProperty(_bookingDate, value)
        End Set
    End Property

    Public Property StartTime As String
        Get
            Return _startTime
        End Get
        Set(value As String)
            SetProperty(_startTime, value)
        End Set
    End Property

    Public Property EndTime As String
        Get
            Return _endTime
        End Get
        Set(value As String)
            SetProperty(_endTime, value)
        End Set
    End Property

    Public Property Purpose As String
        Get
            Return _purpose
        End Get
        Set(value As String)
            SetProperty(_purpose, value)
        End Set
    End Property

    Public ReadOnly Property DetailName As String
        Get
            Return If(SelectedFacility Is Nothing, "No facility found", SelectedFacility.Name)
        End Get
    End Property

    Public ReadOnly Property DetailType As String
        Get
            Return "• Type: " & If(SelectedFacility Is Nothing, "-", SelectedFacility.Type)
        End Get
    End Property

    Public ReadOnly Property DetailCapacity As String
        Get
            Return "• Capacity: " & If(SelectedFacility Is Nothing, "-", SelectedFacility.Capacity.ToString())
        End Get
    End Property

    Public ReadOnly Property DetailLocation As String
        Get
            Return "• Location: " & If(SelectedFacility Is Nothing, "-", SelectedFacility.Location)
        End Get
    End Property

    Private Sub LoadActiveFacilities()
        Try
            Using conn = _database.CreateConnection()
                conn.Open()
                Using cmd As New MySqlCommand("SELECT facility_id, name, type, capacity, location FROM facilities WHERE is_active = 1 ORDER BY name", conn)
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            _allFacilities.Add(New Facility With {
                                .Id = Convert.ToInt32(reader("facility_id")),
                                .Name = Convert.ToString(reader("name")),
                                .Type = Convert.ToString(reader("type")),
                                .Capacity = Convert.ToInt32(reader("capacity")),
                                .Location = Convert.ToString(reader("location"))
                            })
                        End While
                    End Using
                End Using
            End Using
            RefreshFacilities()
            If _allFacilities.Count = 0 Then
                StatusMessage = "There are currently no facilities available for booking."
            End If
        Catch ex As Exception
            ErrorMessage = "Unable to load active facilities: " & ex.Message
            StatusMessage = ErrorMessage
        End Try
    End Sub

    Private Sub RefreshFacilities()
        Dim search = If(SearchText, String.Empty).Trim()
        Dim results = _allFacilities.Where(
            Function(item)
                Return (SelectedType = "All Types" OrElse item.Type = SelectedType) AndAlso
                    (search.Length = 0 OrElse
                     item.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                     item.Type.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                     item.Location.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            End Function).ToList()
        _facilities.Clear()
        For Each item In results
            _facilities.Add(item)
        Next
        If SelectedFacility Is Nothing OrElse Not results.Contains(SelectedFacility) Then
            SelectedFacility = results.FirstOrDefault()
        End If
        If results.Count = 0 Then StatusMessage = "No facility found."
    End Sub

    Private Function TryGetBookingTimes(ByRef startTime As DateTime, ByRef endTime As DateTime) As Boolean
        If SelectedFacility Is Nothing Then
            StatusMessage = "Please select a facility."
            Return False
        End If
        If Not BookingDate.HasValue Then
            StatusMessage = "Please select a date."
            Return False
        End If
        If BookingDate.Value.Date < Date.Today Then
            StatusMessage = "Please select today or a future date."
            Return False
        End If
        If Not DateTime.TryParse(StartTime, startTime) Then
            StatusMessage = "Invalid start time."
            Return False
        End If
        If Not DateTime.TryParse(EndTime, endTime) Then
            StatusMessage = "Invalid end time."
            Return False
        End If
        If endTime.TimeOfDay <= startTime.TimeOfDay Then
            StatusMessage = "End time must be later than start time."
            Return False
        End If
        Return True
    End Function

    Private Sub CheckAvailability()
        Dim startTime As DateTime
        Dim endTime As DateTime
        If Not TryGetBookingTimes(startTime, endTime) Then Return

        Try
            Using conn = _database.CreateConnection()
                conn.Open()
                Using activeCmd As New MySqlCommand("SELECT COUNT(*) FROM facilities WHERE facility_id = @facility_id AND is_active = 1", conn)
                    activeCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                    If Convert.ToInt32(activeCmd.ExecuteScalar()) = 0 Then
                        StatusMessage = "This facility is no longer active. Refresh the booking screen and try again."
                        LoadActiveFacilities()
                        Return
                    End If
                End Using
                If HasConflict(conn, Nothing, startTime, endTime) Then
                    StatusMessage = "This facility is already requested or approved for that time. Choose another slot."
                    Return
                End If
            End Using
            StatusMessage = "Available for " & BookingDate.Value.ToString("MMMM d, yyyy") &
                            " from " & startTime.ToString("hh:mm tt") & " to " & endTime.ToString("hh:mm tt") &
                            ". Your request will be sent to an administrator for approval."
        Catch ex As Exception
            ErrorMessage = "Unable to check availability: " & ex.Message
            StatusMessage = ErrorMessage
        End Try
    End Sub

    Private Function HasConflict(conn As MySqlConnection, transaction As MySqlTransaction, startTime As DateTime, endTime As DateTime) As Boolean
        Using conflictCmd As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility_id AND reservation_date = @reservation_date AND status IN ('pending', 'approved') AND start_time < @end_time AND end_time > @start_time", conn, transaction)
            conflictCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
            conflictCmd.Parameters.AddWithValue("@reservation_date", BookingDate.Value.Date)
            conflictCmd.Parameters.AddWithValue("@start_time", startTime.TimeOfDay)
            conflictCmd.Parameters.AddWithValue("@end_time", endTime.TimeOfDay)
            Return Convert.ToInt32(conflictCmd.ExecuteScalar()) > 0
        End Using
    End Function

    Private Sub Reserve()
        Dim startTime As DateTime
        Dim endTime As DateTime
        If Not TryGetBookingTimes(startTime, endTime) Then Return
        If _session.CurrentUser Is Nothing Then
            StatusMessage = "Please sign in before submitting a reservation."
            Return
        End If
        If String.IsNullOrWhiteSpace(Purpose) Then
            StatusMessage = "Enter the purpose of the reservation."
            Return
        End If
        If BookingDate.Value.Date = Date.Today AndAlso startTime.TimeOfDay <= DateTime.Now.TimeOfDay Then
            StatusMessage = "Choose a start time that has not passed."
            Return
        End If

        Try
            Using conn = _database.CreateConnection()
                conn.Open()
                Using transaction = conn.BeginTransaction()
                    Using facilityLock As New MySqlCommand("SELECT facility_id FROM facilities WHERE facility_id = @facility_id AND is_active = 1 FOR UPDATE", conn, transaction)
                        facilityLock.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                        If facilityLock.ExecuteScalar() Is Nothing Then Throw New InvalidOperationException("This facility is no longer active.")
                    End Using
                    If HasConflict(conn, transaction, startTime, endTime) Then
                        Throw New InvalidOperationException("This facility is already requested or approved for that time.")
                    End If
                    Using insertCmd As New MySqlCommand("INSERT INTO reservations (facility_id, user_id, reservation_date, start_time, end_time, purpose, status, created_at, updated_at) VALUES (@facility_id, @user_id, @reservation_date, @start_time, @end_time, @purpose, 'pending', NOW(), NOW())", conn, transaction)
                        insertCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                        insertCmd.Parameters.AddWithValue("@user_id", _session.CurrentUser.UserId)
                        insertCmd.Parameters.AddWithValue("@reservation_date", BookingDate.Value.Date)
                        insertCmd.Parameters.AddWithValue("@start_time", startTime.TimeOfDay)
                        insertCmd.Parameters.AddWithValue("@end_time", endTime.TimeOfDay)
                        insertCmd.Parameters.AddWithValue("@purpose", Purpose.Trim())
                        insertCmd.ExecuteNonQuery()
                    End Using
                    transaction.Commit()
                End Using
            End Using
            StatusMessage = "Reservation request submitted and pending administrator approval."
            Purpose = String.Empty
        Catch ex As Exception
            ErrorMessage = "Unable to submit reservation: " & ex.Message
            StatusMessage = ErrorMessage
        End Try
    End Sub

    Public Class Facility
        Public Property Id As Integer
        Public Property Name As String
        Public Property Type As String
        Public Property Capacity As Integer
        Public Property Location As String

        Public ReadOnly Property Info As String
            Get
                Return "Type: " & Type & " | Capacity: " & Capacity.ToString()
            End Get
        End Property
    End Class
End Class
