Imports System.Windows

Public Class ClassDetailsPopupViewModel
    Inherits ViewModelBase

    Private _activePopup As String

    Public Sub ShowPopup(kind As String,
                         canManageCourse As Boolean,
                         isStudent As Boolean,
                         closeQuizPopup As Action,
                         setStatusMessage As Action(Of String),
                         notifyAnyPopupVisibility As Action)
        Dim requestedPopup = If(kind, String.Empty)
        If requestedPopup <> "quiz" Then closeQuizPopup()

        Select Case requestedPopup
            Case "material", "announcement", "assignment", "submission", "grade"
                If Not canManageCourse Then
                    setStatusMessage("Only the instructor who created this class can access this feature.")
                    Return
                End If
            Case "submit"
                If Not isStudent AndAlso Not canManageCourse Then
                    setStatusMessage("Only enrolled students and class instructors can view assignment details.")
                    Return
                End If
        End Select

        If SetProperty(_activePopup, requestedPopup, NameOf(ActivePopup)) Then
            NotifyPopupVisibilityProperties()
        End If
        If Not String.IsNullOrEmpty(requestedPopup) Then setStatusMessage(String.Empty)
        notifyAnyPopupVisibility()
    End Sub

    Public ReadOnly Property ActivePopup As String
        Get
            Return _activePopup
        End Get
    End Property

    Public Function PopupVisibility(kind As String) As Visibility
        Return If(String.Equals(_activePopup, kind, StringComparison.Ordinal),
                  Visibility.Visible,
                  Visibility.Collapsed)
    End Function

    Private Sub NotifyPopupVisibilityProperties()
        OnPropertyChanged(NameOf(MaterialPopupVisibility))
        OnPropertyChanged(NameOf(AnnouncementPopupVisibility))
        OnPropertyChanged(NameOf(AssignmentPopupVisibility))
        OnPropertyChanged(NameOf(SubmitPopupVisibility))
        OnPropertyChanged(NameOf(CreateSubmissionPopupVisibility))
        OnPropertyChanged(NameOf(GradePopupVisibility))
    End Sub

    Public ReadOnly Property MaterialPopupVisibility As Visibility
        Get
            Return PopupVisibility("material")
        End Get
    End Property

    Public ReadOnly Property AnnouncementPopupVisibility As Visibility
        Get
            Return PopupVisibility("announcement")
        End Get
    End Property

    Public ReadOnly Property AssignmentPopupVisibility As Visibility
        Get
            Return PopupVisibility("assignment")
        End Get
    End Property

    Public ReadOnly Property SubmitPopupVisibility As Visibility
        Get
            Return PopupVisibility("submit")
        End Get
    End Property

    Public ReadOnly Property CreateSubmissionPopupVisibility As Visibility
        Get
            Return PopupVisibility("submission")
        End Get
    End Property

    Public ReadOnly Property GradePopupVisibility As Visibility
        Get
            Return PopupVisibility("grade")
        End Get
    End Property
End Class
