Public Module Session
    Public CurrentUser As UserInfo = Nothing

    Public Class UserInfo
        Public Property UserId As Integer
        Public Property FullName As String
        Public Property Email As String
        Public Property Role As String
    End Class
End Module
