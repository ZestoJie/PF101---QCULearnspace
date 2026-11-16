Imports MySql.Data.MySqlClient

Public Class DbConnectionFactory
    Implements IDbConnectionFactory

    Private ReadOnly _connectionString As String

    Public Sub New(connectionString As String)
        If String.IsNullOrWhiteSpace(connectionString) Then Throw New ArgumentException("A connection string is required.", NameOf(connectionString))
        _connectionString = connectionString
    End Sub

    Public ReadOnly Property ConnectionString As String Implements IDbConnectionFactory.ConnectionString
        Get
            Return _connectionString
        End Get
    End Property

    Public Function CreateConnection() As MySqlConnection Implements IDbConnectionFactory.CreateConnection
        Return New MySqlConnection(_connectionString)
    End Function
End Class
