Imports MySql.Data.MySqlClient

Class MainWindow
    Private Sub ConnectDB(sender As Object, e As RoutedEventArgs)
        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn IsNot Nothing Then
            MessageBox.Show("Connected to database")
        Else
            MessageBox.Show("Failed to connect to database")
        End If
    End Sub

    Private Sub MakeDB(sender As Object, e As RoutedEventArgs)
        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then
            MessageBox.Show("Failed to connect to database")
            Return
        End If

        Try
            Console.WriteLine("Connected to database")
            Dim sql = "CREATE DATABASE IF NOT EXISTS VBNetDBtest;"
            Using command As New MySqlCommand(sql, conn)
                command.ExecuteNonQuery()
            End Using
            MessageBox.Show("Database created (or already exists).")
        Catch ex As Exception
            MessageBox.Show("Error creating database: " & ex.Message)
        Finally
            db.CloseConnection()
        End Try
    End Sub

    Private Sub TestQuery(sender As Object, e As RoutedEventArgs)
        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then
            MessageBox.Show("Failed to connect to database")
            Return
        End If

        Try
            Using cmd As New MySqlCommand("SELECT VERSION();", conn)
                Dim version = cmd.ExecuteScalar()
                MessageBox.Show("MySQL Version: " & If(version IsNot Nothing, version.ToString(), "unknown"))
            End Using
        Catch ex As Exception
            MessageBox.Show("Test query failed: " & ex.Message)
        Finally
            db.CloseConnection()
        End Try
    End Sub

    Private Sub Connect(sender As Object, e As RoutedEventArgs)

    End Sub
End Class
