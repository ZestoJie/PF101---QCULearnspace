
Imports System
Imports System.Collections.ObjectModel
Imports System.Reflection
Imports System.Data
Imports System.Windows
Imports System.Windows.Controls
Imports MySql.Data.MySqlClient

Partial Public Class FacultyBookingWindow

    Public Class Facility
        Public Property Id As Integer
        Public Property Name As String
        Public Property Type As String
        Public Property Capacity As Integer
        Public Property Location As String

        Public ReadOnly Property Info As String
            Get
                Return "Type: " & Type &
                       " | Capacity: " & Capacity.ToString()
            End Get
        End Property
    End Class

    Private ReadOnly Facilities As New ObservableCollection(Of Facility)
    Private SelectedFacility As Facility

    Public Sub New()
        InitializeComponent()
        FacilityList.ItemsSource = Facilities
        LoadActiveFacilities()
    End Sub

    Private Sub LoadActiveFacilities()
        Try
            Facilities.Clear()
            SelectedFacility = Nothing
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("SELECT facility_id, name, type, capacity, location FROM facilities WHERE is_active = 1 ORDER BY name", conn)
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            Facilities.Add(New Facility With {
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

            If Facilities.Count > 0 Then
                FacilityList.SelectedIndex = 0
            Else
                Dim emptyStateText As TextBlock = TryCast(FindName("DetailName"), TextBlock)
                Dim availabilityStatus As TextBlock = TryCast(FindName("AvailabilityText"), TextBlock)
                emptyStateText.Text = "No active facilities available"
                availabilityStatus.Text = "There are currently no facilities available for booking."
            End If
        Catch ex As Exception
            AvailabilityText.Text = "Unable to load active facilities: " & ex.Message
        End Try
    End Sub

    Private Sub FilterFacilities(typeItem As ComboBoxItem)

        Dim search As String = SearchBox.Text.Trim()
        Dim selectedType As String = "All Types"

        If typeItem IsNot Nothing Then
            selectedType = typeItem.Content.ToString()
        End If

        Dim filtered As New ObservableCollection(Of Facility)

        For Each facility As Facility In Facilities

            If selectedType <> "All Types" AndAlso
               facility.Type <> selectedType Then
                Continue For
            End If

            If search <> "" AndAlso
               facility.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 AndAlso
               facility.Type.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 AndAlso
               facility.Location.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 Then
                Continue For
            End If

            filtered.Add(facility)

        Next

        FacilityList.ItemsSource = filtered

        If filtered.Count > 0 Then
            FacilityList.SelectedIndex = 0
        Else
            SelectedFacility = Nothing
            DetailName.Text = "No facility found"
            DetailType.Text = "• Type: -"
            DetailCapacity.Text = "• Capacity: -"
            DetailLocation.Text = "• Location: -"
            AvailabilityText.Text = ""
        End If

    End Sub

    Private Sub SearchBox_TextChanged(
        sender As Object,
        e As TextChangedEventArgs)

        FilterFacilities()

    End Sub

    Private Sub TypeFilter_SelectionChanged(
        sender As Object,
        e As SelectionChangedEventArgs)

        If IsLoaded Then
            FilterFacilities()
        End If

    End Sub

    Private Sub FilterFacilities()

        Dim search As String = SearchBox.Text.Trim()
        Dim selectedType As String = "All Types"

        Dim typeItem As ComboBoxItem =
        DirectCast(TypeFilter.SelectedItem, ComboBoxItem)

        If typeItem IsNot Nothing Then
            selectedType = typeItem.Content.ToString()
        End If

        Dim filtered As New ObservableCollection(Of Facility)

        For Each facility As Facility In Facilities

            If selectedType <> "All Types" AndAlso
           facility.Type <> selectedType Then
                Continue For
            End If

            If search <> "" AndAlso
           facility.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 AndAlso
           facility.Type.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 AndAlso
           facility.Location.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 Then
                Continue For
            End If

            filtered.Add(facility)

        Next

        FacilityList.ItemsSource = filtered

        If filtered.Count > 0 Then
            FacilityList.SelectedIndex = 0
        Else
            SelectedFacility = Nothing
            DetailName.Text = "No facility found"
            DetailType.Text = "• Type: -"
            DetailCapacity.Text = "• Capacity: -"
            DetailLocation.Text = "• Location: -"
            AvailabilityText.Text = ""
        End If

    End Sub

    Private Sub FacilityList_SelectionChanged(
        sender As Object,
        e As SelectionChangedEventArgs)

        Dim facility As Facility =
            TryCast(FacilityList.SelectedItem, Facility)

        If facility IsNot Nothing Then
            ShowFacility(facility)
        End If

    End Sub

    Private Sub ViewFacility_Click(
        sender As Object,
        e As RoutedEventArgs)

        Dim btn As Button = TryCast(sender, Button)

        If btn Is Nothing Then Return

        Dim facility As Facility = TryCast(btn.Tag, Facility)

        If facility IsNot Nothing Then
            FacilityList.SelectedItem = facility
            ShowFacility(facility)
        End If

    End Sub

    Private Sub ShowFacility(facility As Facility)

        SelectedFacility = facility

        DetailName.Text = facility.Name
        DetailType.Text = "• Type: " & facility.Type
        DetailCapacity.Text = "• Capacity: " &
                              facility.Capacity.ToString()
        DetailLocation.Text = "• Location: " & facility.Location
        AvailabilityText.Text = ""

    End Sub

    Private Function ValidateBooking(
        ByRef startTime As DateTime,
        ByRef endTime As DateTime) As Boolean

        If SelectedFacility Is Nothing Then
            MessageBox.Show("Please select a facility.")
            Return False
        End If

        If Not BookingDatePicker.SelectedDate.HasValue Then
            MessageBox.Show("Please select a date.")
            Return False
        End If

        If BookingDatePicker.SelectedDate.Value.Date < Date.Today Then
            MessageBox.Show("Please select today or a future date.")
            Return False
        End If

        Dim startItem As ComboBoxItem =
            TryCast(StartTimeCombo.SelectedItem, ComboBoxItem)

        Dim endItem As ComboBoxItem =
            TryCast(EndTimeCombo.SelectedItem, ComboBoxItem)

        If startItem Is Nothing OrElse endItem Is Nothing Then
            MessageBox.Show("Please select the start and end times.")
            Return False
        End If

        If Not DateTime.TryParse(
            startItem.Content.ToString(), startTime) Then
            MessageBox.Show("Invalid start time.")
            Return False
        End If

        If Not DateTime.TryParse(
            endItem.Content.ToString(), endTime) Then
            MessageBox.Show("Invalid end time.")
            Return False
        End If

        If endTime.TimeOfDay <= startTime.TimeOfDay Then
            MessageBox.Show("End time must be later than start time.")
            Return False
        End If

        Return True

    End Function

    Private Sub CheckAvailability_Click(
        sender As Object,
        e As RoutedEventArgs)

        Dim startTime As DateTime
        Dim endTime As DateTime

        If Not ValidateBooking(startTime, endTime) Then Return
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using activeCmd As New MySqlCommand("SELECT COUNT(*) FROM facilities WHERE facility_id = @facility_id AND is_active = 1", conn)
                    activeCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                    If Convert.ToInt32(activeCmd.ExecuteScalar()) = 0 Then
                        AvailabilityText.Text = "This facility is no longer active. Refresh the booking screen and try again."
                        LoadActiveFacilities()
                        Return
                    End If
                End Using

                Using conflictCmd As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility_id AND reservation_date = @reservation_date AND status IN ('pending', 'approved') AND start_time < @end_time AND end_time > @start_time", conn)
                    conflictCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                    conflictCmd.Parameters.AddWithValue("@reservation_date", BookingDatePicker.SelectedDate.Value.Date)
                    conflictCmd.Parameters.AddWithValue("@start_time", startTime.TimeOfDay)
                    conflictCmd.Parameters.AddWithValue("@end_time", endTime.TimeOfDay)
                    If Convert.ToInt32(conflictCmd.ExecuteScalar()) > 0 Then
                        AvailabilityText.Text = "This facility is already requested or approved for that time. Choose another slot."
                        Return
                    End If
                End Using
            End Using

            AvailabilityText.Text = "Available for " & BookingDatePicker.SelectedDate.Value.ToString("MMMM d, yyyy") &
                                    " from " & startTime.ToString("hh:mm tt") & " to " & endTime.ToString("hh:mm tt") &
                                    ". Your request will be sent to an administrator for approval."
        Catch ex As Exception
            AvailabilityText.Text = "Unable to check availability: " & ex.Message
        End Try

    End Sub

    Private Sub Reserve_Click(
        sender As Object,
        e As RoutedEventArgs)

        Dim startTime As DateTime
        Dim endTime As DateTime

        If Not ValidateBooking(startTime, endTime) Then Return
        Dim purposeInput As TextBox = TryCast(FindName("PurposeBox"), TextBox)
        If Session.CurrentUser Is Nothing Then
            MessageBox.Show("Please sign in before submitting a reservation.", "Sign in required", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If String.IsNullOrWhiteSpace(purposeInput.Text) Then
            MessageBox.Show("Enter the purpose of the reservation.", "Purpose required", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If BookingDatePicker.SelectedDate.Value.Date = Date.Today AndAlso startTime.TimeOfDay <= DateTime.Now.TimeOfDay Then
            MessageBox.Show("Choose a start time that has not passed.", "Invalid time", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using transaction As MySqlTransaction = conn.BeginTransaction()
                    Using facilityLock As New MySqlCommand("SELECT facility_id FROM facilities WHERE facility_id = @facility_id AND is_active = 1 FOR UPDATE", conn, transaction)
                        facilityLock.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                        If facilityLock.ExecuteScalar() Is Nothing Then Throw New InvalidOperationException("This facility is no longer active.")
                    End Using

                    Using conflictCmd As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility_id AND reservation_date = @reservation_date AND status IN ('pending', 'approved') AND start_time < @end_time AND end_time > @start_time", conn, transaction)
                        conflictCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                        conflictCmd.Parameters.AddWithValue("@reservation_date", BookingDatePicker.SelectedDate.Value.Date)
                        conflictCmd.Parameters.AddWithValue("@start_time", startTime.TimeOfDay)
                        conflictCmd.Parameters.AddWithValue("@end_time", endTime.TimeOfDay)
                        If Convert.ToInt32(conflictCmd.ExecuteScalar()) > 0 Then Throw New InvalidOperationException("This facility is already requested or approved for that time.")
                    End Using

                    Using insertCmd As New MySqlCommand("INSERT INTO reservations (facility_id, user_id, reservation_date, start_time, end_time, purpose, status, created_at, updated_at) VALUES (@facility_id, @user_id, @reservation_date, @start_time, @end_time, @purpose, 'pending', NOW(), NOW())", conn, transaction)
                        insertCmd.Parameters.AddWithValue("@facility_id", SelectedFacility.Id)
                        insertCmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                        insertCmd.Parameters.AddWithValue("@reservation_date", BookingDatePicker.SelectedDate.Value.Date)
                        insertCmd.Parameters.AddWithValue("@start_time", startTime.TimeOfDay)
                        insertCmd.Parameters.AddWithValue("@end_time", endTime.TimeOfDay)
                        insertCmd.Parameters.AddWithValue("@purpose", purposeInput.Text.Trim())
                        insertCmd.ExecuteNonQuery()
                    End Using
                    transaction.Commit()
                End Using
            End Using

            AvailabilityText.Text = "Reservation request submitted and pending administrator approval."
            purposeInput.Clear()
            MessageBox.Show("Your reservation request was submitted. An administrator must approve it before it is confirmed.", "Request submitted", MessageBoxButton.OK, MessageBoxImage.Information)
        Catch ex As Exception
            AvailabilityText.Text = "Unable to submit reservation: " & ex.Message
            MessageBox.Show(AvailabilityText.Text, "Reservation not submitted", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try

    End Sub

    Private Sub Logout_Click(
        sender As Object,
        e As RoutedEventArgs)

        AppNavigator.Logout(Me)

    End Sub

End Class
