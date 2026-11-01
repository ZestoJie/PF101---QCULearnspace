Imports MySql.Data.MySqlClient
Imports System.Windows

Partial Public Class ReservationDetailWindow
    Inherits Window

    Private ReadOnly _reservationId As Integer
    Private ReadOnly FacilityText As Object
    Private ReadOnly FacilityInfoText As Object
    Private ReadOnly BookingInfoText As Object
    Private ReadOnly StatusText As Object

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
                        FacilityText.Text = reader.GetString(0)
                        FacilityInfoText.Text = "Type: " & reader.GetString(1) & Environment.NewLine & "Capacity: " & reader.GetValue(2).ToString() & Environment.NewLine & "Location: " & reader.GetString(3)
                        BookingInfoText.Text = "Date: " & reader.GetDateTime(4).ToString("MMMM d, yyyy") & Environment.NewLine & "Time: " & reader.GetValue(5).ToString() & " - " & reader.GetValue(6).ToString() & Environment.NewLine & "Purpose: " & reader.GetString(7)
                        StatusText.Text = "Status: " & reader.GetString(8)
                    End Using
                End Using
            End Using
        Catch ex As Exception
            StatusText.Text = ex.Message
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
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub Close_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub
End Class