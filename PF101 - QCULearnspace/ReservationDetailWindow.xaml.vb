Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Globalization
Imports System.Windows

Partial Public Class ReservationDetailWindow
    Inherits Window

    Private _reservationId As Integer
    Private _reservations As DataTable

    Public Sub New(reservationId As Integer)
        InitializeComponent()
        _reservationId = reservationId
        ReservationsListView.Visibility = Visibility.Collapsed
        ReservationDetailsView.Visibility = Visibility.Visible
        LoadReservations()
        LoadReservation()
    End Sub

    Private Sub LoadReservations()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT r.reservation_id AS ID, f.name AS Facility, r.reservation_date AS ReservationDate, " &
                                      "CONCAT(DATE_FORMAT(r.reservation_date, '%b %e, %Y'), ' ', TIME_FORMAT(r.start_time, '%h:%i %p'), ' - ', TIME_FORMAT(r.end_time, '%h:%i %p')) AS DateTimeText, " &
                                      "r.purpose AS Purpose, r.status AS Status FROM reservations r " &
                                      "INNER JOIN facilities f ON f.facility_id = r.facility_id WHERE r.user_id = @user_id " &
                                      "ORDER BY r.reservation_date DESC, r.start_time DESC"
                Using adapter As New MySqlDataAdapter(sql, conn)
                    _reservations = New DataTable()
                    adapter.SelectCommand.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    adapter.Fill(_reservations)
                End Using
            End Using
            ApplyReservationTabFilter()
        Catch ex As Exception
            DetailStatus.Text = "Unable to load your reservations: " & ex.Message
        End Try
    End Sub

    Private Sub ApplyReservationTabFilter()
        If _reservations Is Nothing Then Return

        Dim view As DataView = _reservations.DefaultView
        Dim today As String = Date.Today.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
        Select Case ReservationTabs.SelectedIndex
            Case 0
                view.RowFilter = "ReservationDate >= #" & today & "#"
            Case 1
                view.RowFilter = "ReservationDate < #" & today & "#"
            Case Else
                view.RowFilter = String.Empty
        End Select
        ReservationsDataGrid.ItemsSource = view
    End Sub

    Private Sub LoadReservation()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT f.name, f.type, f.capacity, f.location, r.reservation_date, r.start_time, r.end_time, r.purpose, r.status, u.full_name FROM reservations r " &
                                      "INNER JOIN facilities f ON f.facility_id = r.facility_id INNER JOIN users u ON u.user_id = r.user_id " &
                                      "WHERE r.reservation_id = @id AND r.user_id = @user_id"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@id", _reservationId)
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("Reservation was not found.")
                        DetailFacilityName.Text = reader.GetString(0)
                        DetailType.Text = "Type: " & reader.GetString(1)
                        DetailCapacity.Text = "Capacity: " & reader.GetValue(2).ToString()
                        DetailLocation.Text = "Location: " & reader.GetString(3)
                        DetailDate.Text = "Date: " & reader.GetDateTime(4).ToString("MMMM d, yyyy")
                        DetailTime.Text = "Time: " & Convert.ToDateTime(reader.GetValue(5)).ToString("h:mm tt") & " - " & Convert.ToDateTime(reader.GetValue(6)).ToString("h:mm tt")
                        DetailPurpose.Text = "Purpose: " & reader.GetString(7)
                        Dim status = reader.GetString(8)
                        DetailStatus.Text = "Status: " & status
                        DetailBookedBy.Text = "Booked by: " & reader.GetString(9)
                        DetailSchedule.Text = "Schedule: " & reader.GetDateTime(4).ToString("MMMM d, yyyy") & " | " & DetailTime.Text.Substring("Time: ".Length)
                        CancelBookingButton.Visibility = If(status.Equals("pending", StringComparison.OrdinalIgnoreCase) OrElse status.Equals("approved", StringComparison.OrdinalIgnoreCase), Visibility.Visible, Visibility.Collapsed)
                    End Using
                End Using
            End Using
        Catch ex As Exception
            DetailStatus.Text = ex.Message
        End Try
    End Sub

    Private Sub Cancel_Click(sender As Object, e As RoutedEventArgs)
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("UPDATE reservations SET status = 'cancelled', updated_at = NOW() WHERE reservation_id = @id AND user_id = @user_id AND status IN ('pending', 'approved')", conn)
                    cmd.Parameters.AddWithValue("@id", _reservationId)
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("Only pending or approved reservations can be cancelled.")
                End Using
            End Using
            LoadReservation()
            LoadReservations()
        Catch ex As Exception
            DetailStatus.Text = ex.Message
        End Try
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.Logout(Me)
    End Sub

    Private Sub ReservationTabs_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        ApplyReservationTabFilter()
    End Sub

    Private Sub ViewReservation_Click(sender As Object, e As RoutedEventArgs)
        Dim button = TryCast(sender, Controls.Button)
        Dim row = TryCast(button?.Tag, DataRowView)
        If row Is Nothing OrElse Not row.Row.Table.Columns.Contains("ID") Then Return

        _reservationId = Convert.ToInt32(row("ID"))
        ReservationsListView.Visibility = Visibility.Collapsed
        ReservationDetailsView.Visibility = Visibility.Visible
        LoadReservation()
    End Sub

    Private Sub CancelBooking_Click(sender As Object, e As RoutedEventArgs)
        Cancel_Click(sender, e)
    End Sub

    Private Sub Back_Click(sender As Object, e As RoutedEventArgs)
        ReservationDetailsView.Visibility = Visibility.Collapsed
        ReservationsListView.Visibility = Visibility.Visible
        LoadReservations()
    End Sub

    Private Sub Close_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub
End Class