
Imports System
Imports System.Collections.ObjectModel
Imports System.Reflection
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class FacultyBookingWindow

    Public Class Facility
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

        Facilities.Add(New Facility With {
            .Name = "Computer Laboratory",
            .Type = "Laboratory",
            .Capacity = 20,
            .Location = "Academic Building | 2nd Floor"
        })

        Facilities.Add(New Facility With {
            .Name = "Collaboration Room 2",
            .Type = "Collaboration Room",
            .Capacity = 10,
            .Location = "Library Building | 1st Floor"
        })

        Facilities.Add(New Facility With {
            .Name = "Lecture Hall",
            .Type = "Lecture Hall",
            .Capacity = 30,
            .Location = "Academic Building | 3rd Floor"
        })

        FacilityList.ItemsSource = Facilities

        If Facilities.Count > 0 Then
            FacilityList.SelectedIndex = 0
        End If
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
               facility.Name.IndexOf(
                   search,
                   StringComparison.OrdinalIgnoreCase) < 0 Then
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
           facility.Name.IndexOf(
               search, StringComparison.OrdinalIgnoreCase) < 0 Then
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

        AvailabilityText.Text =
            "Selected: " &
            BookingDatePicker.SelectedDate.Value.ToString("MMMM dd, yyyy") &
            Environment.NewLine &
            startTime.ToString("hh:mm tt") & " - " &
            endTime.ToString("hh:mm tt") &
            Environment.NewLine &
            "Demo only: actual availability is not connected to a database."

    End Sub

    Private Sub Reserve_Click(
        sender As Object,
        e As RoutedEventArgs)

        Dim startTime As DateTime
        Dim endTime As DateTime

        If Not ValidateBooking(startTime, endTime) Then Return

        MessageBox.Show(
            "Reservation Summary" & Environment.NewLine &
            "Facility: " & SelectedFacility.Name & Environment.NewLine &
            "Date: " &
            BookingDatePicker.SelectedDate.Value.ToString("MMMM dd, yyyy") &
            Environment.NewLine &
            "Time: " & startTime.ToString("hh:mm tt") &
            " - " & endTime.ToString("hh:mm tt") &
            Environment.NewLine & Environment.NewLine &
            "Demo only: reservation was not saved to a database.",
            "Faculty Booking",
            MessageBoxButton.OK,
            MessageBoxImage.Information)

    End Sub

    Private Sub Logout_Click(
        sender As Object,
        e As RoutedEventArgs)

        AppNavigator.Logout(Me)

    End Sub

End Class
