using LiquidVictor.Enumerations;

namespace LiquidVictor.Entities;

public sealed class DeckInclude
{
    public Guid Id { get; }
    public IncludeType IncludeType { get; }
    public IReadOnlyList<Slide> Slides { get; }
    public IReadOnlyList<ExclusionCondition> ExcludeIf { get; }

    public DeckInclude(Guid id, IncludeType includeType, IEnumerable<Slide> slides, IEnumerable<ExclusionCondition>? excludeIf = null)
    {
        ArgumentNullException.ThrowIfNull(slides);
        if (id == Guid.Empty)
            throw new ArgumentException("An include ID must not be empty.", nameof(id));
        if (!Enum.IsDefined(includeType))
            throw new ArgumentOutOfRangeException(nameof(includeType));

        var slideList = slides.ToArray();
        if (includeType == IncludeType.Slide && slideList.Length != 1)
            throw new ArgumentException("A slide include must contain exactly one slide.", nameof(slides));

        var conditions = (excludeIf ?? []).ToArray();
        foreach (var condition in conditions)
        {
            ArgumentNullException.ThrowIfNull(condition);
            condition.Validate();
        }

        this.Id = id;
        this.IncludeType = includeType;
        this.Slides = slideList;
        this.ExcludeIf = conditions;
    }

    internal DeckInclude Clone(
        bool createNewChildIds,
        IDictionary<Guid, Slide> slideClones,
        IDictionary<Guid, Guid> blockIdClones)
    {
        var slides = this.Slides.Select(slide =>
        {
            if (!createNewChildIds)
                return slide.Clone(createNewId: false);
            if (!slideClones.TryGetValue(slide.Id, out var clone))
            {
                clone = slide.Clone(createNewId: true);
                slideClones.Add(slide.Id, clone);
            }
            return clone;
        }).ToArray();

        var id = this.Id;
        if (createNewChildIds)
        {
            if (this.IncludeType == IncludeType.Slide)
                id = slides[0].Id;
            else if (!blockIdClones.TryGetValue(this.Id, out id))
                blockIdClones.Add(this.Id, id = Guid.NewGuid());
        }

        return new DeckInclude(
            id,
            this.IncludeType,
            slides,
            this.ExcludeIf.Select(condition => new ExclusionCondition(condition.Format, condition.Flag)));
    }
}
