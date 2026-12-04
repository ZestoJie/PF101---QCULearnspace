Imports System.Windows.Controls

Partial Public Class QuizzesWindow
    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        DataContext = New QuizzesViewModel(ApplicationServices.Current.Database,
                                           ApplicationServices.Current.Session,
                                           ApplicationServices.Current.Navigation)
    End Sub
End Class
