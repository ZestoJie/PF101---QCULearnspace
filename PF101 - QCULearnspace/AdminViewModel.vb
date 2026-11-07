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
        Return QueryTable("SELECT CAST(u.user_id AS CHAR) AS ID, u.full_name AS Name, u.email AS Email, r.role_name AS Role, IF(u.is_active = 1, 'Active', 'Inactive') AS Status FROM users u INNER JOIN roles r ON r.role_id = u.role_id ORDER BY u.created_at DESC")
    End Function

    Public Function LoadCourses() As DataTable
        Return QueryTable("SELECT c.course_code AS CourseCode, c.class_code AS ClassCode, c.course_name AS Title, COALESCE(c.description, '') AS Description, u.full_name AS Instructor, (SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id AND cm.role_in_course = 'student') AS Students, c.created_at AS CreatedAt FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id ORDER BY c.created_at DESC")
    End Function

    Public Function LoadInstructors() As DataTable
        Return QueryTable("SELECT u.user_id AS UserId, u.full_name AS FullName FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor' AND u.is_active = 1 ORDER BY u.full_name")
    End Function

    Public Function LoadFacilities() As DataTable
        Return QueryTable("SELECT facility_id AS ID, name AS FacilityName, type AS Type, capacity AS Capacity, location AS Location, IF(is_active = 1, 'Active', 'Inactive') AS Status FROM facilities ORDER BY name")
    End Function

    Public Function LoadBookings() As DataTable
        Return QueryTable("SELECT CAST(r.reservation_id AS CHAR) AS BookingID, f.name AS Facility, u.full_name AS RequestedBy, CONCAT(DATE_FORMAT(r.reservation_date, '%b %e, %Y'), ' (', TIME_FORMAT(r.start_time, '%h:%i %p'), ' - ', TIME_FORMAT(r.end_time, '%h:%i %p'), ')') AS Schedule, r.purpose AS Purpose, r.status AS Status FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id INNER JOIN users u ON u.user_id = r.user_id ORDER BY r.created_at DESC")
    End Function

    Public Function GetDashboardData() As AdminDashboardData
        Dim data As New AdminDashboardData With {
            .TotalUsers = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users")),
            .TotalCourses = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM courses")),
            .TotalBookings = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations")),
            .PendingBookings = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM reservations WHERE status = 'pending'")),
            .RecentUsers = QueryTable("SELECT Activity FROM (SELECT CONCAT('User registered: ', full_name) AS Activity, created_at AS EventDate FROM users UNION ALL SELECT CONCAT('Course created: ', course_name), created_at FROM courses UNION ALL SELECT CONCAT('Booking ', r.status, ': ', f.name), r.created_at FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id) AS activity_feed ORDER BY EventDate DESC LIMIT 6").DefaultView,
            .RecentBookings = QueryTable("SELECT CONCAT(f.name, ' — ', DATE_FORMAT(r.reservation_date, '%b %e, %Y'), ' ', TIME_FORMAT(r.start_time, '%h:%i %p')) AS Activity FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id WHERE r.reservation_date >= CURDATE() AND r.status = 'approved' ORDER BY r.reservation_date, r.start_time LIMIT 6").DefaultView
        }
        Return data
    End Function

    Public Sub UpdateUserRole(userId As Integer, roleName As String)
        Dim roleId = QueryScalar("SELECT role_id FROM roles WHERE role_name = @role LIMIT 1", New MySqlParameter("@role", roleName))
        If roleId Is Nothing OrElse roleId Is DBNull.Value Then Throw New InvalidOperationException("The selected role does not exist in the database.")
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand("UPDATE users SET role_id = @role_id, updated_at = NOW() WHERE user_id = @user_id", conn)
                cmd.Parameters.AddWithValue("@role_id", roleId)
                cmd.Parameters.AddWithValue("@user_id", userId)
                If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The selected user was not found.")
            End Using
        End Using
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

    Public Sub AddFacility(name As String, facilityType As String, capacity As Integer, location As String)
        ExecuteNonQuery("INSERT INTO facilities (name, type, capacity, location, description, is_active, created_at, updated_at) VALUES (@name, @type, @capacity, @location, '', 1, NOW(), NOW())",
                        New MySqlParameter("@name", name),
                        New MySqlParameter("@type", facilityType),
                        New MySqlParameter("@capacity", capacity),
                        New MySqlParameter("@location", location))
    End Sub

    Public Sub SetFacilityActive(facilityId As Integer, isActive As Boolean)
        ExecuteNonQueryRequireRow("UPDATE facilities SET is_active = @is_active, updated_at = NOW() WHERE facility_id = @facility_id",
                                  "The selected facility no longer exists.",
                                  New MySqlParameter("@is_active", If(isActive, 1, 0)),
                                  New MySqlParameter("@facility_id", facilityId))
    End Sub

    Public Sub ReviewBooking(reservationId As Integer, newStatus As String)
        If newStatus <> "approved" AndAlso newStatus <> "declined" Then Throw New ArgumentOutOfRangeException(NameOf(newStatus))
        Using conn = _database.CreateConnection()
            conn.Open()
            Using transaction = conn.BeginTransaction()
                Dim facilityId As Integer
                Dim reservationDate As DateTime
                Dim startTime As Object
                Dim endTime As Object
                Using reservationCmd As New MySqlCommand("SELECT facility_id, reservation_date, start_time, end_time, status FROM reservations WHERE reservation_id = @id FOR UPDATE", conn, transaction)
                    reservationCmd.Parameters.AddWithValue("@id", reservationId)
                    Using reader = reservationCmd.ExecuteReader()
                        If Not reader.Read() Then Throw New InvalidOperationException("The selected booking no longer exists.")
                        facilityId = reader.GetInt32(0)
                        reservationDate = reader.GetDateTime(1)
                        startTime = reader.GetValue(2)
                        endTime = reader.GetValue(3)
                        If Not reader.GetString(4).Equals("pending", StringComparison.OrdinalIgnoreCase) Then Throw New InvalidOperationException("Only pending bookings can be reviewed.")
                    End Using
                End Using

                If newStatus = "approved" Then
                    Using facilityLock As New MySqlCommand("SELECT facility_id FROM facilities WHERE facility_id = @facility_id AND is_active = 1 FOR UPDATE", conn, transaction)
                        facilityLock.Parameters.AddWithValue("@facility_id", facilityId)
                        If facilityLock.ExecuteScalar() Is Nothing Then Throw New InvalidOperationException("This facility is no longer active and cannot be approved.")
                    End Using
                    Using conflictCmd As New MySqlCommand("SELECT COUNT(*) FROM reservations WHERE facility_id = @facility_id AND reservation_id <> @id AND reservation_date = @date AND status = 'approved' AND start_time < @end_time AND end_time > @start_time", conn, transaction)
                        conflictCmd.Parameters.AddWithValue("@facility_id", facilityId)
                        conflictCmd.Parameters.AddWithValue("@id", reservationId)
                        conflictCmd.Parameters.AddWithValue("@date", reservationDate.Date)
                        conflictCmd.Parameters.AddWithValue("@start_time", startTime)
                        conflictCmd.Parameters.AddWithValue("@end_time", endTime)
                        If Convert.ToInt32(conflictCmd.ExecuteScalar()) > 0 Then Throw New InvalidOperationException("Another booking has already been approved for this time.")
                    End Using
                End If

                Using updateCmd As New MySqlCommand("UPDATE reservations SET status = @status, updated_at = NOW() WHERE reservation_id = @id AND status = 'pending'", conn, transaction)
                    updateCmd.Parameters.AddWithValue("@status", newStatus)
                    updateCmd.Parameters.AddWithValue("@id", reservationId)
                    If updateCmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("This booking was already reviewed.")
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
            Case "facility"
                Dim mostRequested = QueryScalar("SELECT f.name FROM reservations r INNER JOIN facilities f ON f.facility_id = r.facility_id GROUP BY f.facility_id, f.name ORDER BY COUNT(*) DESC LIMIT 1")
                Return New AdminReportData With {
                    .Title = "Facility Usage Report",
                    .Content = $"• Registered facilities: {Count("SELECT COUNT(*) FROM facilities")}" & vbCrLf &
                               $"• Active facilities: {Count("SELECT COUNT(*) FROM facilities WHERE is_active = 1")}" & vbCrLf &
                               $"• Inactive facilities: {Count("SELECT COUNT(*) FROM facilities WHERE is_active = 0")}" & vbCrLf &
                               "• Most requested: " & If(mostRequested Is Nothing OrElse mostRequested Is DBNull.Value, "No reservations", mostRequested.ToString())
                }
            Case "booking"
                Return New AdminReportData With {
                    .Title = "Booking Summary Report",
                    .Content = $"• Total reservations: {Count("SELECT COUNT(*) FROM reservations")}" & vbCrLf &
                               $"• Pending approval: {Count("SELECT COUNT(*) FROM reservations WHERE status = 'pending'")}" & vbCrLf &
                               $"• Approved: {Count("SELECT COUNT(*) FROM reservations WHERE status = 'approved'")}" & vbCrLf &
                               $"• Declined: {Count("SELECT COUNT(*) FROM reservations WHERE status = 'declined'")}" & vbCrLf &
                               $"• Cancelled: {Count("SELECT COUNT(*) FROM reservations WHERE status = 'cancelled'")}"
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

    Private Sub ExecuteNonQuery(sql As String, ParamArray parameters() As MySqlParameter)
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                cmd.Parameters.AddRange(parameters)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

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
    Public Property TotalBookings As Integer
    Public Property PendingBookings As Integer
    Public Property RecentUsers As DataView
    Public Property RecentBookings As DataView
End Class

Public Class AdminReportData
    Public Property Title As String
    Public Property Content As String
End Class
