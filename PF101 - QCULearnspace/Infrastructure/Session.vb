Public Module Session
    Public Property CurrentUser As UserInfo
        Get
            Return ApplicationServices.Current.Session.CurrentUser
        End Get
        Set(value As UserInfo)
            ApplicationServices.Current.Session.CurrentUser = value
        End Set
    End Property

    Public Class UserInfo
        Public Property UserId As Integer
        Public Property FullName As String
        Public Property Name As PersonName
        Public Property LoginCode As String
        Public Property Role As String
    End Class
End Module
