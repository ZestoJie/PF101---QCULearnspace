Imports System.ComponentModel
Imports System.Runtime.CompilerServices

Public MustInherit Class ObservableObject
    Implements INotifyPropertyChanged

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Protected Function SetProperty(Of T)(ByRef field As T,
                                         value As T,
                                         <CallerMemberName> Optional propertyName As String = Nothing) As Boolean
        If EqualityComparer(Of T).Default.Equals(field, value) Then Return False

        field = value
        OnPropertyChanged(propertyName)
        Return True
    End Function

    Protected Sub OnPropertyChanged(<CallerMemberName> Optional propertyName As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propertyName))
    End Sub
End Class

Public MustInherit Class ViewModelBase
    Inherits ObservableObject

    Private _isBusy As Boolean
    Private _errorMessage As String
    Private _statusMessage As String

    Public Property IsBusy As Boolean
        Get
            Return _isBusy
        End Get
        Set(value As Boolean)
            SetProperty(_isBusy, value)
        End Set
    End Property

    Public Property ErrorMessage As String
        Get
            Return _errorMessage
        End Get
        Set(value As String)
            SetProperty(_errorMessage, value)
        End Set
    End Property

    Public Property StatusMessage As String
        Get
            Return _statusMessage
        End Get
        Set(value As String)
            SetProperty(_statusMessage, value)
        End Set
    End Property
End Class
