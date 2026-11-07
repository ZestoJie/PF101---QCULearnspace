Imports System.Windows

Class DatabaseTesting
    Inherits Window

    Public Sub New()
        InitializeComponent()
        DataContext = New DatabaseTestingViewModel(ApplicationServices.Current.Database)
    End Sub
End Class