Imports Microsoft.VisualBasic
Imports System.Data
Imports MySql.Data.MySqlClient

Public Class DbConnector
    Private _conn As MySqlConnection

    Public Function GetConnection() As MySqlConnection
        If _conn IsNot Nothing AndAlso _conn.State = ConnectionState.Open Then
            Return _conn
        End If

        _conn = New MySqlConnection()
        Try
            _conn.ConnectionString = "Server=localhost;User ID=root;Password=;Database=QCULearnspace;SslMode=Disabled"
            _conn.Open()
            Console.WriteLine("Connected to MySQL")
            Return _conn
        Catch ex As Exception
            Console.WriteLine("MySQL connection error: " & ex.Message)
            _conn = Nothing
            Return Nothing
        End Try
    End Function

    Public Sub CloseConnection()
        If _conn IsNot Nothing Then
            Try
                _conn.Close()
            Catch
            End Try
            _conn = Nothing
        End If
    End Sub
End Class
