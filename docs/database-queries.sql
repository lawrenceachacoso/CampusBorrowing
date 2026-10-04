SELECT * FROM Equipment;


SELECT Id, Name, Type
FROM Equipment
WHERE Availability = 1;


SELECT s.Name               AS Student,
       e.Name               AS Equipment,
       b.BorrowDate         AS Borrowed,
       b.ExpectedReturnDate AS Due
FROM Borrowings b
INNER JOIN Students  s ON s.Id = b.StudentId
INNER JOIN Equipment e ON e.Id = b.EquipmentId
WHERE b.Status = 'Active'
ORDER BY b.ExpectedReturnDate;


SELECT s.Name, COUNT(b.Id) AS ActiveBorrowings
FROM Students s
LEFT JOIN Borrowings b ON b.StudentId = s.Id AND b.Status = 'Active'
GROUP BY s.Id, s.Name;


SELECT Type, COUNT(*) AS Total
FROM Equipment
GROUP BY Type;


UPDATE Students
SET IsAllowedToBorrow = 1
WHERE StudentNumber = '2023-0003';
-- To undo for testing: UPDATE Students SET IsAllowedToBorrow = 0 WHERE StudentNumber = '2023-0003';