Imports System.Windows.Controls

Partial Public Class AssignmentsWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        DataContext = New AssignmentsViewModel(ApplicationServices.Current.Database,
                                               ApplicationServices.Current.Session,
                                               ApplicationServices.Current.Navigation)
    End Sub
End Class
