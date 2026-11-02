Imports System
Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Reflection
Imports System.Windows
Imports System.Windows.Controls

Partial Public Class SubmissionsWindow

    Public Class Submission
        Public Property Student As String
        Public Property Activity As String
        Public Property Course As String
        Public Property Submitted As String
        Public Property Status As String
    End Class

    Private ReadOnly AllSubmissions As New ObservableCollection(Of Submission)

    Private Sub Filter_SelectionChanged(
        sender As Object,
        e As SelectionChangedEventArgs)

        If IsLoaded Then
            ApplyFilters()
        End If

    End Sub

    Private Sub SearchBox_TextChanged(
        sender As Object,
        e As TextChangedEventArgs)

        ApplyFilters()

    End Sub

    Private Sub ApplyFilters()

        Dim course As String = GetSelectedText(CourseFilter)
        Dim activity As String = GetSelectedText(TypeFilter)
        Dim status As String = GetSelectedText(StatusFilter)
        Dim search As String = SearchBox.Text.Trim()

        Dim results = AllSubmissions.Where(
            Function(s)
                Return (course = "All Courses" OrElse s.Course = course) AndAlso
                       (activity = "All Types" OrElse s.Activity = activity) AndAlso
                       (status = "All Status" OrElse s.Status = status) AndAlso
                       (search = "" OrElse
                        s.Student.IndexOf(
                            search,
                            StringComparison.OrdinalIgnoreCase) >= 0)
            End Function).ToList()

        SubmissionsGrid.ItemsSource = results

    End Sub

    Private Function GetSelectedText(combo As ComboBox) As String

        Dim item As ComboBoxItem =
            TryCast(combo.SelectedItem, ComboBoxItem)

        If item Is Nothing Then
            Return ""
        End If

        Return item.Content.ToString()

    End Function

    Private Sub View_Click(
        sender As Object,
        e As RoutedEventArgs)

        Dim button As Button = TryCast(sender, Button)

        If button Is Nothing Then
            Return
        End If

        Dim submission As Submission =
            TryCast(button.Tag, Submission)

        If submission Is Nothing Then
            Return
        End If

        MessageBox.Show(
            "Student: " & submission.Student & Environment.NewLine &
            "Activity: " & submission.Activity & Environment.NewLine &
            "Course: " & submission.Course & Environment.NewLine &
            "Submitted: " & submission.Submitted & Environment.NewLine &
            "Status: " & submission.Status,
            "Submission Details",
            MessageBoxButton.OK,
            MessageBoxImage.Information)

    End Sub

    Private Sub Logout_Click(
        sender As Object,
        e As RoutedEventArgs)

        AppNavigator.Logout(Me)

    End Sub

End Class