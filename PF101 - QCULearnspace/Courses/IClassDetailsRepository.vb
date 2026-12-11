Public Interface IClassDetailsRepository
    Function LoadCourseDetails(courseId As Integer,
                               userId As Integer,
                               isInstructor As Boolean) As CourseDetails
    Function LoadClassData(courseId As Integer,
                           userId As Integer,
                           isInstructor As Boolean,
                           showArchivedRecords As Boolean) As ClassDetailsSnapshot
    Function LoadInstructorSubmissionFile(courseId As Integer,
                                          submissionId As Integer) As SubmissionFile
    Function LoadStudentSubmissionFile(courseId As Integer,
                                       submissionId As Integer,
                                       userId As Integer) As SubmissionFile
    Sub AddMaterial(courseId As Integer, uploadedBy As Integer, title As String, description As String, fileName As String, fileData As Byte())
    Sub PostAnnouncement(courseId As Integer, userId As Integer, title As String, content As String)
    Sub CreateActivity(courseId As Integer,
                       userId As Integer,
                       title As String,
                       description As String,
                       activityType As String,
                       dueDate As DateTime,
                       maxScore As Decimal,
                       attachmentName As String,
                       attachmentData As Byte())
    Sub UpdateCourseImage(courseId As Integer, userId As Integer, imageBytes As Byte())
    Sub SubmitAssignment(courseId As Integer,
                         activityId As Integer,
                         userId As Integer,
                         fileName As String,
                         fileData As Byte(),
                         content As String)
    Sub GradeSubmission(courseId As Integer,
                        activityId As Integer,
                        userId As Integer,
                        score As Decimal,
                        remarks As String)
    Sub ArchiveCourseRecord(courseId As Integer, recordId As Integer, recordType As String, isActive As Boolean)
End Interface
