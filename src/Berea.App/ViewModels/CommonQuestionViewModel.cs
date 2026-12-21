// COMMON QUESTION: one of the questions people often ask, on the search screen, in the chosen language.

using Berea.App.Feed;

namespace Berea.App.ViewModels;

/// <summary>
/// A question people often ask, and where the Catechism answers it.
/// </summary>
/// <param name="Text">The question, in the chosen language.</param>
/// <param name="Source">Its entry in the questions file: the search and the answering question's number.</param>
public sealed record CommonQuestionViewModel(string Text, QuestionSource Source);
