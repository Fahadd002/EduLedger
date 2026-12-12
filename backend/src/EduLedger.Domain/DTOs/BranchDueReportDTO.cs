namespace EduLedger.Domain.DTOs;

public class BranchDueProgramDTO
{
    public Guid ProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public long TotalDue { get; set; }
    public int StudentCount { get; set; }
}

public class BranchDueReportDTO
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public long TotalDue { get; set; }
    public IList<BranchDueProgramDTO> Programs { get; set; } = new List<BranchDueProgramDTO>();
}
