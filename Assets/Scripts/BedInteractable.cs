using UnityEngine;

namespace BapakSimulator
{
    public sealed class BedInteractable : WorldInteractable
    {
        [SerializeField] private PickupDay household;
        [SerializeField] private string sleepPrompt;
        [SerializeField] private string saveAndAdvancePrompt;
        [SerializeField] private string morningPrompt;

        public override string Prompt => household == null ? morningPrompt :
            household.IsDayRunning ? sleepPrompt : household.NeedsRestSave ? saveAndAdvancePrompt : morningPrompt;

        public override bool TryInteract()
        {
            if (!isActiveAndEnabled || household == null || !household.IsConfigured) return false;
            return household.TryRest();
        }
    }
}
