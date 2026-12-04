Public Class SessionService
    Inherits ObservableObject

    Public Event ProfilePhotoChanged As EventHandler

    Private _currentUser As Session.UserInfo

    Public Property CurrentUser As Session.UserInfo
        Get
            Return _currentUser
        End Get
        Set(value As Session.UserInfo)
            SetProperty(_currentUser, value)
        End Set
    End Property

    Public Sub SetProfilePhoto(photo As System.Windows.Media.ImageSource)
        Dim user = CurrentUser
        If user Is Nothing Then Return

        user.ProfilePhoto = photo
        RaiseEvent ProfilePhotoChanged(Me, EventArgs.Empty)
    End Sub
End Class
