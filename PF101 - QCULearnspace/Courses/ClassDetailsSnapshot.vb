Imports System.Data

Public NotInheritable Class ClassDetailsSnapshot
    Public Sub New(instructors As DataTable,
                   materials As DataTable,
                   announcements As DataTable,
                   activities As DataTable,
                   submissionAssignmentChoices As DataTable,
                   submissions As DataTable,
                   students As DataTable)
        Me.Instructors = instructors
        Me.Materials = materials
        Me.Announcements = announcements
        Me.Activities = activities
        Me.SubmissionAssignmentChoices = submissionAssignmentChoices
        Me.Submissions = submissions
        Me.Students = students
    End Sub

    Public ReadOnly Property Instructors As DataTable
    Public ReadOnly Property Materials As DataTable
    Public ReadOnly Property Announcements As DataTable
    Public ReadOnly Property Activities As DataTable
    Public ReadOnly Property SubmissionAssignmentChoices As DataTable
    Public ReadOnly Property Submissions As DataTable
    Public ReadOnly Property Students As DataTable
End Class
