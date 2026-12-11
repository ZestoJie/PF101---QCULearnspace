Imports System.Collections.Generic

Public NotInheritable Class ClassDetailsFilterService
    Implements IClassDetailsFilterService

    Public Function BuildMaterialFilter(searchText As String) As String _
        Implements IClassDetailsFilterService.BuildMaterialFilter
        Dim search = EscapeSearch(searchText)
        If search.Length = 0 Then Return String.Empty
        Return $"Convert([Title], 'System.String') LIKE '%{search}%' OR Convert([Description], 'System.String') LIKE '%{search}%' OR Convert([FileName], 'System.String') LIKE '%{search}%' OR Convert([Uploaded By], 'System.String') LIKE '%{search}%'"
    End Function

    Public Function BuildActivityFilter(searchText As String, statusFilter As String, now As DateTime) As String _
        Implements IClassDetailsFilterService.BuildActivityFilter
        Dim search = EscapeSearch(searchText)
        Dim filters As New List(Of String)()

        If search.Length > 0 Then
            filters.Add($"(Convert([Title], 'System.String') LIKE '%{search}%' OR Convert([Description], 'System.String') LIKE '%{search}%' OR Convert([Type], 'System.String') LIKE '%{search}%' OR Convert([FileName], 'System.String') LIKE '%{search}%')")
        End If

        Dim dueDate = now.ToString("MM/dd/yyyy HH:mm:ss", Globalization.CultureInfo.InvariantCulture)
        Select Case statusFilter
            Case "Upcoming"
                filters.Add($"[Due Date] IS NOT NULL AND [Due Date] >= #{dueDate}# AND [IsCompleted] = false")
            Case "Past Due"
                filters.Add($"[Due Date] IS NOT NULL AND [Due Date] < #{dueDate}# AND [IsCompleted] = false")
            Case "Completed"
                filters.Add("[IsCompleted] = true")
        End Select

        Return String.Join(" AND ", filters)
    End Function

    Public Function BuildSubmissionFilter(searchText As String,
                                          isInstructor As Boolean,
                                          activityId As Integer,
                                          showUngraded As Boolean,
                                          showGraded As Boolean) As String _
        Implements IClassDetailsFilterService.BuildSubmissionFilter
        Dim search = EscapeSearch(searchText)
        Dim filters As New List(Of String)()

        If search.Length > 0 Then
            filters.Add(If(isInstructor,
                           $"Convert([Student], 'System.String') LIKE '%{search}%'",
                           $"Convert([Assignment], 'System.String') LIKE '%{search}%'") )
        End If

        If isInstructor AndAlso activityId > 0 Then filters.Add("ActivityId = " & activityId.ToString(Globalization.CultureInfo.InvariantCulture))

        If isInstructor Then
            If showUngraded AndAlso Not showGraded Then
                filters.Add("([Status] IS NULL OR [Status] <> 'graded')")
            ElseIf showGraded AndAlso Not showUngraded Then
                filters.Add("[Status] = 'graded'")
            ElseIf Not showUngraded AndAlso Not showGraded Then
                filters.Add("[SubmissionId] < 0")
            End If
        End If

        Return String.Join(" AND ", filters)
    End Function

    Public Function BuildStudentFilter(searchText As String) As String _
        Implements IClassDetailsFilterService.BuildStudentFilter
        Dim search = EscapeSearch(searchText)
        If search.Length = 0 Then Return String.Empty
        Return $"Convert([Student], 'System.String') LIKE '%{search}%'"
    End Function

    Public Function BuildStudentSort(sortField As String) As String _
        Implements IClassDetailsFilterService.BuildStudentSort
        Dim sortColumn = If(sortField = "First Name", "FirstName",
                            If(sortField = "Middle Name", "MiddleName", "LastName"))
        Return sortColumn & " ASC, FirstName ASC, MiddleName ASC, LastName ASC"
    End Function

    Public Function BuildGradeFilter(searchText As String) As String _
        Implements IClassDetailsFilterService.BuildGradeFilter
        Dim search = EscapeSearch(searchText)
        If search.Length = 0 Then Return String.Empty
        Return $"Convert([Student], 'System.String') LIKE '%{search}%'"
    End Function

    Private Shared Function EscapeSearch(searchText As String) As String
        Return If(searchText, String.Empty).Trim().Replace("'", "''")
    End Function
End Class
