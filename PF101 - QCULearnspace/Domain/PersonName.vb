Imports System.Linq

Public Class PersonName
    Inherits ObservableObject

    Private _firstName As String
    Private _middleName As String
    Private _lastName As String

    Public Property FirstName As String
        Get
            Return _firstName
        End Get
        Set(value As String)
            If SetProperty(_firstName, If(value, String.Empty).Trim()) Then OnPropertyChanged(NameOf(DisplayName))
        End Set
    End Property

    Public Property MiddleName As String
        Get
            Return _middleName
        End Get
        Set(value As String)
            If SetProperty(_middleName, If(value, String.Empty).Trim()) Then OnPropertyChanged(NameOf(DisplayName))
        End Set
    End Property

    Public Property LastName As String
        Get
            Return _lastName
        End Get
        Set(value As String)
            If SetProperty(_lastName, If(value, String.Empty).Trim()) Then OnPropertyChanged(NameOf(DisplayName))
        End Set
    End Property

    Public ReadOnly Property DisplayName As String
        Get
            Return String.Join(" ", {If(FirstName, String.Empty).Trim(),
                                      If(MiddleName, String.Empty).Trim(),
                                      If(LastName, String.Empty).Trim()}.
                                      Where(Function(part) part.Length > 0))
        End Get
    End Property

    Public Shared Function FromDisplayName(displayName As String) As PersonName
        Dim parts = If(displayName, String.Empty).Split(New Char() {" "c, ChrW(9), ChrW(10), ChrW(13)},
                                                         StringSplitOptions.RemoveEmptyEntries)
        Dim personName As New PersonName()
        If parts.Length > 0 Then personName.FirstName = parts(0)
        If parts.Length > 1 Then personName.LastName = parts(parts.Length - 1)
        If parts.Length > 2 Then personName.MiddleName = String.Join(" ", parts.Skip(1).Take(parts.Length - 2))
        Return personName
    End Function
End Class
