Imports System.Data
Imports System.Text.RegularExpressions
Imports MySql.Data.MySqlClient

Public Class DatabaseTestingViewModel
    Inherits ViewModelBase

    Private ReadOnly _database As IDbConnectionFactory
    Private _databaseName As String = "VBNetDBtest"
    Private _tableName As String = "test_table"
    Private _id As String
    Private _name As String
    Private _value As String
    Private _results As DataView
    Private _selectedRow As DataRowView

    Public Sub New(database As IDbConnectionFactory)
        If database Is Nothing Then Throw New ArgumentNullException(NameOf(database))
        _database = database
        CreateDatabaseCommand = New RelayCommand(Sub(parameter) CreateDatabase())
        DeleteDatabaseCommand = New RelayCommand(Sub(parameter) DeleteDatabase())
        CreateTableCommand = New RelayCommand(Sub(parameter) CreateTable())
        DeleteTableCommand = New RelayCommand(Sub(parameter) DeleteTable())
        ReadCommand = New RelayCommand(Sub(parameter) ReadData())
        WriteCommand = New RelayCommand(Sub(parameter) WriteData())
        UpdateCommand = New RelayCommand(Sub(parameter) UpdateData())
        ClearCommand = New RelayCommand(Sub(parameter) ClearFields())
    End Sub

    Public ReadOnly Property CreateDatabaseCommand As RelayCommand
    Public ReadOnly Property DeleteDatabaseCommand As RelayCommand
    Public ReadOnly Property CreateTableCommand As RelayCommand
    Public ReadOnly Property DeleteTableCommand As RelayCommand
    Public ReadOnly Property ReadCommand As RelayCommand
    Public ReadOnly Property WriteCommand As RelayCommand
    Public ReadOnly Property UpdateCommand As RelayCommand
    Public ReadOnly Property ClearCommand As RelayCommand

    Public Property DatabaseName As String
        Get
            Return _databaseName
        End Get
        Set(value As String)
            SetProperty(_databaseName, value)
        End Set
    End Property

    Public Property TableName As String
        Get
            Return _tableName
        End Get
        Set(value As String)
            SetProperty(_tableName, value)
        End Set
    End Property

    Public Property Id As String
        Get
            Return _id
        End Get
        Set(value As String)
            SetProperty(_id, value)
        End Set
    End Property

    Public Property Name As String
        Get
            Return _name
        End Get
        Set(value As String)
            SetProperty(_name, value)
        End Set
    End Property

    Public Property Value As String
        Get
            Return _value
        End Get
        Set(value As String)
            SetProperty(_value, value)
        End Set
    End Property

    Public Property Results As DataView
        Get
            Return _results
        End Get
        Private Set(value As DataView)
            SetProperty(_results, value)
        End Set
    End Property

    Public Property SelectedRow As DataRowView
        Get
            Return _selectedRow
        End Get
        Set(value As DataRowView)
            If Not SetProperty(_selectedRow, value) OrElse value Is Nothing Then Return
            Id = ReadColumn(value, "id")
            Name = ReadColumn(value, "name")
            Me.Value = ReadColumn(value, "value")
        End Set
    End Property

    Private Shared Function ReadColumn(row As DataRowView, columnName As String) As String
        If row.Row Is Nothing OrElse Not row.Row.Table.Columns.Contains(columnName) OrElse row.Row.IsNull(columnName) Then Return String.Empty
        Return Convert.ToString(row(columnName))
    End Function

    Private Function TryGetIdentifiers(ByRef database As String, ByRef table As String) As Boolean
        database = If(DatabaseName, String.Empty).Trim()
        table = If(TableName, String.Empty).Trim()
        If Not Regex.IsMatch(database, "^[A-Za-z0-9_]+$") OrElse Not Regex.IsMatch(table, "^[A-Za-z0-9_]+$") Then
            ErrorMessage = "Database and table names may contain only letters, numbers, and underscores."
            Return False
        End If
        Return True
    End Function

    Private Sub CreateDatabase()
        Dim database As String = If(DatabaseName, String.Empty).Trim()
        If Not Regex.IsMatch(database, "^[A-Za-z0-9_]+$") Then
            ErrorMessage = "Database names may contain only letters, numbers, and underscores."
            Return
        End If
        ExecuteSql($"CREATE DATABASE IF NOT EXISTS `{database}`;", "Database created.")
    End Sub

    Private Sub DeleteDatabase()
        Dim database As String = If(DatabaseName, String.Empty).Trim()
        If Not Regex.IsMatch(database, "^[A-Za-z0-9_]+$") Then
            ErrorMessage = "Database names may contain only letters, numbers, and underscores."
            Return
        End If
        ExecuteSql($"DROP DATABASE IF EXISTS `{database}`;", "Database deleted.")
    End Sub

    Private Sub CreateTable()
        Dim database As String = Nothing
        Dim table As String = Nothing
        If Not TryGetIdentifiers(database, table) Then Return
        ExecuteSql($"CREATE TABLE IF NOT EXISTS `{database}`.`{table}` (id INT PRIMARY KEY AUTO_INCREMENT, name VARCHAR(255), value VARCHAR(255));", "Table created.")
    End Sub

    Private Sub DeleteTable()
        Dim database As String = Nothing
        Dim table As String = Nothing
        If Not TryGetIdentifiers(database, table) Then Return
        ExecuteSql($"DROP TABLE IF EXISTS `{database}`.`{table}`;", "Table deleted.")
    End Sub

    Private Sub ReadData()
        Dim database As String = Nothing
        Dim table As String = Nothing
        If Not TryGetIdentifiers(database, table) Then Return
        Try
            Using conn = _database.CreateConnection()
                conn.Open()
                Using adapter As New MySqlDataAdapter($"SELECT * FROM `{database}`.`{table}`;", conn)
                    Dim data As New DataTable()
                    adapter.Fill(data)
                    Results = data.DefaultView
                End Using
            End Using
            StatusMessage = "Data loaded."
        Catch ex As Exception
            ErrorMessage = ex.Message
        End Try
    End Sub

    Private Sub WriteData()
        Dim database As String = Nothing
        Dim table As String = Nothing
        If Not TryGetIdentifiers(database, table) Then Return
        ExecuteSql($"INSERT INTO `{database}`.`{table}` (name, value) VALUES (@name, @value);", "Data inserted.",
                   New MySqlParameter("@name", If(Name, String.Empty)),
                   New MySqlParameter("@value", If(Value, String.Empty)))
        If String.IsNullOrEmpty(ErrorMessage) Then ReadData()
    End Sub

    Private Sub UpdateData()
        Dim database As String = Nothing
        Dim table As String = Nothing
        If Not TryGetIdentifiers(database, table) Then Return
        ExecuteSql($"UPDATE `{database}`.`{table}` SET name = @name, value = @value WHERE id = @id;", "Data updated.",
                   New MySqlParameter("@id", If(Id, String.Empty)),
                   New MySqlParameter("@name", If(Name, String.Empty)),
                   New MySqlParameter("@value", If(Value, String.Empty)))
        If String.IsNullOrEmpty(ErrorMessage) Then ReadData()
    End Sub

    Private Sub ExecuteSql(sql As String, message As String, ParamArray parameters() As MySqlParameter)
        Try
            Using conn = _database.CreateConnection()
                conn.Open()
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddRange(parameters)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            ErrorMessage = String.Empty
            StatusMessage = message
        Catch ex As Exception
            ErrorMessage = ex.Message
        End Try
    End Sub

    Private Sub ClearFields()
        Id = String.Empty
        Name = String.Empty
        Value = String.Empty
        SelectedRow = Nothing
    End Sub
End Class
