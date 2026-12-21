// FEEDBACK: "Meld 'n probleem aan" and "Stel iets voor", one screen for both, the way Leadwood does it. Two steps:
// the person fills it in, then sees exactly what will be sent before anything goes. Stuur sends it straight away
// through the feedback relay, with no account and no other site; once sent, the screen closes and Instellings
// says thank you. If sending fails, the screen stays open with everything typed, and says why.

using System.Runtime.InteropServices;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Feedback;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// One problem report or suggestion while the person writes and sends it.
/// </summary>
public sealed partial class FeedbackViewModel : ViewModelBase
{
    /// <summary>The longest name a suggestion may have: no more than fits in an issue title.</summary>
    public const int TitleLength = FeedbackMessage.TitleLength;

    /// <summary>
    /// The longest each text box may be. Enough for a careful description, and short enough that the whole
    /// message still fits in GitHub's "new issue" address when there is no relay.
    /// </summary>
    public const int TextLength = 2000;

    /// <summary>The area keys from the feedback file, in the order shown; they go into the report for the developer.</summary>
    private readonly IReadOnlyList<string> _areaKeys;

    /// <summary>Posts the message to the relay.</summary>
    private readonly FeedbackSender _sender;

    /// <summary>This installation's version, which goes with every message.</summary>
    private readonly string _version;

    /// <summary>Gets or sets which area the problem is in: an index into <see cref="Areas"/>, -1 for none yet.</summary>
    [ObservableProperty]
    private int _areaIndex = -1;

    /// <summary>Gets or sets how often the problem happens: an index into <see cref="Frequencies"/>.</summary>
    [ObservableProperty]
    private int _frequencyIndex;

    /// <summary>Gets or sets the suggestion's short name.</summary>
    [ObservableProperty]
    private string _title = string.Empty;

    /// <summary>Gets or sets the main text: what happened, or what the idea should do.</summary>
    [ObservableProperty]
    private string _text = string.Empty;

    /// <summary>Gets or sets how the suggestion would help (optional).</summary>
    [ObservableProperty]
    private string _reason = string.Empty;

    /// <summary>Gets or sets a value indicating whether the check-and-send step is showing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilling), nameof(StepText))]
    private bool _isChecking;

    /// <summary>Gets or sets a value indicating whether to say that a required box is still empty.</summary>
    [ObservableProperty]
    private bool _showMissing;

    /// <summary>Gets or sets the message as it will be sent, once the person goes to the check step.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    private FeedbackMessage? _message;

    /// <summary>Gets or sets the line under the send button: sending, sent, failed.</summary>
    [ObservableProperty]
    private string _status = string.Empty;

    /// <summary>Gets or sets a value indicating whether sending is running.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    private bool _isBusy;

    /// <summary>
    /// Start an empty report or suggestion.
    /// </summary>
    /// <param name="kind">Problem or suggestion.</param>
    /// <param name="file">Where feedback goes, and the areas a problem can be in.</param>
    /// <param name="sender">Posts the message to the relay.</param>
    /// <param name="version">This installation's version.</param>
    public FeedbackViewModel(FeedbackKind kind, FeedbackFile file, FeedbackSender sender, AppVersion version)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(version);
        Kind = kind;
        _areaKeys = file.Areas;
        _sender = sender;
        _version = version.Display;
        Areas = [.. file.Areas.Select(Word)];
        Frequencies = [Strings.Report_Always, Strings.Report_Sometimes, Strings.Report_Once];
        DeviceText = "Berea " + _version + ", " + RuntimeInformation.RuntimeIdentifier + ", "
            + RuntimeInformation.OSDescription;
    }

    /// <summary>Raised when the screen closes: true once the message was sent, false when the person went back.</summary>
    public event EventHandler<bool>? Closed;

    /// <summary>Gets whether this is a problem report or a suggestion.</summary>
    public FeedbackKind Kind { get; }

    /// <summary>Gets a value indicating whether this is a problem report (shows the area and how-often boxes).</summary>
    public bool IsProblem => Kind == FeedbackKind.Problem;

    /// <summary>Gets a value indicating whether this is a suggestion (shows the name and reason boxes).</summary>
    public bool IsSuggestion => Kind == FeedbackKind.Suggestion;

    /// <summary>Gets the screen's heading.</summary>
    public string Heading => IsProblem ? Strings.Feedback_Report : Strings.Feedback_Suggest;

    /// <summary>Gets the label above the main text box.</summary>
    public string TextLabel => IsProblem ? Strings.Report_What : Strings.Suggest_Idea;

    /// <summary>Gets the example under the main text box.</summary>
    public string TextHint => IsProblem ? Strings.Report_WhatHint : Strings.Suggest_IdeaHint;

    /// <summary>Gets the parts of Berea a problem can be in, by name.</summary>
    public IReadOnlyList<string> Areas { get; }

    /// <summary>Gets the how-often choices.</summary>
    public IReadOnlyList<string> Frequencies { get; }

    /// <summary>Gets the line about this device that goes with every message, shown before it is sent.</summary>
    public string DeviceText { get; }

    /// <summary>Gets a value indicating whether the fill-in step is showing.</summary>
    public bool IsFilling => !IsChecking;

    /// <summary>Gets "Stap 1 van 2" or "Stap 2 van 2".</summary>
    public string StepText => IsChecking ? Strings.Feedback_Step2 : Strings.Feedback_Step1;

    /// <summary>Gets the message exactly as it will be sent: the title, a blank line, then the text.</summary>
    public string Preview => Message is null ? string.Empty : Message.Title + "\n\n" + Message.Body;

    /// <summary>
    /// Go to the check step, if the required boxes are filled in.
    /// </summary>
    [RelayCommand]
    private void Next()
    {
        bool complete = !string.IsNullOrWhiteSpace(Text)
            && (IsProblem ? AreaIndex >= 0 : !string.IsNullOrWhiteSpace(Title));
        ShowMissing = !complete;
        if (complete)
        {
            Message = Compose();
            IsChecking = true;
        }
    }

    /// <summary>
    /// Go back a step; from the first step, leave the screen. Nothing typed is lost going back.
    /// </summary>
    [RelayCommand]
    private void Back()
    {
        if (IsChecking)
        {
            IsChecking = false;
            Status = string.Empty;
        }
        else
        {
            Closed?.Invoke(this, false);
        }
    }

    /// <summary>
    /// Send the message. Once sent, the screen closes; if not, it stays open and says why.
    /// </summary>
    /// <returns>A task that finishes when the outcome is known.</returns>
    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        IsBusy = true;
        Status = Strings.Feedback_Sending;
        FeedbackResult result = await _sender.SendAsync(Message!).ConfigureAwait(true);
        IsBusy = false;
        if (result.Sent)
        {
            Closed?.Invoke(this, true);
            return;
        }

        Status = result.Detail switch
        {
            "network" => Strings.Feedback_FailedNetwork,
            "busy" => Strings.Feedback_FailedBusy,
            _ => Strings.Feedback_FailedOther,
        };
    }

    /// <summary>Whether Stuur may be pressed now.</summary>
    /// <returns>True when nothing is being sent.</returns>
    private bool CanSend()
    {
        return !IsBusy;
    }

    /// <summary>
    /// Put the message together, with headings in the person's language.
    /// </summary>
    /// <returns>The message, exactly as it will be shown and sent.</returns>
    private FeedbackMessage Compose()
    {
        StringBuilder body = new();
        string title;
        if (IsProblem)
        {
            string area = Areas[AreaIndex];
            title = FeedbackMessage.ShortTitle("[" + area + "] " + Text);
            Section(body, Strings.Report_HeadingWhere, area + " (`" + _areaKeys[AreaIndex] + "`)");
            Section(body, Strings.Report_HeadingWhat, Text);
            Section(body, Strings.Report_HeadingHowOften, Frequencies[FrequencyIndex]);
        }
        else
        {
            title = FeedbackMessage.ShortTitle(Title);
            Section(body, Strings.Suggest_HeadingIdea, Text);

            // The reason is optional; its heading is left out when it is empty.
            if (!string.IsNullOrWhiteSpace(Reason))
            {
                Section(body, Strings.Suggest_HeadingReason, Reason);
            }
        }

        Section(body, Strings.Feedback_HeadingDevice, DeviceText);
        return new FeedbackMessage(Kind, title, body.ToString().TrimEnd() + "\n", _version);
    }

    /// <summary>
    /// Add one Markdown section to the message.
    /// </summary>
    /// <param name="body">The message so far.</param>
    /// <param name="heading">The section's heading.</param>
    /// <param name="text">The section's text.</param>
    private static void Section(StringBuilder body, string heading, string text)
    {
        body.Append("### ").Append(heading).Append("\n\n").Append(text.Trim()).Append("\n\n");
    }

    /// <summary>
    /// Look up a word by its name in the words file, for the areas listed in the feedback file.
    /// </summary>
    /// <param name="key">The word's name, e.g. "Area_Feed".</param>
    /// <returns>The word in the chosen language; the name itself if the words file lacks it.</returns>
    private static string Word(string key)
    {
        return Strings.ResourceManager.GetString(key, Strings.Culture) ?? key;
    }
}
