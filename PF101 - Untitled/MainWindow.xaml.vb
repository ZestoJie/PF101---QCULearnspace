Imports MySql.Data.MySqlClient
Imports System.Text.RegularExpressions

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

    Private Function GetInput() As String
        If DbNameTextBox Is Nothing Then
            Return String.Empty
        End If

        Dim name = DbNameTextBox.Text.Trim()
        If String.IsNullOrEmpty(name) Then
            MessageBox.Show("Please enter a database name.")
            Return String.Empty
        End If
        If Not Regex.IsMatch(name, "^[A-Za-z0-9_]+$") Then
            MessageBox.Show("Database name may only contain letters, numbers and underscore.")
            Return String.Empty
        End If

        Return name
    End Function

    Private Sub MakeDB(sender As Object, e As RoutedEventArgs)
        If DbNameLabel IsNot Nothing Then
            DbNameLabel.Visibility = Visibility.Visible
        End If
        If DbNameTextBox IsNot Nothing Then
            DbNameTextBox.Visibility = Visibility.Visible
            DbNameTextBox.Focus()
            DbNameTextBox.SelectAll()
        End If
        If DbActionCombo IsNot Nothing Then
            DbActionCombo.Visibility = Visibility.Visible
            DbActionCombo.SelectedIndex = 0
        End If
        If Confirm_btn IsNot Nothing Then
            Confirm_btn.Visibility = Visibility.Visible
        End If
    End Sub

    Private Sub ConfirmAction(sender As Object, e As RoutedEventArgs)
        Dim action As String = "Create"
        If DbActionCombo IsNot Nothing AndAlso DbActionCombo.SelectedItem IsNot Nothing Then
            Dim item = TryCast(DbActionCombo.SelectedItem, System.Windows.Controls.ComboBoxItem)
            If item IsNot Nothing Then action = item.Content.ToString()
        End If

        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        Dim dbName As String = GetInput()

        If String.IsNullOrEmpty(dbName) Then Return
        If conn Is Nothing Then
            MessageBox.Show("Failed to connect to database")
            Return
        End If

        Try
            Console.WriteLine("Connected to database")
            If action = "Create" Then
                Dim sql = "CREATE DATABASE IF NOT EXISTS `" & dbName & "`;"
                Using command As New MySqlCommand(sql, conn)
                    command.ExecuteNonQuery()
                End Using
                MessageBox.Show("Database created (or already exists).")
            ElseIf action = "Delete" Then
                Dim confirm = MessageBox.Show($"Are you sure you want to drop database '{dbName}'?", "Confirm delete", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                If confirm <> MessageBoxResult.Yes Then
                    Return
                End If

                Dim sql = "DROP DATABASE IF EXISTS `" & dbName & "`;"
                Using command As New MySqlCommand(sql, conn)
                    command.ExecuteNonQuery()
                End Using
                MessageBox.Show("Database deleted (or did not exist).")
            End If
        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        Finally
            db.CloseConnection()
            If DbNameLabel IsNot Nothing Then DbNameLabel.Visibility = Visibility.Collapsed
            If DbNameTextBox IsNot Nothing Then DbNameTextBox.Visibility = Visibility.Collapsed
            If DbActionCombo IsNot Nothing Then DbActionCombo.Visibility = Visibility.Collapsed
            If Confirm_btn IsNot Nothing Then Confirm_btn.Visibility = Visibility.Collapsed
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
    Private Sub DeleteDB(sender As Object, e As RoutedEventArgs)
        If DbNameLabel IsNot Nothing Then
            DbNameLabel.Visibility = Visibility.Visible
        End If
        If DbNameTextBox IsNot Nothing Then
            DbNameTextBox.Visibility = Visibility.Visible
            DbNameTextBox.Focus()
            DbNameTextBox.SelectAll()
        End If
        If DbActionCombo IsNot Nothing Then
            DbActionCombo.Visibility = Visibility.Visible
            DbActionCombo.SelectedIndex = 1
        End If
        If Confirm_btn IsNot Nothing Then
            Confirm_btn.Visibility = Visibility.Visible
        End If
    End Sub
End Class