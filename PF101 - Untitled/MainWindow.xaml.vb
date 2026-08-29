Imports MySql.Data.MySqlClient
Imports System.Text.RegularExpressions
Imports System.Data

Class MainWindow
    Private Function FindControl(Of T As Class)(name As String) As T
        Return TryCast(Me.FindName(name), T)
    End Function

    Private Sub ConnectDB(sender As Object, e As RoutedEventArgs)
        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn IsNot Nothing Then
            MessageBox.Show("Connected to database")
        Else
            MessageBox.Show("Failed to connect to database")
        End If
    End Sub
    Private Sub TableTest(sender As Object, e As RoutedEventArgs)
        ' Show DB name input (reuse) and table controls
        If DbNameLabel IsNot Nothing Then DbNameLabel.Visibility = Visibility.Visible
        If DbNameTextBox IsNot Nothing Then
            DbNameTextBox.Visibility = Visibility.Visible
            DbNameTextBox.Focus()
            DbNameTextBox.SelectAll()
        End If

        If TableNameLabel IsNot Nothing Then TableNameLabel.Visibility = Visibility.Visible
        If TableNameTextBox IsNot Nothing Then TableNameTextBox.Visibility = Visibility.Visible
        If TableActionCombo IsNot Nothing Then TableActionCombo.Visibility = Visibility.Visible : TableActionCombo.SelectedIndex = 0
        If ConfirmTable_btn IsNot Nothing Then ConfirmTable_btn.Visibility = Visibility.Visible
        Dim btnInsert = FindControl(Of System.Windows.Controls.Button)("InsertRow_btn")
        Dim btnRead = FindControl(Of System.Windows.Controls.Button)("ReadRows_btn")
        Dim btnUpdate = FindControl(Of System.Windows.Controls.Button)("UpdateRow_btn")
        Dim btnDelete = FindControl(Of System.Windows.Controls.Button)("DeleteRow_btn")
        Dim lblId = FindControl(Of System.Windows.Controls.TextBlock)("DataIdLabel")
        Dim txtId = FindControl(Of System.Windows.Controls.TextBox)("DataIdTextBox")
        Dim lblName = FindControl(Of System.Windows.Controls.TextBlock)("DataNameLabel")
        Dim txtName = FindControl(Of System.Windows.Controls.TextBox)("DataNameTextBox")
        Dim grid = FindControl(Of System.Windows.Controls.DataGrid)("ResultsGrid")

        If btnInsert IsNot Nothing Then btnInsert.Visibility = Visibility.Visible
        If btnRead IsNot Nothing Then btnRead.Visibility = Visibility.Visible
        If btnUpdate IsNot Nothing Then btnUpdate.Visibility = Visibility.Visible
        If btnDelete IsNot Nothing Then btnDelete.Visibility = Visibility.Visible
        If lblId IsNot Nothing Then lblId.Visibility = Visibility.Visible
        If txtId IsNot Nothing Then txtId.Visibility = Visibility.Visible
        If lblName IsNot Nothing Then lblName.Visibility = Visibility.Visible
        If txtName IsNot Nothing Then txtName.Visibility = Visibility.Visible
        If grid IsNot Nothing Then grid.Visibility = Visibility.Visible
    End Sub

    Private Sub ConfirmTableAction(sender As Object, e As RoutedEventArgs)
        Dim dbName As String = GetInput()
        Dim tableName As String = GetTableInput()

        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim action As String = "Create"
        If TableActionCombo IsNot Nothing AndAlso TableActionCombo.SelectedItem IsNot Nothing Then
            Dim it = TryCast(TableActionCombo.SelectedItem, System.Windows.Controls.ComboBoxItem)
            If it IsNot Nothing Then action = it.Content.ToString()
        End If

        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then MessageBox.Show("Failed to connect to database") : Return

        Try
            If action = "Create" Then
                Dim sql = $"CREATE TABLE IF NOT EXISTS `{dbName}`.`{tableName}` ( `id` INT PRIMARY KEY AUTO_INCREMENT, `name` VARCHAR(255) );"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.ExecuteNonQuery()
                End Using
                MessageBox.Show($"Table '{tableName}' created in database '{dbName}'.")
            ElseIf action = "Delete" Then
                Dim confirm = MessageBox.Show($"Are you sure you want to drop table '{tableName}' in database '{dbName}'?", "Confirm drop", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                If confirm <> MessageBoxResult.Yes Then Return
                Dim sql = $"DROP TABLE IF EXISTS `{dbName}`.`{tableName}`;"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.ExecuteNonQuery()
                End Using
                MessageBox.Show($"Table '{tableName}' deleted (or did not exist).")
            End If
        Catch ex As Exception
            MessageBox.Show("Table action failed: " & ex.Message)
        Finally
            db.CloseConnection()
            If TableNameLabel IsNot Nothing Then TableNameLabel.Visibility = Visibility.Collapsed
            If TableNameTextBox IsNot Nothing Then TableNameTextBox.Visibility = Visibility.Collapsed
            If TableActionCombo IsNot Nothing Then TableActionCombo.Visibility = Visibility.Collapsed
            If ConfirmTable_btn IsNot Nothing Then ConfirmTable_btn.Visibility = Visibility.Collapsed
            ' Optionally hide DB name if it was only shown for this
            If DbNameLabel IsNot Nothing Then DbNameLabel.Visibility = Visibility.Collapsed
            If DbNameTextBox IsNot Nothing Then DbNameTextBox.Visibility = Visibility.Collapsed
        End Try
    End Sub

    Private Sub InsertRow(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim txtName = FindControl(Of System.Windows.Controls.TextBox)("DataNameTextBox")
        Dim nameVal = If(txtName IsNot Nothing, txtName.Text.Trim(), String.Empty)
        If String.IsNullOrEmpty(nameVal) Then
            MessageBox.Show("Please provide a name to insert.")
            Return
        End If

        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then MessageBox.Show("Failed to connect to database") : Return

        Try
            Dim sql = $"INSERT INTO `{dbName}`.`{tableName}` (`name`) VALUES (@name);"
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@name", nameVal)
                cmd.ExecuteNonQuery()
            End Using
            MessageBox.Show("Row inserted.")
            ReadRows(Nothing, Nothing)
        Catch ex As Exception
            MessageBox.Show("Insert failed: " & ex.Message)
        Finally
            db.CloseConnection()
        End Try
    End Sub

    Private Sub ReadRows(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then MessageBox.Show("Failed to connect to database") : Return

        Try
            Dim sql = $"SELECT * FROM `{dbName}`.`{tableName}`;"
            Using da As New MySqlDataAdapter(sql, conn)
                Dim dt As New DataTable()
                da.Fill(dt)
                Dim grid = FindControl(Of System.Windows.Controls.DataGrid)("ResultsGrid")
                If grid IsNot Nothing Then grid.ItemsSource = dt.DefaultView
            End Using
        Catch ex As Exception
            MessageBox.Show("Read failed: " & ex.Message)
        Finally
            db.CloseConnection()
        End Try
    End Sub

    Private Sub UpdateRow(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim txtId = FindControl(Of System.Windows.Controls.TextBox)("DataIdTextBox")
        Dim txtName2 = FindControl(Of System.Windows.Controls.TextBox)("DataNameTextBox")
        Dim idVal = If(txtId IsNot Nothing, txtId.Text.Trim(), String.Empty)
        Dim nameVal = If(txtName2 IsNot Nothing, txtName2.Text.Trim(), String.Empty)
        If String.IsNullOrEmpty(idVal) OrElse String.IsNullOrEmpty(nameVal) Then
            MessageBox.Show("Please provide both id and name for update.")
            Return
        End If

        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then MessageBox.Show("Failed to connect to database") : Return

        Try
            Dim sql = $"UPDATE `{dbName}`.`{tableName}` SET `name` = @name WHERE `id` = @id;"
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@name", nameVal)
                cmd.Parameters.AddWithValue("@id", idVal)
                Dim rows = cmd.ExecuteNonQuery()
                MessageBox.Show(rows & " row(s) updated.")
            End Using
            ReadRows(Nothing, Nothing)
        Catch ex As Exception
            MessageBox.Show("Update failed: " & ex.Message)
        Finally
            db.CloseConnection()
        End Try
    End Sub

    Private Sub DeleteRowData(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim txtId2 = FindControl(Of System.Windows.Controls.TextBox)("DataIdTextBox")
        Dim idVal = If(txtId2 IsNot Nothing, txtId2.Text.Trim(), String.Empty)
        If String.IsNullOrEmpty(idVal) Then
            MessageBox.Show("Please provide id to delete.")
            Return
        End If

        Dim confirm = MessageBox.Show("Delete row id " & idVal & " from " & tableName & "?", "Confirm delete", MessageBoxButton.YesNo, MessageBoxImage.Warning)
        If confirm <> MessageBoxResult.Yes Then Return

        Dim db = New DbConnector()
        Dim conn = db.GetConnection()
        If conn Is Nothing Then MessageBox.Show("Failed to connect to database") : Return

        Try
            Dim sql = $"DELETE FROM `{dbName}`.`{tableName}` WHERE `id` = @id;"
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@id", idVal)
                Dim rows = cmd.ExecuteNonQuery()
                MessageBox.Show(rows & " row(s) deleted.")
            End Using
            ReadRows(Nothing, Nothing)
        Catch ex As Exception
            MessageBox.Show("Delete failed: " & ex.Message)
        Finally
            db.CloseConnection()
        End Try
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

    Private Function GetTableInput() As String
        If TableNameTextBox Is Nothing Then
            Return String.Empty
        End If

        Dim name = TableNameTextBox.Text.Trim()
        If String.IsNullOrEmpty(name) Then
            MessageBox.Show("Please enter a table name.")
            Return String.Empty
        End If
        If Not Regex.IsMatch(name, "^[A-Za-z0-9_]+$") Then
            MessageBox.Show("Table name may only contain letters, numbers and underscore.")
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