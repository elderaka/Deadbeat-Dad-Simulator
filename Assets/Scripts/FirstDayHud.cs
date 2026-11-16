using UnityEngine;

namespace BapakSimulator
{
    public sealed class FirstDayHud : MonoBehaviour
    {
        [SerializeField] private PickupDay day;
        [SerializeField] private ItemInventory catchBag;
        [SerializeField] private PlayerController player;
        [SerializeField] private SchoolPickupDialogue school;
        [SerializeField] private FactoryPickupRequest factory;
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private UnityEngine.UI.Text prompt;
        [SerializeField] private bool compact;
        [SerializeField, Min(0)] private float activityNoticeSeconds;

        private int shownDay = -1;
        private int shownCash = -1;
        private int shownItems = -1;
        private int shownMinute = -1;

        private string shownObjective;
        private string shownMessage;
        private DayRecap? shownRecap;
        private string shownPrompt;
        private int shownFishingMinutes = -1;
        private float noticeUntil;
        private bool shownNotice;

        public void Configure(PickupDay scenario, PlayerController controller,
            UnityEngine.UI.Text statusText, UnityEngine.UI.Text promptText)
        {
            day = scenario;
            player = controller;
            status = statusText;
            prompt = promptText;
        }

        private void LateUpdate()
        {
            if (!day.IsConfigured) return;

            int items = catchBag != null ? catchBag.TotalCount : -1;
            if (compact && shownMessage != day.Message && day.IsDayRunning && shownDay >= 0)
                noticeUntil = Time.time + activityNoticeSeconds;
            bool showNotice = compact && Time.time < noticeUntil && !string.IsNullOrEmpty(day.Message);
            var recap = day.IsDayRunning ? null : day.LastRecap;
            if (shownItems != items || shownDay != day.DayNumber || shownCash != day.Cash || shownMinute != day.Minute ||
                shownObjective != day.Objective || shownMessage != day.Message || shownNotice != showNotice ||
                (!compact && shownFishingMinutes != day.FishingMinutes) || !System.Nullable.Equals(shownRecap, recap))
            {
                shownDay = day.DayNumber;
                shownCash = day.Cash;
                shownItems = items;
                string bag = items >= 0 ? $"  |  Tas {items}" : string.Empty;
                shownMinute = day.Minute;
                shownRecap = recap;
                shownNotice = showNotice;
                shownFishingMinutes = day.FishingMinutes;
                shownObjective = day.Objective;
                shownMessage = day.Message;
                string time = $"{shownMinute / 60:00}:{shownMinute % 60:00}";
                string value = recap is DayRecap summary
                    ? FormatRecap(summary, day.PreviousRecap, day.RestMessage)
                    : compact
                        ? $"<size=28><b>{time}</b></size>   <color=#F6CD87>HARI {Mathf.Max(1, shownDay)}</color>\n<b>Rp{shownCash:N0}</b>{bag}\n{(showNotice ? shownMessage : shownObjective)}"
                        : $"{time}  |  Sisa: {day.MinutesRemaining}m  |  Mancing: {day.FishingMinutes}m  |  Rp{shownCash}{bag}\n" +
                          $"Hari {Mathf.Max(1, shownDay)} • {shownObjective}\n{shownMessage}";
                if (day.IsDayRunning && school != null && factory != null)
                    value += $"\n{school.CallerName} • {school.Agenda}\n{factory.CallerName} • {factory.Agenda}";
                status.text = value;
            }

            string target = player.FocusedInteractable?.Prompt;
            string binding = player.UsesTouchControls ? "Interaksi" : Application.isMobilePlatform ? "Ketuk kanan" : "E";
            string nextPrompt = string.IsNullOrEmpty(target) ? "·" : $"·\n{binding}  {target}";
            if (shownPrompt == nextPrompt) return;

            shownPrompt = nextPrompt;
            prompt.text = nextPrompt;
        }

        private static string FormatRecap(DayRecap recap, DayRecap? previous, string restMessage)
        {
            string cast = recap.FirstCastMinute is int minute ? $"{minute / 60:00}:{minute % 60:00}" : "—";
            int reclaimed = previous is DayRecap manual && manual.Pickup == PickupProvider.Bapak &&
                recap.Pickup is PickupProvider.Ibu or PickupProvider.PaidTransport
                ? Mathf.Max(0, manual.PickupMinutes - recap.PickupMinutes) : 0;
            string pickupTime = reclaimed > 0 ? $" • Hemat {reclaimed}m perjalanan pulang" : $" • {recap.PickupMinutes}m";
            string pickupFee = recap.PickupFee > 0 ? $" • Rp{recap.PickupFee:N0}" : "";
            string comparison = previous is DayRecap last
                ? $"\nHari {last.DayNumber}: {PickupLabel(last.Pickup)} • Rp{last.Expenses} • {last.FishingMinutes}m • {last.Catches} ikan"
                : string.Empty;
            string work = recap.OjolFares > 0 ? $" | Ojol {recap.OjolFares} order" : string.Empty;
            return $"Hari {recap.DayNumber} selesai • Jemput: {PickupLabel(recap.Pickup)}{pickupTime}{pickupFee}\n" +
                $"Masuk Rp{recap.Income:N0} | Keluar Rp{recap.Expenses:N0} | Δ Utang Rp{recap.DebtChange:N0}\n" +
                $"Mancing {recap.FishingMinutes}m | Ikan {recap.Catches} | Lempar {cast}{work}{comparison}\n" +
                restMessage;
        }

        private static string PickupLabel(PickupProvider provider) => provider switch
        {
            PickupProvider.Bapak => "Bapak",
            PickupProvider.Ibu => "Ibu",
            PickupProvider.PaidTransport => "Antar jemput",
            _ => "Terlewat"
        };
    }
}
