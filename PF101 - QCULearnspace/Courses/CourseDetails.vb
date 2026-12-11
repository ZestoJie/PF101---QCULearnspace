Public NotInheritable Class CourseDetails
    Public Sub New(courseId As Integer,
                   courseCode As String,
                   title As String,
                   inviteCode As String,
                   description As String,
                   instructorName As String,
                   instructorId As Integer,
                   imageBytes As Byte())
        If courseId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(courseId))

        Me.CourseId = courseId
        Me.CourseCode = If(courseCode, String.Empty)
        Me.Title = If(title, String.Empty)
        Me.InviteCode = If(inviteCode, String.Empty)
        Me.Description = If(description, String.Empty)
        Me.InstructorName = If(instructorName, String.Empty)
        Me.InstructorId = instructorId
        Me.ImageBytes = If(imageBytes Is Nothing, Nothing, DirectCast(imageBytes.Clone(), Byte()))
    End Sub

    Public ReadOnly Property CourseId As Integer
    Public ReadOnly Property CourseCode As String
    Public ReadOnly Property Title As String
    Public ReadOnly Property InviteCode As String
    Public ReadOnly Property Description As String
    Public ReadOnly Property InstructorName As String
    Public ReadOnly Property InstructorId As Integer
    Public ReadOnly Property ImageBytes As Byte()
End Class
