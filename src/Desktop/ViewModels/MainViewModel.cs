using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusBorrowing.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private const string RefreshFailedNote =
        " The lists could not be refreshed; check the database connection.";

    private readonly BorrowEquipmentService _borrowService;
    private readonly ReturnEquipmentService _returnService;
    private readonly CatalogQueryService _catalog;

    // Each load takes a ticket; a slower, older load that finishes late is ignored,
    // so quickly toggling the filter cannot leave duplicate or stale rows in the list.
    private int _equipmentLoadVersion;
    private int _borrowingsLoadVersion;

    public ObservableCollection<Equipment> EquipmentList { get; } = new();
    public ObservableCollection<ActiveBorrowingDetails> ActiveBorrowings { get; } = new();

    [ObservableProperty]
    private Equipment? _selectedEquipment;

    [ObservableProperty]
    private ActiveBorrowingDetails? _selectedBorrowing;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private int _studentIdInput = 1;

    // Local calendar date chosen by the user (BR-11). Null means "not chosen".
    [ObservableProperty]
    private DateTime? _expectedReturnInput = DateTime.Today.AddDays(7);

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isEquipmentEmpty;

    [ObservableProperty]
    private bool _isBorrowingsEmpty;

    [ObservableProperty]
    private bool _isEquipmentViewActive = true;

    [ObservableProperty]
    private bool _isBorrowingsViewActive = false;

    [ObservableProperty]
    private bool _showAvailableOnly;

    partial void OnShowAvailableOnlyChanged(bool value) => _ = LoadEquipmentAsync();

    public MainViewModel(
        BorrowEquipmentService borrowService,
        ReturnEquipmentService returnService,
        CatalogQueryService catalog)
    {
        _borrowService = borrowService;
        _returnService = returnService;
        _catalog = catalog;

        // Safe to fire and forget: the query service turns database failures into
        // error results, so nothing here can throw unobserved.
        _ = RefreshAllAsync();
    }

    [RelayCommand]
    private void ShowEquipment()
    {
        IsEquipmentViewActive = true;
        IsBorrowingsViewActive = false;
    }

    [RelayCommand]
    private void ShowBorrowings()
    {
        IsEquipmentViewActive = false;
        IsBorrowingsViewActive = true;
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (await RefreshAllAsync())
            StatusMessage = "Lists refreshed.";
    }

    [RelayCommand]
    private async Task BorrowAsync()
    {
        if (SelectedEquipment is null)
        {
            StatusMessage = "Please select a piece of equipment first.";
            return;
        }

        if (ExpectedReturnInput is null)
        {
            StatusMessage = "Please choose an expected return date.";
            return;
        }

        var result = await _borrowService.BorrowAsync(
            studentId: StudentIdInput,
            equipmentId: SelectedEquipment.Id,
            expectedReturnDate: DateOnly.FromDateTime(ExpectedReturnInput.Value));

        if (result.Success)
        {
            var refreshed = await RefreshAllAsync();
            StatusMessage = $"Borrowed successfully. Borrowing ID: {result.Borrowing!.Id}"
                            + (refreshed ? "" : RefreshFailedNote);
            return;
        }

        await ReportFailureAsync(result.Status, result.FailureReason, "borrow");
    }

    [RelayCommand]
    private async Task ReturnAsync()
    {
        if (SelectedBorrowing is null)
        {
            StatusMessage = "Please select an active borrowing first.";
            return;
        }

        var result = await _returnService.ReturnAsync(SelectedBorrowing.BorrowingId);

        if (result.Success)
        {
            var refreshed = await RefreshAllAsync();
            StatusMessage = $"Returned successfully. Borrowing ID: {result.Borrowing!.Id}"
                            + (refreshed ? "" : RefreshFailedNote);
            return;
        }

        await ReportFailureAsync(result.Status, result.FailureReason, "return");
    }

    // BR-15 / BR-18: a rejection explains itself; a conflict or an unknown outcome also
    // reloads the lists so staff decide from fresh data, and the wording never claims
    // success or failure when that is not known.
    private async Task ReportFailureAsync(OperationStatus status, string? reason, string action)
    {
        var message = status == OperationStatus.Rejected
            ? $"Could not {action}: {reason}"
            : reason ?? $"The {action} could not be completed.";

        if (status is OperationStatus.Conflict or OperationStatus.UnknownOutcome)
        {
            var refreshed = await RefreshAllAsync();
            if (!refreshed)
                message += RefreshFailedNote;
        }

        StatusMessage = message;
    }

    private async Task<bool> RefreshAllAsync()
    {
        IsBusy = true;
        try
        {
            var results = await Task.WhenAll(LoadEquipmentAsync(), LoadBorrowingsAsync());
            return results[0] && results[1];
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<bool> LoadEquipmentAsync()
    {
        var version = ++_equipmentLoadVersion;
        var result = await _catalog.GetEquipmentAsync(ShowAvailableOnly);
        if (version != _equipmentLoadVersion)
            return true;   // a newer load has started; this answer is stale

        if (!result.Success)
        {
            // Keep the current list: "could not load" is not the same as "no equipment".
            StatusMessage = result.Message ?? "Could not load equipment.";
            return false;
        }

        EquipmentList.Clear();
        foreach (var item in result.Value!)
            EquipmentList.Add(item);
        IsEquipmentEmpty = EquipmentList.Count == 0;
        return true;
    }

    private async Task<bool> LoadBorrowingsAsync()
    {
        var version = ++_borrowingsLoadVersion;
        var result = await _catalog.GetActiveBorrowingsAsync();
        if (version != _borrowingsLoadVersion)
            return true;

        if (!result.Success)
        {
            StatusMessage = result.Message ?? "Could not load active borrowings.";
            return false;
        }

        ActiveBorrowings.Clear();
        foreach (var b in result.Value!)
            ActiveBorrowings.Add(b);
        IsBorrowingsEmpty = ActiveBorrowings.Count == 0;
        return true;
    }
}
