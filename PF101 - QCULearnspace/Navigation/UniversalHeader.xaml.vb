Imports System.Windows
Imports System.Windows.Controls

Partial Public Class UniversalHeader
    Inherits UserControl

    Public Shared ReadOnly PageTitleProperty As DependencyProperty =
        DependencyProperty.Register(NameOf(PageTitle), GetType(String), GetType(UniversalHeader), New PropertyMetadata(String.Empty))

    Public Shared ReadOnly PageSubtitleProperty As DependencyProperty =
        DependencyProperty.Register(NameOf(PageSubtitle), GetType(String), GetType(UniversalHeader), New PropertyMetadata(String.Empty))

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

    Public Property PageSubtitle As String
        Get
            Return CStr(GetValue(PageSubtitleProperty))
        End Get
        Set(value As String)
            SetValue(PageSubtitleProperty, value)
        End Set
    End Property

    Private Sub UniversalHeader_Loaded(sender As Object, e As RoutedEventArgs)
        Dim user = ApplicationServices.Current.Session.CurrentUser
        UserNameText.Text = If(user Is Nothing, String.Empty, user.FullName)
        UserRoleText.Text = If(user Is Nothing, String.Empty, user.Role.ToUpperInvariant())
    End Sub

    Private Sub Profile_Click(sender As Object, e As RoutedEventArgs)
        If String.Equals(PageTitle, "Profile", StringComparison.OrdinalIgnoreCase) Then Return
        ApplicationServices.Current.Navigation.ShowDialog(New ProfileWindow())
    End Sub
End Class
