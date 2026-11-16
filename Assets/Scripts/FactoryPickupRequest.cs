using System.Linq;
using UnityEngine;

namespace BapakSimulator
{
    [DefaultExecutionOrder(-20), DisallowMultipleComponent, RequireComponent(typeof(EscortFollower), typeof(NpcResident))]
    public sealed class FactoryPickupRequest : MonoBehaviour
    {
        public enum RequestState { None, Waiting, Promised, Declined, Expired, Completed }

        [SerializeField] private PickupDay household;
        [SerializeField] private NpcRoutineLocation shiftLocation;
        [SerializeField] private CommuteLeg returnTrip;
        [SerializeField, Range(1, 1439)] private int waitUntilMinute;
        [SerializeField, Min(1)] private int ringMinutes;

        private EscortFollower escort;
        private NpcResident resident;
        private ResidentEscortDialogue dialogue;
        private int silencedDay;
        private int requestDay;
        private int requestMinute;
        private NpcProfile.RoutineEntry shiftActivity;
        private RequestState state;

        public string CallerName => resident.Profile.DisplayName;
        public int Deadline => waitUntilMinute;
        internal int ShiftStartMinute => shiftActivity.startMinute;
        internal bool CanPickUp => ShouldWait && escort.IsReturningHome && !escort.IsFollowing;
        private bool HomeReached => returnTrip != null && returnTrip.WasCompletedOn(household.DayNumber);
        private bool ShouldWait => isActiveAndEnabled && household.IsDayRunning &&
            household.Minute >= requestMinute && household.Minute < Deadline && !HomeReached &&
            State is RequestState.None or RequestState.Waiting or RequestState.Promised;
        internal string Agenda => escort.IsFollowing && escort.IsReturningHome ? "dalam perjalanan pulang" :
            State switch
            {
                RequestState.Waiting => $"tunggu di pabrik s.d. {NpcResident.FormatMinute(Deadline)}",
                RequestState.Promised => $"janji jemput s.d. {NpcResident.FormatMinute(Deadline)}",
                RequestState.Declined or RequestState.Expired => HomeReached ? "sudah pulang sendiri" : "pulang sendiri",
                RequestState.Completed => "sudah dijemput",
                _ when HomeReached => "sudah pulang",
                _ when ShouldWait => $"jemput pabrik s.d. {NpcResident.FormatMinute(Deadline)}",
                _ => resident.Agenda
            };
        public RequestState State => household != null && requestDay == household.DayNumber ? state : RequestState.None;
        public bool IsRinging => isActiveAndEnabled && State == RequestState.Waiting && household.IsDayRunning &&
            silencedDay != household.DayNumber &&
            household.Minute < requestMinute + ringMinutes;

        private void Awake()
        {
            escort = GetComponent<EscortFollower>();
            resident = GetComponent<NpcResident>();
            dialogue = GetComponent<ResidentEscortDialogue>();
            var shift = resident.Profile?.Routine.FirstOrDefault(entry => entry.location == shiftLocation) ?? default;
            shiftActivity = shift;
            requestMinute = shift.endMinute;
            if (household != null && shiftLocation != null && returnTrip != null && requestMinute > 0 && ringMinutes > 0 &&
                requestMinute + ringMinutes <= Deadline && Deadline <= household.EndMinute)
                return;

            Debug.LogError($"Factory pickup request on '{name}' needs a household, authored shift location, and valid waiting window.", this);
            enabled = false;
        }

        private void OnEnable() => escort.ArrivedHome.AddListener(Complete);

        private void OnDisable()
        {
            if (escort != null) escort.ArrivedHome.RemoveListener(Complete);
        }

        private void Update()
        {
            if (!household.IsDayRunning) return;

            if (requestDay != household.DayNumber)
            {
                requestDay = household.DayNumber;
                state = RequestState.None;
            }

            if (state == RequestState.None && CanPickUp)
                state = RequestState.Waiting;

            if ((state is RequestState.None or RequestState.Waiting or RequestState.Promised) &&
                household.Minute >= Deadline && !escort.IsFollowing)
                state = RequestState.Expired;
        }

        internal bool TryGetWaitingActivity(out NpcProfile.RoutineEntry activity)
        {
            activity = shiftActivity;
            return ShouldWait;
        }

        internal void SilenceIncomingCall()
        {
            if (IsRinging) silencedDay = household.DayNumber;
        }

        internal bool TryAnswerCall()
        {
            if (!IsRinging || dialogue == null || !dialogue.TryTalk(true)) return false;
            SilenceIncomingCall();
            return true;
        }

        internal bool TryRespond(bool accept)
        {
            if (State != RequestState.Waiting || !household.IsDayRunning || household.Minute >= Deadline) return false;
            state = accept ? RequestState.Promised : RequestState.Declined;
            return true;
        }

        private void Complete()
        {
            if (!household.IsDayRunning || household.Minute < requestMinute ||
                State is not (RequestState.Promised or RequestState.Waiting or RequestState.None)) return;
            requestDay = household.DayNumber;
            state = RequestState.Completed;
        }
    }
}
