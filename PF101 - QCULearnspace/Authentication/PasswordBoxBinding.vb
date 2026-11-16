Imports System.Runtime.CompilerServices
Imports System.Windows
Imports System.Windows.Controls

Public NotInheritable Class PasswordBoxBinding
    Private Shared ReadOnly BindingStates As New ConditionalWeakTable(Of PasswordBox, BindingState)()

    Public Shared ReadOnly BoundPasswordProperty As DependencyProperty =
        DependencyProperty.RegisterAttached("BoundPassword",
                                            GetType(String),
                                            GetType(PasswordBoxBinding),
                                            New FrameworkPropertyMetadata(String.Empty,
                                                                          FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                                                          AddressOf OnBoundPasswordChanged))

    Public Shared Function GetBoundPassword(element As DependencyObject) As String
        Return CStr(element.GetValue(BoundPasswordProperty))
    End Function

    Public Shared Sub SetBoundPassword(element As DependencyObject, value As String)
        element.SetValue(BoundPasswordProperty, value)
    End Sub

    Private Shared Sub OnBoundPasswordChanged(element As DependencyObject, e As DependencyPropertyChangedEventArgs)
        Dim passwordBox = TryCast(element, PasswordBox)
        If passwordBox Is Nothing Then Return

        Dim state = BindingStates.GetOrCreateValue(passwordBox)
        RemoveHandler passwordBox.PasswordChanged, AddressOf PasswordChanged
        If Not state.IsUpdating Then passwordBox.Password = If(e.NewValue, String.Empty).ToString()
        AddHandler passwordBox.PasswordChanged, AddressOf PasswordChanged
    End Sub

    Private Shared Sub PasswordChanged(sender As Object, e As RoutedEventArgs)
        Dim passwordBox = DirectCast(sender, PasswordBox)
        Dim state = BindingStates.GetOrCreateValue(passwordBox)
        state.IsUpdating = True
        SetBoundPassword(passwordBox, passwordBox.Password)
        state.IsUpdating = False
    End Sub

    Private Class BindingState
        Public Property IsUpdating As Boolean
    End Class
End Class
