Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Class DatabaseTesting

    Private Const ConnString As String =
        "Server=localhost;Uid=root;Pwd=;"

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

    Private Sub CreateTable(sender As Object, e As RoutedEventArgs)

        Dim db = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"CREATE TABLE IF NOT EXISTS `{db}`.`{table}` (
                id INT PRIMARY KEY AUTO_INCREMENT,
                name VARCHAR(255),
                value VARCHAR(255)
            );",
            "Table created.")

    End Sub

    Private Sub DeleteTable(sender As Object, e As RoutedEventArgs)

        Dim db = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"DROP TABLE IF EXISTS `{db}`.`{table}`;",
            "Table deleted.")

    End Sub

    Private Sub ReadData(sender As Object, e As RoutedEventArgs)

        Dim db = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        Try
            Using con As New MySqlConnection(ConnString)
                con.Open()

                Using adapter As New MySqlDataAdapter(
                    $"SELECT * FROM `{db}`.`{table}`;", con)

                    Dim data As New DataTable()
                    adapter.Fill(data)

                    ResultsGrid.ItemsSource = data.DefaultView

                End Using
            End Using

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try

    End Sub

    Private Sub WriteData(sender As Object, e As RoutedEventArgs)

        Dim db = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"INSERT INTO `{db}`.`{table}` (name, value)
              VALUES (@name, @value);",
            "Data inserted.",
            New MySqlParameter("@name", NameTextBox.Text),
            New MySqlParameter("@value", ValueTextBox.Text))

        ReadData(Nothing, Nothing)

    End Sub

    Private Sub UpdateData(sender As Object, e As RoutedEventArgs)

        Dim db = DbNameTextBox.Text
        Dim table = TableNameTextBox.Text

        ExecuteSQL(
            $"UPDATE `{db}`.`{table}`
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
            Using con As New MySqlConnection(ConnString)
                con.Open()

                Using cmd As New MySqlCommand(sql, con)

                    cmd.Parameters.AddRange(parameters)
                    cmd.ExecuteNonQuery()

                End Using
            End Using

            MessageBox.Show(message)

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try

    End Sub

    Private Sub ResultsGrid_SelectionChanged(
        sender As Object,
        e As Controls.SelectionChangedEventArgs)

        Dim row = TryCast(ResultsGrid.SelectedItem, DataRowView)

        If row Is Nothing Then Return

        IdTextBox.Text = row("id").ToString()
        NameTextBox.Text = row("name").ToString()
        ValueTextBox.Text = row("value").ToString()

    End Sub

    Private Sub ClearFields(sender As Object, e As RoutedEventArgs)

        IdTextBox.Clear()
        NameTextBox.Clear()
        ValueTextBox.Clear()

    End Sub

End Class