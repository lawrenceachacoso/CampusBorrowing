namespace CampusBorrowing.Domain;

public class Student
{
    public int Id { get;private set;}
    public string Name { get; private set; }
    public string StudentNumber { get; private set; }
    public bool IsAllowedToBorrow { get; private set; }
    public Student(int id, string name, string studentNumber, bool isAllowedToBorrow = true)
    {
        Id = id;
        Name = name;
        StudentNumber = studentNumber;
        IsAllowedToBorrow = isAllowedToBorrow;
    }
    public void Unauthorize() => IsAllowedToBorrow = false;
    public void Authorize() => IsAllowedToBorrow = true;
}
