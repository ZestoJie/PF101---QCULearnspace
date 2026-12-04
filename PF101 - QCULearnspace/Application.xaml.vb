Partial Public Class App
    Inherits System.Windows.Application

    Private _singleInstanceMutex As Threading.Mutex

    Private Async Sub Application_Startup(sender As Object, e As StartupEventArgs)
        Dim isFirstInstance As Boolean
        _singleInstanceMutex = New Threading.Mutex(True, "Local\QCULearnspace.SingleInstance", isFirstInstance)
        If Not isFirstInstance Then
            Shutdown()
            Return
        End If

        AddHandler DispatcherUnhandledException, Sub(s, args)
                                                     System.Windows.MessageBox.Show(
                                                         "Unexpected error: " & args.Exception.Message & vbCrLf & vbCrLf &
                                                         args.Exception.GetType().FullName & vbCrLf &
                                                         args.Exception.StackTrace,
                                                         "Application Error", MessageBoxButton.OK, MessageBoxImage.Error)
                                                     args.Handled = True
                                                 End Sub
        WindowFullscreenBehavior.Initialize()

        Dim splash As New SplashWindow()
        MainWindow = splash
        splash.Show()
        Dim introTask = splash.PlayIntroAsync()

        Dim shell As New AppShellWindow()
        MainWindow = shell
        ApplicationServices.Current.Navigation.NavigateToLogin()
        shell.IsEnabled = False

        Await introTask
        shell.Show()
        Await splash.FadeOutAsync()
        splash.Close()
        shell.IsEnabled = True
        shell.Activate()
    End Sub

    Protected Overrides Sub OnExit(e As ExitEventArgs)
        If _singleInstanceMutex IsNot Nothing Then
            _singleInstanceMutex.Dispose()
            _singleInstanceMutex = Nothing
        End If
        MyBase.OnExit(e)
    End Sub

End Class
