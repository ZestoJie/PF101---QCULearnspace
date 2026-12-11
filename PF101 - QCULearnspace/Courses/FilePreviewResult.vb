Imports System.Windows.Media

Public NotInheritable Class FilePreviewResult
    Public Sub New(fileName As String,
                   image As ImageSource,
                   text As String,
                   message As String,
                   requiresExternalApp As Boolean)
        Me.FileName = If(fileName, String.Empty)
        Me.Image = image
        Me.Text = If(text, String.Empty)
        Me.Message = If(message, String.Empty)
        Me.RequiresExternalApp = requiresExternalApp
    End Sub

    Public ReadOnly Property FileName As String
    Public ReadOnly Property Image As ImageSource
    Public ReadOnly Property Text As String
    Public ReadOnly Property Message As String
    Public ReadOnly Property RequiresExternalApp As Boolean
End Class
