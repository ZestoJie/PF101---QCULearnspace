Imports System.Windows

Partial Public Class ReservationDetailWindow
    Inherits Window

    Private ReadOnly _viewModel As ReservationDetailViewModel

    Public Sub New(reservationId As Integer)
        InitializeComponent()
        _viewModel = New ReservationDetailViewModel(reservationId,
                                                    ApplicationServices.Current.Database,
                                                    ApplicationServices.Current.Session,
                                                    ApplicationServices.Current.Navigation)
        DataContext = _viewModel
        AddHandler _viewModel.CloseRequested, Sub(sender, args) Close()
    End Sub
End Class