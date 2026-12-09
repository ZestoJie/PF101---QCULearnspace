Imports System.Windows.Controls

Partial Public Class CalendarWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        DataContext = New CalendarViewModel(ApplicationServices.Current.Database,
                                            ApplicationServices.Current.Session,
                                            ApplicationServices.Current.Navigation)
    End Sub

    Private Sub ComboBox_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)

    End Sub
End Class