Imports MySql.Data.MySqlClient
Imports System.Windows

Partial Public Class SubmissionDetailWindow
    Inherits Window

    Private ReadOnly _submissionId As Integer

    Public Sub New(submissionId As Integer)
        InitializeComponent()
        _submissionId = submissionId
        LoadSubmission()
    End Sub

    Private Sub LoadSubmission()
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Const sql As String = "SELECT u.full_name, a.title, s.submitted_at, s.content, s.file_path, s.grade, c.instructor_id FROM submissions s INNER JOIN users u ON u.user_id = s.user_id INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id WHERE s.submission_id = @id"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@id", _submissionId)
                    Using reader = cmd.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("Submission was not found.")
                        If reader.GetInt32(6) <> Session.CurrentUser.UserId Then Throw New UnauthorizedAccessException("You can only review submissions from your classes.")
                        StudentText.Text = reader.GetString(0)
                        AssignmentText.Text = reader.GetString(1)
                        SubmittedText.Text = "Submitted: " & reader.GetDateTime(2).ToString("MMMM d, yyyy h:mm tt") & Environment.NewLine & "File: " & If(reader.IsDBNull(4), "No file attached", reader.GetString(4))
                        ContentText.Text = If(reader.IsDBNull(3), "No written content submitted.", reader.GetString(3))
                        If Not reader.IsDBNull(5) Then GradeBox.Text = reader.GetValue(5).ToString()
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Submission details", MessageBoxButton.OK, MessageBoxImage.Warning)
            Close()
        End Try
    End Sub

    Private Sub SaveGrade_Click(sender As Object, e As RoutedEventArgs)
        Dim grade As Decimal
        If Not Decimal.TryParse(GradeBox.Text, grade) Then
            MessageBox.Show("Enter a valid grade.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("UPDATE submissions s INNER JOIN activities a ON a.activity_id = s.activity_id INNER JOIN courses c ON c.course_id = a.course_id SET s.grade = @grade, s.status = 'graded' WHERE s.submission_id = @id AND c.instructor_id = @user_id", conn)
                    cmd.Parameters.AddWithValue("@grade", grade)
                    cmd.Parameters.AddWithValue("@id", _submissionId)
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New UnauthorizedAccessException("You cannot grade this submission.")
                End Using
            End Using
            MessageBox.Show("Grade saved.", "Submission", MessageBoxButton.OK, MessageBoxImage.Information)
            Close()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Unable to save grade", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
    End Sub
End Class