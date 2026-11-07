Imports MySql.Data.MySqlClient

Public Interface IDbConnectionFactory
    ReadOnly Property ConnectionString As String
    Function CreateConnection() As MySqlConnection
End Interface
