namespace ExpenseSplit.Domain.Expenses;

public sealed class ApprovalRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid? EntryId { get; set; }
    public Guid? TargetMembershipId { get; set; }
    public Guid ApplicantMembershipId { get; set; }
    public ApprovalRequestType RequestType { get; set; }
    public string PayloadSnapshot { get; set; } = "{}";
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ReviewerMembershipId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewRemark { get; set; }
    public long Version { get; set; }
}
