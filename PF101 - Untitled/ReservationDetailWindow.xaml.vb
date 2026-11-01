Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Partial Public Class ReservationDetailWindow
    Inherits Window

    Private _reservationId As Integer

    Public Sub New(reservationId As Integer)
        InitializeComponent()
        _reservationId = reservationId
        LoadReservation()
    End Sub

    Private Sub LoadReservation()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT f.name, f.type, f.capacity, f.location, r.reservation_date, r.start_time, r.end_time, r.purpose, r.status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id WHERE r.reservation_id = @id AND r.user_id = @user_id"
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
                        DetailTime.Text = "Time: " & reader.GetValue(5).ToString() & " - " & reader.GetValue(6).ToString()
                        DetailPurpose.Text = "Purpose: " & reader.GetString(7)
                        DetailStatus.Text = "Status: " & reader.GetString(8)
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
                Using cmd As New MySqlCommand("UPDATE reservations SET status = 'cancelled', updated_at = NOW() WHERE reservation_id = @id AND user_id = @user_id", conn)
                    cmd.Parameters.AddWithValue("@id", _reservationId)
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            LoadReservation()
        Catch ex As Exception
            DetailStatus.Text = ex.Message
        End Try
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        Session.CurrentUser = Nothing
        Close()
    End Sub

    Private Sub ReservationTabs_SelectionChanged(sender As Object, e As Controls.SelectionChangedEventArgs)
        If ReservationsDataGrid IsNot Nothing Then
            ReservationsDataGrid.Items.Refresh()
        End If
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
    End Sub

    Private Sub Close_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub
End Class