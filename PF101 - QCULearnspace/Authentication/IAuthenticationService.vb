Public Interface IAuthenticationService
    Function Authenticate(loginCode As String, password As String) As (Success As Boolean, User As Session.UserInfo, ErrorMessage As String)
    Function CreateUser(name As PersonName, studentId As String, password As String, ByRef message As String) As Boolean
    Function ResetPassword(loginCode As String, newPassword As String, ByRef message As String) As Boolean
    Function ChangePassword(userId As Integer, currentPassword As String, newPassword As String, ByRef message As String) As Boolean
End Interface
