using UnityEngine;

namespace BapakSimulator
{
    [DisallowMultipleComponent]
    public sealed class NpcResident : MonoBehaviour
    {
        [SerializeField] private NpcProfile profile;
        [SerializeField] private PickupDay household;

        public NpcProfile Profile => profile;
        private FactoryPickupRequest factoryPickup;
        internal bool IsTalkingInPerson { get; set; }
        internal int DayNumber => household.DayNumber;

        internal string Agenda => TryGetCurrentActivity(out var activity)
            ? activity.blocksRequests ? $"{activity.activity} s.d. {FormatMinute(activity.endMinute)}" : activity.activity
            : "di rumah";
        internal bool TryGetSchoolActivity(out NpcProfile.RoutineEntry activity) =>
            profile.TryGetActivity(household.PickupStartMinute - 1, out activity);

        internal static string FormatMinute(int minute) => $"{minute / 60:00}:{minute % 60:00}";

        internal bool TryGetTravelActivity(out NpcProfile.RoutineEntry activity)
        {
            if (factoryPickup != null && factoryPickup.TryGetWaitingActivity(out activity)) return true;
            if (!TryGetCurrentActivity(out activity)) return false;
            if (activity.waitForSchoolPickup && !household.IsSchoolPickupResolved)
                return TryGetSchoolActivity(out activity);
            return true;
        }
        public bool IsConfigured => household != null && profile != null && profile.IsValid;
        public bool TryGetCurrentActivity(out NpcProfile.RoutineEntry activity)
        {
            if (IsConfigured && household.IsDayRunning)
                return profile.TryGetActivity(household.Minute, out activity);
            activity = default;
            return false;
        }

        private void Awake()
        {
            factoryPickup = GetComponent<FactoryPickupRequest>();
            if (IsConfigured) return;
            Debug.LogError($"Resident '{name}' needs a household and a valid profile with ordered, non-overlapping routines.", this);
            enabled = false;
        }
    }
}
