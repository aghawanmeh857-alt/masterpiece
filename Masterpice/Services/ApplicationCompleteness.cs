namespace Masterpice;

/// <summary>
/// How much of the application form was filled in. It describes the form only and is never a measure of suitability.
/// </summary>
public static class ApplicationCompleteness
{
    public static int Project(string? name, string? email, string? experience, string? message, string? portfolio, string? resume) =>
        Percent(Has(name), Has(email), Has(experience) || Has(message), Has(portfolio), Has(resume));

    public static int Job(string? name, string? email, string? phone, string? location, decimal? years, string? message,
        string? portfolio, string? resume) =>
        Percent(Has(name), Has(email), Has(phone), Has(location), years.HasValue, Has(message), Has(portfolio), Has(resume));

    public static int Internship(string? name, string? email, string? experience, string? message, string? resume) =>
        Percent(Has(name), Has(email), Has(experience), Has(message), Has(resume));

    private static bool Has(string? value) => !string.IsNullOrWhiteSpace(value);
    private static int Percent(params bool[] fields) =>
        (int)Math.Round(100.0 * fields.Count(filled => filled) / fields.Length, MidpointRounding.AwayFromZero);
}
