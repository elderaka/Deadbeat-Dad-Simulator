using UnityEngine;
using Yarn.Unity;

namespace BapakSimulator
{
    [DisallowMultipleComponent, RequireComponent(typeof(NpcResident))]
    public sealed class NeighborBuyout : MonoBehaviour
    {
        [SerializeField] private PickupDay household;
        [SerializeField] private HouseholdFinances finances;
        [SerializeField] private ItemDefinition householdItem;
        [SerializeField] private GameObject itemVisual;
        [SerializeField, Min(1)] private int referenceValue;
        [SerializeField, Min(1)] private int offeredPrice;
        [SerializeField] private string knowledgeFlag;
        [SerializeField] private string declinedFlag;
        [SerializeField] private string soldFlag;
        [SerializeField] private Transform hangout;

        private NpcResident resident;
        private CheckpointSave checkpoint;

        internal Transform Hangout => hangout;
        private RelationshipDefinition Identity => resident.Profile.Identity;
        private PlayerProgression Progression => household.Progression;
        private bool Knows => Progression.HasNpcFlag(Identity, knowledgeFlag);
        private bool Declined => Progression.HasNpcFlag(Identity, declinedFlag);
        private bool Sold => Progression.HasNpcFlag(Identity, soldFlag);
        private bool Eligible => isActiveAndEnabled && household.IsConfigured && household.IsDayRunning &&
            !Declined && !Sold && (finances.BillOverdue || finances.LoanOverdue);
        private bool CanDisclose => Eligible && !Knows;
        private bool CanOffer => Eligible && Knows &&
            household.DayNumber > checkpoint.LastTransactionDay(TransactionKind.Disclosure, Identity.PersistentId);

        private void Awake()
        {
            resident = GetComponent<NpcResident>();
            if (household != null) checkpoint = household.GetComponent<CheckpointSave>();
            if (resident.IsConfigured && checkpoint != null && finances != null && householdItem != null &&
                householdItem.IsValid && itemVisual != null && offeredPrice > 0 && offeredPrice < referenceValue &&
                !string.IsNullOrWhiteSpace(knowledgeFlag) && !string.IsNullOrWhiteSpace(declinedFlag) &&
                !string.IsNullOrWhiteSpace(soldFlag) && knowledgeFlag != declinedFlag &&
                knowledgeFlag != soldFlag && declinedFlag != soldFlag) return;
            Debug.LogError($"Neighbor buyout on '{name}' needs finances with a checkpoint, an item, a low offer and distinct memory flags.", this);
            enabled = false;
        }

        private void LateUpdate()
        {
            if (household.IsConfigured && itemVisual.activeSelf == Sold) itemVisual.SetActive(!Sold);
        }

        internal void Prepare(VariableStorageBehaviour variables)
        {
            bool configured = isActiveAndEnabled && household.IsConfigured;
            variables.SetValue("$buyout_disclose", configured && CanDisclose);
            variables.SetValue("$buyout_available", configured && CanOffer);
            variables.SetValue("$buyout_declined", configured && Declined);
            variables.SetValue("$buyout_sold", configured && Sold);
            if (!configured) return;
            variables.SetValue("$buyout_item", householdItem.DisplayName);
            variables.SetValue("$buyout_price", offeredPrice.ToString("N0"));
            variables.SetValue("$buyout_value", referenceValue.ToString("N0"));
        }

        internal bool Execute(string action)
        {
            bool disclosure = action == "disclose_finances";
            if (disclosure ? !CanDisclose : !CanOffer) return false;
            var kind = disclosure ? TransactionKind.Disclosure : TransactionKind.BuyoutDecision;
            if (!household.TryCommit(kind, Identity.PersistentId, () => Apply(action))) return false;
            if (Sold) itemVisual.SetActive(false);
            return true;
        }

        private bool Apply(string action)
        {
            if (action == "disclose_finances")
            {
                Progression.SetNpcFlag(Identity, knowledgeFlag);
                return true;
            }

            switch (action)
            {
                case "decline_buyout":
                    Progression.SetNpcFlag(Identity, declinedFlag);
                    return true;
                case "accept_buyout":
                    if (offeredPrice > int.MaxValue - household.Cash) return false;
                    Progression.SetNpcFlag(Identity, soldFlag);
                    Progression.CreditCash(offeredPrice);
                    household.ReportActivity($"{householdItem.DisplayName} terjual • +Rp{offeredPrice:N0}.");
                    return true;
                default:
                    return false;
            }
        }
    }
}
