Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class AnnouncementsWindow
    Inherits Window

    Private ReadOnly announcementList As New ObservableCollection(Of Announcement)()

    Public Sub New()
        InitializeComponent()

        ' Sample announcement data
        announcementList.Add(New Announcement With {
            .Course = "CC101 - Introduction to Computing",
            .Title = "Class Suspension (September 10)",
            .Author = "Prof. Bernabe",
            .AnnouncementDate = "Sept. 11, 2026",
            .Status = "Active"
        })

        announcementList.Add(New Announcement With {
            .Course = "CC101 - Introduction to Computing",
            .Title = "Project Guidelines",
            .Author = "Prof. Soriano",
            .AnnouncementDate = "Sept. 16, 2026",
            .Status = "Active"
        })

        announcementList.Add(New Announcement With {
            .Course = "CC101 - Introduction to Computing",
            .Title = "Midterm Schedule",
            .Author = "Prof. Nadera",
            .AnnouncementDate = "Sept. 12, 2026",
            .Status = "Active"
        })

        announcementList.Add(New Announcement With {
            .Course = "CC101 - Introduction to Computing",
            .Title = "Midterm Schedule",
            .Author = "Prof. Jumoc",
            .AnnouncementDate = "Sept. 15, 2026",
            .Status = "Active"
        })

        ' Populate the status filter through a separate ComboBox
        ' if you add one to the XAML in the future.

        AnnouncementsDataGrid.ItemsSource = announcementList

        AddHandler CourseFilterComboBox.SelectionChanged,
            AddressOf Filters_Changed

    End Sub

    ' Announcement model
    Public Class Announcement
        Public Property Course As String
        Public Property Title As String
        Public Property Author As String
        Public Property AnnouncementDate As String
        Public Property Status As String
    End Class

    ' Search and filter announcements
    Private Sub Filters_Changed(sender As Object, e As RoutedEventArgs)

        Dim searchText As String = SearchTextBox.Text.Trim()

        Dim selectedCourse As String = "All Courses"

        If TypeOf CourseFilterComboBox.SelectedItem Is ComboBoxItem Then
            selectedCourse = DirectCast(
                CourseFilterComboBox.SelectedItem,
                ComboBoxItem
            ).Content.ToString()
        End If

        Dim filteredAnnouncements = announcementList.Where(
            Function(a)

                Dim matchesSearch As Boolean =
                    String.IsNullOrWhiteSpace(searchText) OrElse
                    a.Title.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    a.Author.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    a.Course.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    a.Status.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0

                Dim matchesCourse As Boolean =
                    selectedCourse = "All Courses" OrElse
                    a.Course = selectedCourse

                Return matchesSearch AndAlso matchesCourse

            End Function
        ).ToList()

        AnnouncementsDataGrid.ItemsSource = filteredAnnouncements

    End Sub

    ' Create announcement button
    Private Sub CreateAnnouncement_Click(
        sender As Object,
        e As RoutedEventArgs
    )

        MessageBox.Show(
            "Create Announcement clicked!",
            "Announcements",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        )

    End Sub

    ' Edit announcement button
    Private Sub EditAnnouncement_Click(
        sender As Object,
        e As RoutedEventArgs
    )

        Dim selectedAnnouncement =
            TryCast(AnnouncementsDataGrid.SelectedItem, Announcement)

        If selectedAnnouncement Is Nothing Then
            MessageBox.Show("Please select an announcement first.")
            Return
        End If

        MessageBox.Show(
            "Selected announcement: " & selectedAnnouncement.Title,
            "Edit Announcement",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        )

    End Sub

    ' Attachment button
    Private Sub Attachment_Click(
        sender As Object,
        e As RoutedEventArgs
    )

        Dim selectedAnnouncement =
            TryCast(AnnouncementsDataGrid.SelectedItem, Announcement)

        If selectedAnnouncement Is Nothing Then
            MessageBox.Show("Please select an announcement first.")
            Return
        End If

        MessageBox.Show(
            "Attachment for: " & selectedAnnouncement.Title,
            "Announcement Attachment",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        )

    End Sub

End Class