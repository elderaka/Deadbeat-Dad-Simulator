using UnityEngine;

namespace BapakSimulator
{
    [DisallowMultipleComponent, RequireComponent(typeof(EscortFollower), typeof(NpcResident))]
    public sealed class ResidentEscortDialogue : MonoBehaviour
    {
        [SerializeField] private NeighborhoodDialogue dialogue;
        [SerializeField] private PickupDay household;
        [SerializeField] private string node;
        [SerializeField] private string pickupMentionedFlag;

        private EscortFollower escort;
        private NpcResident resident;
        private FactoryPickupRequest factoryPickup;

        private void Awake()
        {
            escort = GetComponent<EscortFollower>();
            resident = GetComponent<NpcResident>();
            factoryPickup = GetComponent<FactoryPickupRequest>();
        }

        internal bool IsAtReturnStop => escort.IsReturningHome && !escort.IsFollowing;
        private bool CanEscort
        {
            get
            {
                if (!household.IsDayRunning || escort.IsFollowing) return false;
                if (escort.IsReturningHome)
                    return factoryPickup != null ? factoryPickup.CanPickUp : household.CanStartManualPickup;
                if (factoryPickup != null) return household.Minute < factoryPickup.ShiftStartMinute;
                return resident.TryGetSchoolActivity(out var school) && household.Minute < school.startMinute;
            }
        }

        public void Call()
        {
            if (TryTalk(true) && factoryPickup != null) factoryPickup.SilenceIncomingCall();
        }

        internal bool TryTalk(bool byPhone = false)
        {
            if (!isActiveAndEnabled || dialogue == null || household == null || !household.IsConfigured ||
                !resident.IsConfigured || resident.IsTalkingInPerson) return false;

            if ((byPhone || escort.IsReturningHome || !CanEscort) && resident.TryGetCurrentActivity(out var activity) &&
                activity.blocksRequests)
            {
                household.ReportActivity($"{resident.Profile.DisplayName} • {activity.activity} s.d. {NpcResident.FormatMinute(activity.endMinute)}.");
                return false;
            }
            if (escort.IsReturningHome && household.Minute >= (factoryPickup != null ? factoryPickup.Deadline : household.PickupDeadline))
            {
                household.ReportActivity($"{resident.Profile.DisplayName} sudah waktunya pulang sendiri.");
                return false;
            }

            int dayNumber = household.DayNumber;
            var identity = resident.Profile.Identity;
            var progression = household.Progression;
            resident.IsTalkingInPerson = !byPhone;
            bool started = dialogue.TryStart(node, variables =>
            {
                variables.SetValue("$by_phone", byPhone);
                variables.SetValue("$factory_waiting", factoryPickup != null &&
                    factoryPickup.State == FactoryPickupRequest.RequestState.Waiting);
                variables.SetValue("$factory_promised", factoryPickup != null &&
                    factoryPickup.State == FactoryPickupRequest.RequestState.Promised);
                variables.SetValue("$factory_self_return", factoryPickup != null &&
                    factoryPickup.State is FactoryPickupRequest.RequestState.Declined or FactoryPickupRequest.RequestState.Expired);
                variables.SetValue("$factory_done", factoryPickup != null &&
                    factoryPickup.State == FactoryPickupRequest.RequestState.Completed);
                variables.SetValue("$factory_deadline", factoryPickup == null ? "" :
                    $"{factoryPickup.Deadline / 60:00}:{factoryPickup.Deadline % 60:00}");
                variables.SetValue("$return_trip", escort.IsReturningHome);
                variables.SetValue("$can_escort", CanEscort);
                variables.SetValue("$pickup_open", factoryPickup != null ? household.CanPromiseManualPickup :
                    IsAtReturnStop && household.CanStartManualPickup);
                variables.SetValue("$school_deadline", NpcResident.FormatMinute(household.PickupDeadline));
                variables.SetValue("$school_missed", household.SchoolPickupMissed);
                variables.SetValue("$pickup_promised", household.ManualPickupPromised);
                variables.SetValue("$pickup_mentioned", !string.IsNullOrEmpty(pickupMentionedFlag) &&
                    progression.HasNpcFlag(identity, pickupMentionedFlag));
                variables.SetValue("$affinity", (float)progression.GetRelationship(identity));
            }, action =>
            {
                if (household.DayNumber != dayNumber) return false;
                switch (action)
                {
                    case "accept_factory_pickup": return factoryPickup != null && factoryPickup.TryRespond(true);
                    case "decline_factory_pickup": return factoryPickup != null && factoryPickup.TryRespond(false);
                    case "escort": return !byPhone && CanEscort && escort.TryStartFollowing();
                    case "ask_coverage": return household.TryAskIbu();
                    case "promise_pickup": return household.TryPromiseManualPickup();
                    case "remember_pickup":
                        progression.SetNpcFlag(identity, pickupMentionedFlag);
                        return true;
                    default: return false;
                }
            }, () => resident.IsTalkingInPerson = false);
            if (!started) resident.IsTalkingInPerson = false;
            return started;
        }
    }
}
