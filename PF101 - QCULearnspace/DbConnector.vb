Imports Microsoft.VisualBasic
Imports System.Data
Imports MySql.Data.MySqlClient

Public Class DbConnector
    Private ReadOnly _connectionFactory As IDbConnectionFactory
    Private _conn As MySqlConnection

    Public Sub New()
        Me.New(ApplicationServices.Current.Database)
    End Sub

    Public Sub New(connectionFactory As IDbConnectionFactory)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        _connectionFactory = connectionFactory
    End Sub

    Public Function GetConnection() As MySqlConnection
        If _conn IsNot Nothing AndAlso _conn.State = ConnectionState.Open Then
            Return _conn
        End If

        Try
            _conn = _connectionFactory.CreateConnection()
            _conn.Open()
            Return _conn
        Catch
            _conn?.Dispose()
            _conn = Nothing
            Return Nothing
        End Try
    End Function

    Public Sub CloseConnection()
        If _conn IsNot Nothing Then
            _conn.Dispose()
            _conn = Nothing
        End If
    End Sub
End Class
