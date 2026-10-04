namespace CampusBorrowing.Domain;

public class Equipment
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Type { get; private set; }
    public bool Availability { get; private set; }

    public Equipment(int id, string name, string type, bool availability = true)
    {
        Id = id;
        Name = name;
        Type = type;
        Availability = availability;
    }
    public void Borrowed() => Availability = false;
    public void Available() => Availability = true;
}
