using UnityEngine;

namespace BapakSimulator
{
    [RequireComponent(typeof(PlayerProgression))]
    public sealed class PickupDay : MonoBehaviour
    {
        private enum DayState { Ready, Running, Finished }

        [SerializeField] private DaySchedule schedule;
        [SerializeField] private bool startAutomatically;
        [SerializeField, Min(1)] private int transportFee = 5000;
        [SerializeField] private NpcResident familyPickupContact;
        [SerializeField] private EscortFollower schoolEscort;

        private GameClock clock;
        private CheckpointSave checkpoint;
        private HouseholdFinances finances;
        private PlaytestDebug debug;
        private string pickupObjective;
        private DayState state;
        private readonly PickupOccurrence pickup = new PickupOccurrence();
        private bool recurringTransport;
        private int transportSkipDay;
        private bool manualPickupPromised;
        private bool fishingActive;
        private int dayExpenses;
        private int? firstCastMinute;
        private int? escortStartedMinute;
        private int pickupMinutes;
        private int pickupFeePaid;
        private int coveredPickupMinute;
        private bool? restSaved;

        internal event System.Action DayFinished;
        internal event System.Action DayStarted;

        internal bool TryCommit(TransactionKind kind, string sourceId, System.Func<bool> apply) =>
            checkpoint == null ? apply() : checkpoint.TryCommit(kind, sourceId, apply);

        internal CheckpointData.ActiveDayData CaptureActiveDay() => !IsDayRunning ? null :
            new CheckpointData.ActiveDayData
            {
                day = DayNumber,
                minute = clock.CurrentMinute,
                pickup = (int)pickup.Status,
                coverage = (int)pickup.Coverage,
                manualPickupPromised = manualPickupPromised,
                expenses = dayExpenses,
                fishingMinutes = FishingMinutes,
                catches = CatchesToday,
                firstCastMinute = firstCastMinute ?? -1,
                pickupMinutes = pickupMinutes,
                pickupFee = pickupFeePaid,
                coveredPickupMinute = coveredPickupMinute
            };

        internal bool IsValidActiveDay(CheckpointData.ActiveDayData data, int cash) =>
            data.day > 0 && data.day < int.MaxValue && data.minute >= schedule.StartMinute &&
            data.minute <= schedule.EndMinute && System.Enum.IsDefined(typeof(PickupStatus), data.pickup) &&
            System.Enum.IsDefined(typeof(PickupCoverage), data.coverage) &&
            (data.pickup != (int)PickupStatus.Pending || (data.minute <= schedule.PickupDeadline &&
                (data.coverage != (int)PickupCoverage.Transport || cash >= transportFee))) &&
            data.expenses >= 0 && data.catches >= 0 && data.fishingMinutes >= 0 &&
            data.fishingMinutes <= schedule.EndMinute - schedule.StartMinute &&
            data.pickupMinutes >= 0 && data.pickupMinutes <= schedule.PickupDeadline - schedule.StartMinute &&
            data.pickupFee >= 0 && data.pickupFee <= data.expenses &&
            (data.coveredPickupMinute == 0 || (data.coveredPickupMinute >= schedule.PickupStartMinute &&
                data.coveredPickupMinute <= schedule.PickupDeadline)) &&
            (data.firstCastMinute == -1 || (data.firstCastMinute >= schedule.StartMinute &&
                data.firstCastMinute <= data.minute));

        private void RestoreActiveDay(CheckpointData.ActiveDayData data)
        {
            DayNumber = data.day;
            clock.Reset();
            clock.Advance(data.minute - schedule.StartMinute);
            pickup.Restore((PickupStatus)data.pickup, (PickupCoverage)data.coverage);
            manualPickupPromised = data.manualPickupPromised;
            dayExpenses = data.expenses;
            FishingMinutes = data.fishingMinutes;
            CatchesToday = data.catches;
            firstCastMinute = data.firstCastMinute < 0 ? null : data.firstCastMinute;
            pickupMinutes = data.pickupMinutes;
            pickupFeePaid = data.pickupFee;
            coveredPickupMinute = data.coveredPickupMinute;
            state = DayState.Running;
        }

        internal void RestoreCheckpoint(CheckpointData data)
        {
            LastRecap = data.latest.day > 0 ? data.latest.ToRecap() : null;
            PreviousRecap = data.previous.day > 0 ? data.previous.ToRecap() : null;
            recurringTransport = data.recurringTransport;
            transportSkipDay = data.transportSkipDay;
            if (data.activeDay != null)
            {
                RestoreActiveDay(data.activeDay);
                Message = "Hari dilanjutkan dari penyimpanan terakhir.";
                return;
            }
            var recap = LastRecap.Value;
            DayNumber = recap.DayNumber;
            pickup.Restore(recap.Pickup == PickupProvider.Missed ? PickupStatus.Missed : PickupStatus.Completed, PickupCoverage.None);
            CatchesToday = recap.Catches;
            FishingMinutes = recap.FishingMinutes;
            state = DayState.Finished;
            restSaved = true;
            Message = $"{RestLocationLabel}: mulai hari berikutnya";
        }

        public int CatchesToday { get; private set; }
        public DayRecap? LastRecap { get; private set; }
        public DayRecap? PreviousRecap { get; private set; }

        public bool IsConfigured => clock != null;
        internal bool IsSchoolPickupResolved => pickup.Status != PickupStatus.Pending;
        public bool IsDayRunning => state == DayState.Running;
        public int DayNumber { get; private set; }
        internal PlayerProgression Progression { get; private set; }
        public int Cash => Progression != null ? Progression.Cash : 0;
        public int AvailableCash => state == DayState.Running && pickup.Status == PickupStatus.Pending &&
            pickup.Coverage == PickupCoverage.Transport ? Cash - transportFee : Cash;

        internal bool TrySpendCash(int amount)
        {
            return amount <= AvailableCash && Charge(amount);
        }

        private bool Charge(int amount)
        {
            if (!IsConfigured || !Progression.TrySpendCash(amount)) return false;
            if (IsDayRunning)
                dayExpenses = (int)System.Math.Min(int.MaxValue, (long)dayExpenses + amount);
            return true;
        }

        internal void ReportActivity(string message) => Message = message;

        private string RestLocationLabel => startAutomatically ? "Kasur" : "Rumah";
        internal bool NeedsRestSave => state == DayState.Finished && checkpoint != null && restSaved != true;
        internal string RestMessage => checkpoint == null ? $"{RestLocationLabel}: mulai hari berikutnya" :
            restSaved switch
            {
                true => $"Tersimpan • {RestLocationLabel}: mulai hari berikutnya",
                false => $"Gagal menyimpan • {RestLocationLabel}: coba lagi",
                null => $"{RestLocationLabel}: simpan & mulai hari berikutnya"
            };
        internal float ClockMinute => clock.CurrentMinute;
        internal int EndMinute => schedule.EndMinute;
        public int Minute => clock.Minute;
        public int MinutesRemaining => clock.MinutesRemaining;
        public int FishingMinutes { get; private set; }
        internal int ExpensesToday => dayExpenses;
        public bool CanPromiseManualPickup => IsDayRunning && pickup.Status == PickupStatus.Pending &&
            pickup.Coverage == PickupCoverage.None && clock.Minute < schedule.PickupDeadline;
        internal bool CanStartManualPickup => CanPromiseManualPickup && Minute >= schedule.PickupStartMinute;
        public bool ManualPickupPromised => CanPromiseManualPickup && manualPickupPromised;

        internal bool TryPromiseManualPickup()
        {
            if (!CanStartManualPickup) return false;
            return TryCommit(TransactionKind.PickupAgreement, null, PromiseManualPickup);
        }

        private bool PromiseManualPickup()
        {
            manualPickupPromised = true;
            Message = "Sudah janji jemput Anak di sekolah.";
            return true;
        }

        internal int PickupStartMinute => schedule.PickupStartMinute;
        internal int PickupDeadline => schedule.PickupDeadline;
        internal int PickupResolutionMinute => pickup.Coverage == PickupCoverage.None ? schedule.PickupDeadline :
            coveredPickupMinute > 0 ? coveredPickupMinute :
            pickup.Coverage == PickupCoverage.Transport ? schedule.TransportPickupMinute : schedule.PickupDeadline;
        internal bool SchoolPickupMissed => pickup.Status == PickupStatus.Missed;
        internal PickupProvider SchoolPickupProvider => SchoolPickupMissed ? PickupProvider.Missed
            : state == DayState.Finished && LastRecap is DayRecap recap
            ? recap.Pickup
            : pickup.Coverage switch
            {
                PickupCoverage.Family => PickupProvider.Ibu,
                PickupCoverage.Transport => PickupProvider.PaidTransport,
                _ => PickupProvider.Bapak
            };
        internal int TransportFee => transportFee;
        public bool HasRecurringTransport => recurringTransport;
        internal int TransportSkipDay => transportSkipDay;
        internal bool HasScheduledPickup => IsDayRunning && pickup.Status == PickupStatus.Pending &&
            pickup.Coverage != PickupCoverage.None;
        internal bool HasPaidPickupToday => HasScheduledPickup && pickup.Coverage == PickupCoverage.Transport;
        internal bool CanChangeTomorrowTransport => IsDayRunning && recurringTransport && DayNumber < int.MaxValue - 1;
        internal bool TransportPausedTomorrow => CanChangeTomorrowTransport && transportSkipDay == DayNumber + 1;
        public string Message { get; private set; } = "Lihat penanda Rumah, lalu berinteraksi untuk mulai.";
        public string Objective => state switch
        {
            DayState.Ready => "Mulai di Rumah",
            DayState.Finished => pickup.Status == PickupStatus.Completed ? "Hari selesai • Jemput berhasil" : "Hari selesai • Jemput terlewat",
            _ when pickup.Status == PickupStatus.Completed => "Jemput selesai • Mancing atau pulang",
            _ when pickup.Status == PickupStatus.Missed => "Jemput terlewat • Mancing atau pulang",
            _ when pickup.Coverage == PickupCoverage.Family => "Jemput dikonfirmasi • Ibu",
            _ when pickup.Coverage == PickupCoverage.Transport => "Jemput dikonfirmasi • Antar jemput",
            _ when ManualPickupPromised => "Bapak akan " + pickupObjective.ToLowerInvariant(),
            _ => pickupObjective
        };

        private void Awake()
        {
            Progression = GetComponent<PlayerProgression>();
            checkpoint = GetComponent<CheckpointSave>();
            finances = GetComponent<HouseholdFinances>();
            debug = GetComponent<PlaytestDebug>();
            string error = schedule != null ? schedule.ValidationError : "Assign a Day Schedule.";
            if (error == null && (Progression == null || !Progression.HasValidStartingCash || transportFee <= 0))
                error = "Assign Player Progression with nonnegative Starting Cash and a positive Transport Fee.";
            if (error != null)
            {
                Debug.LogError($"{nameof(PickupDay)} on '{name}': {error}", this);
                enabled = false;
                return;
            }

            clock = new GameClock(schedule.StartMinute, schedule.EndMinute);
            pickupObjective = $"Jemput anak {FormatTime(schedule.PickupStartMinute)}–{FormatTime(schedule.PickupDeadline)}";
        }

        private static string FormatTime(int minute) => $"{minute / 60:00}:{minute % 60:00}";

        private void OnEnable()
        {
            if (schoolEscort != null) schoolEscort.EscortStarted += OnSchoolEscortStarted;
        }

        private void OnDisable()
        {
            if (schoolEscort != null) schoolEscort.EscortStarted -= OnSchoolEscortStarted;
        }

        private void OnSchoolEscortStarted()
        {
            if (schoolEscort.IsReturningHome && CanStartManualPickup) escortStartedMinute = Minute;
        }

        private void Update()
        {
            float rate = debug != null ? debug.ClockRate : 1;
            if (state == DayState.Running && rate > 0 && Time.deltaTime > 0)
                Advance(Time.deltaTime * schedule.MinutesPerSecond * rate);
        }

        internal void StartAfterCheckpoint()
        {
            if (startAutomatically && IsConfigured && !IsDayRunning) BeginNextDay();
        }

        public void UseHome() => TryRest();

        internal bool TryRest()
        {
            if (!IsConfigured) return false;
            if (state != DayState.Running)
            {
                if (NeedsRestSave && !SaveAtRest()) return false;
                BeginNextDay();
                return true;
            }

            if (pickup.Status == PickupStatus.Pending)
            {
                Message = "Jemput belum selesai. Tunggu sampai selesai sebelum pulang.";
                return false;
            }

            Finish();
            return SaveAtRest();
        }

        private bool SaveAtRest()
        {
            if (checkpoint == null) return true;
            bool saved = checkpoint.TrySaveAtRest();
            restSaved = saved;
            Message = RestMessage;
            return saved;
        }

        private void BeginNextDay()
        {
            DayNumber++;
            clock.Reset();
            restSaved = null;

            manualPickupPromised = false;
            FishingMinutes = 0;
            fishingActive = false;
            firstCastMinute = null;
            CatchesToday = 0;
            dayExpenses = 0;
            pickupMinutes = 0;
            pickupFeePaid = 0;
            escortStartedMinute = null;
            state = DayState.Running;
            if (transportSkipDay < DayNumber) transportSkipDay = 0;
            bool skipped = transportSkipDay == DayNumber;
            pickup.Reset(recurringTransport && !skipped && Cash >= transportFee ? PickupCoverage.Transport : PickupCoverage.None);
            coveredPickupMinute = pickup.Coverage == PickupCoverage.Transport ? schedule.TransportPickupMinute : 0;
            Message = pickup.Coverage == PickupCoverage.Transport
                ? "Antar jemput terjadwal lagi hari ini."
                : skipped ? "Antar jemput dilewati hari ini. Atur jemput Anak."
                : recurringTransport ? "Saldo kurang untuk antar jemput hari ini." : "Jemput anak sesuai jadwal.";
            DayStarted?.Invoke();
        }

        public void PickUp()
        {
            if (!CanArrangePickup()) return;
            if (clock.Minute < schedule.PickupStartMinute)
            {
                Message = $"Jemput mulai pukul {FormatTime(schedule.PickupStartMinute)}.";
                return;
            }

            if (!clock.CanAdvance(schedule.PickupDuration, schedule.PickupDeadline))
            {
                Message = $"Waktu tersisa kurang dari {schedule.PickupDuration} menit untuk menjemput.";
                return;
            }

            if (TryCommit(TransactionKind.PickupSettlement, null, () =>
                {
                    pickup.Complete();
                    pickupMinutes = schedule.PickupDuration;
                    TickClock(schedule.PickupDuration);
                    Message = "Anak sudah dijemput.";
                    return true;
                })) Advance(0);
        }

        public void CompleteEscortedPickup()
        {
            if (!CanArrangePickup()) return;
            if (clock.Minute < schedule.PickupStartMinute)
            {
                Message = $"Jemput mulai pukul {FormatTime(schedule.PickupStartMinute)}.";
                return;
            }

            TryCommit(TransactionKind.PickupSettlement, null, () =>
            {
                pickup.Complete();
                pickupMinutes = escortStartedMinute.HasValue ? Minute - escortStartedMinute.Value : 0;
                Message = "Anak sudah sampai rumah.";
                return true;
            });
        }

        public void AskIbu() => TryAskIbu();

        internal bool TryAskIbu()
        {
            if (!CanArrangePickup()) return false;

            float earliest = Mathf.Max(clock.CurrentMinute, schedule.PickupStartMinute);
            if (familyPickupContact == null || !familyPickupContact.IsConfigured ||
                !familyPickupContact.Profile.TryFindAvailableStart(earliest, schedule.PickupDeadline, schedule.PickupDuration,
                    out int availableStart))
            {
                Message = "Ibu belum bisa menjemput karena jadwal kerja.";
                return false;
            }

            return TryCommit(TransactionKind.PickupAgreement, familyPickupContact.Profile.Identity.PersistentId, () =>
            {
                pickup.Confirm(PickupCoverage.Family);
                coveredPickupMinute = availableStart + schedule.PickupDuration;
                Message = "Ibu bersedia menjemput hari ini.";
                return true;
            });
        }

        public void ArrangeTransport() => TryArrangeTransport();

        internal bool TryArrangeTransport()
        {
            if (!CanArrangePickup()) return false;
            if (Cash < transportFee)
            {
                Message = $"Saldo kurang. Biaya antar jemput Rp{transportFee}.";
                return false;
            }

            return TryCommit(TransactionKind.PickupAgreement, null, () =>
            {
                recurringTransport = true;
                if (transportSkipDay == DayNumber) transportSkipDay = 0;
                pickup.Confirm(PickupCoverage.Transport);
                coveredPickupMinute = Mathf.Clamp(Mathf.CeilToInt(clock.CurrentMinute) + schedule.PickupDuration,
                    schedule.TransportPickupMinute, schedule.PickupDeadline);
                Message = $"Antar jemput terjadwal. Biaya Rp{transportFee} tiap kali dijemput.";
                return true;
            });
        }

        internal bool TrySetTomorrowTransportPaused(bool paused)
        {
            if (!CanChangeTomorrowTransport || TransportPausedTomorrow == paused) return false;
            return TryCommit(TransactionKind.PickupSchedule, null, () =>
            {
                transportSkipDay = paused ? DayNumber + 1 : 0;
                Message = paused ? "Antar jemput besok dilewati." : "Antar jemput besok dijadwalkan lagi.";
                return true;
            });
        }

        private bool CanArrangePickup()
        {
            if (!IsConfigured) return false;
            if (state == DayState.Running && pickup.CanArrange)
                return true;

            Message = state != DayState.Running ? "Mulai hari di Rumah." :
                pickup.Status == PickupStatus.Completed ? "Anak sudah dijemput." :
                pickup.Status == PickupStatus.Missed ? "Waktu jemput sudah lewat." : "Jemput sudah dikonfirmasi.";
            return false;
        }

        internal bool TryBeginFishingCast()
        {
            if (!IsDayRunning || fishingActive) return false;

            fishingActive = true;
            firstCastMinute ??= clock.Minute;
            return true;
        }

        internal void EndFishingCast(bool caught)
        {
            if (fishingActive && caught && IsDayRunning) CatchesToday++;
            fishingActive = false;
        }

        public void Fish()
        {
            if (!IsConfigured) return;
            if (state != DayState.Running)
            {
                Message = "Mulai hari di Rumah.";
                return;
            }

            if (!clock.CanAdvance(schedule.FishingDuration, schedule.EndMinute))
            {
                Message = $"Waktu tersisa kurang dari {schedule.FishingDuration} menit untuk mancing.";
                return;
            }

            FishingMinutes += schedule.FishingDuration;
            Message = $"Bapak mancing selama {schedule.FishingDuration} menit.";
            Advance(schedule.FishingDuration);
        }

        internal bool TryUseLeisureTime(int minutes)
        {
            if (!IsDayRunning || minutes <= 0 || !clock.CanAdvance(minutes, schedule.EndMinute - 1)) return false;
            Advance(minutes);
            return true;
        }

        internal void Advance(float minutes)
        {
            if (!IsDayRunning || minutes < 0) return;
            float target = Mathf.Min(schedule.EndMinute, clock.CurrentMinute + minutes);
            do
            {
                float next = target;
                if (pickup.Status == PickupStatus.Pending)
                    next = Mathf.Min(next, Mathf.Max(clock.CurrentMinute, PickupResolutionMinute));
                if (finances?.ScheduledWageMinute is int payMinute)
                    next = Mathf.Min(next, Mathf.Max(clock.CurrentMinute, payMinute));
                TickClock(next - clock.CurrentMinute);
                if (pickup.Status == PickupStatus.Pending && clock.Minute >= PickupResolutionMinute)
                    ResolvePickup();
                finances?.SettleScheduledWages();
            } while (clock.CurrentMinute < target);
            if (clock.HasEnded) Finish();
        }

        private void TickClock(float minutes)
        {
            int before = clock.Minute;
            clock.Advance(minutes);
            if (fishingActive) FishingMinutes += clock.Minute - before;
        }

        private void ResolvePickup()
        {
            if (pickup.Coverage == PickupCoverage.None)
            {
                pickup.Miss();
                Message = "Waktu jemput sudah lewat.";
                return;
            }

            if (TryCommit(TransactionKind.PickupSettlement, null, () =>
                {
                    if (!pickup.TryFulfill(() => pickup.Coverage != PickupCoverage.Transport ||
                        Charge(transportFee))) return false;
                    pickupFeePaid = pickup.Coverage == PickupCoverage.Transport ? transportFee : 0;
                    Message = pickup.Coverage == PickupCoverage.Transport
                        ? $"Anak dijemput. Biaya Rp{transportFee} dibayar." : "Ibu sudah menjemput.";
                    return true;
                })) return;
            pickup.Miss();
            Message = "Jemput gagal diselesaikan.";
        }

        private void Finish()
        {
            var provider = pickup.Status == PickupStatus.Completed ? SchoolPickupProvider : PickupProvider.Missed;
            long income = 0;
            long debtChange = 0;
            int ojolFares = 0;
            if (checkpoint != null) checkpoint.GetDayTotals(DayNumber, out income, out debtChange, out ojolFares);
            PreviousRecap = LastRecap;
            LastRecap = new DayRecap(DayNumber, provider, dayExpenses, FishingMinutes, CatchesToday, firstCastMinute,
                pickupMinutes, pickupFeePaid, income, debtChange, ojolFares);
            fishingActive = false;
            state = DayState.Finished;
            Message = RestMessage;
            DayFinished?.Invoke();
        }
    }
}
