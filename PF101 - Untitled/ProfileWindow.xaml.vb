Imports MySql.Data.MySqlClient
Imports System.Windows

Partial Public Class ProfileWindow
    Inherits Window

    Public Sub New()
        InitializeComponent()
        ProfileNameText.Text = Session.CurrentUser.FullName
        ProfileRoleText.Text = If(Session.CurrentUser.Role.Equals("instructor", StringComparison.OrdinalIgnoreCase), "Teacher", Session.CurrentUser.Role)
        FullNameBox.Text = Session.CurrentUser.FullName
        EmailBox.Text = Session.CurrentUser.Email
        RoleBox.Text = ProfileRoleText.Text
        UserIdBox.Text = Session.CurrentUser.UserId.ToString()
    End Sub

    Private Sub Save_Click(sender As Object, e As RoutedEventArgs)
        Try
            Using conn As New MySqlConnection(Auth.ConnectionString)
                conn.Open()
                Using cmd As New MySqlCommand("UPDATE users SET full_name = @full_name, email = @email, updated_at = NOW() WHERE user_id = @user_id", conn)
                    cmd.Parameters.AddWithValue("@full_name", FullNameBox.Text.Trim())
                    cmd.Parameters.AddWithValue("@email", EmailBox.Text.Trim())
                    cmd.Parameters.AddWithValue("@user_id", Session.CurrentUser.UserId)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            Session.CurrentUser.FullName = FullNameBox.Text.Trim()
            Session.CurrentUser.Email = EmailBox.Text.Trim()
            ProfileNameText.Text = Session.CurrentUser.FullName
            StatusText.Text = "Profile saved."
        Catch ex As Exception
            StatusText.Text = ex.Message
        End Try
    End Sub

    Private Sub Close_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub
End Class