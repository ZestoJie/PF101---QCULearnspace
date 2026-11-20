
Imports MySql.Data.MySqlClient

Public Class CreateCourseViewModel
    Inherits ViewModelBase

    Private ReadOnly _database As IDbConnectionFactory
    Private ReadOnly _session As SessionService

    Private _courseCode As String
    Private _classCode As String
    Private _courseName As String
    Private _description As String

    Public Sub New(database As IDbConnectionFactory, session As SessionService)
        If database Is Nothing Then Throw New ArgumentNullException(NameOf(database))
        If session Is Nothing Then Throw New ArgumentNullException(NameOf(session))

        _database = database
        _session = session

        SaveCommand = New RelayCommand(Sub(parameter) Save())
    End Sub

    Public ReadOnly Property SaveCommand As RelayCommand
    Public Event CloseRequested As EventHandler

    Public Property CourseCode As String
        Get
            Return _courseCode
        End Get
        Set(value As String)
            SetProperty(_courseCode, value)
        End Set
    End Property

    Public Property ClassCode As String
        Get
            Return _classCode
        End Get
        Set(value As String)
            SetProperty(_classCode, value)
        End Set
    End Property

    Public Property CourseName As String
        Get
            Return _courseName
        End Get
        Set(value As String)
            SetProperty(_courseName, value)
        End Set
    End Property

    Public Property Description As String
        Get
            Return _description
        End Get
        Set(value As String)
            SetProperty(_description, value)
        End Set
    End Property

    Private Function GenerateClassCode() As String
        Return "QCU-" & Guid.NewGuid().ToString("N").Substring(0, 10).ToUpperInvariant()
    End Function

    Private Sub Save()
        If String.IsNullOrWhiteSpace(CourseCode) OrElse
           String.IsNullOrWhiteSpace(CourseName) Then

            ErrorMessage = "Course code and class name are required."
            Return
        End If

        Dim user = _session.CurrentUser

        If user Is Nothing Then
            ErrorMessage = "Please sign in before creating a class."
            Return
        End If

        Try
            ClassCode = GenerateClassCode()

            Using conn = _database.CreateConnection()
                conn.Open()

                Using transaction = conn.BeginTransaction()

                    Using cmd As New MySqlCommand(
                        "INSERT INTO courses " &
                        "(course_code, class_code, course_name, description, instructor_id, created_at, updated_at) " &
                        "VALUES (@code, @class, @name, @description, @instructor, NOW(), NOW())",
                        conn, transaction)

                        cmd.Parameters.AddWithValue("@code", CourseCode.Trim())
                        cmd.Parameters.AddWithValue("@class", ClassCode)
                        cmd.Parameters.AddWithValue("@name", CourseName.Trim())
                        cmd.Parameters.AddWithValue("@description", If(Description, String.Empty).Trim())
                        cmd.Parameters.AddWithValue("@instructor", user.UserId)

                        cmd.ExecuteNonQuery()

                        Dim newCourseId As Long = cmd.LastInsertedId

                        Using memberCmd As New MySqlCommand(
                            "INSERT INTO course_members " &
                            "(course_id, user_id, role_in_course, joined_at) " &
                            "VALUES (@course_id, @user_id, 'instructor', NOW())",
                            conn, transaction)

                            memberCmd.Parameters.AddWithValue("@course_id", newCourseId)
                            memberCmd.Parameters.AddWithValue("@user_id", user.UserId)

                            memberCmd.ExecuteNonQuery()
                        End Using
                    End Using

                    transaction.Commit()
                End Using
            End Using

            StatusMessage = "Course created successfully."
            RaiseEvent CloseRequested(Me, EventArgs.Empty)

        Catch ex As Exception
            ErrorMessage = ex.Message
        End Try
    End Sub

End Class
