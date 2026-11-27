using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusBorrowing.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private enum Page { Equipment, Borrowings, Students, EquipmentAdmin, History }

    private readonly BorrowEquipmentService _borrowService;
    private readonly ReturnEquipmentService _returnService;
    private readonly CatalogQueryService _catalog;
    private readonly StudentManagementService _students;
    private readonly CheckOutMultipleService _checkOutMultiple;

    // Each load takes a ticket; a slower, older load that finishes late is ignored,
    // so quickly toggling the filter cannot leave duplicate or stale rows in a list.
    private int _equipmentLoadVersion;
    private int _borrowingsLoadVersion;
    private int _borrowersLoadVersion;

    public StudentsViewModel StudentsPage { get; }
    public EquipmentAdminViewModel EquipmentAdminPage { get; }
    public BorrowingHistoryViewModel BorrowingHistoryPage { get; }

    public ObservableCollection<EquipmentRow> EquipmentList { get; } = new();
    public ObservableCollection<ActiveBorrowingDetails> ActiveBorrowings { get; } = new();
    public ObservableCollection<Student> Borrowers { get; } = new();

    [ObservableProperty]
    private EquipmentRow? _selectedEquipment;

    [ObservableProperty]
    private ActiveBorrowingDetails? _selectedBorrowing;

    [ObservableProperty]
    private Student? _selectedBorrower;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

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
    private bool _isBorrowingsViewActive;

    [ObservableProperty]
    private bool _isStudentsViewActive;

    [ObservableProperty]
    private bool _isEquipmentAdminViewActive;

    [ObservableProperty]
    private bool _isHistoryViewActive;

    [ObservableProperty]
    private bool _showAvailableOnly;

    partial void OnShowAvailableOnlyChanged(bool value) => _ = LoadEquipmentAsync();

    public MainViewModel(
        BorrowEquipmentService borrowService,
        ReturnEquipmentService returnService,
        CatalogQueryService catalog,
        StudentManagementService students,
        CheckOutMultipleService checkOutMultiple,
        StudentsViewModel studentsPage,
        EquipmentAdminViewModel equipmentAdminPage,
        BorrowingHistoryViewModel borrowingHistoryPage)
    {
        _borrowService = borrowService;
        _returnService = returnService;
        _catalog = catalog;
        _students = students;
        _checkOutMultiple = checkOutMultiple;
        StudentsPage = studentsPage;
        EquipmentAdminPage = equipmentAdminPage;
        BorrowingHistoryPage = borrowingHistoryPage;

        // Safe to fire and forget: the services turn database failures into error results,
        // so nothing here can throw unobserved.
        _ = RefreshAllAsync();
    }

    private void SetPage(Page page)
    {
        IsEquipmentViewActive = page == Page.Equipment;
        IsBorrowingsViewActive = page == Page.Borrowings;
        IsStudentsViewActive = page == Page.Students;
        IsEquipmentAdminViewActive = page == Page.EquipmentAdmin;
        IsHistoryViewActive = page == Page.History;
    }

    // Lists are reloaded when a page is opened, so changes made on the management pages
    // (new students, new equipment) show up on the borrowing pages.
    [RelayCommand]
    private void ShowEquipment()
    {
        SetPage(Page.Equipment);
        _ = RefreshAllAsync();
    }

    [RelayCommand]
    private void ShowBorrowings()
    {
        SetPage(Page.Borrowings);
        _ = RefreshAllAsync();
    }

    [RelayCommand]
    private void ShowStudents()
    {
        SetPage(Page.Students);
        _ = StudentsPage.LoadAsync();
    }

    [RelayCommand]
    private void ShowEquipmentAdmin()
    {
        SetPage(Page.EquipmentAdmin);
        _ = EquipmentAdminPage.LoadAsync();
    }

    [RelayCommand]
    private void ShowHistory()
    {
        SetPage(Page.History);
        _ = BorrowingHistoryPage.RefreshCommand.ExecuteAsync(null);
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
        if (SelectedBorrower is null)
        {
            StatusMessage = "Please select a student first.";
            return;
        }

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
            studentId: SelectedBorrower.Id,
            equipmentId: SelectedEquipment.Id,
            expectedReturnDate: DateOnly.FromDateTime(ExpectedReturnInput.Value));

        if (result.Success)
        {
            var refreshed = await RefreshAllAsync();
            StatusMessage = $"Borrowed successfully. Borrowing ID: {result.Borrowing!.Id}"
                            + (refreshed ? "" : OperationMessages.RefreshFailedNote);
            return;
        }

        await ReportFailureAsync(result.Status, result.FailureReason, "borrow");
    }

    // UC-06: every ticked item is issued to the selected student together, or none is (BR-12, BR-15).
    [RelayCommand]
    private async Task CheckOutTickedAsync()
    {
        if (SelectedBorrower is null)
        {
            StatusMessage = "Please select a student first.";
            return;
        }

        if (ExpectedReturnInput is null)
        {
            StatusMessage = "Please choose an expected return date.";
            return;
        }

        var ids = EquipmentList.Where(r => r.IsChecked).Select(r => r.Id).ToList();

        var result = await _checkOutMultiple.CheckOutAsync(
            SelectedBorrower.Id,
            ids,
            DateOnly.FromDateTime(ExpectedReturnInput.Value));

        if (result.Success)
        {
            var borrowingIds = string.Join(", ", result.Value!.Select(b => b.Id));
            var refreshed = await RefreshAllAsync();
            StatusMessage = $"Checked out {result.Value!.Count} items. Borrowing IDs: {borrowingIds}"
                            + (refreshed ? "" : OperationMessages.RefreshFailedNote);
            return;
        }

        await ReportFailureAsync(result.Status, result.Message, "check out");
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
                            + (refreshed ? "" : OperationMessages.RefreshFailedNote);
            return;
        }

        await ReportFailureAsync(result.Status, result.FailureReason, "return");
    }

    // BR-15 / BR-18: a conflict or an unknown outcome reloads the lists so staff decide
    // from fresh data, and the wording never claims success or failure when that is not known.
    private async Task ReportFailureAsync(OperationStatus status, string? reason, string action)
    {
        var message = OperationMessages.ForFailure(status, reason, action);

        if (OperationMessages.NeedsRefresh(status) && !await RefreshAllAsync())
            message += OperationMessages.RefreshFailedNote;

        StatusMessage = message;
    }

    private async Task<bool> RefreshAllAsync()
    {
        IsBusy = true;
        try
        {
            var results = await Task.WhenAll(LoadEquipmentAsync(), LoadBorrowingsAsync(), LoadBorrowersAsync());
            return results.All(ok => ok);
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
            EquipmentList.Add(new EquipmentRow(item));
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

    private async Task<bool> LoadBorrowersAsync()
    {
        var version = ++_borrowersLoadVersion;
        var result = await _students.GetStudentsAsync();
        if (version != _borrowersLoadVersion)
            return true;

        if (!result.Success)
        {
            StatusMessage = result.Message ?? "Could not load students.";
            return false;
        }

        var selectedId = SelectedBorrower?.Id;
        Borrowers.Clear();
        foreach (var s in result.Value!)
            Borrowers.Add(s);
        SelectedBorrower = Borrowers.FirstOrDefault(s => s.Id == selectedId);
        return true;
    }
}
