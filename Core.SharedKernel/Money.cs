namespace Core.SharedKernel;

/// <summary>
/// مبلغ پولی با واحد ذخیره‌سازی ریال.
/// </summary>
public readonly record struct Money(decimal Rials)
{
    public static Money Zero => new(0m);

    public static Money FromRials(decimal rials) => new(rials);

    public static Money operator +(Money left, Money right) => new(left.Rials + right.Rials);

    public static Money operator -(Money left, Money right) => new(left.Rials - right.Rials);

    public static Money operator -(Money value) => new(-value.Rials);

    public static Money operator *(Money value, decimal multiplier) => new(value.Rials * multiplier);

    public static Money operator *(decimal multiplier, Money value) => value * multiplier;

    public static Money operator /(Money value, decimal divisor) => new(value.Rials / divisor);

    public override string ToString() => Rials.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
}
