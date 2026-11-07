Imports System.Threading.Tasks
Imports System.Windows.Input

Public Class AsyncRelayCommand
    Implements ICommand

    Private ReadOnly _execute As Func(Of Object, Task)
    Private ReadOnly _canExecute As Predicate(Of Object)
    Private _isExecuting As Boolean

    Public Sub New(execute As Func(Of Object, Task), Optional canExecute As Predicate(Of Object) = Nothing)
        If execute Is Nothing Then Throw New ArgumentNullException(NameOf(execute))
        _execute = execute
        _canExecute = canExecute
    End Sub

    Public Event CanExecuteChanged As EventHandler Implements ICommand.CanExecuteChanged

    Public Function CanExecute(parameter As Object) As Boolean Implements ICommand.CanExecute
        Return Not _isExecuting AndAlso (_canExecute Is Nothing OrElse _canExecute(parameter))
    End Function

    Public Async Sub Execute(parameter As Object) Implements ICommand.Execute
        If Not CanExecute(parameter) Then Return

        _isExecuting = True
        NotifyCanExecuteChanged()
        Try
            Await _execute(parameter)
        Finally
            _isExecuting = False
            NotifyCanExecuteChanged()
        End Try
    End Sub

    Public Sub NotifyCanExecuteChanged()
        RaiseEvent CanExecuteChanged(Me, EventArgs.Empty)
    End Sub
End Class
