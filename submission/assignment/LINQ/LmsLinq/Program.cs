using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);




#region 01-STUDENT SUCCESS OFFICER
var cutoffDate = DateTime.UtcNow.AddDays(-30);

//Method

var studentSuccessOfficerMethod = db.StudentList
    .Where(s => s.AdmissionDate.Year == 2025 &&
        (s.User.LastLoginAtUtc == null ||
         s.User.LastLoginAtUtc <= cutoffDate))
    .OrderBy(s => s.User.LastLoginAtUtc != null)
    .ThenBy(s => s.User.LastLoginAtUtc)
    .Select(s => new
    {
        s.StudentNumber,
        FullName = $"{s.User.FirstName} {s.User.LastName}",
        LastLogin = s.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"
    });

foreach (var student in studentSuccessOfficerMethod)
{
    Console.WriteLine($"{student.StudentNumber}  {student.FullName}  last login: {student.LastLogin}");
}

Console.WriteLine();

//Query


var studentSuccessOfficerQuery =
    from s in db.StudentList
    where s.AdmissionDate.Year == 2025
       && (s.User.LastLoginAtUtc == null ||
           s.User.LastLoginAtUtc <= cutoffDate)
    orderby s.User.LastLoginAtUtc != null,
            s.User.LastLoginAtUtc
    select new
    {
        s.StudentNumber,
        FullName = $"{s.User.FirstName} {s.User.LastName}",
        LastLogin = s.User.LastLoginAtUtc == null
            ? "never"
            : s.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
    };

foreach (var student in studentSuccessOfficerQuery)
{
    Console.WriteLine($"{student.StudentNumber}  {student.FullName}  last login: {student.LastLogin}");
} 
#endregion



