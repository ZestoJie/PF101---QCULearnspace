Imports System.Windows.Controls

Public Class AppShellViewModel
    Inherits ViewModelBase

    Private _currentView As UserControl

    Public Property CurrentView As UserControl
        Get
            Return _currentView
        End Get
        Set(value As UserControl)
            SetProperty(_currentView, value)
        End Set
    End Property
End Class
