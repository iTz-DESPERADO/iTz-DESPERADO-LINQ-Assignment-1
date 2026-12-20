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

#region 02-COURSE DESIGNER

//Method

var methodResult = db.CourseList
    .Where(course => course.Code == "CS101")
    .SelectMany(course => course.Modules)
    .OrderBy(module => module.SortOrder)
    .Take(1)
    .SelectMany(module => module.Lessons)
    .OrderBy(lesson => lesson.SortOrder)
    .Select(lesson => new
    {
        lesson.Title,
        lesson.EstimatedMinutes
    })
    .ToList();

int number = 1;

foreach (var lesson in methodResult)
{
    Console.WriteLine(
        $"{number++}. {lesson.Title} ({lesson.EstimatedMinutes} min)");
}

Console.WriteLine(
    $"Total Minutes: {methodResult.Sum(lesson => lesson.EstimatedMinutes)} min");

//Query

var firstModule =
    (from course in db.CourseList
     where course.Code == "CS101"
     from module in course.Modules
     orderby module.SortOrder
     select module).Take(1);

var queryResult =
    (from module in firstModule
     from lesson in module.Lessons
     orderby lesson.SortOrder
     select new
     {
         lesson.Title,
         lesson.EstimatedMinutes
     }).ToList();

number = 1;

foreach (var lesson in queryResult)
{
    Console.WriteLine(
        $"{number++}. {lesson.Title} ({lesson.EstimatedMinutes} min)");
}

Console.WriteLine(
    $"Total Minutes: {queryResult.Sum(lesson => lesson.EstimatedMinutes)} min");

#endregion

#region 03-REGISTRAR

var sections =
    db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING" && !section.Enrollments.Any())
    .Select(section => new
    {
        sectionName = section.SectionCode,
        courseName = section.Course.Title,
        capacity = section.Capacity
    });


foreach (var section in sections)
    Console.WriteLine($"{section.sectionName}  {section.courseName} (capacity {section.capacity})");

#endregion

#region 04-HR MANAGER

var mostSeniorInstructors =
    db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instrutor => instrutor.HireDate)
    .Take(5)
    .Select(instrutor => new
    {
        HireDate = instrutor.HireDate,
        FullName = $"{instrutor.User.FirstName} {instrutor.User.LastName}",
        AcademicTitle = instrutor.AcademicTitle
    });


foreach (var instrutor in mostSeniorInstructors)
    Console.WriteLine($"{instrutor.HireDate.ToString("yyyy-MM-dd")} {instrutor.FullName}, {instrutor.AcademicTitle}");
#endregion

#region 05-STUDENT APP

var studentOpenWeek = db.StudentList
    .Where(student =>
        student.StudentNumber == "S202500108")
    .SelectMany(student => student.Enrollments)
    .Where(enroll =>
        enroll.EnrollmentStatusId == 1 &&
        enroll.Section.Term.TermCode == "2026-SPRING")
    .SelectMany(
        enroll => enroll.Section.MeetingSlots,
        (enroll, meeting) => new OpenWeekResponse(
            meeting.DayCode,
            meeting.StartTime,
            meeting.EndTime,
            enroll.Section.Course.Code,
            enroll.Section.Course.Title,
            enroll.Section.Location
        ))
    .OrderBy(meeting => Array.IndexOf(
        new[] { 'S', 'M', 'T', 'W', 'R', 'F' },
        meeting.FirstCharDay))
    .ThenBy(meeting => meeting.StartTime);

foreach (var openweek in studentOpenWeek)
    Console.WriteLine($"{openweek.FirstCharDay} {openweek.StartTime.ToString("hh:mm")}-{openweek.EndTime.ToString("hh:mm")}  {openweek.CourseCode} {openweek.CourseName} @ {openweek.RoomLocation}");

#endregion

#region 06-INSTRUCTOR DASHBOARD

var today = new DateTime(2026, 3, 15);

var instructorDashboard = db.InstructorList
    .Where(instructor =>
        instructor.EmployeeNumber == "EMP-2015-1000")
    .SelectMany(instructor => instructor.SectionAssignments)
    .Where(assignment =>
        assignment.AssignedAtUtc.Date <= today.Date &&
        assignment.Section.Term.TermCode == "2026-SPRING")
    .Select(assignment => assignment.Section)
    .Select(section => new
    {
        section.SectionCode,
        section.Capacity,

        Enrolled = section.Enrollments
            .Count(enroll => enroll.EnrollmentStatusId == 1),

        Waitlist = section.Enrollments
            .Count(enroll => enroll.WaitlistPosition > 0)
    })
    .Select(section => new
    {
        section.SectionCode,
        section.Capacity,
        section.Enrolled,
        section.Waitlist,

        FillPercentage = section.Capacity == 0
            ? 0
            : section.Enrolled * 100.0 / section.Capacity
    })
    .OrderByDescending(section => section.FillPercentage);

foreach (var section in instructorDashboard)
{
    Console.WriteLine(
        $"{section.SectionCode} " +
        $"{section.Enrolled}/{section.Capacity} " +
        $"({section.FillPercentage:F0}%) " +
        $"waitlist {section.Waitlist}");
}

#endregion

#region 07-CFO

var eachPaymentMethod =
    db.PaymentMethodList
    .Select(method => new
    {
        method.Name,
        TotalAmount = method.Payments.Sum(payment => payment.Amount),
        Largest = method.Payments.Any() ? method.Payments.Max(payment => payment.Amount) : 0
    }).OrderByDescending(result => result.TotalAmount);

foreach (var method in eachPaymentMethod)
{
    Console.WriteLine(
        $"{method.Name} {method.TotalAmount:N0} EGP " +
        $"largest {method.Largest:N0}");
}

#endregion

#region 08-DEPARTMENT SCHEDULER

var instructorNoSections = db.InstructorList
    .Where(instructor => !instructor.SectionAssignments
        .Any(assignment =>
            assignment.Section.Term.TermCode == "2026-SPRING"))
    .Select(instructor => new
    {
        instructor.Department.Code,
        FullName = instructor.User.FirstName + " " +
                   instructor.User.LastName,
        instructor.AcademicTitle
    });

foreach (var instructor in instructorNoSections)
    Console.WriteLine($"{instructor.Code} {instructor.FullName} ({instructor.AcademicTitle})");

#endregion

#region 09-SEARCH PAGE

var courses = db.CourseList
    .Where(course => course.Title.Contains(
        "data", StringComparison.OrdinalIgnoreCase));

var programs = db.ProgramList
    .Where(program => program.Name.Contains(
        "data", StringComparison.OrdinalIgnoreCase));

var departments = db.DepartmentList
    .Where(department => department.Name.Contains(
        "data", StringComparison.OrdinalIgnoreCase));

var searchResults = courses.Cast<object>()
    .Concat(programs.Cast<object>())
    .Concat(departments.Cast<object>());


var coursesTab = searchResults.OfType<Course>();

Console.WriteLine(
    $"{searchResults.Count()} results; Courses tab:");

foreach (var course in coursesTab)
{
    Console.WriteLine(
        $"{course.Code} {course.Title}");
}

#endregion

#region 10-REGISTRAR

var sectionFreeSeats = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING" && section.Capacity > section.Enrollments
            .Count(enroll => enroll.EnrollmentStatusId == 1))
    .Select(section => new
    {
        section.SectionCode,

        NextStudent = section.Enrollments
            .Where(enroll => enroll.EnrollmentStatusId == 4)
            .OrderBy(enroll => enroll.WaitlistPosition)
            .Select(enroll => enroll.Student.StudentNumber)
            .FirstOrDefault()
    })
    .Where(section => section.NextStudent is not null);

foreach (var section in sectionFreeSeats)
    Console.WriteLine($"{section.SectionCode}: promote {section.NextStudent} (waitlist #1)");
#endregion

#region 11-CLASS ROSTER
int pageNumber = 2;
int pageSize = 10;

var rosterPage = db.SectionList
    .Where(section => section.SectionCode == "CS101-T6-S1")
    .SelectMany(section => section.Enrollments)
    .Where(enroll => enroll.EnrollmentStatusId == 1)
    .OrderBy(enroll => enroll.Student.User.LastName)
    .ThenBy(enroll => enroll.Student.User.FirstName)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .Select(enroll => new
    {
        FullName = enroll.Student.User.LastName + ", " +
                   enroll.Student.User.FirstName
    });

Console.WriteLine(string.Join("| ", rosterPage.Select(page => page.FullName)));
#endregion

#region 12-STUDENT ACCOUNTS
var invoice =
    db.InvoiceList
    .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .Select(
        invoice => new
        {
            invoice.TotalAmount,
            invoice.PaidAmount,
            Remaining = invoice.TotalAmount - invoice.PaidAmount,
            Lines = invoice.Items.Select(item => new { item.Description, item.LineAmount })

        }).First();

foreach (var item in invoice.Lines)
    Console.WriteLine($"{item.Description}       {item.LineAmount}");

Console.WriteLine($"Total {invoice.TotalAmount}  Paid {invoice.PaidAmount} Remaining {invoice.Remaining}");

#endregion

#region 13-FINANCE AUTOMATION

var unpaidInvoices = db.InvoiceList
    .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
    .Select(invoice => invoice.Student.User.Email)
    .Distinct()
    .OrderBy(email => email)
    .Chunk(100);

foreach (var batch in unpaidInvoices)
    Console.WriteLine($"batch of {batch.Length}: " + $"{batch.First()} .. {batch.Last()}");


#endregion

#region 14-ACADEMIC ADVISOR

var result = db.StudentList
    .Where(student =>
        student.StudentNumber == "S202400059")

    .SelectMany(
        student => student.Memberships,
        (student, membership) => new
        {
            Student = student,
            Program = membership.Program
        })

    .Select(result => new
    {
        ProgramCode = result.Program.Code,

        PassedCourses = result.Student.Enrollments
            .Where(enroll =>
                enroll.FinalScore >=
                enroll.Section.Course.PassingScore)
            .Select(enroll => enroll.Section.CourseId)
            .Distinct()
            .Count(),

        AvailableCourses = result.Program.ProgramCourses
            .Select(programCourse => programCourse.Course)

            .Where(course => !result.Student.Enrollments
                .Any(enroll =>
                    enroll.Section.CourseId == course.Id &&
                    enroll.FinalScore >= course.PassingScore))

            .Where(course => course.Prerequisites
                .All(prerequisite => result.Student.Enrollments
                    .Any(enroll =>
                        enroll.Section.CourseId ==
                            prerequisite.PrerequisiteCourseId &&
                        enroll.FinalScore >=
                            enroll.Section.Course.PassingScore &&
                        enroll.FinalScore >=
                            prerequisite.MinimumGradePercent)))

            .OrderBy(course => course.Code)
            .Select(course => course.Code)
    })
    .FirstOrDefault();

if (result is not null)
{
    Console.WriteLine(
        $"{result.ProgramCode}, passed " +
        $"{result.PassedCourses} courses");

    Console.WriteLine(
        string.Join(", ", result.AvailableCourses));
}


#endregion

#region 15-ACADEMIC ADVISOR

var minStudentsGrades =
    db.StudentList
    .Where(student => student.CurrentGpa < 2.0m)
    .SelectMany(student => student.Enrollments)
    .Where(enroll => enroll.EnrollmentStatusId == 1 && enroll.Section.Term.TermCode == "2026-SPRING" && enroll.AttendanceRecords.Any(record => record.AttendanceStatusId == 2))
    .Select(result => new
    {
        result.Student.StudentNumber,
        result.Student.CurrentGpa,
        result.Section.Course.Code
    });

foreach (var student in minStudentsGrades)
    Console.WriteLine($"{student.StudentNumber} {student.CurrentGpa:F2} {student.Code}");

#endregion

#region 16-DEAN

var award = db.EnrollmentList
    .Where(enroll =>
        enroll.Section?.Term?.TermCode == "2025-SPRING" &&
        enroll.AttendanceRecords.Any() &&
        enroll.AttendanceRecords.Count ==
            enroll.Section.AttendanceSessions.Count &&
        enroll.AttendanceRecords.All(record =>
            record.AttendanceStatus?.CountsAsPresent == true &&
            record.MinutesLate == 0))
    .Select(enroll => new
    {
        StudentNumber = enroll.Student?.StudentNumber,
        Code = enroll.Section?.Course?.Code,
        enroll.AttendanceRecords.Count
    });

foreach (var student in award)
    Console.WriteLine($"{student.StudentNumber} {student.Code} ({student.Count} sessions)");

#endregion

#region 17-STUDENT SUCCESS OFFICER

var risky =
    db.StudentList
    .Where(student => student.CurrentGpa < 2.0m && student.Enrollments.Any(enroll => enroll.Section.Term.TermCode == "2026-SPRING" &&
            enroll.EnrollmentStatusId == 1) && student.Invoices.Any(invoice => invoice.TotalAmount > invoice.PaidAmount))
    .Select(student => new
    {
        student.StudentNumber,
        student.CurrentGpa,

        Owes = student.Invoices
            .Where(invoice =>
                invoice.TotalAmount > invoice.PaidAmount)
            .Sum(invoice =>
                invoice.TotalAmount - invoice.PaidAmount)
    })
    .OrderBy(result => result.CurrentGpa)
    .ThenByDescending(result => result.Owes);

foreach (var student in risky)
    Console.WriteLine($"{student.StudentNumber} GPA {student.CurrentGpa}  owes {student.Owes}");


#endregion

#region 18-VICE PRESIDENT

var hardestCourses = db.EnrollmentList
    .Where(enroll =>
        enroll.Section?.Term?.TermCode == "2025-SPRING" &&
        enroll.Section?.Course != null &&
        enroll.FinalScore.HasValue)
    .GroupBy(enroll => enroll.Section.Course.Code)
    .Select(group => new
    {
        Code = group.Key,
        Avg = group.Average(enroll => enroll.FinalScore),
        Min = group.Min(enroll => enroll.FinalScore),
        Max = group.Max(enroll => enroll.FinalScore)
    })
    .OrderBy(result => result.Avg)
    .Take(5);

foreach (var course in hardestCourses)
    Console.WriteLine($"{course.Code} avg {course.Avg:F2} " + $"min {course.Min:F2} max {course.Max:F2}");

#endregion

#region 19-STUDENT PORTAL

var transcript = db.StudentList
    .Where(student => student.StudentNumber == "S202300178")
    .SelectMany(student => student.Enrollments)
    .Where(enroll =>
        enroll.FinalScore.HasValue &&
        enroll.FinalGrade != null &&
        enroll.Section?.Course != null &&
        enroll.Section.Term != null)
    .Select(enroll => new
    {
        enroll.Section.Term.TermCode,
        enroll.Section.Term.StartDate,
        enroll.Section.Course.Code,
        enroll.FinalGrade,
        enroll.FinalScore,
        enroll.Section.Course.CreditHours,
        enroll.Section.Course.PassingScore
    })
    .OrderBy(result => result.StartDate)
    .ThenBy(result => result.Code)
    .ToList();

foreach (var course in transcript)
{
    Console.WriteLine(
        $"{course.TermCode} {course.Code} " +
        $"{course.FinalGrade} {course.CreditHours}h");
}

var creditsEarned = transcript
    .Where(course => course.FinalScore >= course.PassingScore)
    .Sum(course => course.CreditHours);

var lastTerm = transcript
    .OrderByDescending(course => course.StartDate)
    .Select(course => course.TermCode)
    .FirstOrDefault();

Console.WriteLine($"Credits earned: {creditsEarned}");
Console.WriteLine($"Last term: {lastTerm ?? "N/A"}");


#endregion

#region 20-REGISTRAR

var extraSections =
    db.SectionList
    .Where(section =>
        section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course.Code)
    .Where(group =>
        group.All(section =>
            section.Capacity > 0 &&
            section.Enrollments.Count(enroll =>
                enroll.EnrollmentStatusId == 1)
                >= section.Capacity * 0.8m)

        && group.Any(section =>
            section.Enrollments.Any(enroll =>
                enroll.EnrollmentStatusId == 4)))
    .Select(group => new
    {
        Code = group.Key,
        Sections = group.Count()
    });

foreach (var course in extraSections)
    Console.WriteLine($"{course.Code}: {course.Sections} sections");
#endregion
public record OpenWeekResponse(char FirstCharDay, TimeOnly StartTime, TimeOnly EndTime, string CourseCode, string CourseName, string? RoomLocation);