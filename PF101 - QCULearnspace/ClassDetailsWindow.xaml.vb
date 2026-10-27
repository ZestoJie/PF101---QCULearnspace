Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Windows

Partial Public Class ClassDetailsWindow
    Inherits Window

    Private ReadOnly _courseCode As String

    Public Sub New(courseCode As String)
        InitializeComponent()
        _courseCode = courseCode
        LoadClass()
    End Sub

    Private Sub LoadClass()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Dim courseId As Integer
                Using cmd As New MySqlCommand("SELECT c.course_id, c.course_name, c.class_code, c.description, u.full_name FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id WHERE c.course_code = @code", conn)
                    cmd.Parameters.AddWithValue("@code", _courseCode)
                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("Class not found.")
                        courseId = reader.GetInt32(0)
                        CourseTitleText.Text = reader.GetString(1)
                        CourseMetaText.Text = reader.GetString(2) & "  •  " & _courseCode
                        DescriptionText.Text = If(reader.IsDBNull(3), "No class description provided.", reader.GetString(3))
                        InstructorText.Text = "Teacher: " & reader.GetString(4)
                    End Using
                End Using
                MaterialsGrid.ItemsSource = GetTable(conn, "SELECT title AS 'File Title', description AS Description, file_type AS Type, uploaded_at AS Date, file_path AS FilePath FROM learning_materials WHERE course_id = @course_id ORDER BY uploaded_at DESC", courseId).DefaultView
                ActivitiesGrid.ItemsSource = GetTable(conn, "SELECT activity_id AS ID, title AS Title, type AS Type, due_date AS 'Due Date', max_score AS 'Max Score' FROM activities WHERE course_id = @course_id ORDER BY due_date", courseId).DefaultView
            End Using
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Class details", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub

    Private Function GetTable(conn As MySqlConnection, sql As String, courseId As Integer) As DataTable
        Using cmd As New MySqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@course_id", courseId)
            Using adapter As New MySqlDataAdapter(cmd)
                Dim result As New DataTable()
                adapter.Fill(result)
                Return result
            End Using
        End Using
    End Function
End Class