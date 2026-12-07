namespace Intercon.Infrastructure.Services.Emails;

public sealed record EmailContent(string Subject, string Text, string Html);

public sealed record ActionEmailModel(
    string Preheader,
    string Heading,
    IReadOnlyList<string> Paragraphs,
    string? Code,
    string? ButtonLabel,
    string? Url,
    string? Footnote,
    string? WebUrl);
