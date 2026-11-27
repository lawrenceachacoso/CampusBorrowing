using CampusBorrowing.Domain;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusBorrowing.Desktop.ViewModels;

// One line of the borrow page's equipment list: the item plus a tick box used to choose
// several items for a multi-item checkout (UC-06). The tick state lives here, not in the domain.
public partial class EquipmentRow : ObservableObject
{
    public Equipment Item { get; }

    public int Id => Item.Id;
    public string Name => Item.Name;
    public string Identifier => Item.Identifier;
    public bool Availability => Item.Availability;

    [ObservableProperty]
    private bool _isChecked;

    public EquipmentRow(Equipment item)
    {
        Item = item;
    }
}
