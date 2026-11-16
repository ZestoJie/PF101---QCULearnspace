Public NotInheritable Class ApplicationServices
    Private Shared ReadOnly _current As New ApplicationServices()

    Public Shared ReadOnly Property Current As ApplicationServices
        Get
            Return _current
        End Get
    End Property

    Public ReadOnly Property Database As IDbConnectionFactory
    Public ReadOnly Property Authentication As IAuthenticationService
    Public ReadOnly Property Session As SessionService
    Public ReadOnly Property Navigation As INavigationService

    Private Sub New()
        Database = New DbConnectionFactory("Server=localhost;User ID=root;Password=;Database=QCULearnspace;SslMode=Disabled")
        Session = New SessionService()
        Authentication = New AuthenticationService(Database)
        Navigation = New WpfNavigationService()
    End Sub
End Class
