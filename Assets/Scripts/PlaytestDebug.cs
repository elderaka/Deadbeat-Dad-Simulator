using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BapakSimulator
{
    [DisallowMultipleComponent, RequireComponent(typeof(PickupDay), typeof(CheckpointSave))]
    public sealed class PlaytestDebug : MonoBehaviour
    {
        // TODO BEFORE PUBLIC RELEASE: turn off the debug hotkey in the scene. Keep this binding for future playtests.
        [SerializeField] private bool enableDebugHotkey;
        [SerializeField] private InputAction toggle;
        [SerializeField] private InputAction clockPause;
        [SerializeField] private InputAction clockSpeed;
        [SerializeField] private InputAction advanceMinutes;
        [SerializeField] private InputAction nextEvent;
        [SerializeField] private InputAction tomorrow;
        [SerializeField] private InputAction grantCash;
        [SerializeField] private InputAction loadFixture;
        [SerializeField] private InputAction inspect;
        [SerializeField] private PlayerController player;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text status;
        [SerializeField] private Text readout;
        [SerializeField] private Text indicator;
        [SerializeField] private TextAsset mampusFixture;
        [SerializeField] private NgojolMechanic rider;
        [SerializeField] private FuelStation fuelStation;
        [SerializeField, Min(1)] private int stepMinutes;
        [SerializeField, Min(1)] private int cashGrant;

        private PickupDay day;
        private CheckpointSave checkpoint;
        private HouseholdFinances finances;
        private InputAction[] actions;
        private int speed = 1;
        private bool clockPaused;
        private bool inspecting;
        private int fareDay;
        private float fareStartMinute;
        private double fuelAtFareStart;
        private string fareResult;

        internal float ClockRate => !isActiveAndEnabled ? 1 : clockPaused ? 0 : speed;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (indicator != null) indicator.gameObject.SetActive(false);
            if (!enableDebugHotkey || (!Application.isEditor && !Debug.isDebugBuild))
            {
                enabled = false;
                return;
            }

            day = GetComponent<PickupDay>();
            checkpoint = GetComponent<CheckpointSave>();
            finances = GetComponent<HouseholdFinances>();
            actions = new[] { toggle, clockPause, clockSpeed, advanceMinutes, nextEvent, tomorrow, grantCash, loadFixture, inspect };
            if (player != null && panel != null && status != null && readout != null && indicator != null &&
                mampusFixture != null && rider != null && fuelStation != null && stepMinutes > 0 && cashGrant > 0 &&
                System.Array.TrueForAll(actions, action => action != null && action.bindings.Count > 0)) return;

            Debug.LogError($"{nameof(PlaytestDebug)} on '{name}' needs its bindings, panel, fixture, and positive command values.", this);
            enabled = false;
        }

        private void OnEnable()
        {
            if (actions == null) return;
            foreach (var action in actions) action.Enable();
            rider.OrderAccepted += RecordFareStart;
            rider.FareCompleted += RecordFareEnd;
        }

        private void OnDisable()
        {
            if (actions != null)
                foreach (var action in actions) action?.Disable();
            if (rider != null)
            {
                rider.OrderAccepted -= RecordFareStart;
                rider.FareCompleted -= RecordFareEnd;
            }
            if (panel != null) panel.SetActive(false);
            if (indicator != null) indicator.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (day == null || !day.IsConfigured) return;
            ReadCommands(Application.isFocused && player.CanOpenDialogue);
            RefreshReadout();
        }

        private void ReadCommands(bool hasFocus)
        {
            if (toggle.WasPressedThisFrame() && (hasFocus || panel.activeSelf))
            {
                panel.SetActive(!panel.activeSelf);
                status.text = checkpoint.IsPlaytest ? "Playtest save" : "Viewing current save • edits use a playtest copy";
                return;
            }

            if (!player.CanOpenDialogue && panel.activeSelf) panel.SetActive(false);
            if (panel.activeSelf && hasFocus) HandleCommand();
        }

        private void HandleCommand()
        {
            if (inspect.WasPressedThisFrame())
            {
                inspecting = !inspecting;
                return;
            }
            if (loadFixture.WasPressedThisFrame())
            {
                StartFixture();
                return;
            }

            if (clockPause.WasPressedThisFrame())
            {
                if (!UsePlaytestSave()) return;
                clockPaused = !clockPaused;
                status.text = clockPaused ? "Household clock paused" : "Household clock running";
            }
            else if (clockSpeed.WasPressedThisFrame())
            {
                if (!UsePlaytestSave()) return;
                speed = speed == 4 ? 1 : speed * 2;
                clockPaused = false;
                status.text = $"Clock speed {speed}×";
            }
            else if (advanceMinutes.WasPressedThisFrame()) AdvanceBy(stepMinutes);
            else if (nextEvent.WasPressedThisFrame()) AdvanceToEvent();
            else if (tomorrow.WasPressedThisFrame()) CloseDay();
            else if (grantCash.WasPressedThisFrame()) GrantCash();
        }

        private bool UsePlaytestSave()
        {
            if (checkpoint.TryForkPlaytest()) return true;
            status.text = "Could not create the playtest save.";
            return false;
        }

        private bool UseRunningDay()
        {
            if (day.IsDayRunning) return UsePlaytestSave();
            status.text = "Start the next morning before using this command.";
            return false;
        }

        private void AdvanceBy(float minutes)
        {
            if (!UseRunningDay()) return;
            day.Advance(minutes);
            status.text = day.IsDayRunning ? $"Clock advanced to {FormatMinute(day.Minute)} • {day.Message}" :
                "Day ended • see the recap";
        }

        private void AdvanceToEvent()
        {
            int minute = day.EndMinute;
            if (!day.IsSchoolPickupResolved)
            {
                if (day.PickupStartMinute > day.ClockMinute) minute = day.PickupStartMinute;
                else if (day.PickupResolutionMinute > day.ClockMinute) minute = day.PickupResolutionMinute;
            }
            if (finances?.ScheduledWageMinute is int wageMinute && wageMinute > day.ClockMinute)
                minute = Mathf.Min(minute, wageMinute);
            AdvanceBy(minute - day.ClockMinute);
        }

        private void CloseDay()
        {
            if (!UsePlaytestSave()) return;
            if (day.IsDayRunning)
            {
                day.Advance(day.EndMinute - day.ClockMinute);
                panel.SetActive(false);
            }
            else day.UseHome();
        }

        private void GrantCash()
        {
            if (!UseRunningDay()) return;
            if (cashGrant > int.MaxValue - day.Cash)
            {
                status.text = "The grant exceeds the wallet limit.";
                return;
            }
            bool saved = day.TryCommit(TransactionKind.DebugGrant, null, () =>
            {
                day.Progression.CreditCash(cashGrant);
                return true;
            });
            status.text = saved ? $"Debug grant +Rp{cashGrant:N0}" : day.Message;
        }

        private void StartFixture()
        {
            if (!checkpoint.TryCreatePlaytest(mampusFixture, out var request))
            {
                status.text = "Could not load the playtest fixture.";
                return;
            }
            NewGameLaunch.Set(request);
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void RefreshReadout()
        {
            bool showIndicator = checkpoint.IsPlaytest;
            if (indicator.gameObject.activeSelf != showIndicator) indicator.gameObject.SetActive(showIndicator);
            if (showIndicator)
                SetText(indicator, clockPaused ? "DEBUG • PLAYTEST SAVE • CLOCK PAUSED" : $"DEBUG • PLAYTEST SAVE • {speed}×");
            if (readout.gameObject.activeSelf != inspecting) readout.gameObject.SetActive(inspecting);
            if (!panel.activeSelf || !inspecting) return;
            string bill = finances != null && !finances.BillPaid ? $"Day {finances.BillDueDay} • Rp{finances.BillAmount:N0}" : "—";
            string transaction = checkpoint.LastTransaction is CheckpointData.TransactionData entry
                ? $"{entry.kind} • Rp{entry.cashChange:+#,0;-#,0;0}" : "—";
            SetText(readout, $"Day {day.DayNumber} • {FormatMinute(day.Minute)}\nCash Rp{day.Cash:N0} • Reserved Rp{day.Cash - day.AvailableCash:N0}\n" +
                $"Next bill {bill}\nPickup {day.Objective}\nLedger {transaction}" +
                (fareResult != null ? "\n" + fareResult : ""));
        }

        private void RecordFareStart()
        {
            if (!checkpoint.IsPlaytest) return;
            fareDay = day.DayNumber;
            fareStartMinute = day.ClockMinute;
            fuelAtFareStart = checkpoint.FuelUsedLiters;
            fareResult = "Measuring ojol fare";
        }

        private void RecordFareEnd(int grossFare)
        {
            if (fareDay == 0 || fareDay != day.DayNumber) return;
            double liters = System.Math.Max(0, checkpoint.FuelUsedLiters - fuelAtFareStart);
            int fuelCost = (int)System.Math.Ceiling(liters * fuelStation.PricePerLiter);
            fareResult = $"Ojol {day.ClockMinute - fareStartMinute:0.0}m • {liters:0.000} L • net Rp{grossFare - fuelCost:N0}";
            fareDay = 0;
        }

        private static string FormatMinute(int minute) => $"{minute / 60:00}:{minute % 60:00}";

        private static void SetText(Text field, string value)
        {
            if (field.text != value) field.text = value;
        }
    }
}
