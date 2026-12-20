namespace Core.Platform.ValueObjects;

public readonly record struct BusinessProfileId(Guid Value)
{
    public static BusinessProfileId New() => new(Guid.NewGuid());
}
