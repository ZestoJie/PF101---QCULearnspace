Imports MySql.Data.MySqlClient
Imports System
Imports System.Windows

Public NotInheritable Class DbRunner
    Private Sub New()
    End Sub

    Public Shared Sub WithConnection(action As Action(Of MySqlConnection), errorPrefix As String, Optional finallyAction As Action = Nothing)
        Dim db As New DbConnector()
        Dim conn = db.GetConnection()

        If conn Is Nothing Then
            MessageBox.Show("Failed to connect to database.", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error)
            Return
        End If

        Try
            action(conn)
        Catch ex As Exception
            MessageBox.Show($"{errorPrefix}: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error)
        Finally
            db.CloseConnection()
            finallyAction?.Invoke()
        End Try
    End Sub
End Class
