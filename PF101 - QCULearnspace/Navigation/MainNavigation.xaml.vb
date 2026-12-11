Imports System.IO
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Partial Public Class MainNavigation
    Inherits UserControl

    Public Shared ReadOnly CurrentPageProperty As DependencyProperty =
        DependencyProperty.Register(
            NameOf(CurrentPage),
            GetType(String),
            GetType(MainNavigation),
            New PropertyMetadata("Dashboard", AddressOf OnCurrentPageChanged))

    Public Sub New()
        InitializeComponent()
        AddHandler Loaded, AddressOf MainNavigation_Loaded
    End Sub

    Public Property CurrentPage As String
        Get
            Return CStr(GetValue(CurrentPageProperty))
        End Get
        Set(value As String)
            SetValue(CurrentPageProperty, value)
        End Set
    End Property

    Private Shared Sub OnCurrentPageChanged(
        sender As DependencyObject,
        e As DependencyPropertyChangedEventArgs)

        Dim navigation = TryCast(sender, MainNavigation)
        If navigation IsNot Nothing Then
            navigation.UpdateSelection()
        End If
    End Sub

    Private Sub MainNavigation_Loaded(sender As Object, e As RoutedEventArgs)
        LoadSidebarBackground()
        LoadSidebarLogo()

        Dim user = ApplicationServices.Current.Session.CurrentUser
        PortalTitleText.Text =
            If(user Is Nothing,
               "LEARNING PORTAL",
               If(user.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase),
                  "FACULTY PORTAL",
                  "STUDENT PORTAL"))

        AssignmentsButton.Visibility =
            If(user IsNot Nothing AndAlso
               user.Role.Equals("student", StringComparison.OrdinalIgnoreCase),
               Visibility.Visible,
               Visibility.Collapsed)

        QuizzesButton.Visibility =
            If(user IsNot Nothing AndAlso
               user.Role.Equals("student", StringComparison.OrdinalIgnoreCase),
               Visibility.Visible,
               Visibility.Collapsed)

        UpdateSelection()
    End Sub

    Private Sub LoadSidebarBackground()
        Dim sidebarBackground = TryCast(FindName("SidebarBackground"), Image)
        If sidebarBackground Is Nothing Then
            Return
        End If

        Dim backgroundPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assetski",
            "QCUGate.jpg")

        If Not File.Exists(backgroundPath) Then
            Return
        End If

        Try
            Dim bitmap As New BitmapImage()
            bitmap.BeginInit()
            bitmap.CacheOption = BitmapCacheOption.OnLoad
            bitmap.UriSource = New Uri(backgroundPath, UriKind.Absolute)
            bitmap.EndInit()

            sidebarBackground.Source = bitmap
        Catch
            sidebarBackground.Source = Nothing
        End Try
    End Sub

    Private Sub LoadSidebarLogo()
        Dim logoPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assetski",
            "QcuLS_LOGO.png")

        If Not File.Exists(logoPath) Then
            Return
        End If

        Try
            Dim bitmap As New BitmapImage()
            bitmap.BeginInit()
            bitmap.CacheOption = BitmapCacheOption.OnLoad
            bitmap.UriSource = New Uri(logoPath, UriKind.Absolute)
            bitmap.EndInit()

            SidebarLogo.Source = bitmap
            SidebarLogo.Visibility = Visibility.Visible
            LogoFallback.Visibility = Visibility.Collapsed
        Catch
            SidebarLogo.Source = Nothing
            SidebarLogo.Visibility = Visibility.Collapsed
            LogoFallback.Visibility = Visibility.Visible
        End Try
    End Sub

    Private Sub UpdateSelection()
        If DashboardButton Is Nothing Then Return

        For Each button In {
            DashboardButton,
            ClassesButton,
            CalendarButton,
            AssignmentsButton,
            QuizzesButton,
            ProfileButton
        }
            Dim selected = String.Equals(
                button.Tag.ToString(),
                CurrentPage,
                StringComparison.OrdinalIgnoreCase)

            button.Background =
                If(selected,
                   CType(FindResource("BrandGoldBrush"), Media.Brush),
                   Media.Brushes.Transparent)

            button.Foreground =
                If(selected,
                   CType(FindResource("BrandDarkNavyBrush"), Media.Brush),
                   Media.Brushes.White)

            button.FontWeight =
                If(selected, FontWeights.Bold, FontWeights.Normal)
        Next
    End Sub

    Public Sub ToggleSidebar()
        Dim parentGrid =
            TryCast(System.Windows.Media.VisualTreeHelper.GetParent(Me), Grid)

        If parentGrid Is Nothing Then Return

        Dim columnIndex = Grid.GetColumn(Me)
        If columnIndex >= parentGrid.ColumnDefinitions.Count Then Return

        Dim column = parentGrid.ColumnDefinitions(columnIndex)

        If Visibility = Visibility.Visible Then
            Visibility = Visibility.Collapsed
            column.Width = New GridLength(0)
        Else
            Visibility = Visibility.Visible
            column.Width = New GridLength(215)
        End If
    End Sub

    Private Sub Dashboard_Click(sender As Object, e As RoutedEventArgs)
        ApplicationServices.Current.Navigation.NavigateHome()
        CloseDialogWindow()
    End Sub

    Private Sub Classes_Click(sender As Object, e As RoutedEventArgs)
        ApplicationServices.Current.Navigation.Navigate(New CoursesWindow())
        CloseDialogWindow()
    End Sub

    Private Sub Calendar_Click(sender As Object, e As RoutedEventArgs)
        ApplicationServices.Current.Navigation.Navigate(New CalendarWindow())
        CloseDialogWindow()
    End Sub

    Private Sub Assignments_Click(sender As Object, e As RoutedEventArgs)
        ApplicationServices.Current.Navigation.Navigate(New AssignmentsWindow())
        CloseDialogWindow()
    End Sub

    Private Sub Quizzes_Click(sender As Object, e As RoutedEventArgs)
        ApplicationServices.Current.Navigation.Navigate(New QuizzesWindow())
        CloseDialogWindow()
    End Sub

    Private Sub Profile_Click(sender As Object, e As RoutedEventArgs)
        If Not String.Equals(
            CurrentPage,
            "Profile",
            StringComparison.OrdinalIgnoreCase) Then

            ApplicationServices.Current.Navigation.Navigate(New ProfileWindow())
        End If
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        ApplicationServices.Current.Session.CurrentUser = Nothing
        ApplicationServices.Current.Navigation.NavigateToLogin()
        CloseDialogWindow()
    End Sub

    Private Sub CloseDialogWindow()
        Dim parentWindow = Window.GetWindow(Me)

        If parentWindow IsNot Nothing AndAlso
           Not ReferenceEquals(parentWindow, Application.Current.MainWindow) Then
            parentWindow.Close()
        End If
    End Sub
End Class