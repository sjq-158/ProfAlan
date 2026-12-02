using ProfAlan.Features.Classes.Models;

namespace ProfAlan.Features.Classes.Services;

/// <summary>Hands a question drafted with AI to the question editor without a round trip.</summary>
public sealed class PendingQuestionDraft
{
    private QuestionDraft? pending;

    public void Offer(QuestionDraft draft) => pending = draft;

    public QuestionDraft? Take()
    {
        var taken = pending;
        pending = null;
        return taken;
    }
}
