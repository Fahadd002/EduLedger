namespace EduLedger.Domain.DTOs;

public class ProgramCourseInputDTO
{
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long Fee { get; set; }
}

public class ProgramCourseDTO
{
    public Guid CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long Fee { get; set; }
    public bool IsActive { get; set; }
}

public class ProgramDTO
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsActive { get; set; }
    public long TotalFee { get; set; }
    public IList<ProgramCourseDTO> Courses { get; set; } = new List<ProgramCourseDTO>();
}
