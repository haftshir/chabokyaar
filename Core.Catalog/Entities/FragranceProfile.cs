using Core.Catalog.Exceptions;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Core.Catalog.Entities;

public sealed class FragranceProfile : AggregateRoot<Guid>
{
    private FragranceProfile(string name, string brand, FragranceSource? source) : base(Guid.NewGuid())
    {
        Name = RequireText(name, "نام عطر", "CATALOG_FRAGRANCE_NAME_REQUIRED");
        Brand = RequireText(brand, "برند عطر", "CATALOG_FRAGRANCE_BRAND_REQUIRED");
        Source = source;
    }

    public string Name { get; }
    public string Brand { get; }
    public FragranceSource? Source { get; }
    public FragranceDetails Details { get; private set; } = new();
    public IReadOnlyList<FragranceNote> Notes { get; private set; } = [];
    public IReadOnlyList<FragranceAccord> Accords { get; private set; } = [];
    public IReadOnlyList<SimilarFragrance> Similar { get; private set; } = [];
    public bool AiUsability => Accords.Count > 0
        && (Notes.Any(note => note.Tier == NoteTier.Unspecified)
        || (Notes.Any(note => note.Tier == NoteTier.Top)
        && Notes.Any(note => note.Tier == NoteTier.Middle)
        && Notes.Any(note => note.Tier == NoteTier.Base)));

    public static FragranceProfile CreateManual(string name, string brand) => new(name, brand, null);

    public static FragranceProfile Import(string name, string brand, FragranceSource source,
        FragranceDetails details, IEnumerable<FragranceNote> notes,
        IEnumerable<FragranceAccord> accords, IEnumerable<SimilarFragrance> similar)
    {
        ArgumentNullException.ThrowIfNull(source);
        RequireText(source.BrandName, "برند در منبع عطر", "CATALOG_FRAGRANCE_SOURCE_BRAND_REQUIRED");
        var profile = new FragranceProfile(name, brand, source);
        profile.Describe(details);
        profile.SetScent(notes, accords);
        profile.Similar = Array.AsReadOnly(similar.ToArray());
        return profile;
    }

    public void Describe(FragranceDetails details) =>
        Details = details ?? throw new ArgumentNullException(nameof(details));

    public void SetScent(IEnumerable<FragranceNote> notes, IEnumerable<FragranceAccord> accords)
    {
        var nextNotes = notes.ToArray();
        var nextAccords = accords.ToArray();
        if (nextNotes.Any(note => string.IsNullOrWhiteSpace(note.Name) || !Enum.IsDefined(note.Tier)))
            throw new CatalogDomainException("نام یا سطح نوت عطر معتبر نیست.", "CATALOG_INVALID_FRAGRANCE_NOTE");
        if (nextAccords.Any(accord => string.IsNullOrWhiteSpace(accord.Name)))
            throw new CatalogDomainException("نام آکورد عطر لازم است.", "CATALOG_INVALID_FRAGRANCE_ACCORD");
        Notes = Array.AsReadOnly(nextNotes);
        Accords = Array.AsReadOnly(nextAccords);
    }

    private static string RequireText(string text, string field, string code) =>
        !string.IsNullOrWhiteSpace(text)
            ? text.Trim()
            : throw new CatalogDomainException($"{field} نمی‌تواند خالی باشد.", code);
}
