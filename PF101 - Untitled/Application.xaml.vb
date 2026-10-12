Partial Public Class App
    Inherits System.Windows.Application

    Private Sub Application_Startup(sender As Object, e As StartupEventArgs)
        Dim login As New LoginWindow()
        MainWindow = login
        login.Show()
    End Sub

End Class
