Imports System

Public Class ColumnDef
    Public Property Name As String
    Public Property Type As String
    Public Property IsPK As Boolean
    Public Property IsAI As Boolean
    Public Property IsFK As Boolean
    Public Property IsNullable As Boolean
    Public Property DefaultValue As String
    Public Property RefTable As String
    Public Property RefColumn As String

    Public Overrides Function ToString() As String
        Dim s = $"{Name} {Type}"
        If IsPK Then s &= " PRIMARY KEY"
        If IsAI Then s &= " AUTO_INCREMENT"
        If IsFK Then s &= $" FK->{RefTable}({RefColumn})"
        If IsNullable Then s &= " NULL"
        If Not String.IsNullOrEmpty(DefaultValue) Then s &= $" DEFAULT('{DefaultValue}')"
        Return s
    End Function
End Class
