using LiquidVictor.Enumerations;

namespace LiquidVictor.Entities;

public sealed class ExclusionCondition
{
    public Format? Format { get; set; }
    public string? Flag { get; set; }

    public ExclusionCondition()
    { }

    public ExclusionCondition(Format? format = null, string? flag = null)
    {
        this.Format = format;
        this.Flag = flag;
    }

    internal bool Matches(Format format, ISet<string> flags)
    {
        return this.Format == format
            || (!string.IsNullOrWhiteSpace(this.Flag) && flags.Contains(this.Flag));
    }

    internal void Validate()
    {
        if (this.Format.HasValue == !string.IsNullOrWhiteSpace(this.Flag))
            throw new ArgumentException("An exclusion condition must specify exactly one of Format or Flag.");
        if (this.Format.HasValue && !Enum.IsDefined(this.Format.Value))
            throw new ArgumentException($"Invalid exclusion format '{this.Format}'.");
    }
}
