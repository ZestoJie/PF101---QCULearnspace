Public Interface IClassDetailsFilterService
    Function BuildMaterialFilter(searchText As String) As String
    Function BuildActivityFilter(searchText As String, statusFilter As String, now As DateTime) As String
    Function BuildSubmissionFilter(searchText As String,
                                   isInstructor As Boolean,
                                   activityId As Integer,
                                   showUngraded As Boolean,
                                   showGraded As Boolean) As String
    Function BuildStudentFilter(searchText As String) As String
    Function BuildStudentSort(sortField As String) As String
    Function BuildGradeFilter(searchText As String) As String
End Interface
