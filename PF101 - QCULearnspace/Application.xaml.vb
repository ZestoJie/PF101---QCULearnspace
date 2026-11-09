Partial Public Class App
    Inherits System.Windows.Application

    Private Sub Application_Startup(sender As Object, e As StartupEventArgs)
        AddHandler DispatcherUnhandledException, Sub(s, args)
                                                     System.Windows.MessageBox.Show(
                                                         "Unexpected error: " & args.Exception.Message & vbCrLf & vbCrLf &
                                                         args.Exception.GetType().FullName & vbCrLf &
                                                         args.Exception.StackTrace,
                                                         "Application Error", MessageBoxButton.OK, MessageBoxImage.Error)
                                                     args.Handled = True
                                                 End Sub
        WindowFullscreenBehavior.Initialize()
        Dim shell As New AppShellWindow()
        MainWindow = shell
        ApplicationServices.Current.Navigation.NavigateToLogin()
        shell.Show()
    End Sub

End Class
