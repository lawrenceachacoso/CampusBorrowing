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

// UC-15 register equipment, UC-16 update descriptive details. Availability is shown but is
// never an input: it changes only through borrowing and returning (BR-07).
public partial class EquipmentAdminViewModel : ViewModelBase
{
    private readonly CatalogQueryService _catalog;
    private readonly EquipmentManagementService _service;
    private List<Equipment> _all = new();
    private int _loadVersion;
    private bool _applyingFilter;

    public ObservableCollection<Equipment> Items { get; } = new();

    [ObservableProperty] private Equipment? _selectedItem;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _formIdentifier = string.Empty;
    [ObservableProperty] private string _formName = string.Empty;
    [ObservableProperty] private string _formType = string.Empty;
    [ObservableProperty] private string _formDescription = string.Empty;
    [ObservableProperty] private string _selectedAvailabilityText = "No item selected.";
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _emptyText = string.Empty;
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private bool _isBusy;

    public EquipmentAdminViewModel(CatalogQueryService catalog, EquipmentManagementService service)
    {
        _catalog = catalog;
        _service = service;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedItemChanged(Equipment? value)
    {
        if (_applyingFilter)
            return;

        if (value is null)
        {
            SelectedAvailabilityText = "No item selected.";
            return;
        }

        FormIdentifier = value.Identifier;
        FormName = value.Name;
        FormType = value.Type ?? string.Empty;
        FormDescription = value.Description ?? string.Empty;
        SelectedAvailabilityText = AvailabilityText(value);
    }

    private static string AvailabilityText(Equipment e) =>
        e.Availability ? "Available" : "On loan (availability changes only by borrowing or returning)";

    public async Task<bool> LoadAsync()
    {
        var version = ++_loadVersion;
        IsBusy = true;
        try
        {
            var result = await _catalog.GetEquipmentAsync(availableOnly: false);
            if (version != _loadVersion)
                return true;

            if (!result.Success)
            {
                StatusMessage = result.Message ?? "Could not load equipment.";
                return false;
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
            : _all.Where(e => e.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                              || e.Identifier.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();

        var selectedId = SelectedItem?.Id;
        _applyingFilter = true;
        try
        {
            Items.Clear();
            foreach (var e in filtered)
                Items.Add(e);
            SelectedItem = Items.FirstOrDefault(e => e.Id == selectedId);
        }
        finally
        {
            _applyingFilter = false;
        }

        SelectedAvailabilityText = SelectedItem is null ? "No item selected." : AvailabilityText(SelectedItem);
        IsEmpty = Items.Count == 0;
        EmptyText = _all.Count == 0 ? "No equipment registered yet." : "No equipment matches your search.";
    }

    private void SelectById(int id) => SelectedItem = Items.FirstOrDefault(e => e.Id == id);

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (await LoadAsync())
            StatusMessage = "Equipment list refreshed.";
    }

    [RelayCommand]
    private void NewItem()
    {
        SelectedItem = null;
        FormIdentifier = string.Empty;
        FormName = string.Empty;
        FormType = string.Empty;
        FormDescription = string.Empty;
        StatusMessage = "Enter the details of the new item, then press Register as new item.";
    }

    // UC-15
    [RelayCommand]
    private async Task RegisterAsync()
    {
        var result = await _service.RegisterAsync(FormIdentifier, FormName, FormType, FormDescription);
        if (!result.Success)
        {
            await ReportFailureAsync(result.Status, result.Message, "register the equipment");
            return;
        }

        var loaded = await LoadAsync();
        SelectById(result.Value!.Id);
        StatusMessage = $"Registered {result.Value.Name} ({result.Value.Identifier}). It is available."
                        + (loaded ? "" : OperationMessages.RefreshFailedNote);
    }

    // UC-16
    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (SelectedItem is null)
        {
            StatusMessage = "Select an item to update first.";
            return;
        }

        var id = SelectedItem.Id;
        var result = await _service.UpdateAsync(id, FormIdentifier, FormName, FormType, FormDescription);
        if (!result.Success)
        {
            await ReportFailureAsync(result.Status, result.Message, "update the equipment");
            return;
        }

        var loaded = await LoadAsync();
        SelectById(id);
        StatusMessage = "Equipment updated. Availability and borrowing history are unchanged."
                        + (loaded ? "" : OperationMessages.RefreshFailedNote);
    }

    private async Task ReportFailureAsync(OperationStatus status, string? reason, string action)
    {
        var message = OperationMessages.ForFailure(status, reason, action);
        if (OperationMessages.NeedsRefresh(status) && !await LoadAsync())
            message += OperationMessages.RefreshFailedNote;
        StatusMessage = message;
    }
}
