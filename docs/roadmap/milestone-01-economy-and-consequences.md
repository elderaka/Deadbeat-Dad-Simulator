---
title: "Milestone 01 — Household Economy and Consequence Loop"
type: roadmap
status: proposed
updated: 2026-11-11
---

# Milestone 01 — Household Economy and Consequence Loop

**Current state (2026-11-11):** the creator reports a **bare playable vertical slice**. The main branch contains physical school/factory transport, an ojol fare, fishing/fish sales, a phone, bills and pinjol, simulated judol, NPC routines/dialogues, the TV lowball offer, and checkpoint persistence. Scripted Unity Play Mode checks are documented in [Neighborhood and Phone Prototype](neighborhood-phone.md); this note is not a fresh hands-on validation.

**Trial scope:** one recurring essential bill, scheduled wages and a household contribution, a manual-versus-paid pickup comparison, and an arrears branch that can reach Pak Yanto through disclosure. Rent, groceries, and longer-run balance remain follow-up work.

## First M01 sprint

- **Pickup tomorrow.** Ask Pak Sopir by phone or in person to skip tomorrow. Today's confirmation and fee reserve still apply. Tomorrow has no automatic booking or reserve. The standing arrangement resumes on the following day if affordable. Bapak can restore tomorrow's booking before the day ends.
- **An arrears consequence.** After Bapak discloses his arrears, Pak Yanto can bring up the TV on a later day while arrears remain. Paying the overdue balance before the follow-up closes the offer. Pak Yanto's knowledge and Bapak's response survive Continue.
- **A readable comparison.** Play one manual return leg, then a paid pickup day with fishing or an ojol fare. The recap labels the measured return-leg time, fee, and actual activity. Use this pair to judge whether paying for pickup buys a worthwhile choice.

## Goal

Deliver **one complete readable chain**: a player decision changes household cash/time → a bill or obligation responds → a resident observes or is told a relevant fact → a later opportunity, schedule or relationship changes → the player sees why in a recap. Make at least one responsible recovery route viable.

## Work order and scope

| Priority | Work package | Minimum vertical proof |
|---|---|---|
| P0 | **Durable financial transactions** | Persist a committed action, its affected state, and its ledger entry together. Exercise interruption, Continue, and older checkpoints. |
| P0 | **Recurring household budget** | Prove one recurring essential bill and one contribution from Ibu's scheduled pay. Preserve her retained wages and the school transport reserve. |
| P1 | **Meaningful income choices** | Ojol payout after route/fuel/time; fishing access fees, catches and warung sales; demonstrate that neither dominates all decisions. Nambak remains later. |
| P1 | **Readable consequences** | Unpaid bills/loan affect next-day choices, feasible contact or disclosure, resident knowledge and one negotiation/lowball/supportive event; no omniscient NPCs. |
| P1 | **Time and household recap** | Show daily income, spend, debt change, obligation coverage, free time gained, and who covered each family task; compare to previous day. |
| P1 | **Scenario/difficulty integrity** | Starting cash and inherited debt remain playable; vary recurring economic circumstances only with a verified legitimate recovery route. No hard mode where judol is the only apparent path. |

## Acceptance scenarios (demonstrate, don't just expose controls)

1. **Responsible recovery:** normal preset → earn via an ojol ride or caught fish → meet a realistic bill/loan obligation or arrange a viable partial/negotiated solution → next-day finances, obligations and NPC knowledge reflect actions.
2. **Poor decision with consequence:** leave a bill unpaid or borrow → reach arrears → see a reminder → disclose the problem to Pak Yanto → choose whether to take his lowball offer.
3. **Time reclaimed:** arrange an alternative school pickup → keep task covered → show actual saved time, fee and subsequent leisure or work option.
4. **Persistence:** quit/relaunch at an unsafe moment after a transaction and after a completed day; no duplicated cash, forgotten due debt, reset NPC knowledge or replayed settlement.
5. **Fairness:** on every difficulty, at least one non-gambling path can cover essentials through work, negotiation or support within a realistic period; test across multiple days, not just the first.
6. **Player comprehension:** a tester can explain where cash went, why an NPC reacted, and what one upgrade or agreement changed.

## Implementation contract for the trial

- `PlayerProgression` owns spendable cash. `HouseholdFinances` owns bill and wage occurrences, Ibu's retained wages, and outstanding debt. `HouseholdLedger` records committed actions and supplies recap totals.
- The bed saves the completed day. Pause exits to the title, and Continue starts the next morning after a bed save. `CheckpointSave` still writes recovery snapshots at day start and after accepted transactions. A failed transaction write restores the prior state. Scene positions and active rides, fishing, and minigames restart from scene setup.
- `PickupOccurrence` owns pickup status and confirmed coverage. `PickupDay` supplies the school window, transport reserve, one-day skip, and scene-specific fulfillment rules. The manual comparison measures the escorted return leg from recruitment to arrival.
- Checkpoint v9 preserves the transport skip and completed ojol count in recaps. Pak Yanto's follow-up reads the date from the existing resident-scoped disclosure entry in the ledger.
- Kampung's contribution represents a standing household agreement in the trial. Ibu's authored factory routine supplies the payday's shift-end time. A conversation that changes the agreement remains a design follow-up.
- Housing collapse and separation remain gradual *future* consequence branches, not mandatory M01 deliverables. The creator's three-day post-housing-loss rescue concept is a candidate that needs agency, support and pacing rules.

## Trial evidence

The first M01 Play Mode check exercised Pak Sopir's dialogue commands, including undoing the skip, and verified that a saved skip preserves today's reserve, leaves the next day open for manual pickup, and resumes paid coverage the day after. A staged paid-pickup recap showed the previous manual return-leg time, fishing minutes, and a completed ojol fare. Pak Yanto's offer stayed unavailable on the disclosure day after Continue, became available the next day, and disappeared when Bapak paid the overdue bill. The alternate refusal also survived Continue. The seven-day preset checks and the v8 Mampus fixture still passed after the v9 change.

On 2026-11-11, the Unity 6000.6.8f1 Play Mode check passed through title New Game and Continue. It staged the clock and escort arrival, compared manual and paid pickup, sold a staged catch through the buyer, verified a recurring payment and contribution, forced a failed write, and verified that an overdue bill and Bapak's decision to decline Pak Yanto's offer survived reloading. It also checked version-seven migration and the fixed-duration pickup through the same save path in Kontrakan. Run **Bapak Simulator → Validate Milestone Economy** in the Editor.

The staged seven-day recovery check also passed on all three presets with inherited debt enabled. Each run completed manual pickup, sold one staged catch on days 1–3, and paid both electricity bills and the inherited loan on time. Santai ended with Rp29,000 and Normal with Rp17,000. Mampus used the first ojol fare on day 5, paid for a staged 0.14 L refill, and earned Rp7,099 net against the Rp7,000 shortfall. Mampus ended with Rp7,099. The check stages the catch, clock, pickup arrival, fare drop-off, and fuel used.

Hands-on pacing, physical route timing and fuel use, and device acceptance are open. See the [pacing trial](first-30-days.md#playable-days-and-calendar-jumps).

## Hands-on pre-sprint check

On 2026-11-11, the creator played the build and confirmed the pre-sprint slice is ready to proceed into the milestone. The sign-off is qualitative. Route timings, fuel measurements, and pacing observations remain provisional.

The local Windows x64 development build at `Builds/Playtest-Windows/Deadbeat-Dad-Simulator.exe` was built from the current checkout with Unity 6000.6.8f1. A batch-mode startup smoke check initialized Direct3D 12 and the Input System and kept the player running for 12 seconds. The check covers startup. The route and pacing checks below use interactive play.

1. **Mampus recovery.** From Kampung on foot, open **Ctrl+Shift+5** and press **7**. Leave the clock at **1×**. Open **P → Ojol**, then take Pak Yanto from Warung to Pabrik Tekstil on the Supra. Stop in the marked bays and let him finish the walk at the destination.
2. **Record the result.** On foot, reopen the debug panel and press **I**. Record the trip minutes, fuel used, estimated net fare, and the time when the Rp18,000 electricity bill is paid in **P → Keuangan**. The recovery target is at least Rp7,000 net and payment before the day ends, using the starting wallet and the fare.
3. **Normal pacing.** Compare a manual pickup day with a paid coverage day. Note when Bapak becomes free for fishing or work, what he actually does with the time, and whether the recap makes the fee and time saved clear.

## Explicit deferrals

Full 30-day campaign, entire fishing map, restricted fishing enforcement, nambak, rental fleet/tycoon loops, multi-house real estate, child aging/ending simulation, complex addiction model, Android-device certification and full graphics polish.

**Next:** validate M01, then use paid pond versus public river as the first [progression proof](../gdd/16-connected-progression.md). Use the [30-day pacing sketch](first-30-days.md) to frame later vehicle, family, and home experiments.
