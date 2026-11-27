using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusBorrowing.Desktop.ViewModels;

public partial class BorrowingHistoryViewModel : ViewModelBase
{
    private readonly CatalogQueryService _queries;
    private readonly StudentManagementService _studentService;
    private readonly EquipmentManagementService _equipmentService;
    private int _studentLoadVersion;
    private int _equipmentLoadVersion;
    private int _searchVersion;
    private int _busyOperations;

    public ObservableCollection<Student> Students { get; } = new();
    public ObservableCollection<Equipment> Equipment { get; } = new();
    public ObservableCollection<StudentChoice> StudentChoices { get; } = new();
    public ObservableCollection<EquipmentChoice> EquipmentChoices { get; } = new();
    public ObservableCollection<BorrowingHistoryRow> StudentHistory { get; } = new();
    public ObservableCollection<BorrowingHistoryRow> EquipmentHistory { get; } = new();
    public ObservableCollection<BorrowingHistoryRow> Results { get; } = new();
    public Array StatusOptions { get; } = Enum.GetValues<BorrowingStatusFilter>();
    public Array SortOptions { get; } = Enum.GetValues<BorrowingSortField>();
    public Array DirectionOptions { get; } = Enum.GetValues<SortDirection>();

    [ObservableProperty] private Student? _selectedStudent;
    [ObservableProperty] private Equipment? _selectedEquipment;
    [ObservableProperty] private StudentChoice? _selectedStudentChoice;
    [ObservableProperty] private EquipmentChoice? _selectedEquipmentChoice;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private BorrowingStatusFilter _statusFilter;
    [ObservableProperty] private BorrowingSortField _sortField;
    [ObservableProperty] private SortDirection _sortDirection = SortDirection.Descending;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _studentHistoryEmpty;
    [ObservableProperty] private bool _equipmentHistoryEmpty;
    [ObservableProperty] private bool _resultsEmpty;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public BorrowingHistoryViewModel(CatalogQueryService queries, StudentManagementService studentService,
        EquipmentManagementService equipmentService)
    {
        _queries = queries;
        _studentService = studentService;
        _equipmentService = equipmentService;
        _ = LoadChoicesAsync();
    }

    partial void OnSelectedStudentChanged(Student? value) => _ = LoadStudentHistoryAsync();
    partial void OnSelectedEquipmentChanged(Equipment? value) => _ = LoadEquipmentHistoryAsync();
    partial void OnSelectedStudentChoiceChanged(StudentChoice? value) => SelectedStudent = value?.Student;
    partial void OnSelectedEquipmentChoiceChanged(EquipmentChoice? value) => SelectedEquipment = value?.Equipment;
    partial void OnStatusFilterChanged(BorrowingStatusFilter value) => _ = SearchAsync();
    partial void OnSortFieldChanged(BorrowingSortField value) => _ = SearchAsync();
    partial void OnSortDirectionChanged(SortDirection value) => _ = SearchAsync();

    private void BeginLoad() => IsBusy = Interlocked.Increment(ref _busyOperations) > 0;
    private void EndLoad() => IsBusy = Interlocked.Decrement(ref _busyOperations) > 0;

    private async Task LoadChoicesAsync()
    {
        BeginLoad();
        try
        {
            var students = await _studentService.GetStudentsAsync();
            var equipment = await _equipmentService.GetAllAsync();
            if (!students.Success || !equipment.Success)
            {
                StatusMessage = students.Message ?? equipment.Message ?? "Could not load students and equipment.";
                return;
            }
            var selectedStudentId = SelectedStudent?.Id;
            var selectedEquipmentId = SelectedEquipment?.Id;
            Students.Clear(); StudentChoices.Clear();
            foreach (var item in students.Value!)
            {
                Students.Add(item);
                StudentChoices.Add(new StudentChoice(item));
            }
            Equipment.Clear(); EquipmentChoices.Clear();
            foreach (var item in equipment.Value!)
            {
                Equipment.Add(item);
                EquipmentChoices.Add(new EquipmentChoice(item));
            }
            SelectedStudentChoice = StudentChoices.FirstOrDefault(item => item.Id == selectedStudentId);
            SelectedEquipmentChoice = EquipmentChoices.FirstOrDefault(item => item.Id == selectedEquipmentId);
        }
        finally { EndLoad(); }
        await SearchAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadChoicesAsync();

    [RelayCommand]
    private async Task LoadStudentHistoryAsync()
    {
        var version = ++_studentLoadVersion;
        if (SelectedStudent is null) { StudentHistory.Clear(); StudentHistoryEmpty = false; return; }
        BeginLoad();
        try
        {
            var result = await _queries.GetStudentHistoryAsync(SelectedStudent.Id);
            if (version != _studentLoadVersion) return;
            if (!result.Success) { StatusMessage = result.Message ?? "Could not load student history."; return; }
            StudentHistory.Clear();
            foreach (var row in result.Value!) StudentHistory.Add(row);
            StudentHistoryEmpty = StudentHistory.Count == 0;
        }
        finally { EndLoad(); }
    }

    [RelayCommand]
    private async Task LoadEquipmentHistoryAsync()
    {
        var version = ++_equipmentLoadVersion;
        if (SelectedEquipment is null) { EquipmentHistory.Clear(); EquipmentHistoryEmpty = false; return; }
        BeginLoad();
        try
        {
            var result = await _queries.GetEquipmentHistoryAsync(SelectedEquipment.Id);
            if (version != _equipmentLoadVersion) return;
            if (!result.Success) { StatusMessage = result.Message ?? "Could not load equipment history."; return; }
            EquipmentHistory.Clear();
            foreach (var row in result.Value!) EquipmentHistory.Add(row);
            EquipmentHistoryEmpty = EquipmentHistory.Count == 0;
        }
        finally { EndLoad(); }
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        var version = ++_searchVersion;
        BeginLoad();
        try
        {
            var result = await _queries.SearchBorrowingsAsync(SearchText, StatusFilter, SortField, SortDirection);
            if (version != _searchVersion) return;
            if (!result.Success) { StatusMessage = result.Message ?? "Could not search borrowings."; return; }
            Results.Clear(); foreach (var row in result.Value!) Results.Add(row);
            ResultsEmpty = Results.Count == 0;
            StatusMessage = ResultsEmpty ? "No borrowings match these criteria." : $"Found {Results.Count} borrowing record(s).";
        }
        finally { EndLoad(); }
    }

    [RelayCommand]
    private async Task ClearCriteriaAsync()
    {
        SearchText = string.Empty;
        StatusFilter = BorrowingStatusFilter.All;
        SortField = BorrowingSortField.CheckoutDate;
        SortDirection = SortDirection.Descending;
        await SearchAsync();
    }
}

public sealed record StudentChoice(Student Student)
{
    public int Id => Student.Id;
    public string DisplayName => $"{Student.Name} ({Student.StudentNumber})";
    public override string ToString() => DisplayName;
}

public sealed record EquipmentChoice(Equipment Equipment)
{
    public int Id => Equipment.Id;
    public string DisplayName => $"{Equipment.Name} ({Equipment.Identifier})";
    public override string ToString() => DisplayName;
}
