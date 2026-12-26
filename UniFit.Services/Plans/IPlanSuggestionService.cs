using UniFit.Models.Plans;

namespace UniFit.Services.Plans;

public interface IPlanSuggestionService
{
    /// <summary>Builds a plan from the exercise catalog. The same wish always gives the same plan.</summary>
    TrainingPlan Suggest(PlanWish wish);
}
