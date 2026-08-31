Imports System.ComponentModel
Imports System.Windows

Class MainWindow
    Public Sub New()
        InitializeComponent()

        If DesignerProperties.GetIsInDesignMode(Me) Then
            Return
        End If
    End Sub

    Private Sub OpenDbTest(sender As Object, e As RoutedEventArgs)
        OpenWindow(Of DatabaseTesting)()
    End Sub

    Private Sub OpenWindow(Of T As {Window, New})()
        Dim window As New T()
        window.Owner = Me
        Me.Hide()
        AddHandler window.Closed,
            Sub()
                Me.Show()
                Me.Activate()
            End Sub
        window.Show()
    End Sub
End Class