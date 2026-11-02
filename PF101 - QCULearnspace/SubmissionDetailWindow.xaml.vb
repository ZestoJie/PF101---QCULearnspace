Imports System
Imports System.Windows

Partial Public Class SubmissionDetailWindow
    Inherits Window

    Private ReadOnly _SubmissionId As Integer

    Public Sub New()
        InitializeComponent()
        _SubmissionId = 0
    End Sub

    Public Sub New(submissionId As Integer)
        InitializeComponent()
        _SubmissionId = submissionId
        LoadSubmission()
    End Sub

    Private Sub LoadSubmission()
        Throw New NotImplementedException()
    End Sub

    Private Sub Download_Click(sender As Object, e As RoutedEventArgs)
        MessageBox.Show(
            "Wala pang naka-connect na submission file.",
            "Download",
            MessageBoxButton.OK,
            MessageBoxImage.Information)
    End Sub

    Private Sub SubmitGrade_Click(sender As Object, e As RoutedEventArgs)
        Dim score As Integer

        If Not Integer.TryParse(ScoreBox.Text, score) Then
            MessageBox.Show("Enter a valid score from 0 to 100.")
            Return
        End If

        If score < 0 OrElse score > 100 Then
            MessageBox.Show("The score must be between 0 and 100.")
            Return
        End If

        MessageBox.Show(
            "Grade submitted." & Environment.NewLine &
            "Score: " & score.ToString() & "/100" & Environment.NewLine &
            "Feedback: " & FeedbackBox.Text,
            "Grade Submitted",
            MessageBoxButton.OK,
            MessageBoxImage.Information)
    End Sub

    Private Sub Logout_Click(sender As Object, e As RoutedEventArgs)
        AppNavigator.Logout(Me)
    End Sub

End Class