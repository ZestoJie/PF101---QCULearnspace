Partial Public Class ForgotPasswordView

    Inherits UserControl

    Public Sub New()
        InitializeComponent()
        Dim viewModel As New ForgotPasswordViewModel(ApplicationServices.Current.Authentication,
                                                      ApplicationServices.Current.Navigation)
        DataContext = viewModel
        AddHandler viewModel.PasswordResetSucceeded,
            Sub(sender, args)
                MessageBox.Show(viewModel.StatusMessage, "Success", MessageBoxButton.OK, MessageBoxImage.Information)
                ApplicationServices.Current.Navigation.NavigateToLogin()
            End Sub
    End Sub
End Class