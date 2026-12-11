Public NotInheritable Class SubmissionFile
    Public Sub New(fileName As String, data As Byte())
        Me.FileName = If(fileName, String.Empty)
        Me.Data = If(data Is Nothing, Nothing, DirectCast(data.Clone(), Byte()))
    End Sub

    Public ReadOnly Property FileName As String
    Public ReadOnly Property Data As Byte()
End Class
