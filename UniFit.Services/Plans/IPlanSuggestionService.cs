using UniFit.Models.Plans;
using UniFit.Services.Equipment;

namespace UniFit.Services.Plans;

public interface IPlanSuggestionService
{
    /// <summary>Builds a plan from the exercise catalog. The same wish always gives the same plan.</summary>
    /// <param name="wish">What the plan should look like.</param>
    /// <param name="inventory">Only used when the wish asks for weights.</param>
    TrainingPlan Suggest(PlanWish wish, Inventory inventory);
}
