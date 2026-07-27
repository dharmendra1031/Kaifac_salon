namespace KaifacSalon.Domain.Entities;

public sealed class EmployeeProfile : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? PhotoUrl { get; set; }
    public string? MobileNormalized { get; set; }
    public string? EmailNormalized { get; set; }
    public string? JobTitleEnglish { get; set; }
    public string? JobTitleArabic { get; set; }
    public DateOnly HireDate { get; set; }
    public bool IsBookable { get; set; } = true;
    public string? Notes { get; set; }

    public Salon Salon { get; set; } = null!;
    public ICollection<EmployeeBranchAssignment> BranchAssignments { get; set; } = new List<EmployeeBranchAssignment>();
    public ICollection<EmployeeSkill> Skills { get; set; } = new List<EmployeeSkill>();
    public ICollection<EmployeeAvailabilityRule> AvailabilityRules { get; set; } = new List<EmployeeAvailabilityRule>();
    public ICollection<EmployeeShift> Shifts { get; set; } = new List<EmployeeShift>();
}

public sealed class EmployeeBranchAssignment : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid BranchId { get; set; }
    public bool IsPrimary { get; set; }

    public EmployeeProfile Employee { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}

public sealed class EmployeeSkill : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid ServiceId { get; set; }
    public int ProficiencyLevel { get; set; }
    public int? CustomDurationMinutes { get; set; }
    public bool IsBookable { get; set; } = true;

    public EmployeeProfile Employee { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
}

public sealed class EmployeeAvailabilityRule : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid? BranchId { get; set; }
    public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsAvailable { get; set; } = true;

    public EmployeeProfile Employee { get; set; } = null!;
    public Branch? Branch { get; set; }
}

public sealed class EmployeeShift : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid BranchId { get; set; }
    public DateOnly ShiftDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int BreakMinutes { get; set; }

    public EmployeeProfile Employee { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
