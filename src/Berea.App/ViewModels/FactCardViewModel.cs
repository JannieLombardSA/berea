// FACT CARD ("Weet jy?"): one short fact with its source.

using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;

namespace Berea.App.ViewModels;

/// <summary>
/// A card with one fact.
/// </summary>
/// <param name="fact">The fact and its source.</param>
public sealed class FactCardViewModel(FactSource fact) : CardViewModel
{
    /// <summary>Gets the fact shown.</summary>
    public FactSource Fact { get; } = fact;

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText { get; } = new StringBuilder()
        .Append('*').Append(Strings.Fact_Heading).Append("*\n\n")
        .Append(fact.Text).Append("\n\n_").Append(fact.Source).Append("_\n\n")
        .Append(Strings.Share_Attribution).ToString();

    /// <inheritdoc />
    protected override void OnActivated()
    {
    }

    /// <inheritdoc />
    protected override void OnDeactivated()
    {
    }
}
