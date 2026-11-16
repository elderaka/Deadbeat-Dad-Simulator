using System;
using System.IO;
using System.Reflection;
using BapakSimulator;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class MilestoneEconomyCheck
{
    private const string SessionKey = "BapakSimulator.MilestoneEconomyCheck";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string TitleScene = "Assets/Scenes/prototype-title.unity";
    private static int phase;
    private static double deadline;
    private static string preference;
    private static string previousSlot;
    private static string testPath;
    private static string fixturePreference;
    private static string fixturePreviousSlot;
    private static string fixturePath;
    private static int savedCash;
    private static string weeklyPath;
    private static DifficultyPreset[] presets;
    private static int presetIndex;
    private static string debugForkPath;
    private static string debugFixturePath;
    private static string originalDebugSave;

    static MilestoneEconomyCheck()
    {
        if (!SessionState.GetBool(SessionKey, false)) return;
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update += Check;
    }

    [MenuItem("Bapak Simulator/Validate Milestone Economy")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(TitleScene);
        SessionState.SetBool(SessionKey, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Check()
    {
        try
        {
            if (EditorApplication.timeSinceStartup >= deadline)
                throw new TimeoutException($"Economy check timed out at phase {phase}.");
            if (!EditorApplication.isPlaying) return;
            var title = Object.FindFirstObjectByType<PrototypeTitleScreen>();
            if (phase == 0 && title != null)
            {
                preference = "continue." + Field(title, "gameplaySlot").GetValue(title);
                previousSlot = PlayerPrefs.GetString(preference, null);
                ((UnityEngine.UI.Toggle)Field(title, "skipHistory").GetValue(title)).SetIsOnWithoutNotify(true);
                title.StartNewGame();
                phase++;
                return;
            }

            if ((phase == 2 || phase == 4 || phase == 12) && title != null)
            {
                title.ContinueGame();
                phase++;
                return;
            }

            if (phase == 10 && title != null)
            {
                var button = (UnityEngine.UI.Button)Field(title, "continueButton").GetValue(title);
                Require(Time.timeScale == 1 && button.interactable, "Exit did not restore the title clock or offer Continue.");
                button.onClick.Invoke();
                phase = 11;
                return;
            }

            if (phase == 6)
            {
                CheckPickupFixture();
                return;
            }

            if (phase == 7 && title != null)
            {
                presets = (DifficultyPreset[])Field(title, "presets").GetValue(title);
                ((UnityEngine.UI.Slider)Field(title, "difficulty").GetValue(title)).SetValueWithoutNotify(presetIndex);
                ((UnityEngine.UI.Toggle)Field(title, "skipHistory").GetValue(title)).SetIsOnWithoutNotify(false);
                title.StartNewGame();
                phase = 8;
                return;
            }

            var finances = Object.FindFirstObjectByType<HouseholdFinances>();
            if (finances == null) return;
            var day = finances.GetComponent<PickupDay>();
            var checkpoint = finances.GetComponent<CheckpointSave>();
            if (phase == 14)
            {
                var dialogue = Object.FindFirstObjectByType<NeighborhoodDialogue>();
                if ((bool)Field(dialogue, "active").GetValue(dialogue)) return;
                SceneManager.LoadScene(0);
                phase = 2;
                return;
            }
            if (phase == 9)
            {
                if (!day.IsDayRunning) return;
                debugFixturePath = (string)Field(checkpoint, "path").GetValue(checkpoint);
                Require(IsPlaytest(checkpoint) && day.DayNumber == 5 && day.Cash == 11000 &&
                    finances.BillDueDay == 5 && finances.LoanOutstanding == 0 &&
                    Object.FindFirstObjectByType<NgojolMechanic>().CanOpenOffer,
                    "The day-five fixture did not restore the authored recovery setup.");
                Require(originalDebugSave == File.ReadAllText(weeklyPath) &&
                    PlayerPrefs.GetString(preference) == Path.GetFileNameWithoutExtension(weeklyPath),
                    "The debug commands or fixture changed the regular save or Continue pointer.");
                CheckRestSaveRetry(day, checkpoint, debugFixturePath);
                Debug.Log("Playtest hotkey, commands, save isolation and day-five fixture passed.");
                Finish(null);
                return;
            }
            if (phase == 8)
            {
                weeklyPath = (string)Field(checkpoint, "path").GetValue(checkpoint);
                if (weeklyPath == null) return;
                var sequence = Object.FindFirstObjectByType<SceneSequence>();
                if (sequence != null) sequence.enabled = false;
                if (day.IsDayRunning) CheckRecoveryWeek(day, finances, checkpoint);
                return;
            }
            if (phase == 1)
            {
                testPath = (string)Field(checkpoint, "path").GetValue(checkpoint);
                if (testPath == null) return;
                var sequence = Object.FindFirstObjectByType<SceneSequence>();
                if (sequence != null) sequence.enabled = false;
                if (!day.IsDayRunning) return;
                Require(day.DayNumber == 1 && File.Exists(testPath), "New Game did not save day one.");

                var school = (EscortFollower)Field(day, "schoolEscort").GetValue(day);
                var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
                CheckBusyFamily(day, school);
                AdvanceTo(day, schedule.PickupStartMinute + 5);
                Call(school, "SyncRoutineArrival", school.NextStop);
                Require((bool)Call(school, "TryStartFollowing"), "School escort did not start.");
                AdvanceTo(day, day.Minute + 10);
                Call(school, "CompleteLeg");
                var bed = Object.FindFirstObjectByType<BedInteractable>();
                Require(bed.TryInteract() && day.Message.Contains("Tersimpan"), "Sleeping at the bed did not save.");
                Require(day.LastRecap?.Pickup == PickupProvider.Bapak && day.LastRecap?.PickupMinutes == 10,
                    "Manual pickup duration did not reach the recap.");
                var checkpointData = typeof(PickupDay).Assembly.GetType("BapakSimulator.CheckpointData");
                string legacy = File.ReadAllText(testPath).Replace("\"version\": 10", "\"version\": 7");
                object migrated = checkpointData.GetMethod("Read").Invoke(null, new object[] { legacy });
                Require((bool)Call(checkpoint, "IsValid", migrated), "A version-seven day checkpoint could not migrate.");

                var pause = Object.FindFirstObjectByType<PauseMenu>();
                pause.Open();
                Require(Time.timeScale == 0, "The pause overlay did not pause.");
                phase = 10;
                ((UnityEngine.UI.Button)Field(pause, "exitButton").GetValue(pause)).onClick.Invoke();
                return;
            }

            if (phase == 11 && day.IsDayRunning)
            {
                var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
                Require(day.DayNumber == 2 && day.LastRecap?.DayNumber == 1 &&
                    day.Minute >= schedule.StartMinute && day.Minute < schedule.PickupStartMinute,
                    "Continue did not start the morning after the bed save.");
                Debug.Log("Bed save, pause Exit to Title, and Continue passed.");

                int cashBefore = day.Cash;
                day.ArrangeTransport();
                Require(day.HasRecurringTransport && day.AvailableCash < day.Cash,
                    "Confirmed transport did not reserve its fee.");
                CheckTomorrowPickupChoice(day);
                AdvanceTo(day, schedule.TransportPickupMinute);
                Require(day.Cash < cashBefore, "Paid pickup did not charge.");
                Require((bool)Call(day, "TryBeginFishingCast"), "Could not stage the fishing session.");
                AdvanceTo(day, day.Minute + 8);
                Call(day, "EndFishingCast", false);
                StageFareAndRefuel(day);
                AdvanceTo(day, 15 * 60);
                Require(day.Cash > cashBefore - (int)Field(day, "transportFee").GetValue(day),
                    "The authored contribution did not reach the household.");

                var buyer = Object.FindFirstObjectByType<ItemBuyer>();
                var bag = (ItemInventory)Field(buyer, "inventory").GetValue(buyer);
                var offer = (BuyOffer)Field(buyer, "offer").GetValue(buyer);
                var fish = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Economy/pond-fish.asset");
                Require(bag.TryAdd(fish, 1) && (bool)Call(buyer, "Sell", fish, 1, offer.UnitPrice) && bag.Count(fish) == 0,
                    "A caught fish could not be sold through the existing buyer.");

                var pathField = Field(checkpoint, "path");
                pathField.SetValue(checkpoint, Path.Combine(testPath, "blocked.json"));
                int cashBeforeFailure = day.Cash;
                Require(!finances.TryPayBill() && day.Cash == cashBeforeFailure && finances.BillDueDay == 2,
                    "A failed checkpoint changed the cash or bill.");
                pathField.SetValue(checkpoint, testPath);
                Require(finances.TryPayBill() && finances.BillDueDay == 5, "Payment did not advance the recurring bill.");
                savedCash = day.Cash;
                phase = 14;
                return;
            }

            if (phase == 3 && day.IsDayRunning)
            {
                Require(day.DayNumber == 2 && day.Minute >= 15 * 60 && day.Cash == savedCash &&
                    finances.BillDueDay == 5 && day.HasRecurringTransport && TomorrowPaused(day),
                    "Continue failed to restore the mid-day economy.");
                Require(day.Cash == savedCash, "Reload repeated the contribution.");
                day.UseHome();
                Require(day.LastRecap?.Pickup == PickupProvider.PaidTransport &&
                    day.LastRecap?.Income > 0 && day.LastRecap?.PickupFee > 0 && day.PreviousRecap?.PickupMinutes == 10 &&
                    day.LastRecap?.OjolFares == 1 && day.LastRecap?.FishingMinutes == 8,
                    "The comparative recap lost paid coverage, income, or manual trip time.");
                var hud = Object.FindFirstObjectByType<FirstDayHud>();
                Call(hud, "LateUpdate");
                var status = (UnityEngine.UI.Text)Field(hud, "status").GetValue(hud);
                Require(status.text.Contains("Hemat 10m") && status.text.Contains("Ojol 1 order") &&
                    status.text.Contains("Mancing 8m"), "The recap did not show measured time and observed activities.");

                var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
                for (int nextDay = 3; nextDay <= 6; nextDay++)
                {
                    day.UseHome();
                    Require(day.DayNumber == nextDay, $"Could not start day {nextDay}.");
                    if (nextDay == 3)
                    {
                        Require(day.AvailableCash == day.Cash && day.HasRecurringTransport && day.CanPromiseManualPickup,
                            "Paused coverage reserved cash or removed the recurring arrangement.");
                        int unreservedCash = day.Cash;
                        var school = (EscortFollower)Field(day, "schoolEscort").GetValue(day);
                        AdvanceTo(day, schedule.PickupStartMinute + 5);
                        Call(school, "SyncRoutineArrival", Field(school, "destination").GetValue(school));
                        Require((bool)Call(school, "TryStartFollowing"), "Could not start manual pickup on the skipped day.");
                        AdvanceTo(day, day.Minute + 10);
                        Call(school, "CompleteLeg");
                        Require(day.Cash == unreservedCash, "Skipped pickup charged a fee.");
                    }
                    if (nextDay == 4)
                        Require(day.AvailableCash < day.Cash, "Recurring transport did not resume after the skipped day.");
                    AdvanceTo(day, schedule.PickupDeadline);
                    if (nextDay < 6) day.UseHome();
                }
                var neighbor = Object.FindFirstObjectByType<NeighborBuyout>();
                Require(finances.BillOverdue && !(bool)Call(neighbor, "Execute", "decline_buyout") &&
                    (bool)Call(neighbor, "Execute", "disclose_finances") &&
                    !(bool)Call(neighbor, "Execute", "decline_buyout"), "An offer appeared before or on the disclosure day.");
                SceneManager.LoadScene(0);
                phase++;
                return;
            }

            if (phase == 5 && day.IsDayRunning)
            {
                var neighbor = Object.FindFirstObjectByType<NeighborBuyout>();
                Require(day.DayNumber == 6 && finances.BillOverdue && !CanOffer(neighbor),
                    "A same-day reload made the offer available.");
                day.UseHome();
                day.UseHome();
                Require(day.DayNumber == 7 && CanOffer(neighbor), "The offer was unavailable the day after disclosure.");

                object beforeRecovery = Call(checkpoint, "Capture");
                var buyer = Object.FindFirstObjectByType<ItemBuyer>();
                var bag = (ItemInventory)Field(buyer, "inventory").GetValue(buyer);
                var offer = (BuyOffer)Field(buyer, "offer").GetValue(buyer);
                Require(bag.TryAdd(offer.Item, 2) && (bool)Call(buyer, "Sell", offer.Item, 2, offer.UnitPrice) &&
                    finances.TryPayBill() && !CanOffer(neighbor), "Paying the overdue bill left the offer available.");
                Call(checkpoint, "Restore", beforeRecovery, true);
                Require((bool)Call(neighbor, "Execute", "decline_buyout"), "The next-day offer could not be refused.");
                phase = 12;
                SceneManager.LoadScene(0);
                return;
            }

            if (phase == 13 && day.IsDayRunning)
            {
                var neighbor = Object.FindFirstObjectByType<NeighborBuyout>();
                Require(day.DayNumber == 7 && finances.BillOverdue &&
                    (bool)neighbor.GetType().GetProperty("Declined", PrivateInstance).GetValue(neighbor),
                    "Continue forgot the overdue bill or the resident's response.");
                Debug.Log("M01 pickup pause, activity recap, and next-day arrears branches passed.");
                OpenPickupFixture();
            }
        }
        catch (Exception error)
        {
            Finish(error);
        }
    }

    private static void CheckBusyFamily(PickupDay day, EscortFollower school)
    {
        AdvanceTo(day, 11 * 60);
        var factory = Object.FindFirstObjectByType<FactoryPickupRequest>();
        var worker = factory.GetComponent<EscortFollower>();
        foreach (var escort in new[] { school, worker })
        {
            Call(escort, "SyncRoutineArrival", Field(escort, "destination").GetValue(escort));
            var dialogue = escort.GetComponent<ResidentEscortDialogue>();
            Require(!(bool)Call(dialogue, "TryTalk", true) && !(bool)Call(dialogue, "TryTalk", false),
                "A resident was available for pickup during school or work.");
            string closing = escort == school ? "12:00" : "14:00";
            Require(day.Message.Contains(closing), "The busy response omitted when the activity ends.");
        }
        Require(!Object.FindFirstObjectByType<SchoolPickupDialogue>().HasIncomingCall && !factory.IsRinging,
            "A resident called for pickup before their activity ended.");
        var hud = Object.FindFirstObjectByType<FirstDayHud>();
        Call(hud, "LateUpdate");
        var status = (UnityEngine.UI.Text)Field(hud, "status").GetValue(hud);
        Require(status.text.Contains("Anak • Sekolah s.d. 12:00") && status.text.Contains("Ibu • Shift pabrik s.d. 14:00"),
            "The HUD omitted the active family schedule.");
        Canvas.ForceUpdateCanvases();
        Require(status.preferredHeight <= status.rectTransform.rect.height &&
            status.rectTransform.offsetMin.y >= 0 && status.rectTransform.offsetMax.y <= 0,
            "The family agenda did not fit inside the HUD card.");
        var phone = Object.FindFirstObjectByType<PhonePanel>();
        phone.ShowNotes();
        string notes = ((UnityEngine.UI.Text)Field(phone, "notes").GetValue(phone)).text;
        Require(notes.Contains("Anak • Sekolah s.d. 12:00") && notes.Contains("Ibu • Shift pabrik s.d. 14:00"),
            "Catatan did not match the HUD schedule.");
        Call(school, "SyncRoutineArrival", Field(school, "home").GetValue(school));
    }

    private static void CheckFamilyReturnTargets(PickupDay day, bool released)
    {
        var factory = Object.FindFirstObjectByType<FactoryPickupRequest>();
        var school = (EscortFollower)Field(day, "schoolEscort").GetValue(day);
        var worker = factory.GetComponent<EscortFollower>();
        Call(factory, "Update");
        foreach (var escort in new[] { school, worker })
        {
            var resident = escort.GetComponent<NpcResident>();
            var args = new object[] { null };
            Require((bool)Call(resident, "TryGetTravelActivity", args), "A resident had no routine destination.");
            var actual = (NpcProfile.RoutineEntry)args[0];
            string expected = released ? "Pulang ke rumah" : escort == school ? "Sekolah" : "Shift pabrik";
            Require(actual.activity == expected, $"Expected {expected} in the family routine, found {actual.activity}.");
        }
        if (released)
            Require(factory.State == FactoryPickupRequest.RequestState.Expired && day.Minute == 19 * 60,
                "Unclaimed pickup windows did not close at 19:00.");
    }

    private static void CheckTomorrowPickupChoice(PickupDay day)
    {
        var transport = Object.FindFirstObjectByType<TransportDialogue>();
        var dialogue = (NeighborhoodDialogue)Field(transport, "dialogue").GetValue(transport);
        transport.Talk();
        int availableBefore = day.AvailableCash;
        Call(dialogue, "PerformAction", "pause_transport_tomorrow");
        Require(TomorrowPaused(day) && day.AvailableCash == availableBefore,
            "Pak Sopir's dialogue did not skip tomorrow while preserving today's reservation.");
        Call(dialogue, "PerformAction", "resume_transport_tomorrow");
        Require(!TomorrowPaused(day), "Pak Sopir could not restore tomorrow's booking.");
        Call(dialogue, "PerformAction", "pause_transport_tomorrow");
        Require(TomorrowPaused(day), "Tomorrow's pause was not restored.");
        Call(dialogue, "StopSequenceLine");
    }

    private static bool TomorrowPaused(PickupDay day) => (bool)typeof(PickupDay)
        .GetProperty("TransportPausedTomorrow", PrivateInstance).GetValue(day);

    private static bool CanOffer(NeighborBuyout neighbor) => (bool)typeof(NeighborBuyout)
        .GetProperty("CanOffer", PrivateInstance).GetValue(neighbor);

    private static void CheckRestSaveRetry(PickupDay day, CheckpointSave checkpoint, string path)
    {
        string beforeEnd = File.ReadAllText(path);
        var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
        AdvanceTo(day, schedule.EndMinute);
        Require(!day.IsDayRunning && File.ReadAllText(path) == beforeEnd,
            "Automatic day end wrote a bed checkpoint.");

        var bed = Object.FindFirstObjectByType<BedInteractable>();
        var pathField = Field(checkpoint, "path");
        pathField.SetValue(checkpoint, Path.Combine(path, "blocked.json"));
        Require(!bed.TryInteract() && day.DayNumber == 5 && day.Message.Contains("Gagal menyimpan"),
            "A failed bed save advanced the day or hid the error.");
        pathField.SetValue(checkpoint, path);
        Require(bed.TryInteract() && day.DayNumber == 6 && File.ReadAllText(path) != beforeEnd,
            "Retrying at the bed did not save and start the next morning.");
    }

    private static void OpenPickupFixture()
    {
        const string sceneSlot = "4eff8a3749a745ba844d32ec3c3f6862";
        string runSlot = Guid.NewGuid().ToString("N");
        fixturePreference = "continue." + sceneSlot;
        fixturePreviousSlot = PlayerPrefs.GetString(fixturePreference, null);

        var launch = typeof(PickupDay).Assembly.GetType("BapakSimulator.NewGameLaunch");
        var requestType = launch.GetNestedType("Request", BindingFlags.Public | BindingFlags.NonPublic);
        var request = Activator.CreateInstance(requestType, nonPublic: true);
        requestType.GetField("SceneSlot").SetValue(request, sceneSlot);
        requestType.GetField("RunSlot").SetValue(request, runSlot);
        launch.GetMethod("Set").Invoke(null, new[] { request });
        phase = 6;
        SceneManager.LoadScene(2);
    }

    private static void CheckPickupFixture()
    {
        if (SceneManager.GetActiveScene().name != "kontrakan-blockout") return;
        var day = Object.FindFirstObjectByType<PickupDay>();
        var checkpoint = day.GetComponent<CheckpointSave>();
        fixturePath = (string)Field(checkpoint, "path").GetValue(checkpoint);
        if (fixturePath == null) return;

        Require(day.DayNumber == 0, "Kontrakan did not use its new fixture slot.");
        day.UseHome();
        var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
        AdvanceTo(day, schedule.PickupStartMinute);
        day.PickUp();
        day.UseHome();
        Require(day.LastRecap?.Pickup == PickupProvider.Bapak &&
            day.LastRecap?.PickupMinutes == schedule.PickupDuration && File.Exists(fixturePath),
            "The fixed-duration pickup could not commit through the shared path.");
        phase = 7;
        SceneManager.LoadScene(0);
    }

    private static void CheckRecoveryWeek(PickupDay day, HouseholdFinances finances, CheckpointSave checkpoint)
    {
        var preset = presets[presetIndex];
        Require(checkpoint.DifficultyId == preset.Id && finances.LoanOutstanding == preset.InheritedDebt,
            $"Incorrect starting conditions for {preset.DisplayName}.");
        var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
        var school = (EscortFollower)Field(day, "schoolEscort").GetValue(day);
        var buyer = Object.FindFirstObjectByType<ItemBuyer>();
        var bag = (ItemInventory)Field(buyer, "inventory").GetValue(buyer);
        var offer = (BuyOffer)Field(buyer, "offer").GetValue(buyer);
        int netFare = 0;
        for (int number = 1; number <= 7; number++)
        {
            Require(day.DayNumber == number && day.IsDayRunning, $"Could not start day {number}.");
            AdvanceTo(day, schedule.PickupStartMinute + 5);
            Call(school, "SyncRoutineArrival", school.NextStop);
            Require((bool)Call(school, "TryStartFollowing"), "School escort did not start.");
            AdvanceTo(day, day.Minute + 10);
            Call(school, "CompleteLeg");

            if (number <= 3)
                Require(bag.TryAdd(offer.Item, 1) && (bool)Call(buyer, "Sell", offer.Item, 1, offer.UnitPrice),
                    $"Staged fish sale failed on day {number}.");
            AdvanceTo(day, 15 * 60);

            bool billDue = finances.BillDueDay == number;
            bool debtDue = finances.LoanOutstanding > 0 && finances.LoanDueDay == number;
            int due = (billDue ? finances.BillAmount : 0) + (debtDue ? finances.LoanOutstanding : 0);
            if (day.AvailableCash < due)
            {
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-captureMampusFixture") >= 0)
                {
                    object snapshot = Call(checkpoint, "Capture");
                    File.WriteAllText("Assets/Settings/mampus-day-five-playtest.json", JsonUtility.ToJson(snapshot, true));
                }
                AdvanceTo(day, 16 * 60);
                netFare += StageFareAndRefuel(day);
            }
            if (billDue) Require(finances.TryPayBill(), $"{preset.DisplayName} missed the bill on day {number}.");
            if (debtDue) Require(finances.TryRepay(), $"{preset.DisplayName} missed the loan on day {number}.");
            day.UseHome();
            Require(day.LastRecap?.Pickup == PickupProvider.Bapak && !finances.BillOverdue && !finances.LoanOverdue,
                $"{preset.DisplayName} failed the day {number} obligations.");
            if (number < 7) day.UseHome();
        }
        Require(finances.LoanOutstanding == 0, $"{preset.DisplayName} finished with inherited debt.");
        Debug.Log($"Seven-day recovery {preset.DisplayName}: cash Rp{day.Cash}, net fare Rp{netFare}.");

        if (++presetIndex == presets.Length)
        {
            var debug = Object.FindFirstObjectByType<PlaytestDebug>();
            if (debug != null) CheckDebugCommands(debug, day, checkpoint);
            else Finish(null);
        }
        else
        {
            DeleteSlotFiles(weeklyPath);
            weeklyPath = null;
            phase = 7;
            SceneManager.LoadScene(0);
        }
    }

    private static void CheckDebugCommands(PlaytestDebug debug, PickupDay day, CheckpointSave checkpoint)
    {
        Require(debug.enabled, "Debug panel or input setup is invalid.");
        day.UseHome();
        originalDebugSave = File.ReadAllText(weeklyPath);
        int cash = day.Cash;
        int minute = day.Minute;
        var panel = (GameObject)Field(debug, "panel").GetValue(debug);
        var inputSettings = InputSystem.settings;
        var previousBackground = inputSettings.backgroundBehavior;
        var previousEditorBehavior = inputSettings.editorInputBehaviorInPlayMode;
        // Batch Play Mode has no focused Game view. Process the test keyboard in the player input update.
        inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            Press(debug, keyboard, Key.Digit5);
            Require(!panel.activeSelf, "Digit 5 alone opened the panel.");
            Press(debug, keyboard, Key.LeftCtrl, Key.LeftShift, Key.Digit5);
            Require(panel.activeSelf && day.IsDayRunning && day.Minute == minute && !IsPlaytest(checkpoint),
                "Ctrl+Shift+5 did not open the read-only panel or also fired End Day.");
            Press(debug, keyboard, Key.I);
            Call(debug, "RefreshReadout");
            var readout = (UnityEngine.UI.Text)Field(debug, "readout").GetValue(debug);
            Require(readout.gameObject.activeSelf && readout.text.Contains("Next bill"), "Inspect did not show the readout.");
            Press(debug, keyboard, Key.Digit1);
            debugForkPath = (string)Field(checkpoint, "path").GetValue(checkpoint);
            Require(IsPlaytest(checkpoint) && debugForkPath != weeklyPath && (bool)Field(debug, "clockPaused").GetValue(debug),
                "Pausing the clock did not create an isolated playtest.");
            Press(debug, keyboard, Key.Digit2);
            Require((int)Field(debug, "speed").GetValue(debug) == 2 &&
                !(bool)Field(debug, "clockPaused").GetValue(debug), "Clock speed did not switch to 2×.");
            Press(debug, keyboard, Key.Digit3);
            Require(day.Minute == minute + 15, "The 15-minute step did not advance the clock.");
            Press(debug, keyboard, Key.Digit4);
            var schedule = (DaySchedule)Field(day, "schedule").GetValue(day);
            Require(day.Minute == schedule.PickupStartMinute, "Next Event missed the pickup opening.");
            Press(debug, keyboard, Key.Digit6);
            Require(day.Cash == cash + 10000 && File.ReadAllText(debugForkPath) != originalDebugSave,
                "The debug grant did not reach the playtest checkpoint.");
            Press(debug, keyboard, Key.Digit4);
            Require(day.Minute == 14 * 60, "Next Event did not reach Ibu's shift end.");
            CheckFamilyReturnTargets(day, released: false);
            Press(debug, keyboard, Key.Digit4);
            CheckFamilyReturnTargets(day, released: true);
            Press(debug, keyboard, Key.Digit5);
            Require(!day.IsDayRunning && day.LastRecap?.Pickup == PickupProvider.Missed && day.Cash > cash + 10000,
                "End Day did not settle wages and resolve the missed pickup before the recap.");
            Press(debug, keyboard, Key.LeftCtrl, Key.LeftShift, Key.Digit5);
            Press(debug, keyboard, Key.Digit5);
            Require(day.IsDayRunning && day.DayNumber == 9, "The next morning did not start.");
            phase = 9;
            Press(debug, keyboard, Key.Digit7);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            inputSettings.backgroundBehavior = previousBackground;
            inputSettings.editorInputBehaviorInPlayMode = previousEditorBehavior;
        }
    }

    private static bool IsPlaytest(CheckpointSave checkpoint) => (bool)checkpoint.GetType()
        .GetProperty("IsPlaytest", PrivateInstance).GetValue(checkpoint);

    private static void Press(PlaytestDebug debug, Keyboard keyboard, params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        InputSystem.Update();
        Call(debug, "ReadCommands", true);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }

    private static int StageFareAndRefuel(PickupDay day)
    {
        int startingCash = day.Cash;
        var fare = Object.FindFirstObjectByType<NgojolMechanic>();
        Require((bool)Call(fare, "AcceptOrder"), "The first authored fare was unavailable.");
        Call(fare, "OnParkingArrival");
        Require(!fare.HasActiveOrder && day.Cash > startingCash, "The fare did not settle.");

        var pump = Object.FindFirstObjectByType<FuelStation>();
        var bay = (ParkingMarker)Field(pump, "serviceBay").GetValue(pump);
        var bikeHandling = AssetDatabase.LoadAssetAtPath<VehicleHandling>("Assets/Vehicles/motor-supra-handling.asset");
        var bike = Array.Find(Object.FindObjectsByType<VehicleDrive>(FindObjectsSortMode.None),
            vehicle => Field(vehicle, "handling").GetValue(vehicle) == bikeHandling);
        Require(bike != null, "Could not find the authored Supra.");
        var record = Call(bike, "CaptureCheckpoint");
        const float stagedLiters = 0.14f;
        record.GetType().GetField("tankLiters").SetValue(record, bike.FuelCapacity - stagedLiters);
        Call(bike, "RestoreCheckpoint", record);
        bike.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        var trigger = bay.GetComponent<BoxCollider>();
        bike.transform.position = trigger.transform.TransformPoint(trigger.center);
        Physics.SyncTransforms();
        Call(bay, "SetParked", bike, true);
        Require((bool)Call(bay, "ContainsStoppedVehicle", bike), "The staged bike was outside the pump bay or moving.");
        Require(pump.TryInteract(), $"Could not refuel the staged vehicle. {day.Message}");
        Require(bike.FuelSpent > 0, "Refueling did not debit the wallet.");
        return day.Cash - startingCash;
    }

    private static FieldInfo Field(object target, string name) => target.GetType().GetField(name, PrivateInstance);
    private static object Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, PrivateInstance).Invoke(target, args);
    private static void AdvanceTo(PickupDay day, int minute) =>
        Call(day, "Advance", minute - (float)typeof(PickupDay).GetProperty("ClockMinute", PrivateInstance).GetValue(day));

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Finish(Exception error)
    {
        EditorApplication.update -= Check;
        SessionState.EraseBool(SessionKey);
        RestoreSlot(preference, previousSlot, testPath);
        RestoreSlot(fixturePreference, fixturePreviousSlot, fixturePath);
        DeleteSlotFiles(weeklyPath);
        DeleteSlotFiles(debugForkPath);
        DeleteSlotFiles(debugFixturePath);
        PlayerPrefs.Save();
        if (error == null) Debug.Log("Milestone economy check passed.");
        else Debug.LogException(error);
        if (Application.isBatchMode) EditorApplication.Exit(error == null ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    private static void RestoreSlot(string key, string previous, string path)
    {
        if (key == null) return;
        if (previous == null) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetString(key, previous);
        DeleteSlotFiles(path);
    }

    private static void DeleteSlotFiles(string path)
    {
        if (path == null) return;
        foreach (string suffix in new[] { "", ".bak", ".tmp" }) File.Delete(path + suffix);
    }
}
