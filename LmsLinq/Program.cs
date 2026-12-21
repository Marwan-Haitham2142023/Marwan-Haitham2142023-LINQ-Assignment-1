using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

var db = LmsDb.CreateSeeded(seed: 42);

// Q01
{
    var today = new DateTime(2026, 3, 15);
    var cutoff = today.AddDays(-30);

    // Method syntax
    var methodResult = db.StudentList
        .Where(student => student.AdmissionDate.Year == 2025
            && (student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc < cutoff))
        .OrderBy(student => student.User.LastLoginAtUtc)
        .Select(student => $"{student.StudentNumber}  {student.User.FirstName} {student.User.LastName}  last login: {student.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"}");

    // Query syntax
    var queryResult =
        from student in db.StudentList
        where student.AdmissionDate.Year == 2025
            && (student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc < cutoff)
        orderby student.User.LastLoginAtUtc
        select $"{student.StudentNumber}  {student.User.FirstName} {student.User.LastName}  last login: {student.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"}";

    foreach (var line in methodResult) Console.WriteLine(line);
    foreach (var line in queryResult) Console.WriteLine(line);
}

// Q02
{
    // Method syntax
    var firstModule = db.CourseModuleList
        .Where(module => module.Course.Code == "CS101")
        .OrderBy(module => module.SortOrder)
        .First();

    var lessons = firstModule.Lessons.OrderBy(lesson => lesson.SortOrder).ToList();
    foreach (var lesson in lessons)
        Console.WriteLine($"{lesson.SortOrder}. {lesson.Title} ({lesson.EstimatedMinutes ?? 0} min)");
    Console.WriteLine(firstModule.Title);
    Console.WriteLine($"Total: {lessons.Sum(lesson => lesson.EstimatedMinutes ?? 0)} min");

    // Query syntax
    var firstModuleQuery = (from module in db.CourseModuleList
        where module.Course.Code == "CS101"
        orderby module.SortOrder
        select module).First();

    var lessonsQuery = (from lesson in db.LessonList
        where lesson.ModuleId == firstModuleQuery.Id
        orderby lesson.SortOrder
        select lesson).ToList();

    foreach (var lesson in lessonsQuery)
        Console.WriteLine($"{lesson.SortOrder}. {lesson.Title} ({lesson.EstimatedMinutes ?? 0} min)");
    Console.WriteLine(firstModuleQuery.Title);
    Console.WriteLine($"Total: {lessonsQuery.Sum(lesson => lesson.EstimatedMinutes ?? 0)} min");
}

// Q03
foreach (var section in db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING" && section.Enrollments.Count == 0)
    .OrderBy(section => section.SectionCode))
    Console.WriteLine($"{section.SectionCode}  {section.Course.Title}  (capacity {section.Capacity})");

// Q04
foreach (var instructor in db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Take(5))
    Console.WriteLine($"{instructor.HireDate:yyyy-MM-dd}  {instructor.User.FirstName} {instructor.User.LastName}, {instructor.AcademicTitle}");

// Q05
{
    var student = db.StudentList.First(student => student.StudentNumber == "S202500108");
    foreach (var slot in student.Enrollments
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING" && enrollment.EnrollmentStatusId == 1)
        .SelectMany(enrollment => enrollment.Section.MeetingSlots)
        .OrderBy(slot => "SMTWRF".IndexOf(slot.DayCode))
        .ThenBy(slot => slot.StartTime))
        Console.WriteLine($"{slot.DayCode} {slot.StartTime:HH\\:mm}-{slot.EndTime:HH\\:mm}  {slot.Section.Course.Code} {slot.Section.Course.Title}  @ {slot.Section.Location}");
}

// Q06
{
    var today = new DateTime(2026, 3, 15);
    var instructor = db.InstructorList.First(profile => profile.EmployeeNumber == "EMP-2015-1000");

    var loads = db.SectionList
        .Where(section => section.Instructors.Any(si => si.InstructorId == instructor.Id)
            && section.Term.StartDate <= DateOnly.FromDateTime(today)
            && section.Term.EndDate >= DateOnly.FromDateTime(today))
        .Select(section => new
        {
            section.SectionCode,
            Enrolled = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 1),
            section.Capacity,
            Waitlist = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 4)
        })
        .OrderByDescending(row => row.Enrolled * 100 / row.Capacity)
        .ThenBy(row => row.SectionCode);

    foreach (var row in loads)
        Console.WriteLine($"{row.SectionCode}  {row.Enrolled}/{row.Capacity} ({row.Enrolled * 100 / row.Capacity}%)  waitlist {row.Waitlist}");
}

// Q07
{
    var report = db.PaymentMethodList
        .Select(method => new
        {
            method.Name,
            Amounts = db.PaymentList
                .Where(payment => payment.PaymentMethodId == method.Id)
                .Select(payment => payment.Amount)
                .ToList()
        })
        .Select(row => new
        {
            row.Name,
            Total = row.Amounts.Any() ? row.Amounts.Sum() : 0m,
            Largest = row.Amounts.Any() ? row.Amounts.Max() : 0m
        })
        .OrderByDescending(row => row.Total);

    foreach (var row in report)
        Console.WriteLine($"{row.Name}    {row.Total:N0} EGP   largest {row.Largest:N0}");
}

// Q08
foreach (var instructor in db.InstructorList
    .Where(instructor => !instructor.SectionAssignments.Any(assignment => assignment.Section.Term.TermCode == "2026-SPRING"))
    .OrderBy(instructor => instructor.User.FirstName)
    .ThenBy(instructor => instructor.User.LastName))
    Console.WriteLine($"{instructor.Department.Code}  {instructor.User.FirstName} {instructor.User.LastName} ({instructor.AcademicTitle})");

// Q09
{
    var term = "data";
    var courses = db.CourseList
        .Where(course => course.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
            || course.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
        .Select(course => new { Kind = "Course", Label = $"{course.Code} {course.Title}" });

    var programs = db.ProgramList
        .Where(program => program.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
            || program.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
        .Select(program => new { Kind = "Program", Label = $"{program.Code} {program.Name}" });

    var departments = db.DepartmentList
        .Where(department => department.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
            || department.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
        .Select(department => new { Kind = "Department", Label = $"{department.Code} {department.Name}" });

    var allResults = courses.Concat(programs).Concat(departments).ToList();
    Console.WriteLine($"{allResults.Count} results; Courses tab:");
    foreach (var result in allResults.Where(result => result.Kind == "Course"))
        Console.WriteLine(result.Label);
}

// Q10
foreach (var section in db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .Select(section => new
    {
        section.Id,
        section.SectionCode,
        section.Capacity,
        Enrolled = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 1),
        Next = section.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatusId == 4 && enrollment.WaitlistPosition != null)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .FirstOrDefault()
    })
    .Where(row => row.Enrolled < row.Capacity && row.Next != null)
    .OrderBy(row => row.Id))
    Console.WriteLine($"{section.SectionCode}: promote {section.Next!.Student.StudentNumber} (waitlist #{section.Next.WaitlistPosition})");

// Q11
Console.WriteLine(string.Join(" | ", db.EnrollmentList
    .Where(enrollment => enrollment.Section.SectionCode == "CS101-T6-S1" && enrollment.EnrollmentStatusId == 1)
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .Skip(10)
    .Take(10)
    .Select(enrollment => $"{enrollment.Student.User.LastName}, {enrollment.Student.User.FirstName}")));

// Q12
{
    var invoice = db.InvoiceList.First(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014");
    foreach (var item in invoice.Items)
        Console.WriteLine($"{item.Description,-40}{(item.LineAmount ?? item.Quantity * item.UnitPrice),9}");
    Console.WriteLine($"Total {invoice.TotalAmount}  Paid {invoice.PaidAmount}  Remaining {invoice.TotalAmount - invoice.PaidAmount}");
}

// Q13
{
    var emails = db.InvoiceList
        .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
        .Select(invoice => invoice.Student.User.Email)
        .Distinct()
        .OrderBy(email => email)
        .ToList();

    var batches = emails
        .Select((email, index) => new { Email = email, Index = index })
        .GroupBy(item => item.Index / 100);

    foreach (var batch in batches)
        Console.WriteLine($"batch of {batch.Count()}: {batch.First().Email} .. {batch.Last().Email}");
}

// Q14
{
    var student = db.StudentList.First(student => student.StudentNumber == "S202400059");
    var program = student.Memberships.First(membership => membership.IsActive).Program;

    var passed = student.Enrollments
        .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
        .GroupBy(enrollment => enrollment.Section.CourseId)
        .Select(group => new
        {
            CourseId = group.Key,
            Best = group.Max(enrollment => enrollment.FinalScore ?? 0m)
        })
        .ToList();

    var nextCourses = program.ProgramCourses
        .Select(programCourse => programCourse.Course)
        .Where(course => course.IsActive)
        .Where(course => !passed.Any(passedCourse => passedCourse.CourseId == course.Id))
        .Where(course => course.Prerequisites.All(prerequisite =>
            passed.Any(passedCourse => passedCourse.CourseId == prerequisite.PrerequisiteCourseId
                && passedCourse.Best >= prerequisite.MinimumGradePercent)))
        .OrderBy(course => course.Code);

    Console.WriteLine($"{program.Code}, passed {passed.Count} courses");
    Console.WriteLine(string.Join(", ", nextCourses.Select(course => course.Code)));
}

// Q15
{
    var rows = db.StudentList
        .Where(student => student.CurrentGpa < 2.0m)
        .OrderBy(student => student.Id)
        .SelectMany(student => student.Enrollments
            .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
                && enrollment.EnrollmentStatusId == 1
                && enrollment.AttendanceRecords.Any(record => record.AttendanceStatus.Code == "ABSENT")
                && enrollment.ProgramMembership.Program.ProgramCourses.Any(programCourse =>
                    programCourse.CourseId == enrollment.Section.CourseId))
            .Select(enrollment => enrollment.Section.Course.Code)
            .OrderBy(code => code)
            .Select(code => $"{student.StudentNumber} {student.CurrentGpa:0.00}  {code}"));

    foreach (var row in rows)
        Console.WriteLine(row);
}

// Q16
{
    var rows = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
            && enrollment.Section.AttendanceSessions.Count > 0
            && enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count
            && enrollment.AttendanceRecords.All(record =>
                record.AttendanceStatus.CountsAsPresent && record.MinutesLate == 0))
        .OrderBy(enrollment => enrollment.Section.CourseId)
        .ThenBy(enrollment => enrollment.Id)
        .Select(enrollment => $"{enrollment.Student.StudentNumber}  {enrollment.Section.Course.Code}  ({enrollment.Section.AttendanceSessions.Count} sessions)");

    foreach (var row in rows)
        Console.WriteLine(row);
}

// Q17
{
    var rows = db.StudentList
        .Where(student => student.CurrentGpa < 2.0m
            && student.Enrollments.Any(enrollment =>
                enrollment.Section.Term.TermCode == "2026-SPRING" && enrollment.EnrollmentStatusId == 1))
        .Select(student => new
        {
            student.StudentNumber,
            Gpa = student.CurrentGpa ?? 0m,
            Owed = student.Invoices
                .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
                .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
        })
        .Where(row => row.Owed > 0)
        .OrderBy(row => row.Gpa)
        .ThenByDescending(row => row.Owed)
        .ThenBy(row => row.StudentNumber);

    foreach (var row in rows)
        Console.WriteLine($"{row.StudentNumber}  GPA {row.Gpa:0.00}  owes {row.Owed}");
}

// Q18
{
    var rows = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING" && enrollment.FinalScore != null)
        .GroupBy(enrollment => enrollment.Section.Course.Code)
        .Select(group => new
        {
            Course = group.Key,
            Avg = group.Average(enrollment => enrollment.FinalScore ?? 0m),
            Min = group.Min(enrollment => enrollment.FinalScore ?? 0m),
            Max = group.Max(enrollment => enrollment.FinalScore ?? 0m)
        })
        .OrderBy(row => row.Avg)
        .Take(5);

    foreach (var row in rows)
        Console.WriteLine($"{row.Course}  avg {row.Avg:F2}  min {row.Min:F2}  max {row.Max:F2}");
}

// Q19
{
    var student = db.StudentList.First(student => student.StudentNumber == "S202300178");
    var graded = student.Enrollments
        .Where(enrollment => enrollment.FinalGrade != null)
        .OrderBy(enrollment => enrollment.Section.Term.StartDate)
        .ThenBy(enrollment => enrollment.Section.Course.Code)
        .ToList();

    foreach (var enrollment in graded)
        Console.WriteLine($"{enrollment.Section.Term.TermCode,-13}{enrollment.Section.Course.Code,-7}{enrollment.FinalGrade,-4}{enrollment.Section.Course.CreditHours:0}h");

    var credits = graded
        .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
        .Sum(enrollment => enrollment.Section.Course.CreditHours);
    Console.WriteLine($"Credits earned: {credits}  Last term: {graded.LastOrDefault()?.Section.Term.TermCode ?? "none"}");
}

// Q20
foreach (var group in db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course.Code)
    .Where(group => group.All(section =>
            section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 1) * 100 >= 80 * section.Capacity)
        && group.Any(section =>
            section.Enrollments.Any(enrollment => enrollment.EnrollmentStatusId == 4)))
    .OrderBy(group => group.Min(section => section.Id)))
    Console.WriteLine($"{group.Key}: {group.Count()} sections");
