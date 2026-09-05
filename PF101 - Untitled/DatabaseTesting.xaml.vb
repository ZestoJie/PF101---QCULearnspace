Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Class DatabaseTesting

    Private ReadOnly db As New DbConnector()

    Private Sub CreateDatabase(sender As Object, e As RoutedEventArgs)

        ExecuteSQL(
            $"CREATE DATABASE IF NOT EXISTS `{DbNameTextBox.Text}`;",
            "Database created.")

    End Sub

    Private Sub DeleteDatabase(sender As Object, e As RoutedEventArgs)

        ExecuteSQL(
            $"DROP DATABASE IF EXISTS `{DbNameTextBox.Text}`;",
            "Database deleted.")

    End Sub


    ' =========================
    ' TABLE
    ' =========================

    Private Sub CreateTable(sender As Object, e As RoutedEventArgs)

        Dim database = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"CREATE TABLE IF NOT EXISTS `{database}`.`{table}` (
                id INT PRIMARY KEY AUTO_INCREMENT,
                name VARCHAR(255),
                value VARCHAR(255)
            );",
            "Table created.")

    End Sub

    Private Sub DeleteTable(sender As Object, e As RoutedEventArgs)

        Dim database = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"DROP TABLE IF EXISTS `{database}`.`{table}`;",
            "Table deleted.")

    End Sub

    Private Sub ReadData(sender As Object, e As RoutedEventArgs)

        Dim database = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        Try
            Dim con = db.GetConnection()

            If con Is Nothing Then Return

            Using adapter As New MySqlDataAdapter(
                $"SELECT * FROM `{database}`.`{table}`;", con)

                Dim data As New DataTable()
                adapter.Fill(data)

                ResultsGrid.ItemsSource = data.DefaultView

            End Using

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try

    End Sub

    Private Sub WriteData(sender As Object, e As RoutedEventArgs)

        Dim database = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"INSERT INTO `{database}`.`{table}` (name, value)
              VALUES (@name, @value);",
            "Data inserted.",
            New MySqlParameter("@name", NameTextBox.Text),
            New MySqlParameter("@value", ValueTextBox.Text))

        ReadData(Nothing, Nothing)

    End Sub

    Private Sub UpdateData(sender As Object, e As RoutedEventArgs)

        Dim database = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"UPDATE `{database}`.`{table}`
              SET name = @name, value = @value
              WHERE id = @id;",
            "Data updated.",
            New MySqlParameter("@id", IdTextBox.Text),
            New MySqlParameter("@name", NameTextBox.Text),
            New MySqlParameter("@value", ValueTextBox.Text))

        ReadData(Nothing, Nothing)

    End Sub

    Private Sub ExecuteSQL(
        sql As String,
        message As String,
        ParamArray parameters() As MySqlParameter)

        Try
            Dim con = db.GetConnection()

            If con Is Nothing Then Return

            Using cmd As New MySqlCommand(sql, con)

                cmd.Parameters.AddRange(parameters)
                cmd.ExecuteNonQuery()

            End Using

            MessageBox.Show(message)

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try

    End Sub

    Private Sub ResultsGrid_SelectionChanged(
        sender As Object,
        e As Controls.SelectionChangedEventArgs)

        Dim row = TryCast(
            ResultsGrid.SelectedItem,
            DataRowView)

        If row Is Nothing Then Return
        ' Attempt a safe mapping of columns to controls. Preserve previous behavior as a fallback.
        If row.Row IsNot Nothing AndAlso row.Row.Table IsNot Nothing Then
            Dim tbl As DataTable = row.Row.Table

            ' Clear existing fields first
            IdTextBox.Clear()
            NameTextBox.Clear()
            ValueTextBox.Clear()

            For Each col As DataColumn In tbl.Columns
                Dim colName = col.ColumnName.ToLowerInvariant()
                Dim cellValue = row(col.ColumnName)
                If IsDBNull(cellValue) Then Continue For

                Select Case colName
                    Case "id"
                        IdTextBox.Text = cellValue.ToString()
                    Case "name"
                        NameTextBox.Text = cellValue.ToString()
                    Case "value"
                        ValueTextBox.Text = cellValue.ToString()
                        ' Add additional column mappings here as needed
                End Select
            Next
        Else
            ' Fallback to original direct indexing if table info isn't available
            IdTextBox.Text = row("id").ToString()
            NameTextBox.Text = row("name").ToString()
            ValueTextBox.Text = row("value").ToString()
        End If

    End Sub

    Private Sub ClearFields(
        sender As Object,
        e As RoutedEventArgs)

        IdTextBox.Clear()
        NameTextBox.Clear()
        ValueTextBox.Clear()

    End Sub

End Class