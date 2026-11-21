using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusBorrowing.Desktop.ViewModels;

// UC-12 register, UC-13 update, UC-14 eligibility. Staff locate a student with the search box,
// select it, and the form shows its details.
public partial class StudentsViewModel : ViewModelBase
{
    private readonly StudentManagementService _service;
    private List<Student> _all = new();
    private int _loadVersion;
    private bool _applyingFilter;

    public ObservableCollection<Student> Students { get; } = new();

    [ObservableProperty] private Student? _selectedStudent;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _formName = string.Empty;
    [ObservableProperty] private string _formNumber = string.Empty;
    [ObservableProperty] private string _formContact = string.Empty;
    [ObservableProperty] private string _selectedEligibilityText = "No student selected.";
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _emptyText = string.Empty;
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private bool _isBusy;

    public StudentsViewModel(StudentManagementService service)
    {
        _service = service;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedStudentChanged(Student? value)
    {
        if (_applyingFilter)
            return;   // re-selecting after a list rebuild must not overwrite what staff are typing

        if (value is null)
        {
            SelectedEligibilityText = "No student selected.";
            return;
        }

        FormName = value.Name;
        FormNumber = value.StudentNumber;
        FormContact = value.ContactInfo ?? string.Empty;
        SelectedEligibilityText = EligibilityText(value);
    }

    private static string EligibilityText(Student s) =>
        s.IsAllowedToBorrow ? "Eligible to borrow" : "Restricted from borrowing";

    public async Task<bool> LoadAsync()
    {
        var version = ++_loadVersion;
        IsBusy = true;
        try
        {
            var result = await _service.GetStudentsAsync();
            if (version != _loadVersion)
                return true;   // a newer load started; ignore this stale answer

            if (!result.Success)
            {
                StatusMessage = result.Message ?? "Could not load students.";
                return false;   // keep the current list: an error is not the same as "no students"
            }

            _all = result.Value!.ToList();
            ApplyFilter();
            return true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilter()
    {
        var term = SearchText.Trim();
        var filtered = string.IsNullOrEmpty(term)
            ? _all
            : _all.Where(s => s.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                              || s.StudentNumber.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();

        var selectedId = SelectedStudent?.Id;
        _applyingFilter = true;
        try
        {
            Students.Clear();
            foreach (var s in filtered)
                Students.Add(s);
            SelectedStudent = Students.FirstOrDefault(s => s.Id == selectedId);
        }
        finally
        {
            _applyingFilter = false;
        }

        SelectedEligibilityText = SelectedStudent is null ? "No student selected." : EligibilityText(SelectedStudent);
        IsEmpty = Students.Count == 0;
        EmptyText = _all.Count == 0 ? "No students registered yet." : "No students match your search.";
    }

    private void SelectById(int id) => SelectedStudent = Students.FirstOrDefault(s => s.Id == id);

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (await LoadAsync())
            StatusMessage = "Student list refreshed.";
    }

    [RelayCommand]
    private void NewStudent()
    {
        SelectedStudent = null;
        FormName = string.Empty;
        FormNumber = string.Empty;
        FormContact = string.Empty;
        StatusMessage = "Enter the details of the new student, then press Register as new student.";
    }

    // UC-12
    [RelayCommand]
    private async Task RegisterAsync()
    {
        var result = await _service.RegisterAsync(FormName, FormNumber, FormContact);
        if (!result.Success)
        {
            await ReportFailureAsync(result.Status, result.Message, "register the student");
            return;
        }

        var loaded = await LoadAsync();
        SelectById(result.Value!.Id);
        StatusMessage = $"Registered {result.Value.Name} ({result.Value.StudentNumber}). They are eligible to borrow."
                        + (loaded ? "" : OperationMessages.RefreshFailedNote);
    }

    // UC-13
    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (SelectedStudent is null)
        {
            StatusMessage = "Select a student to update first.";
            return;
        }

        var id = SelectedStudent.Id;
        var result = await _service.UpdateAsync(id, FormName, FormNumber, FormContact);
        if (!result.Success)
        {
            await ReportFailureAsync(result.Status, result.Message, "update the student");
            return;
        }

        var loaded = await LoadAsync();
        SelectById(id);
        StatusMessage = "Student updated. Borrowing history is unchanged."
                        + (loaded ? "" : OperationMessages.RefreshFailedNote);
    }

    // UC-14
    [RelayCommand]
    private Task PermitAsync() => ChangeEligibilityAsync(true);

    [RelayCommand]
    private Task RestrictAsync() => ChangeEligibilityAsync(false);

    private async Task ChangeEligibilityAsync(bool allowed)
    {
        if (SelectedStudent is null)
        {
            StatusMessage = "Select a student first.";
            return;
        }

        var id = SelectedStudent.Id;
        var result = await _service.SetEligibilityAsync(id, allowed);
        if (!result.Success)
        {
            await ReportFailureAsync(result.Status, result.Message, allowed ? "permit the student" : "restrict the student");
            return;
        }

        var loaded = await LoadAsync();
        SelectById(id);

        // A repeated choice comes back as a success carrying an explanation.
        var message = result.Message ?? (allowed
            ? "Student is now permitted to borrow."
            : "Student is now restricted. Existing loans stay active and can still be returned.");
        StatusMessage = message + (loaded ? "" : OperationMessages.RefreshFailedNote);
    }

    private async Task ReportFailureAsync(OperationStatus status, string? reason, string action)
    {
        var message = OperationMessages.ForFailure(status, reason, action);
        if (OperationMessages.NeedsRefresh(status) && !await LoadAsync())
            message += OperationMessages.RefreshFailedNote;
        StatusMessage = message;
    }
}
