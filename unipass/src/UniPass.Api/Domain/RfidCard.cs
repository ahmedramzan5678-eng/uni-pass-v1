namespace UniPass.Api.Domain;

public sealed class RfidCard
{
    public long Id { get; set; }
    public required byte[] Identifier { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class CardAssignment
{
    public long Id { get; set; }
    public long CardId { get; set; }
    public long StudentId { get; set; }
    public DateTime AssignedUtc { get; set; }
    public DateTime? EndedUtc { get; set; }
}
