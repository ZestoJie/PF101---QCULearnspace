Imports MySql.Data.MySqlClient
Imports System.Data

Public NotInheritable Class ClassDetailsRepository
    Implements IClassDetailsRepository

    Private ReadOnly _connectionFactory As IDbConnectionFactory

    Public Sub New(connectionFactory As IDbConnectionFactory)
        If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
        _connectionFactory = connectionFactory
    End Sub

    Public Function LoadCourseDetails(courseId As Integer,
                                      userId As Integer,
                                      isInstructor As Boolean) As CourseDetails _
        Implements IClassDetailsRepository.LoadCourseDetails
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "SELECT c.course_id, c.course_code, c.course_name, c.class_code, " &
                "c.description, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name), c.instructor_id, c.course_image " &
                "FROM courses c INNER JOIN users u ON u.user_id = c.instructor_id " &
                "WHERE c.course_id = @course_id " &
                "AND ((@is_instructor = 1 AND (c.instructor_id = @user_id OR EXISTS (" &
                "SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id " &
                "AND cm.user_id = @user_id AND cm.role_in_course = 'instructor'))) " &
                "OR (@is_instructor = 0 AND EXISTS (" &
                "SELECT 1 FROM course_members cm WHERE cm.course_id = c.course_id " &
                "AND cm.user_id = @user_id AND cm.role_in_course = 'student')))", connection)
                command.Parameters.AddWithValue("@course_id", courseId)
                command.Parameters.AddWithValue("@user_id", userId)
                command.Parameters.AddWithValue("@is_instructor", If(isInstructor, 1, 0))

                Using reader = command.ExecuteReader()
                    If Not reader.Read() Then
                        Throw New UnauthorizedAccessException("You are not enrolled in or the instructor of this class.")
                    End If

                    Dim imageBytes = If(reader.IsDBNull(7), Nothing, DirectCast(reader("course_image"), Byte()))
                    Return New CourseDetails(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        If(reader.IsDBNull(4), "No class description provided.", reader.GetString(4)),
                        reader.GetString(5),
                        reader.GetInt32(6),
                        imageBytes)
                End Using
            End Using
        End Using
    End Function

    Public Function LoadClassData(courseId As Integer,
                                  userId As Integer,
                                  isInstructor As Boolean,
                                  showArchivedRecords As Boolean) As ClassDetailsSnapshot _
        Implements IClassDetailsRepository.LoadClassData
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Dim activeFlag = If(showArchivedRecords, 0, 1)

            Dim instructors As New DataTable()
            Using command As New MySqlCommand(
                "SELECT u.user_id AS UserId, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS FullName " &
                "FROM users u INNER JOIN roles r ON r.role_id = u.role_id " &
                "WHERE r.role_name = 'instructor' AND u.is_active = 1 ORDER BY u.last_name, u.first_name, u.middle_name", connection)
                Using adapter As New MySqlDataAdapter(command)
                    adapter.Fill(instructors)
                End Using
            End Using

            Dim materials = GetTable(connection, courseId,
                "SELECT lm.material_id AS RecordId, 'material' AS RecordType, lm.is_active AS IsActive, " &
                "IF(lm.is_active = 1, 'Archive', 'Restore') AS ArchiveAction, " &
                "lm.title AS Title, lm.description AS Description, lm.file_type AS Type, " &
                "lm.uploaded_at AS Date, lm.file_path AS FilePath, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS 'Uploaded By' " &
                "FROM learning_materials lm INNER JOIN users u ON u.user_id = lm.uploaded_by " &
                "WHERE lm.course_id = @course_id AND lm.is_active = " & activeFlag.ToString() & " ORDER BY lm.uploaded_at DESC")
            If Not materials.Columns.Contains("FileName") Then materials.Columns.Add("FileName", GetType(String))
            For Each materialRow As DataRow In materials.Rows
                materialRow("FileName") = IO.Path.GetFileName(Convert.ToString(materialRow("FilePath")))
            Next

            Dim announcements = GetTable(connection, courseId,
                "SELECT a.title AS Title, a.content AS Content, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Author, a.created_at AS Date " &
                "FROM announcements a INNER JOIN users u ON u.user_id = a.posted_by " &
                "WHERE a.course_id = @course_id AND a.is_active = 1 ORDER BY a.created_at DESC")

            Dim activities = GetTable(connection, courseId,
                "SELECT activity_id AS ID, activity_id AS RecordId, 'activity' AS RecordType, is_active AS IsActive, " &
                "IF(is_active = 1, 'Archive', 'Restore') AS ArchiveAction, title AS Title, " &
                "description AS Description, type AS Type, due_date AS 'Due Date', " &
                "CONCAT(max_score, '%') AS 'Max Score', attachment_path AS AttachmentPath, " &
                "EXISTS (SELECT 1 FROM submissions s WHERE s.activity_id = activities.activity_id " &
                "AND s.user_id = @user_id AND s.is_active = 1 " &
                "AND (s.is_submitted = 1 OR s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late'))) AS IsCompleted " &
                "FROM activities WHERE course_id = @course_id AND is_active = " & activeFlag.ToString() & " ORDER BY due_date", userId)
            If Not activities.Columns.Contains("FileName") Then activities.Columns.Add("FileName", GetType(String))
            For Each activityRow As DataRow In activities.Rows
                activityRow("FileName") = IO.Path.GetFileName(Convert.ToString(activityRow("AttachmentPath")))
            Next

            Dim submissionAssignmentChoices = GetTable(connection, courseId,
                "SELECT activity_id AS ID, title AS Title FROM activities " &
                "WHERE course_id = @course_id AND is_active = 1 AND LOWER(type) = 'assignment' " &
                "ORDER BY due_date")
            Dim allSubmissionsRow = submissionAssignmentChoices.NewRow()
            allSubmissionsRow("ID") = 0
            allSubmissionsRow("Title") = "All submissions"
            submissionAssignmentChoices.Rows.InsertAt(allSubmissionsRow, 0)

            Dim submissions As DataTable
            Dim students As DataTable = Nothing
            If isInstructor Then
                submissions = GetTable(connection, courseId,
                    "SELECT s.submission_id AS SubmissionId, s.activity_id AS ActivityId, s.user_id AS UserId, " &
                    "COALESCE(NULLIF(s.file_name, ''), s.file_path, '') AS FileName, CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, " &
                    "a.title AS Assignment, s.submitted_at AS 'Submitted At', s.status AS Status, " &
                    "CASE WHEN s.grade IS NULL THEN '--' ELSE CONCAT(ROUND(s.grade / NULLIF(a.max_score, 0) * 100, 2), '%') END AS Grade, " &
                    "s.file_path AS 'File Path', s.content AS Content, " &
                    "s.remarks AS Remarks, s.is_active AS IsActive, " &
                    "IF(s.is_active = 1, 'Archive', 'Restore') AS ArchiveAction, 'submission' AS RecordType, " &
                    "s.submission_id AS RecordId " &
                    "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                    "INNER JOIN users u ON u.user_id = s.user_id " &
                    "WHERE a.course_id = @course_id AND a.is_active = 1 AND s.is_active = " & activeFlag.ToString() & " " &
                    "AND (s.is_submitted = 1 OR s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late')) " &
                    "ORDER BY s.submitted_at DESC")
                students = GetTable(connection, courseId,
                    "SELECT CONCAT_WS(' ', u.first_name, NULLIF(u.middle_name, ''), u.last_name) AS Student, cm.joined_at AS 'Joined At', " &
                    "u.first_name AS FirstName, u.middle_name AS MiddleName, u.last_name AS LastName " &
                    "FROM course_members cm INNER JOIN users u ON u.user_id = cm.user_id " &
                    "WHERE cm.course_id = @course_id AND cm.role_in_course = 'student' " &
                    "ORDER BY u.last_name, u.first_name, u.middle_name")
            Else
                submissions = GetTable(connection, courseId,
                    "SELECT s.submission_id AS SubmissionId, s.activity_id AS ActivityId, " &
                    "a.title AS Assignment, COALESCE(NULLIF(s.file_name, ''), s.file_path, '') AS FileName, " &
                    "s.submitted_at AS 'Submitted At', s.status AS Status, " &
                    "CASE WHEN s.grade IS NULL THEN '--' ELSE CONCAT(ROUND(s.grade / NULLIF(a.max_score, 0) * 100, 2), '%') END AS Grade, " &
                    "s.file_path AS 'File Path', s.content AS Content, " &
                    "s.remarks AS Remarks " &
                    "FROM submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                    "WHERE a.course_id = @course_id AND a.is_active = 1 AND s.user_id = @user_id AND s.is_active = 1 " &
                    "AND (s.submitted_at IS NOT NULL OR LOWER(COALESCE(s.status, '')) IN ('submitted', 'graded', 'late')) " &
                    "ORDER BY s.submitted_at DESC", userId)
            End If

            Return New ClassDetailsSnapshot(instructors, materials, announcements, activities,
                                            submissionAssignmentChoices, submissions, students)
        End Using
    End Function

    Public Function LoadInstructorSubmissionFile(courseId As Integer,
                                                 submissionId As Integer) As SubmissionFile _
        Implements IClassDetailsRepository.LoadInstructorSubmissionFile
        Return LoadSubmissionFile(courseId, submissionId, Nothing, True)
    End Function

    Public Sub AddMaterial(courseId As Integer, uploadedBy As Integer, title As String, description As String, filePath As String) _
        Implements IClassDetailsRepository.AddMaterial
        ExecuteCourseCommand(courseId,
            "INSERT INTO learning_materials (course_id, uploaded_by, title, description, file_path, file_type, uploaded_at) " &
            "VALUES (@course_id, @user_id, @title, @description, @path, @type, NOW())",
            New MySqlParameter("@user_id", uploadedBy),
            New MySqlParameter("@title", title),
            New MySqlParameter("@description", description),
            New MySqlParameter("@path", filePath),
            New MySqlParameter("@type", IO.Path.GetExtension(filePath)))
    End Sub

    Public Sub PostAnnouncement(courseId As Integer, userId As Integer, title As String, content As String) _
        Implements IClassDetailsRepository.PostAnnouncement
        ExecuteCourseCommand(courseId,
            "INSERT INTO announcements (course_id, posted_by, title, content, is_active, created_at, updated_at) " &
            "VALUES (@course_id, @user_id, @title, @content, 1, NOW(), NOW())",
            New MySqlParameter("@user_id", userId),
            New MySqlParameter("@title", title),
            New MySqlParameter("@content", content))
    End Sub

    Public Sub CreateActivity(courseId As Integer,
                              userId As Integer,
                              title As String,
                              description As String,
                              activityType As String,
                              dueDate As DateTime,
                              maxScore As Decimal,
                              attachmentPath As String) _
        Implements IClassDetailsRepository.CreateActivity
        ExecuteCourseCommand(courseId,
            "INSERT INTO activities (course_id, created_by, title, description, type, due_date, max_score, attachment_path, created_at) " &
            "VALUES (@course_id, @user_id, @title, @description, @type, @due_date, @max_score, @attachment_path, NOW())",
            New MySqlParameter("@user_id", userId),
            New MySqlParameter("@title", title),
            New MySqlParameter("@description", description),
            New MySqlParameter("@type", activityType),
            New MySqlParameter("@due_date", dueDate),
            New MySqlParameter("@max_score", maxScore),
            New MySqlParameter("@attachment_path", If(String.IsNullOrWhiteSpace(attachmentPath), CType(DBNull.Value, Object), attachmentPath.Trim())))
    End Sub

    Public Sub UpdateCourseImage(courseId As Integer, userId As Integer, imageBytes As Byte()) _
        Implements IClassDetailsRepository.UpdateCourseImage
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "UPDATE courses SET course_image = @image, updated_at = NOW() " &
                "WHERE course_id = @course_id AND (instructor_id = @user_id OR EXISTS (" &
                "SELECT 1 FROM course_members cm WHERE cm.course_id = courses.course_id " &
                "AND cm.user_id = @user_id AND cm.role_in_course = 'instructor'))", connection)
                command.Parameters.Add("@image", MySqlDbType.MediumBlob).Value = imageBytes
                command.Parameters.AddWithValue("@course_id", courseId)
                command.Parameters.AddWithValue("@user_id", userId)
                If command.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("Unable to save the course photo.")
            End Using
        End Using
    End Sub

    Public Sub ArchiveCourseRecord(courseId As Integer, recordId As Integer, recordType As String, isActive As Boolean) _
        Implements IClassDetailsRepository.ArchiveCourseRecord
        Dim sql As String
        Select Case recordType
            Case "material"
                sql = "UPDATE learning_materials SET is_active = @active WHERE material_id = @id AND course_id = @course_id"
            Case "activity"
                sql = "UPDATE activities SET is_active = @active WHERE activity_id = @id AND course_id = @course_id"
            Case "submission"
                sql = "UPDATE submissions s INNER JOIN activities a ON a.activity_id = s.activity_id " &
                      "SET s.is_active = @active WHERE s.submission_id = @id AND a.course_id = @course_id"
            Case Else
                Throw New ArgumentException("This record cannot be archived.")
        End Select

        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(sql, connection)
                command.Parameters.AddWithValue("@active", If(isActive, 0, 1))
                command.Parameters.AddWithValue("@id", recordId)
                command.Parameters.AddWithValue("@course_id", courseId)
                If command.ExecuteNonQuery() = 0 Then Throw New InvalidOperationException("The record was not found.")
            End Using
        End Using
    End Sub

    Public Sub SubmitAssignment(courseId As Integer,
                                activityId As Integer,
                                userId As Integer,
                                filePath As String,
                                fileName As String,
                                fileData As Byte(),
                                content As String) _
        Implements IClassDetailsRepository.SubmitAssignment
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using activity As New MySqlCommand(
                "SELECT COUNT(*) FROM activities a " &
                "INNER JOIN course_members cm ON cm.course_id = a.course_id " &
                "WHERE a.activity_id = @activity_id AND a.course_id = @course_id " &
                "AND cm.user_id = @user_id AND cm.role_in_course = 'student'", connection)
                activity.Parameters.AddWithValue("@activity_id", activityId)
                activity.Parameters.AddWithValue("@course_id", courseId)
                activity.Parameters.AddWithValue("@user_id", userId)
                If Convert.ToInt32(activity.ExecuteScalar()) = 0 Then
                    Throw New UnauthorizedAccessException("That assignment is not part of this class.")
                End If
            End Using

            Using command As New MySqlCommand(
                "INSERT INTO submissions (activity_id, user_id, file_path, file_name, file_data, content, submitted_at, status, is_submitted, is_active) " &
                "VALUES (@activity_id, @user_id, @file_path, @file_name, @file_data, @content, NOW(), 'submitted', 1, 1) " &
                "ON DUPLICATE KEY UPDATE file_path = @file_path, file_name = @file_name, file_data = @file_data, content = @content, " &
                "submitted_at = NOW(), grade = NULL, status = 'submitted', is_submitted = 1, is_active = 1, remarks = NULL", connection)
                command.Parameters.AddWithValue("@activity_id", activityId)
                command.Parameters.AddWithValue("@user_id", userId)
                command.Parameters.AddWithValue("@file_path", If(filePath, String.Empty).Trim())
                command.Parameters.AddWithValue("@file_name", If(fileName, CType(DBNull.Value, Object)))
                command.Parameters.Add("@file_data", MySqlDbType.LongBlob).Value = If(fileData Is Nothing, CType(DBNull.Value, Object), fileData)
                command.Parameters.AddWithValue("@content", If(content, String.Empty).Trim())
                command.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub GradeSubmission(courseId As Integer,
                               activityId As Integer,
                               userId As Integer,
                               score As Decimal,
                               remarks As String) _
        Implements IClassDetailsRepository.GradeSubmission
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "UPDATE submissions s " &
                "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                "SET s.grade = @grade, s.status = 'graded', s.is_submitted = 1, s.remarks = @remarks " &
                "WHERE s.activity_id = @activity_id AND s.user_id = @user_id " &
                "AND a.course_id = @course_id", connection)
                command.Parameters.AddWithValue("@grade", score)
                command.Parameters.AddWithValue("@remarks", If(String.IsNullOrWhiteSpace(remarks), CType(DBNull.Value, Object), remarks.Trim()))
                command.Parameters.AddWithValue("@activity_id", activityId)
                command.Parameters.AddWithValue("@user_id", userId)
                command.Parameters.AddWithValue("@course_id", courseId)
                If command.ExecuteNonQuery() = 0 Then
                    Throw New InvalidOperationException("The selected submission was not found in this class.")
                End If
            End Using
        End Using
    End Sub

    Private Sub ExecuteCourseCommand(courseId As Integer, sql As String, ParamArray parameters() As MySqlParameter)
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Using command As New MySqlCommand(sql, connection)
                command.Parameters.AddWithValue("@course_id", courseId)
                command.Parameters.AddRange(parameters)
                command.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Function LoadStudentSubmissionFile(courseId As Integer,
                                              submissionId As Integer,
                                              userId As Integer) As SubmissionFile _
        Implements IClassDetailsRepository.LoadStudentSubmissionFile
        Return LoadSubmissionFile(courseId, submissionId, userId, False)
    End Function

    Private Function LoadSubmissionFile(courseId As Integer,
                                        submissionId As Integer,
                                        userId As Integer?,
                                        loadPathFallback As Boolean) As SubmissionFile
        Using connection = _connectionFactory.CreateConnection()
            connection.Open()
            Dim sql = "SELECT s.file_name, s.file_data, s.file_path FROM submissions s " &
                      "INNER JOIN activities a ON a.activity_id = s.activity_id " &
                      "WHERE s.submission_id = @submission_id AND a.course_id = @course_id"
            If userId.HasValue Then sql &= " AND s.user_id = @user_id"

            Using command As New MySqlCommand(sql, connection)
                command.Parameters.AddWithValue("@submission_id", submissionId)
                command.Parameters.AddWithValue("@course_id", courseId)
                If userId.HasValue Then command.Parameters.AddWithValue("@user_id", userId.Value)

                Dim fileName As String = String.Empty
                Dim filePath As String = String.Empty
                Dim fileData As Byte() = Nothing
                Using reader = command.ExecuteReader()
                    If Not reader.Read() Then Throw New InvalidOperationException("The submitted file is no longer available.")
                    fileName = If(reader.IsDBNull(0), String.Empty, IO.Path.GetFileName(reader.GetString(0)))
                    fileData = If(reader.IsDBNull(1), Nothing, DirectCast(reader("file_data"), Byte()))
                    filePath = If(reader.IsDBNull(2), String.Empty, reader.GetString(2))
                End Using

                If Not String.IsNullOrWhiteSpace(filePath) AndAlso
                   String.IsNullOrWhiteSpace(IO.Path.GetExtension(fileName)) Then
                    fileName = IO.Path.GetFileName(filePath.Trim())
                End If

                If loadPathFallback AndAlso (fileData Is Nothing OrElse fileData.Length = 0) AndAlso
                   Not String.IsNullOrWhiteSpace(filePath) Then
                    Dim fullPath = IO.Path.GetFullPath(filePath.Trim())
                    If IO.File.Exists(fullPath) Then
                        fileData = IO.File.ReadAllBytes(fullPath)
                        If String.IsNullOrWhiteSpace(fileName) Then fileName = IO.Path.GetFileName(fullPath)
                    End If
                End If

                If loadPathFallback AndAlso String.IsNullOrWhiteSpace(fileName) Then fileName = "submission"
                Return New SubmissionFile(fileName, fileData, filePath)
            End Using
        End Using
    End Function

    Private Function GetTable(connection As MySqlConnection,
                              courseId As Integer,
                              sql As String,
                              Optional userId As Integer? = Nothing) As DataTable
        Using command As New MySqlCommand(sql, connection)
            command.Parameters.AddWithValue("@course_id", courseId)
            If userId.HasValue Then command.Parameters.AddWithValue("@user_id", userId.Value)

            Using adapter As New MySqlDataAdapter(command)
                Dim result As New DataTable()
                adapter.Fill(result)
                Return result
            End Using
        End Using
    End Function
End Class
