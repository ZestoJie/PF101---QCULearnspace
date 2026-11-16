Public Class SessionService
    Inherits ObservableObject

    Private _currentUser As Session.UserInfo

    Public Property CurrentUser As Session.UserInfo
        Get
            Return _currentUser
        End Get
        Set(value As Session.UserInfo)
            SetProperty(_currentUser, value)
        End Set
    End Property
End Class
