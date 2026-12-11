Public NotInheritable Class SubmissionFile
    Public Sub New(fileName As String, data As Byte(), storagePath As String)
        Me.FileName = If(fileName, String.Empty)
        Me.Data = If(data Is Nothing, Nothing, DirectCast(data.Clone(), Byte()))
        Me.StoragePath = If(storagePath, String.Empty)
    End Sub

    Public ReadOnly Property FileName As String
    Public ReadOnly Property Data As Byte()
    Public ReadOnly Property StoragePath As String
End Class
