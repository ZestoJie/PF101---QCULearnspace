Imports System.Data
Imports System.IO
Imports System.Security.Cryptography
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
            If _session.CurrentUser IsNot Nothing AndAlso _session.CurrentUser.UserId > 0 Then
                Return _session.CurrentUser.UserId
            End If
            Dim fallbackId = QueryScalar("SELECT u.user_id FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'admin' AND u.is_active = 1 ORDER BY u.user_id ASC LIMIT 1")
            Return If(fallbackId IsNot Nothing AndAlso fallbackId IsNot DBNull.Value, Convert.ToInt32(fallbackId), 3)
        End Get
    End Property

    Public Sub Logout()
        _session.CurrentUser = Nothing
        _navigation.NavigateToLogin()
    End Sub

    ''' <summary>
    ''' Automatically adds the extended wireframe columns to qculearnspace if they are not yet present.
    ''' </summary>
    Public Sub EnsureWireframeSchema()
        Dim userColumns As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
            {"email", "VARCHAR(150) NULL"},
            {"program", "VARCHAR(50) NULL"},
            {"year_level", "VARCHAR(30) NULL"},
            {"section", "VARCHAR(30) NULL"},
            {"department", "VARCHAR(100) NULL"},
            {"contact_number", "VARCHAR(30) NULL"},
            {"position_title", "VARCHAR(100) NULL"},
            {"campus", "VARCHAR(100) NULL"},
            {"profile_photo_data", "MEDIUMBLOB NULL"}
        }

        For Each kvp In userColumns
            Dim existsCount As Integer = Convert.ToInt32(QueryScalar(
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'users' AND COLUMN_NAME = @col",
                New MySqlParameter("@col", kvp.Key)))
            If existsCount = 0 Then
                ExecuteNonQuery($"ALTER TABLE `users` ADD COLUMN `{kvp.Key}` {kvp.Value}")
            End If
        Next

        Dim photoColumnExists As Integer = Convert.ToInt32(QueryScalar(
            "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'users' AND COLUMN_NAME = 'profile_photo_data'"))
        If photoColumnExists = 0 Then
            ExecuteNonQuery("ALTER TABLE `users` ADD COLUMN `profile_photo_data` MEDIUMBLOB NULL")
        End If

        Dim courseActiveExists As Integer = Convert.ToInt32(QueryScalar(
            "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'courses' AND COLUMN_NAME = 'is_active'"))
        If courseActiveExists = 0 Then
            ExecuteNonQuery("ALTER TABLE `courses` ADD COLUMN `is_active` TINYINT(1) NOT NULL DEFAULT 1")
        End If
    End Sub

    ' =========================================================================
    ' 1. DASHBOARD DATA
    ' =========================================================================
    Public Function GetDashboardData() As AdminDashboardData
        Dim adminNameObj = QueryScalar("SELECT CONCAT_WS(' ', first_name, NULLIF(middle_name, ''), last_name) FROM users WHERE user_id = @uid LIMIT 1", New MySqlParameter("@uid", CurrentUserId))
        Dim adminFullName As String = If(adminNameObj IsNot Nothing AndAlso adminNameObj IsNot DBNull.Value, adminNameObj.ToString(), "Admin")

        Return New AdminDashboardData With {
            .AdminFullName = adminFullName,
            .TotalStudents = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'student'")),
            .TotalFaculty = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor'")),
            .TotalClasses = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM courses")),
            .ActiveClasses = Convert.ToInt32(QueryScalar("SELECT COUNT(*) FROM courses WHERE is_active = 1")),
            .RecentStudents = QueryTable("SELECT CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName, DATE_FORMAT(u.created_at, '%b %d, %Y') AS DateLabel FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'student' ORDER BY u.created_at DESC LIMIT 6").DefaultView,
            .RecentFaculty = QueryTable("SELECT CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName, DATE_FORMAT(u.created_at, '%b %d, %Y') AS DateLabel FROM users u INNER JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'instructor' ORDER BY u.created_at DESC LIMIT 4").DefaultView,
            .RecentClasses = QueryTable("SELECT course_name AS CourseName, course_code AS CourseCode FROM courses ORDER BY created_at DESC LIMIT 4").DefaultView
        }
    End Function

    ' =========================================================================
    ' 2. STUDENT MANAGEMENT
    ' =========================================================================
    Public Function LoadStudents() As DataTable
        Return QueryTable(
            "SELECT u.user_id AS UserId, u.login_code AS StudentID, " &
            "CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName, " &
            "u.first_name AS FirstName, u.middle_name AS MiddleName, u.last_name AS LastName, " &
            "COALESCE(u.email, '') AS Email, COALESCE(u.program, '') AS Program, " &
            "COALESCE(u.year_level, '') AS YearLevel, COALESCE(u.section, '') AS Section, " &
            "IF(u.is_active = 1, 'ACTIVE', 'INACTIVE') AS Status " &
            "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
            "WHERE r.role_name = 'student' ORDER BY u.last_name, u.first_name, u.middle_name")
    End Function

    Public Sub SaveStudent(editingUserId As Integer?, studentIdCode As String, name As PersonName, email As String, program As String, yearLevel As String, section As String, rawPassword As String, isActive As Boolean)
        If String.IsNullOrWhiteSpace(studentIdCode) Then Throw New ArgumentException("Student ID is required.")
        If name Is Nothing OrElse String.IsNullOrWhiteSpace(name.FirstName) OrElse String.IsNullOrWhiteSpace(name.LastName) Then
            Throw New ArgumentException("First name and last name are required.")
        End If

        If Not editingUserId.HasValue Then
            Dim effectivePassword As String = If(String.IsNullOrWhiteSpace(rawPassword), studentIdCode.Trim(), rawPassword.Trim())
            Dim hash As String = HashPasswordPBKDF2(effectivePassword)

            ExecuteNonQuery(
                "INSERT INTO users (role_id, first_name, middle_name, last_name, full_name, email, program, year_level, section, password_hash, is_active, created_at, updated_at, login_code) " &
                "VALUES ((SELECT role_id FROM roles WHERE role_name = 'student' LIMIT 1), @first_name, @middle_name, @last_name, @full_name, @email, @program, @year_level, @section, @password_hash, @is_active, NOW(), NOW(), @login_code)",
                New MySqlParameter("@first_name", name.FirstName),
                New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
                New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
                New MySqlParameter("@full_name", name.DisplayName),
                New MySqlParameter("@email", DbNullIfEmpty(email)),
                New MySqlParameter("@program", DbNullIfEmpty(program)),
                New MySqlParameter("@year_level", DbNullIfEmpty(yearLevel)),
                New MySqlParameter("@section", DbNullIfEmpty(section)),
                New MySqlParameter("@password_hash", hash),
                New MySqlParameter("@is_active", If(isActive, 1, 0)),
                New MySqlParameter("@login_code", studentIdCode.Trim()))
        Else
            If String.IsNullOrWhiteSpace(rawPassword) Then
                ExecuteNonQueryRequireRow(
                    "UPDATE users SET login_code = @login_code, first_name = @first_name, middle_name = @middle_name, last_name = @last_name, " &
                    "full_name = @full_name, email = @email, program = @program, " &
                    "year_level = @year_level, section = @section, is_active = @is_active, updated_at = NOW() WHERE user_id = @uid",
                    "Student record was not found.",
                    New MySqlParameter("@login_code", studentIdCode.Trim()),
                    New MySqlParameter("@first_name", name.FirstName),
                    New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
                    New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
                    New MySqlParameter("@full_name", name.DisplayName),
                    New MySqlParameter("@email", DbNullIfEmpty(email)),
                    New MySqlParameter("@program", DbNullIfEmpty(program)),
                    New MySqlParameter("@year_level", DbNullIfEmpty(yearLevel)),
                    New MySqlParameter("@section", DbNullIfEmpty(section)),
                    New MySqlParameter("@is_active", If(isActive, 1, 0)),
                    New MySqlParameter("@uid", editingUserId.Value))
            Else
                ExecuteNonQueryRequireRow(
                    "UPDATE users SET login_code = @login_code, first_name = @first_name, middle_name = @middle_name, last_name = @last_name, " &
                    "full_name = @full_name, email = @email, program = @program, " &
                    "year_level = @year_level, section = @section, password_hash = @password_hash, is_active = @is_active, updated_at = NOW() WHERE user_id = @uid",
                    "Student record was not found.",
                    New MySqlParameter("@login_code", studentIdCode.Trim()),
                    New MySqlParameter("@first_name", name.FirstName),
                    New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
                    New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
                    New MySqlParameter("@full_name", name.DisplayName),
                    New MySqlParameter("@email", DbNullIfEmpty(email)),
                    New MySqlParameter("@program", DbNullIfEmpty(program)),
                    New MySqlParameter("@year_level", DbNullIfEmpty(yearLevel)),
                    New MySqlParameter("@section", DbNullIfEmpty(section)),
                    New MySqlParameter("@password_hash", HashPasswordPBKDF2(rawPassword.Trim())),
                    New MySqlParameter("@is_active", If(isActive, 1, 0)),
                    New MySqlParameter("@uid", editingUserId.Value))
            End If
        End If
    End Sub

    ' =========================================================================
    ' 3. FACULTY MANAGEMENT
    ' =========================================================================
    Public Function LoadFaculty() As DataTable
        Return QueryTable(
            "SELECT u.user_id AS UserId, u.login_code AS FacultyID, " &
            "CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName, " &
            "u.first_name AS FirstName, u.middle_name AS MiddleName, u.last_name AS LastName, " &
            "COALESCE(u.email, '') AS Email, COALESCE(u.department, '') AS Department, " &
            "(SELECT COUNT(*) FROM courses c WHERE c.instructor_id = u.user_id) AS AssignedClasses, " &
            "IF(u.is_active = 1, 'ACTIVE', 'INACTIVE') AS Status " &
            "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
            "WHERE r.role_name = 'instructor' ORDER BY u.created_at DESC")
    End Function

    Public Function LoadActiveInstructors() As DataTable
        Return QueryTable(
            "SELECT u.user_id AS UserId, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName " &
            "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
            "WHERE r.role_name = 'instructor' AND u.is_active = 1 ORDER BY u.last_name, u.first_name, u.middle_name")
    End Function

    Public Sub SaveFaculty(editingUserId As Integer?, facultyIdCode As String, name As PersonName, email As String, department As String, rawPassword As String, isActive As Boolean)
        If String.IsNullOrWhiteSpace(facultyIdCode) Then Throw New ArgumentException("Faculty ID is required.")
        If name Is Nothing OrElse String.IsNullOrWhiteSpace(name.FirstName) OrElse String.IsNullOrWhiteSpace(name.LastName) Then
            Throw New ArgumentException("First name and last name are required.")
        End If

        If Not editingUserId.HasValue Then
            Dim effectivePassword As String = If(String.IsNullOrWhiteSpace(rawPassword), facultyIdCode.Trim(), rawPassword.Trim())
            Dim hash As String = HashPasswordPBKDF2(effectivePassword)

            ExecuteNonQuery(
                "INSERT INTO users (role_id, first_name, middle_name, last_name, full_name, email, department, password_hash, is_active, created_at, updated_at, login_code) " &
                "VALUES ((SELECT role_id FROM roles WHERE role_name = 'instructor' LIMIT 1), @first_name, @middle_name, @last_name, @full_name, @email, @department, @password_hash, @is_active, NOW(), NOW(), @login_code)",
                New MySqlParameter("@first_name", name.FirstName),
                New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
                New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
                New MySqlParameter("@full_name", name.DisplayName),
                New MySqlParameter("@email", DbNullIfEmpty(email)),
                New MySqlParameter("@department", DbNullIfEmpty(department)),
                New MySqlParameter("@password_hash", hash),
                New MySqlParameter("@is_active", If(isActive, 1, 0)),
                New MySqlParameter("@login_code", facultyIdCode.Trim()))
        Else
            If String.IsNullOrWhiteSpace(rawPassword) Then
                ExecuteNonQueryRequireRow(
                    "UPDATE users SET login_code = @login_code, first_name = @first_name, middle_name = @middle_name, last_name = @last_name, " &
                    "full_name = @full_name, email = @email, department = @department, " &
                    "is_active = @is_active, updated_at = NOW() WHERE user_id = @uid",
                    "Faculty record was not found.",
                    New MySqlParameter("@login_code", facultyIdCode.Trim()),
                    New MySqlParameter("@first_name", name.FirstName),
                    New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
                    New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
                    New MySqlParameter("@full_name", name.DisplayName),
                    New MySqlParameter("@email", DbNullIfEmpty(email)),
                    New MySqlParameter("@department", DbNullIfEmpty(department)),
                    New MySqlParameter("@is_active", If(isActive, 1, 0)),
                    New MySqlParameter("@uid", editingUserId.Value))
            Else
                ExecuteNonQueryRequireRow(
                    "UPDATE users SET login_code = @login_code, first_name = @first_name, middle_name = @middle_name, last_name = @last_name, " &
                    "full_name = @full_name, email = @email, department = @department, " &
                    "password_hash = @password_hash, is_active = @is_active, updated_at = NOW() WHERE user_id = @uid",
                    "Faculty record was not found.",
                    New MySqlParameter("@login_code", facultyIdCode.Trim()),
                    New MySqlParameter("@first_name", name.FirstName),
                    New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
                    New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
                    New MySqlParameter("@full_name", name.DisplayName),
                    New MySqlParameter("@email", DbNullIfEmpty(email)),
                    New MySqlParameter("@department", DbNullIfEmpty(department)),
                    New MySqlParameter("@password_hash", HashPasswordPBKDF2(rawPassword.Trim())),
                    New MySqlParameter("@is_active", If(isActive, 1, 0)),
                    New MySqlParameter("@uid", editingUserId.Value))
            End If
        End If
    End Sub

    ' =========================================================================
    ' 4. CLASS / COURSE MANAGEMENT
    ' =========================================================================
    Public Function LoadCourses() As DataTable
        Return QueryTable(
            "SELECT c.course_id AS CourseId, c.course_name AS ClassName, c.course_code AS CourseCode, " &
            "c.class_code AS ClassCode, COALESCE(c.description, '') AS Description, " &
            "c.instructor_id AS InstructorId, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Instructor, " &
            "(SELECT COUNT(*) FROM course_members cm WHERE cm.course_id = c.course_id AND cm.role_in_course = 'student') AS Students, " &
            "IF(c.is_active = 1, 'ACTIVE', 'INACTIVE') AS Status " &
            "FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id " &
            "ORDER BY c.created_at DESC")
    End Function

    Public Sub SaveCourse(editingCourseId As Integer?, courseCode As String, classCode As String, className As String, description As String, instructorId As Integer, isActive As Boolean)
        If String.IsNullOrWhiteSpace(courseCode) Then Throw New ArgumentException("Course Code is required.")
        If String.IsNullOrWhiteSpace(classCode) Then Throw New ArgumentException("Class Code is required.")
        If String.IsNullOrWhiteSpace(className) Then Throw New ArgumentException("Class Name is required.")

        Using conn = _database.CreateConnection()
            conn.Open()
            Using tx = conn.BeginTransaction()
                If Not editingCourseId.HasValue Then
                    Using cmd As New MySqlCommand(
                        "INSERT INTO courses (course_code, class_code, course_name, description, instructor_id, is_active, created_at, updated_at) " &
                        "VALUES (@course_code, @class_code, @course_name, @description, @instructor_id, @is_active, NOW(), NOW())", conn, tx)
                        cmd.Parameters.AddWithValue("@course_code", courseCode.Trim())
                        cmd.Parameters.AddWithValue("@class_code", classCode.Trim())
                        cmd.Parameters.AddWithValue("@course_name", className.Trim())
                        cmd.Parameters.AddWithValue("@description", DbNullIfEmpty(description))
                        cmd.Parameters.AddWithValue("@instructor_id", instructorId)
                        cmd.Parameters.AddWithValue("@is_active", If(isActive, 1, 0))
                        cmd.ExecuteNonQuery()

                        Using memberCmd As New MySqlCommand(
                            "INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@course_id, @user_id, 'instructor', NOW())", conn, tx)
                            memberCmd.Parameters.AddWithValue("@course_id", cmd.LastInsertedId)
                            memberCmd.Parameters.AddWithValue("@user_id", instructorId)
                            memberCmd.ExecuteNonQuery()
                        End Using
                    End Using
                Else
                    Using cmd As New MySqlCommand(
                        "UPDATE courses SET course_code = @course_code, class_code = @class_code, course_name = @course_name, " &
                        "description = @description, instructor_id = @instructor_id, is_active = @is_active, updated_at = NOW() WHERE course_id = @cid", conn, tx)
                        cmd.Parameters.AddWithValue("@course_code", courseCode.Trim())
                        cmd.Parameters.AddWithValue("@class_code", classCode.Trim())
                        cmd.Parameters.AddWithValue("@course_name", className.Trim())
                        cmd.Parameters.AddWithValue("@description", DbNullIfEmpty(description))
                        cmd.Parameters.AddWithValue("@instructor_id", instructorId)
                        cmd.Parameters.AddWithValue("@is_active", If(isActive, 1, 0))
                        cmd.Parameters.AddWithValue("@cid", editingCourseId.Value)
                        If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("Class record was not found.")
                    End Using

                    Using cleanCmd As New MySqlCommand("DELETE FROM course_members WHERE course_id = @cid AND role_in_course = 'instructor'", conn, tx)
                        cleanCmd.Parameters.AddWithValue("@cid", editingCourseId.Value)
                        cleanCmd.ExecuteNonQuery()
                    End Using

                    Using addMemberCmd As New MySqlCommand(
                        "INSERT INTO course_members (course_id, user_id, role_in_course, joined_at) VALUES (@cid, @uid, 'instructor', NOW()) " &
                        "ON DUPLICATE KEY UPDATE role_in_course = 'instructor'", conn, tx)
                        addMemberCmd.Parameters.AddWithValue("@cid", editingCourseId.Value)
                        addMemberCmd.Parameters.AddWithValue("@uid", instructorId)
                        addMemberCmd.ExecuteNonQuery()
                    End Using
                End If
                tx.Commit()
            End Using
        End Using
    End Sub

    ' =========================================================================
    ' 5. PROFILE & PHOTO MANAGEMENT
    ' =========================================================================
    Public Function GetAdminProfile() As AdminProfileData
        Dim dt = QueryTable(
            "SELECT login_code, first_name, middle_name, last_name, " &
            "COALESCE(email, '') AS email, COALESCE(contact_number, '') AS contact_number, " &
            "COALESCE(department, 'Administrative Office') AS department, COALESCE(position_title, 'Administrator') AS position_title, " &
            "COALESCE(campus, 'SAN BARTOLOME') AS campus, profile_photo_data " &
            "FROM users WHERE user_id = @uid LIMIT 1",
            New MySqlParameter("@uid", CurrentUserId))

        If dt.Rows.Count = 0 Then
            Return New AdminProfileData With {
                .LoginCode = "001QCU#Learnspace",
                .Name = PersonName.FromDisplayName("Admin"),
                .Department = "Administrative Office",
                .PositionTitle = "Administrator",
                .Campus = "SAN BARTOLOME"
            }
        End If

        Dim r = dt.Rows(0)
        Return New AdminProfileData With {
            .LoginCode = r("login_code").ToString(),
            .Name = New PersonName With {
                .FirstName = If(IsDBNull(r("first_name")), String.Empty, r("first_name").ToString()),
                .MiddleName = If(IsDBNull(r("middle_name")), String.Empty, r("middle_name").ToString()),
                .LastName = If(IsDBNull(r("last_name")), String.Empty, r("last_name").ToString())
            },
            .Email = r("email").ToString(),
            .ContactNumber = r("contact_number").ToString(),
            .Department = r("department").ToString(),
            .PositionTitle = r("position_title").ToString(),
            .Campus = r("campus").ToString(),
            .ProfilePhotoData = If(IsDBNull(r("profile_photo_data")), Nothing, DirectCast(r("profile_photo_data"), Byte()))
        }
    End Function

    Public Sub SaveAdminProfile(name As PersonName, email As String, contactNumber As String, department As String, positionTitle As String, campus As String)
        If name Is Nothing OrElse String.IsNullOrWhiteSpace(name.FirstName) OrElse String.IsNullOrWhiteSpace(name.LastName) Then
            Throw New ArgumentException("First name and last name are required.")
        End If

        ExecuteNonQueryRequireRow(
            "UPDATE users SET first_name = @first_name, middle_name = @middle_name, last_name = @last_name, " &
            "full_name = @full_name, email = @email, contact_number = @contact, " &
            "department = @department, position_title = @position, campus = @campus, updated_at = NOW() WHERE user_id = @uid",
            "Administrator profile record was not found.",
            New MySqlParameter("@first_name", name.FirstName),
            New MySqlParameter("@middle_name", DbNullIfEmpty(name.MiddleName)),
            New MySqlParameter("@last_name", DbNullIfEmpty(name.LastName)),
            New MySqlParameter("@full_name", name.DisplayName),
            New MySqlParameter("@email", DbNullIfEmpty(email)),
            New MySqlParameter("@contact", DbNullIfEmpty(contactNumber)),
            New MySqlParameter("@department", DbNullIfEmpty(department)),
            New MySqlParameter("@position", DbNullIfEmpty(positionTitle)),
            New MySqlParameter("@campus", DbNullIfEmpty(campus)),
            New MySqlParameter("@uid", CurrentUserId))
    End Sub

    Public Sub SaveAdminPhoto(sourceFilePath As String)
        If String.IsNullOrWhiteSpace(sourceFilePath) OrElse Not File.Exists(sourceFilePath) Then
            Throw New FileNotFoundException("Selected image file was not found.")
        End If

        Dim imageBytes = File.ReadAllBytes(sourceFilePath)
        If imageBytes.Length > 10 * 1024 * 1024 Then
            Throw New ArgumentException("Choose an image smaller than 10 MB.")
        End If

        Dim selectedPhoto = ProfilePhotoStore.Load(imageBytes)
        If selectedPhoto Is Nothing Then
            Throw New InvalidDataException("Selected image file is not a valid image.")
        End If

        ExecuteNonQueryRequireRow(
            "UPDATE users SET profile_photo_data = @photo, updated_at = NOW() WHERE user_id = @uid",
            "Administrator profile record was not found.",
            New MySqlParameter("@photo", MySqlDbType.MediumBlob) With {.Value = imageBytes},
            New MySqlParameter("@uid", CurrentUserId))

        _session.SetProfilePhoto(selectedPhoto)
    End Sub

    ' =========================================================================
    ' DATABASE & PBKDF2 HELPERS
    ' =========================================================================
    Private Shared Function HashPasswordPBKDF2(password As String) As String
        Const iterations As Integer = 100000
        Dim salt(15) As Byte
        Using rng As RandomNumberGenerator = RandomNumberGenerator.Create()
            rng.GetBytes(salt)
        End Using

        Dim hash As Byte() = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32)
        Return $"PBKDF2${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}"
    End Function

    Private Shared Function DbNullIfEmpty(value As String) As Object
        Return If(String.IsNullOrWhiteSpace(value), DBNull.Value, CObj(value.Trim()))
    End Function

    Private Function QueryTable(sql As String, ParamArray parameters() As MySqlParameter) As DataTable
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                If parameters IsNot Nothing Then cmd.Parameters.AddRange(parameters)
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
                If parameters IsNot Nothing Then cmd.Parameters.AddRange(parameters)
                Return cmd.ExecuteScalar()
            End Using
        End Using
    End Function

    Private Sub ExecuteNonQuery(sql As String, ParamArray parameters() As MySqlParameter)
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                If parameters IsNot Nothing Then cmd.Parameters.AddRange(parameters)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub ExecuteNonQueryRequireRow(sql As String, missingRecordMessage As String, ParamArray parameters() As MySqlParameter)
        Using conn = _database.CreateConnection()
            conn.Open()
            Using cmd As New MySqlCommand(sql, conn)
                If parameters IsNot Nothing Then cmd.Parameters.AddRange(parameters)
                If cmd.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException(missingRecordMessage)
            End Using
        End Using
    End Sub
End Class

Public Class AdminDashboardData
    Public Property AdminFullName As String
    Public Property TotalStudents As Integer
    Public Property TotalFaculty As Integer
    Public Property TotalClasses As Integer
    Public Property ActiveClasses As Integer
    Public Property RecentStudents As DataView
    Public Property RecentFaculty As DataView
    Public Property RecentClasses As DataView
End Class

Public Class AdminProfileData
    Public Property LoginCode As String
    Public Property Name As PersonName
    Public ReadOnly Property FullName As String
        Get
            Return If(Name Is Nothing, String.Empty, Name.DisplayName)
        End Get
    End Property
    Public Property Email As String
    Public Property ContactNumber As String
    Public Property Department As String
    Public Property PositionTitle As String
    Public Property Campus As String
    Public Property ProfilePhotoData As Byte()
End Class