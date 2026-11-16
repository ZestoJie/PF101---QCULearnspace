Imports System.Data
Imports MySql.Data.MySqlClient

Public Class AdminViewModel
    Inherits ViewModelBase

    Private ReadOnly _database As IDbConnectionFactory
    Private ReadOnly _session As SessionService
    Private ReadOnly _navigation As INavigationService

    Public Sub New(database As IDbConnectionFactory, session As SessionService, navigation As INavigationService)
        If database Is Nothing Then Throw New ArgumentNullException(NameOf(database))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))
        If navigation Is Nothing Then Throw New ArgumentNullException(NameOf(navigation))
        _database = database
        _session = session
        _navigation = navigation
    End Sub

    Public ReadOnly Property IsAdministrator As Boolean
        Get
            Return _session.CurrentUser IsNot Nothing AndAlso _session.CurrentUser.Role.Equals("admin", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    Public ReadOnly Property CurrentUserId As Integer
        Get
            Return If(_session.CurrentUser Is Nothing, 0, _session.CurrentUser.UserId)
        End Get
    End Property

    Public Sub Logout()
        _session.CurrentUser = Nothing
        _navigation.NavigateToLogin()
    End Sub

    Public Function LoadUsers() As DataTable
        Return QueryTable("SELECT CAST(u.user_id AS CHAR) AS ID, u.full_name AS Name, u.login_code AS LoginCode, COALESCE(u.email, '') AS Email, r.role_name AS Role, IF(u.is_active = 1, 'Active', 'Inactive') AS Status FROM users u INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC")
    End Function

    Public Function LoadCourses() As DataTable
        Return QueryTable("SELECT c.course_code AS CourseCode, c.class_code AS ClassCode, c.course_name AS Title, COALESCE(c.description, '') AS Description, u.full_name AS Instructor, (SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id AND cm.role_in_course = 'student') AS Students, c.created_at AS CreatedAt FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id ORDER BY c.created_at DESC")
    End Function

    Public Function LoadInstructors() As DataTable
        Return QueryTable("SELECT u.user_id AS UserId, u.full_name AS FullName FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor' AND u.is_active = 1 ORDER BY u.full_name")
    End Function

    Public Function GetDashboardData() As AdminDashboardData
        Dim data As New AdminDashboardData With {
            .TotalUsers = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users")),
            .TotalCourses = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM courses")),
            .RecentUsers = QueryTable("SELECT Activity FROM (SELECT CONCAT('User registered: ', full_name) AS Activity, created_at AS EventDate FROM users UNION ALL SELECT CONCAT('Course created: ', course_name), created_at FROM courses) AS activity_feed ORDER BY EventDate DESC LIMIT 6").DefaultView
        }
        Return data
    End Function

    Public Sub UpdateUserRole(userId As Integer, roleName As String)
        Dim roleId = QueryScalar("SELECT role_id FROM roles WHERE role_name = @role LIMIT 1", New MySqlParameter("@role", roleName))
        If roleId Is Nothing OrElse roleId Is DBNull.Value Then Throw New InvalidOperationException("The selected role does not exist in the database.")
        Dim codePrefix = If(roleName.Equals("student", StringComparison.OrdinalIgnoreCase), "S-", If(roleName.Equals("instructor", StringComparison.OrdinalIgnoreCase), "F-", "ADMIN-"))
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand("UPDATE users SET role_id = @role_id, login_code = CONCAT(@code_prefix, LPAD(user_id, 6, '0')), updated_at = NOW() WHERE user_id = @user_id", conn)
                cmd.Parameters.AddWithValue("@role_id", roleId)
                cmd.Parameters.AddWithValue("@code_prefix", codePrefix)
                cmd.Parameters.AddWithValue("@user_id", userId)
                If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The selected user was not found.")
            End Using
        End Using
    End Sub

    Public Sub UpdateUserLoginCode(userId As Integer, loginCode As String)
        If userId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(userId))
        If String.IsNullOrWhiteSpace(loginCode) Then Throw New ArgumentException("Enter a login ID/code.", NameOf(loginCode))
        ExecuteNonQueryRequireRow("UPDATE users SET login_code = @login_code, updated_at = NOW() WHERE user_id = @user_id",
                                  "The selected user was not found.",
                                  New MySqlParameter("@login_code", loginCode.Trim()),
                                  New MySqlParameter("@user_id", userId))
    End Sub

    Public Sub SetUserActive(userId As Integer, isActive As Boolean)
        ExecuteNonQueryRequireRow("UPDATE users SET is_active = @is_active, updated_at = NOW() WHERE user_id = @user_id",
                                  "The selected user was not found.",
                                  New MySqlParameter("@is_active", If(isActive, 1, 0)),
                                  New MySqlParameter("@user_id", userId))
    End Sub

    Public Sub AddCourse(code As String, classCode As String, title As String, description As String, instructorId As Integer)
        Using conn = _database.CreateConnection()
            conn.Open()
            Using transaction = conn.BeginTransaction()
                Using cmd As New MySqlCommand("INSERT INTO courses (course_code, class_code, course_name, description, instructor_id, created_at, updated_at) VALUES (@code, @class_code, @name, @description, @instructor_id, NOW(), NOW())", conn, transaction)
                    cmd.Parameters.AddWithValue("@code", code)
                    cmd.Parameters.AddWithValue("@class_code", classCode)
                    cmd.Parameters.AddWithValue("@name", title)
                    cmd.Parameters.AddWithValue("@description", description)
                    cmd.Parameters.AddWithValue("@instructor_id", instructorId)
                    cmd.ExecuteNonQuery()
                    Using memberCmd As New MySqlCommand("INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'instructor', NOW())", conn, transaction)
                        memberCmd.Parameters.AddWithValue("@course_id", cmd.LastInsertedId)
                        memberCmd.Parameters.AddWithValue("@user_id", instructorId)
                        memberCmd.ExecuteNonQuery()
                    End Using
                End Using
                transaction.Commit()
            End Using
        End Using
    End Sub

    Public Function GetReport(reportTag As String) As AdminReportData
        Select Case reportTag
            Case "user"
                Return New AdminReportData With {
                    .Title = "User Registration Report",
                    .Content = $"• Total users: {Count("SELECT COUNT(*) FROM users")}" & vbCrLf &
                               $"• Active students: {Count("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'student' AND u.is_active = 1")}" & vbCrLf &
                               $"• Active instructors: {Count("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor' AND u.is_active = 1")}" & vbCrLf &
                               $"• Administrators: {Count("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'admin'")}" & vbCrLf & "All-time totals from the database."
                }
            Case "course"
                Dim mostEnrolled = QueryScalar("SELECT CONCAT(c.course_code, ' - ', c.course_name) FROM courses c LEFT JOIN course_members cm ON cm.course_id = c.course_id AND cm.role_in_course = 'student' GROUP BY c.course_id, c.course_code, c.course_name ORDER BY COUNT(cm.member_id) DESC LIMIT 1")
                Return New AdminReportData With {
                    .Title = "Course Enrollment Report",
                    .Content = $"• Courses: {Count("SELECT COUNT(*) FROM courses")}" & vbCrLf &
                               $"• Student enrollments: {Count("SELECT COUNT(*) FROM course_members WHERE role_in_course = 'student'")}" & vbCrLf &
                               "• Most enrolled: " & If(mostEnrolled Is Nothing OrElse mostEnrolled Is DBNull.Value, "No courses", mostEnrolled.ToString()) & vbCrLf & "All-time totals from the database."
                }
            Case Else
                Throw New ArgumentOutOfRangeException(NameOf(reportTag))
        End Select
    End Function

    Private Function Count(sql As String) As Integer
        Return Convert.ToInt32(QueryScalar(sql))
    End Function

    Private Function QueryTable(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Using adapter As New MySqlDataAdapter(cmd)
                    Dim result As New DataTable()
                    adapter.Fill(result)
                    Return result
                End Using
            End Using
        End Using
    End Function

    Private Function QueryScalar(sql As String, ParamArray parameters() As MySqlParameter) As Object
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                Return cmd.ExecuteScalar()
            End Using
        End Using
    End Function

    Private Sub ExecuteNonQueryRequireRow(sql As String, missingRecordMessage As String, ParamArray parameters() As MySqlParameter)
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException(missingRecordMessage)
            End Using
        End Using
    End Sub
End Class

Public Class AdminDashboardData
    Public Property TotalUsers As Integer
    Public Property TotalCourses As Integer
    Public Property RecentUsers As DataView
End Class

Public Class AdminReportData
    Public Property Title As String
    Public Property Content As String
End Class
