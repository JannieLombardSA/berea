// PRIVACY TESTS: the privacy policy the app shows and PRIVACY.md (the page Google Play links to) say the same, in
// both languages, and the policy says what the feedback form really sends.

using Avalonia.Headless.XUnit;
using Berea.App.Feed;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the privacy policy.
/// </summary>
public sealed class PrivacyTests
{
    /// <summary>
    /// Every heading and paragraph of the app's policy, Afrikaans and English, is in PRIVACY.md word for word, with the
    /// same date.
    /// </summary>
    [AvaloniaFact]
    public void TheAppAndPrivacyMdAgree()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        PrivacyFile policy = services.GetRequiredService<PrivacyFile>();
        string page = File.ReadAllText(FindPrivacyMd());

        Assert.Contains(policy.DateAf, page, StringComparison.Ordinal);
        Assert.Contains(policy.DateEn, page, StringComparison.Ordinal);
        foreach (PrivacySectionSource section in policy.Sections)
        {
            Assert.Contains("### " + section.HeadingAf, page, StringComparison.Ordinal);
            Assert.Contains("### " + section.HeadingEn, page, StringComparison.Ordinal);
            Assert.Contains(section.Af, page, StringComparison.Ordinal);
            Assert.Contains(section.En, page, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The policy names what a report carries (the version and the device's system) and that it becomes public.
    /// </summary>
    [AvaloniaFact]
    public void ThePolicySaysWhatAReportCarries()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        string english = string.Join("\n", services.GetRequiredService<PrivacyFile>().Sections.Select(section => section.En));

        Assert.Contains("operating system", english, StringComparison.Ordinal);
        Assert.Contains("public project page on GitHub", english, StringComparison.Ordinal);
        Assert.Contains("HTTPS", english, StringComparison.Ordinal);
    }

    /// <summary>
    /// PRIVACY.md at the top of the repository, found by walking up from the test's folder.
    /// </summary>
    /// <returns>Its path.</returns>
    private static string FindPrivacyMd()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string path = Path.Combine(folder.FullName, "PRIVACY.md");
            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("PRIVACY.md was not found above the test's folder.");
    }
}
