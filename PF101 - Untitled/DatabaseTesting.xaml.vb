Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.ComponentModel
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media

Class DatabaseTesting

#Region "Fields"
    Private ReadOnly Columns As New List(Of ColumnDef)()

    Private Shared ReadOnly IdentifierRegex As New Regex("^[A-Za-z0-9_]+$", RegexOptions.Compiled)

    Private ReadOnly ManagedBoxNames As String() = {
        "DbNameTextBox", "TableNameTextBox", "ColNameTextBox",
        "ColRefTableTextBox", "ColRefColTextBox", "DataIdTextBox"
    }

    ' Cached control lookups
    Private _addColBtn, _remColBtn, _readColsBtn, _insertBtn, _readBtn, _updateBtn, _deleteBtn As Button
    Private _colName As TextBox
    Private _colType As ComboBox
    Private _colPK, _colAI, _colFK As CheckBox
    Private _refTable, _refCol As TextBox
    Private _colsList As ListBox
    Private _lblId As TextBlock
    Private _txtId As TextBox
    Private _grid As DataGrid

    ' NOTE: named "_rowFieldsWrap", NOT "_rowFieldsPanel" — VB auto-generates a
    ' WithEvents backing field named "_RowFieldsPanel" for the XAML control
    ' x:Name="RowFieldsPanel" (case-insensitive collision). Do not rename this
    ' back to "_rowFieldsPanel" or BC31061/BC31429 errors will return.
    Private _rowFieldsWrap As WrapPanel

    ' Dynamic row-data input fields, keyed by column name
    Private ReadOnly _dynamicFields As New Dictionary(Of String, TextBox)()
#End Region

#Region "Init"
    Public Sub New()
        InitializeComponent()
        If DesignerProperties.GetIsInDesignMode(Me) Then Return

        CacheControls()
        SetupPlaceholders()
    End Sub

    Private Sub CacheControls()
        _addColBtn = FindControl(Of Button)("AddColumn_btn")
        _remColBtn = FindControl(Of Button)("RemoveColumn_btn")
        _readColsBtn = FindControl(Of Button)("ReadColumns_btn")
        _insertBtn = FindControl(Of Button)("InsertRow_btn")
        _readBtn = FindControl(Of Button)("ReadRows_btn")
        _updateBtn = FindControl(Of Button)("UpdateRow_btn")
        _deleteBtn = FindControl(Of Button)("DeleteRow_btn")

        _colName = FindControl(Of TextBox)("ColNameTextBox")
        _colType = FindControl(Of ComboBox)("ColTypeCombo")
        _colPK = FindControl(Of CheckBox)("ColPKCheck")
        _colAI = FindControl(Of CheckBox)("ColAICheck")
        _colFK = FindControl(Of CheckBox)("ColFKCheck")
        _refTable = FindControl(Of TextBox)("ColRefTableTextBox")
        _refCol = FindControl(Of TextBox)("ColRefColTextBox")
        _colsList = FindControl(Of ListBox)("ColumnsListBox")

        _lblId = FindControl(Of TextBlock)("DataIdLabel")
        _txtId = FindControl(Of TextBox)("DataIdTextBox")
        _rowFieldsWrap = FindControl(Of WrapPanel)("RowFieldsPanel")
        _grid = FindControl(Of DataGrid)("ResultsGrid")
    End Sub

    Private Sub SetupPlaceholders()
        For Each nm In ManagedBoxNames
            Dim tb = FindControl(Of TextBox)(nm)
            If tb Is Nothing Then Continue For
            Dim ph = If(tb.Tag?.ToString(), String.Empty)
            If Not String.IsNullOrEmpty(ph) Then ApplyPlaceholder(tb, ph)
        Next
    End Sub

    Private Sub ApplyPlaceholder(tb As TextBox, placeholder As String)
        Dim setPlaceholder = Sub()
                                 tb.Text = placeholder
                                 tb.Foreground = Brushes.Gray
                             End Sub
        Dim clearPlaceholder = Sub()
                                   If tb.Text = placeholder Then tb.Text = String.Empty
                                   tb.Foreground = Brushes.Black
                               End Sub

        If String.IsNullOrEmpty(tb.Text) Then setPlaceholder()

        AddHandler tb.GotFocus, Sub(s, e) clearPlaceholder()
        AddHandler tb.LostFocus, Sub(s, e)
                                     If String.IsNullOrWhiteSpace(tb.Text) Then setPlaceholder()
                                 End Sub
    End Sub
#End Region

#Region "Window"
    Private Sub ReturnToMainMenu(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub
#End Region

#Region "Column Definition"
    Private Class ColumnDef
        Public Property Name As String
        Public Property Type As String
        Public Property IsPK As Boolean
        Public Property IsAI As Boolean
        Public Property IsFK As Boolean
        Public Property IsNullable As Boolean
        Public Property DefaultValue As String
        Public Property RefTable As String
        Public Property RefColumn As String

        Public Overrides Function ToString() As String
            Dim s = $"{Name} {Type}"
            If IsPK Then s &= " PRIMARY KEY"
            If IsAI Then s &= " AUTO_INCREMENT"
            If IsFK Then s &= $" FK->{RefTable}({RefColumn})"
            If IsNullable Then s &= " NULL"
            If Not String.IsNullOrEmpty(DefaultValue) Then s &= $" DEFAULT('{DefaultValue}')"
            Return s
        End Function
    End Class
#End Region

#Region "Connection / Test"
    Private Sub ConnectDB(sender As Object, e As RoutedEventArgs)
        WithConnection(
            Sub(conn) MessageBox.Show("Connected to database.", "Connection", MessageBoxButton.OK, MessageBoxImage.Information),
            "Failed to connect to database")
    End Sub

    Private Sub TestQuery(sender As Object, e As RoutedEventArgs)
        WithConnection(
            Sub(conn)
                Using cmd As New MySqlCommand("SELECT VERSION();", conn)
                    Dim version = cmd.ExecuteScalar()
                    MessageBox.Show(
                        "MySQL Version: " & If(version?.ToString(), "unknown"),
                        "MySQL Version", MessageBoxButton.OK, MessageBoxImage.Information)
                End Using
            End Sub,
            "Test query failed")
    End Sub
#End Region

#Region "Database UI / Actions"
    Private Sub MakeDB(sender As Object, e As RoutedEventArgs)
        ShowDatabaseControls(defaultIndex:=0)
    End Sub

    Private Sub DeleteDB(sender As Object, e As RoutedEventArgs)
        ShowDatabaseControls(defaultIndex:=1)
    End Sub

    Private Sub ShowDatabaseControls(defaultIndex As Integer)
        SetVisible(True, DbNameLabel, DbNameTextBox, DbActionCombo, Confirm_btn)
        If DbNameTextBox IsNot Nothing Then
            DbNameTextBox.Focus()
            DbNameTextBox.SelectAll()
        End If
        If DbActionCombo IsNot Nothing Then DbActionCombo.SelectedIndex = defaultIndex
    End Sub

    Private Sub ConfirmAction(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        If String.IsNullOrEmpty(dbName) Then Return

        Dim action = GetComboBoxAction(DbActionCombo)

        WithConnection(
            Sub(conn)
                Select Case action
                    Case "Create"
                        Using command As New MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{dbName}`;", conn)
                            command.ExecuteNonQuery()
                        End Using
                        MessageBox.Show("Database created (or already exists).", "Database", MessageBoxButton.OK, MessageBoxImage.Information)

                    Case "Delete"
                        If Not Confirm($"Are you sure you want to drop database '{dbName}'?", "Confirm delete") Then Return
                        Using command As New MySqlCommand($"DROP DATABASE IF EXISTS `{dbName}`;", conn)
                            command.ExecuteNonQuery()
                        End Using
                        MessageBox.Show("Database deleted (or did not exist).", "Database", MessageBoxButton.OK, MessageBoxImage.Information)
                End Select
            End Sub,
            "Database action failed",
            finallyAction:=Sub() SetVisible(False, DbNameLabel, DbNameTextBox, DbActionCombo, Confirm_btn))
    End Sub
#End Region

#Region "Table UI"
    Private Sub TableTest(sender As Object, e As RoutedEventArgs)
        SetVisible(True, DbNameLabel, DbNameTextBox, TableNameLabel, TableNameTextBox,
                   TableActionCombo, ConfirmTable_btn,
                   _addColBtn, _remColBtn, _colName, _colType, _colPK, _colAI, _colFK,
                   _refTable, _refCol, _colsList,
                   _insertBtn, _readBtn, _readColsBtn, _updateBtn, _deleteBtn,
                   _lblId, _txtId, _rowFieldsWrap, _grid)

        BuildRowInputFields(Nothing) ' default single "name" field until columns are read

        If TableActionCombo IsNot Nothing Then TableActionCombo.SelectedIndex = 0
        If DbNameTextBox IsNot Nothing Then
            DbNameTextBox.Focus()
            DbNameTextBox.SelectAll()
        End If
    End Sub

    Private Sub HideTableControls()
        SetVisible(False, DbNameLabel, DbNameTextBox, TableNameLabel, TableNameTextBox,
                   TableActionCombo, ConfirmTable_btn,
                   _addColBtn, _remColBtn, _colName, _colType, _colPK, _colAI, _colFK,
                   _refTable, _refCol)

        _colsList?.Items.Clear()
        Columns.Clear()
        _rowFieldsWrap?.Children.Clear()
        _dynamicFields.Clear()
    End Sub
#End Region

#Region "Table Create / Delete"
    Private Sub ConfirmTableAction(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim action = GetComboBoxAction(TableActionCombo)

        WithConnection(
            Sub(conn)
                Select Case action
                    Case "Create"
                        CreateTable(dbName, tableName, conn)
                        MessageBox.Show($"Table '{tableName}' created in database '{dbName}'.", "Table", MessageBoxButton.OK, MessageBoxImage.Information)
                        BuildRowInputFields(Columns) ' reflect newly created schema immediately

                    Case "Delete"
                        If Not Confirm($"Are you sure you want to drop table '{tableName}' in database '{dbName}'?", "Confirm drop") Then Return
                        Using cmd As New MySqlCommand($"DROP TABLE IF EXISTS `{dbName}`.`{tableName}`;", conn)
                            cmd.ExecuteNonQuery()
                        End Using
                        MessageBox.Show($"Table '{tableName}' deleted (or did not exist).", "Table", MessageBoxButton.OK, MessageBoxImage.Information)
                End Select
            End Sub,
            "Table action failed",
            finallyAction:=Sub() HideTableControls())
    End Sub

    Private Sub CreateTable(dbName As String, tableName As String, conn As MySqlConnection)
        If Columns.Count = 0 Then
            Dim defaultSql = $"CREATE TABLE IF NOT EXISTS `{dbName}`.`{tableName}` (`id` INT PRIMARY KEY AUTO_INCREMENT, `name` VARCHAR(255));"
            Using cmd As New MySqlCommand(defaultSql, conn)
                cmd.ExecuteNonQuery()
            End Using
            Return
        End If

        Dim parts As New List(Of String)()
        Dim foreignKeys As New List(Of String)()

        For Each column In Columns
            Dim definition = $"`{column.Name}` {column.Type}"
            If column.IsAI Then definition &= " AUTO_INCREMENT"
            If column.IsPK Then definition &= " PRIMARY KEY"
            If column.IsNullable Then definition &= " NULL"
            If Not String.IsNullOrEmpty(column.DefaultValue) Then definition &= $" DEFAULT('{column.DefaultValue}')"
            parts.Add(definition)

            If column.IsFK AndAlso Not String.IsNullOrEmpty(column.RefTable) AndAlso Not String.IsNullOrEmpty(column.RefColumn) Then
                foreignKeys.Add($"FOREIGN KEY (`{column.Name}`) REFERENCES `{column.RefTable}`(`{column.RefColumn}`)")
            End If
        Next

        parts.AddRange(foreignKeys)

        Dim sql = $"CREATE TABLE IF NOT EXISTS `{dbName}`.`{tableName}` ({String.Join(", ", parts)});"
        Using cmd As New MySqlCommand(sql, conn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub
#End Region

#Region "Column Reading"
    Private Sub ReadColumns(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        WithConnection(
            Sub(conn)
                Const sql As String =
                    "SELECT column_name, column_type, is_nullable, column_key, column_default, extra " &
                    "FROM information_schema.columns " &
                    "WHERE table_schema=@schema AND table_name=@tname " &
                    "ORDER BY ordinal_position;"

                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.Add("@schema", MySqlDbType.VarChar).Value = dbName
                    cmd.Parameters.Add("@tname", MySqlDbType.VarChar).Value = tableName

                    Using adapter As New MySqlDataAdapter(cmd)
                        Dim dt As New DataTable()
                        adapter.Fill(dt)

                        SetResultsGrid(dt)
                        UpdateColumnsFromDataTable(dt)
                        BuildRowInputFields(Columns)
                    End Using
                End Using
            End Sub,
            "Read columns failed")
    End Sub

    Private Sub UpdateColumnsFromDataTable(dt As DataTable)
        If _colsList Is Nothing Then Return

        _colsList.Items.Clear()
        Columns.Clear()

        For Each row As DataRow In dt.Rows
            Dim extra = Convert.ToString(row("extra"))
            Dim column As New ColumnDef With {
                .Name = Convert.ToString(row("column_name")),
                .Type = Convert.ToString(row("column_type")),
                .IsPK = String.Equals(Convert.ToString(row("column_key")), "PRI", StringComparison.OrdinalIgnoreCase),
                .IsAI = extra IsNot Nothing AndAlso extra.IndexOf("auto_increment", StringComparison.OrdinalIgnoreCase) >= 0,
                .IsNullable = String.Equals(Convert.ToString(row("is_nullable")), "YES", StringComparison.OrdinalIgnoreCase),
                .DefaultValue = If(row("column_default") Is DBNull.Value, String.Empty, Convert.ToString(row("column_default")))
            }
            Columns.Add(column)
            _colsList.Items.Add(column.ToString())
        Next
    End Sub
#End Region

#Region "Column Builder"
    Private Sub AddColumn(sender As Object, e As RoutedEventArgs)
        If _colName Is Nothing OrElse _colType Is Nothing OrElse _colsList Is Nothing Then Return

        Dim name = _colName.Text.Trim()
        If String.IsNullOrEmpty(name) Then
            MessageBox.Show("Column name required.", "Column", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        If Not IsValidIdentifier(name) Then
            MessageBox.Show("Column name may only contain letters, numbers and underscore.", "Invalid Column", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim typeName = GetSelectedColumnType()

        Dim column As New ColumnDef With {
            .Name = name,
            .Type = typeName,
            .IsPK = _colPK?.IsChecked.GetValueOrDefault(False),
            .IsAI = _colAI?.IsChecked.GetValueOrDefault(False),
            .IsFK = _colFK?.IsChecked.GetValueOrDefault(False),
            .RefTable = If(_refTable?.Text.Trim(), String.Empty),
            .RefColumn = If(_refCol?.Text.Trim(), String.Empty)
        }

        Columns.Add(column)
        _colsList.Items.Add(column.ToString())
        BuildRowInputFields(Columns) ' keep row-data fields in sync with the builder
        ClearColumnInputs()
    End Sub

    Private Function GetSelectedColumnType() As String
        If _colType Is Nothing Then Return "VARCHAR(255)"
        Dim selected = TryCast(_colType.SelectedItem, ComboBoxItem)
        Return If(selected?.Content?.ToString(), "VARCHAR(255)")
    End Function

    Private Sub ClearColumnInputs()
        _colName?.Clear()
        If _colPK IsNot Nothing Then _colPK.IsChecked = False
        If _colAI IsNot Nothing Then _colAI.IsChecked = False
        If _colFK IsNot Nothing Then _colFK.IsChecked = False
        _refTable?.Clear()
        _refCol?.Clear()
    End Sub

    Private Sub RemoveColumn(sender As Object, e As RoutedEventArgs)
        If _colsList Is Nothing Then Return
        Dim idx = _colsList.SelectedIndex
        If idx >= 0 AndAlso idx < Columns.Count Then
            Columns.RemoveAt(idx)
            _colsList.Items.RemoveAt(idx)
            BuildRowInputFields(Columns)
        End If
    End Sub
#End Region

#Region "Dynamic Row Fields"
    ''' <summary>Rebuilds the row-input fields to match the current table's columns.
    ''' Falls back to a single "name" field if no schema has been loaded/defined yet.</summary>
    Private Sub BuildRowInputFields(columns As List(Of ColumnDef))
        If _rowFieldsWrap Is Nothing Then Return

        _rowFieldsWrap.Children.Clear()
        _dynamicFields.Clear()

        If columns Is Nothing OrElse columns.Count = 0 Then
            AddRowField("name", "Name")
            Return
        End If

        For Each c In columns
            ' Skip auto-increment columns (typically the PK) — the DB assigns these;
            ' the user identifies rows for update/delete via DataIdTextBox instead.
            If c.IsAI Then Continue For
            AddRowField(c.Name, c.Name)
        Next

        ' Safety net: if every column was auto-increment, still give the user something to fill in.
        If _dynamicFields.Count = 0 Then AddRowField("name", "Name")
    End Sub

    Private Sub AddRowField(columnName As String, label As String)
        Dim wrapper As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .Margin = New Thickness(0, 0, 12, 8)
        }
        wrapper.Children.Add(New TextBlock With {
            .Text = label & ":",
            .VerticalAlignment = VerticalAlignment.Center,
            .Margin = New Thickness(0, 0, 6, 0)
        })
        Dim input As New TextBox With {.Width = 150, .Tag = columnName}
        wrapper.Children.Add(input)

        _rowFieldsWrap.Children.Add(wrapper)
        _dynamicFields(columnName) = input
    End Sub
#End Region

#Region "Default Table Structure"
    Private Sub EnsureTableHasDefaultColumns(dbName As String, tableName As String, conn As MySqlConnection)
        Const existsSql As String = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=@schema AND table_name=@tname;"
        Using existsCmd As New MySqlCommand(existsSql, conn)
            existsCmd.Parameters.Add("@schema", MySqlDbType.VarChar).Value = dbName
            existsCmd.Parameters.Add("@tname", MySqlDbType.VarChar).Value = tableName

            Dim exists = Convert.ToInt32(existsCmd.ExecuteScalar()) > 0
            If Not exists Then
                Dim createSql = $"CREATE TABLE `{dbName}`.`{tableName}` (`id` INT PRIMARY KEY AUTO_INCREMENT, `name` VARCHAR(255));"
                Using createCmd As New MySqlCommand(createSql, conn)
                    createCmd.ExecuteNonQuery()
                End Using
                Return
            End If
        End Using

        Const columnSql As String = "SELECT column_name FROM information_schema.columns WHERE table_schema=@schema AND table_name=@tname;"
        Dim hasId = False
        Dim hasName = False

        Using cmd As New MySqlCommand(columnSql, conn)
            cmd.Parameters.Add("@schema", MySqlDbType.VarChar).Value = dbName
            cmd.Parameters.Add("@tname", MySqlDbType.VarChar).Value = tableName

            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    Dim columnName = Convert.ToString(reader("column_name"))
                    If String.Equals(columnName, "id", StringComparison.OrdinalIgnoreCase) Then
                        hasId = True
                    ElseIf String.Equals(columnName, "name", StringComparison.OrdinalIgnoreCase) Then
                        hasName = True
                    End If
                End While
            End Using
        End Using

        If Not hasId Then
            Using cmd As New MySqlCommand($"ALTER TABLE `{dbName}`.`{tableName}` ADD COLUMN `id` INT PRIMARY KEY AUTO_INCREMENT;", conn)
                cmd.ExecuteNonQuery()
            End Using
        End If
        If Not hasName Then
            Using cmd As New MySqlCommand($"ALTER TABLE `{dbName}`.`{tableName}` ADD COLUMN `name` VARCHAR(255);", conn)
                cmd.ExecuteNonQuery()
            End Using
        End If
    End Sub
#End Region

#Region "Row CRUD"
    Private Sub ReadRows(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        WithConnection(
            Sub(conn)
                Using adapter As New MySqlDataAdapter($"SELECT * FROM `{dbName}`.`{tableName}`;", conn)
                    Dim dt As New DataTable()
                    adapter.Fill(dt)
                    SetResultsGrid(dt)
                End Using
            End Sub,
            "Read failed")
    End Sub

    Private Sub InsertRow(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim cols As New List(Of String)
        Dim values As New Dictionary(Of String, String)

        For Each kvp In _dynamicFields
            Dim val = kvp.Value.Text.Trim()
            If Not String.IsNullOrEmpty(val) Then
                cols.Add(kvp.Key)
                values(kvp.Key) = val
            End If
        Next

        If cols.Count = 0 Then
            MessageBox.Show("Please enter at least one field value.", "Insert", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        WithConnection(
            Sub(conn)
                ' Only force the legacy id/name schema when no custom columns were defined
                If Columns.Count = 0 Then EnsureTableHasDefaultColumns(dbName, tableName, conn)

                Dim colList = String.Join(", ", cols.Select(Function(c) $"`{c}`"))
                Dim paramList = String.Join(", ", cols.Select(Function(c) $"@{c}"))
                Dim sql = $"INSERT INTO `{dbName}`.`{tableName}` ({colList}) VALUES ({paramList});"

                Using cmd As New MySqlCommand(sql, conn)
                    For Each c In cols
                        cmd.Parameters.Add($"@{c}", MySqlDbType.VarChar).Value = values(c)
                    Next
                    cmd.ExecuteNonQuery()
                End Using

                MessageBox.Show("Row inserted.", "Insert", MessageBoxButton.OK, MessageBoxImage.Information)
                ReadRows(Nothing, Nothing)
            End Sub,
            "Insert failed")
    End Sub

    Private Sub UpdateRow(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim idValue = If(_txtId?.Text.Trim(), String.Empty)
        If String.IsNullOrEmpty(idValue) Then
            MessageBox.Show("Please provide a Row ID to update.", "Update", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim id As Integer
        If Not Integer.TryParse(idValue, id) Then
            MessageBox.Show("ID must be a valid number.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim setCols As New List(Of String)
        Dim values As New Dictionary(Of String, String)

        For Each kvp In _dynamicFields
            Dim val = kvp.Value.Text.Trim()
            If Not String.IsNullOrEmpty(val) Then
                setCols.Add(kvp.Key)
                values(kvp.Key) = val
            End If
        Next

        If setCols.Count = 0 Then
            MessageBox.Show("Please enter at least one field value to update.", "Update", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        WithConnection(
            Sub(conn)
                If Columns.Count = 0 Then EnsureTableHasDefaultColumns(dbName, tableName, conn)

                Dim setClause = String.Join(", ", setCols.Select(Function(c) $"`{c}`=@{c}"))
                Dim sql = $"UPDATE `{dbName}`.`{tableName}` SET {setClause} WHERE `id`=@id;"

                Using cmd As New MySqlCommand(sql, conn)
                    For Each c In setCols
                        cmd.Parameters.Add($"@{c}", MySqlDbType.VarChar).Value = values(c)
                    Next
                    cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = id

                    Dim rows = cmd.ExecuteNonQuery()
                    MessageBox.Show($"{rows} row(s) updated.", "Update", MessageBoxButton.OK, MessageBoxImage.Information)
                End Using

                ReadRows(Nothing, Nothing)
            End Sub,
            "Update failed")
    End Sub

    Private Sub DeleteRowData(sender As Object, e As RoutedEventArgs)
        Dim dbName = GetInput()
        Dim tableName = GetTableInput()
        If String.IsNullOrEmpty(dbName) OrElse String.IsNullOrEmpty(tableName) Then Return

        Dim idValue = If(_txtId?.Text.Trim(), String.Empty)
        If String.IsNullOrEmpty(idValue) Then
            MessageBox.Show("Please provide id to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Dim id As Integer
        If Not Integer.TryParse(idValue, id) Then
            MessageBox.Show("ID must be a valid number.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        If Not Confirm($"Delete row id {id} from {tableName}?", "Confirm delete") Then Return

        WithConnection(
            Sub(conn)
                Using cmd As New MySqlCommand($"DELETE FROM `{dbName}`.`{tableName}` WHERE `id`=@id;", conn)
                    cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = id
                    Dim rows = cmd.ExecuteNonQuery()
                    MessageBox.Show($"{rows} row(s) deleted.", "Delete", MessageBoxButton.OK, MessageBoxImage.Information)
                End Using
                ReadRows(Nothing, Nothing)
            End Sub,
            "Delete failed")
    End Sub
#End Region

#Region "Input Validation"
    Private Function GetInput() As String
        If DbNameTextBox Is Nothing Then Return String.Empty
        Return ValidateIdentifier(DbNameTextBox.Text, "database")
    End Function

    Private Function GetTableInput() As String
        If TableNameTextBox Is Nothing Then Return String.Empty
        Return ValidateIdentifier(TableNameTextBox.Text, "table")
    End Function

    Private Function ValidateIdentifier(value As String, typeName As String) As String
        Dim name = value.Trim()

        If String.IsNullOrEmpty(name) Then
            MessageBox.Show($"Please enter a {typeName} name.", "Input Required", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return String.Empty
        End If

        If Not IdentifierRegex.IsMatch(name) Then
            MessageBox.Show(
                $"{Char.ToUpper(typeName(0)) & typeName.Substring(1)} name may only contain letters, numbers and underscore.",
                "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return String.Empty
        End If

        Return name
    End Function

    Private Function IsValidIdentifier(value As String) As Boolean
        Return Not String.IsNullOrWhiteSpace(value) AndAlso IdentifierRegex.IsMatch(value)
    End Function
#End Region

#Region "Helpers"
    Private Function FindControl(Of T As Class)(name As String) As T
        Return TryCast(Me.FindName(name), T)
    End Function

    ''' <summary>Opens a connection, runs the action, always closes, and reports connection/errors uniformly.</summary>
    Private Sub WithConnection(action As Action(Of MySqlConnection), errorPrefix As String, Optional finallyAction As Action = Nothing)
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

    Private Function GetComboBoxAction(comboBox As ComboBox) As String
        If comboBox Is Nothing OrElse comboBox.SelectedItem Is Nothing Then Return "Create"
        Dim item = TryCast(comboBox.SelectedItem, ComboBoxItem)
        Return If(item?.Content?.ToString(), "Create")
    End Function

    Private Function Confirm(message As String, title As String) As Boolean
        Return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) = MessageBoxResult.Yes
    End Function

    Private Sub SetVisible(visible As Boolean, ParamArray controls() As UIElement)
        Dim vis = If(visible, Visibility.Visible, Visibility.Collapsed)
        For Each c In controls
            If c IsNot Nothing Then c.Visibility = vis
        Next
    End Sub

    Private Sub SetResultsGrid(dt As DataTable)
        If _grid Is Nothing Then Return
        _grid.ItemsSource = dt.DefaultView
        _grid.Visibility = Visibility.Visible
    End Sub
#End Region

End Class