Imports MySql.Data.MySqlClient
Imports System.Windows

Partial Public Class CreateCourseWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub CreateCourse_Save_Click(sender As Object, e As RoutedEventArgs)
        Try
            If String.IsNullOrWhiteSpace(CourseCodeBox.Text) OrElse
               String.IsNullOrWhiteSpace(ClassCodeBox.Text) OrElse
               String.IsNullOrWhiteSpace(CourseNameBox.Text) Then
                ValidationMessage.Visibility = Visibility.Visible
                ValidationMessage.Text = "Course code, class code, and class name are required."
                Return
            End If

            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()

                Using transaction = conn.BeginTransaction()
                    Using cmd As New MySqlCommand(
                        "INSERT INTO courses (course_code, class_code, course_name, description, instructor_id, created_at, updated_at) 
                         VALUES (@code, @class, @name, @description, @instructor, NOW(), NOW())",
                        conn, transaction)

                        cmd.Parameters.AddWithValue("@code", CourseCodeBox.Text.Trim())
                        cmd.Parameters.AddWithValue("@class", ClassCodeBox.Text.Trim())
                        cmd.Parameters.AddWithValue("@name", CourseNameBox.Text.Trim())
                        cmd.Parameters.AddWithValue("@description", CourseDescriptionBox.Text.Trim())
                        cmd.Parameters.AddWithValue("@instructor", Session.CurrentUser.UserId)

                        cmd.ExecuteNonQuery()

                        Using memberCmd As New MySqlCommand(
                            "INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) 
                             VALUES (@course_id, @user_id, 'instructor', NOW())",
                            conn, transaction)

                            memberCmd.Parameters.AddWithValue("@course_id", cmd.LastInsertedId)
                            memberCmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                            memberCmd.ExecuteNonQuery()
                        End Using
                    End Using

                    transaction.Commit()
                End Using
            End Using

            MessageBox.Show("Course created successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information)
            Close()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Create Course Error", MessageBoxButton.OK, MessageBoxImage.Error)
        End Try
    End Sub
End Class