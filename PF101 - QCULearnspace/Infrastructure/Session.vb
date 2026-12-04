Imports System.Windows.Media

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
        Inherits ObservableObject

        Private _profilePhoto As ImageSource

        Public Property UserId As Integer
        Public Property FullName As String
        Public Property Name As PersonName
        Public Property LoginCode As String
        Public Property Role As String

        Public Property ProfilePhoto As ImageSource
            Get
                Return _profilePhoto
            End Get
            Set(value As ImageSource)
                SetProperty(_profilePhoto, value)
            End Set
        End Property
    End Class
End Module
