Imports System.Windows
Imports System.Windows.Threading

Public Class ClassDetailsToastViewModel
    Inherits ViewModelBase

    Private ReadOnly _toastTimer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(50)}
    Private ReadOnly _clearStatusMessage As Action(Of String)
    Private _toastElapsed As TimeSpan
    Private _toastMessage As String
    Private _toastVisibility As Visibility = Visibility.Collapsed
    Private _toastOpacity As Double

    Public Sub New(clearStatusMessage As Action(Of String))
        If clearStatusMessage Is Nothing Then Throw New ArgumentNullException(NameOf(clearStatusMessage))
        _clearStatusMessage = clearStatusMessage
        AddHandler _toastTimer.Tick, AddressOf AdvanceToast
    End Sub

    Public Property ToastMessage As String
        Get
            Return _toastMessage
        End Get
        Private Set(value As String)
            SetProperty(_toastMessage, value)
        End Set
    End Property

    Public Property ToastVisibility As Visibility
        Get
            Return _toastVisibility
        End Get
        Private Set(value As Visibility)
            SetProperty(_toastVisibility, value)
        End Set
    End Property

    Public Property ToastOpacity As Double
        Get
            Return _toastOpacity
        End Get
        Private Set(value As Double)
            SetProperty(_toastOpacity, value)
        End Set
    End Property

    Public Sub ShowToast(message As String)
        _toastTimer.Stop()
        ToastMessage = message
        ToastOpacity = 1
        ToastVisibility = Visibility.Visible
        _toastElapsed = TimeSpan.Zero
        _clearStatusMessage(String.Empty)
        _toastTimer.Start()
    End Sub

    Private Sub AdvanceToast(sender As Object, e As EventArgs)
        _toastElapsed += _toastTimer.Interval
        If _toastElapsed.TotalSeconds <= 4 Then Return

        ToastOpacity = Math.Max(0, 1 - (_toastElapsed.TotalSeconds - 4))
        If _toastElapsed.TotalSeconds >= 5 Then
            _toastTimer.Stop()
            ToastVisibility = Visibility.Collapsed
            ToastMessage = String.Empty
            ToastOpacity = 0
        End If
    End Sub
End Class
