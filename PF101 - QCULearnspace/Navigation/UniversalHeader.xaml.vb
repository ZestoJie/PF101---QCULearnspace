Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.ComponentModel

Partial Public Class UniversalHeader
    Inherits UserControl

    Public Shared ReadOnly PageTitleProperty As DependencyProperty =
        DependencyProperty.Register(NameOf(PageTitle), GetType(String), GetType(UniversalHeader), New PropertyMetadata(String.Empty))

    Public Shared ReadOnly PageSubtitleProperty As DependencyProperty =
        DependencyProperty.Register(NameOf(PageSubtitle), GetType(String), GetType(UniversalHeader), New PropertyMetadata(String.Empty))

    Public Shared ReadOnly ProfilePhotoProperty As DependencyProperty =
        DependencyProperty.Register(NameOf(ProfilePhoto), GetType(ImageSource), GetType(UniversalHeader), New PropertyMetadata(Nothing))

    Public Sub New()
        InitializeComponent()
        AddHandler Loaded, AddressOf UniversalHeader_Loaded
    End Sub

    Public Property PageTitle As String
        Get
            Return CStr(GetValue(PageTitleProperty))
        End Get
        Set(value As String)
            SetValue(PageTitleProperty, value)
        End Set
    End Property

    Public Property ProfilePhoto As ImageSource
        Get
            Return DirectCast(GetValue(ProfilePhotoProperty), ImageSource)
        End Get
        Set(value As ImageSource)
            SetValue(ProfilePhotoProperty, value)
        End Set
    End Property

    Public Property PageSubtitle As String
        Get
            Return CStr(GetValue(PageSubtitleProperty))
        End Get
        Set(value As String)
            SetValue(PageSubtitleProperty, value)
        End Set
    End Property

    Private Sub UniversalHeader_Loaded(sender As Object, e As RoutedEventArgs)
        AddHandler ApplicationServices.Current.Session.PropertyChanged, AddressOf Session_PropertyChanged
        AddHandler ApplicationServices.Current.Session.ProfilePhotoChanged, AddressOf Session_ProfilePhotoChanged
        RefreshUserProfile()
    End Sub

    Private Sub Session_ProfilePhotoChanged(sender As Object, e As EventArgs)
        RefreshUserProfile()
    End Sub

    Private Sub Session_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
        If e.PropertyName = NameOf(SessionService.CurrentUser) Then RefreshUserProfile()
    End Sub

    Private Sub User_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
        If e.PropertyName = NameOf(Session.UserInfo.ProfilePhoto) Then RefreshUserProfile()
    End Sub

    Private Sub RefreshUserProfile()
        Dim user = ApplicationServices.Current.Session.CurrentUser
        If user IsNot Nothing Then
            RemoveHandler user.PropertyChanged, AddressOf User_PropertyChanged
            AddHandler user.PropertyChanged, AddressOf User_PropertyChanged

            If user.ProfilePhoto Is Nothing Then
                user.ProfilePhoto = ProfilePhotoStore.Load(user.UserId, ApplicationServices.Current.Database)
            End If
        End If

        UserNameText.Text = If(user Is Nothing, String.Empty, user.FullName)
        UserRoleText.Text = If(user Is Nothing, String.Empty, user.Role.ToUpperInvariant())
        ProfilePhoto = If(user Is Nothing, Nothing, user.ProfilePhoto)
        UserProfileImage.Source = ProfilePhoto
        UserProfileImage.Visibility = If(ProfilePhoto Is Nothing, Visibility.Collapsed, Visibility.Visible)
        UserAvatarIcon.Visibility = If(ProfilePhoto Is Nothing, Visibility.Visible, Visibility.Collapsed)
    End Sub

    Private Sub Profile_Click(sender As Object, e As RoutedEventArgs)
        If String.Equals(PageTitle, "Profile", StringComparison.OrdinalIgnoreCase) Then Return
        ApplicationServices.Current.Navigation.Navigate(New ProfileWindow())
    End Sub

    Private Sub Menu_Click(sender As Object, e As RoutedEventArgs)
        Dim parentWindow As Window = Window.GetWindow(Me)
        If parentWindow Is Nothing Then Return

        Dim navigation = FindVisualChild(Of MainNavigation)(parentWindow)
        If navigation IsNot Nothing Then
            navigation.ToggleSidebar()
            Return
        End If

        Dim facultyWindow = FindVisualChild(Of FacultyWindow)(parentWindow)
        If facultyWindow IsNot Nothing Then
            Dim facultyViewModel = TryCast(facultyWindow.DataContext, FacultyViewModel)
            If facultyViewModel IsNot Nothing Then facultyViewModel.ToggleSidebarCommand.Execute(Nothing)
            Return
        End If

        Dim adminWindow = FindVisualChild(Of AdminWindow)(parentWindow)
        If adminWindow IsNot Nothing Then adminWindow.ToggleSidebar()
    End Sub

    Private Function FindVisualChild(Of T As DependencyObject)(parent As DependencyObject) As T
        For index = 0 To VisualTreeHelper.GetChildrenCount(parent) - 1
            Dim child = VisualTreeHelper.GetChild(parent, index)
            Dim match = TryCast(child, T)
            If match IsNot Nothing Then Return match

            match = FindVisualChild(Of T)(child)
            If match IsNot Nothing Then Return match
        Next

        Return Nothing
    End Function
End Class
