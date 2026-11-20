namespace CampusBorrowing.Domain;

public class Student
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public string StudentNumber { get; private set; }
    public string StudentNumberKey { get; private set; }
    public string? ContactInfo { get; private set; }
    public bool IsAllowedToBorrow { get; private set; }

    public Student(int id, string name, string studentNumber, bool isAllowedToBorrow = true, string? contactInfo = null)
    {
        Id = id;
        Name = name.Trim();
        StudentNumber = studentNumber.Trim();
        StudentNumberKey = TextNormalizer.Key(studentNumber);
        ContactInfo = TextNormalizer.CleanOptional(contactInfo);
        IsAllowedToBorrow = isAllowedToBorrow;
    }

    public void UpdateDetails(string name, string studentNumber, string? contactInfo)
    {
        Name = name.Trim();
        StudentNumber = studentNumber.Trim();
        StudentNumberKey = TextNormalizer.Key(studentNumber);
        ContactInfo = TextNormalizer.CleanOptional(contactInfo);
    }

    public void Unauthorize() => IsAllowedToBorrow = false;
    public void Authorize() => IsAllowedToBorrow = true;
}