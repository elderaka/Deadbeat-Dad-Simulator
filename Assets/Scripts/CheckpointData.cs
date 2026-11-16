using System;
using UnityEngine;

namespace BapakSimulator
{
    [Serializable]
    internal sealed class CheckpointData
    {
        public const int CurrentVersion = 10;

        public int version;
        public int cash;
        public bool recurringTransport;
        public int transportSkipDay;
        public RecapData latest;
        public RecapData previous;
        public Entry[] relationships;
        public Entry[] inventory;
        public string[] completedTrips;
        public VehicleData[] vehicles;
        public string[] npcFlags;
        public bool billPaid;
        public int paidBills;
        public int wagePayments;
        public int wageRecipientCash;
        public int loanOutstanding;
        public int loanDueDay;
        public string loanOfferId;
        public string difficultyId;
        public bool inheritedHistory;
        public RiskGameState[] risk;
        public ActiveDayData activeDay;
        public TransactionData[] transactions;

        [Serializable]
        public sealed class ActiveDayData
        {
            public int day;
            public float minute;
            public int pickup;
            public int coverage;
            public bool manualPickupPromised;
            public int expenses;
            public int fishingMinutes;
            public int catches;
            public int firstCastMinute;
            public int pickupMinutes;
            public int pickupFee;
            public int coveredPickupMinute;

            internal bool IsEmpty => day == 0 && minute == 0 && pickup == 0 && coverage == 0 &&
                !manualPickupPromised && expenses == 0 && fishingMinutes == 0 && catches == 0 &&
                firstCastMinute == 0 && pickupMinutes == 0 && pickupFee == 0 && coveredPickupMinute == 0;
        }

        [Serializable]
        public struct TransactionData
        {
            public int sequence;
            public int day;
            public int minute;
            public TransactionKind kind;
            public string sourceId;
            public int cashChange;
            public int debtChange;
            public long cashIn;
        }

        [Serializable]
        public struct VehicleData
        {
            public string id;
            public bool unlocked;
            public float tankLiters;
            public double odometerMeters;
            public double fuelUsedLiters;
            public double fuelPurchasedLiters;
            public long fuelSpent;

            public bool IsValid => NonnegativeFinite(tankLiters) && NonnegativeFinite(odometerMeters) &&
                NonnegativeFinite(fuelUsedLiters) && NonnegativeFinite(fuelPurchasedLiters) && fuelSpent >= 0;

            private static bool NonnegativeFinite(double value) => value >= 0 && !double.IsInfinity(value);
        }

        [Serializable]
        public struct Entry
        {
            public string id;
            public int value;

            public Entry(string id, int value)
            {
                this.id = id;
                this.value = value;
            }
        }

        [Serializable]
        public sealed class RecapData
        {
            public int day;
            public PickupProvider pickup;
            public int expenses;
            public int fishingMinutes;
            public int catches;
            public int firstCastMinute;
            public int pickupMinutes;
            public int pickupFee;
            public long income;
            public long debtChange;
            public int ojolFares;

            public RecapData(DayRecap recap)
            {
                day = recap.DayNumber;
                pickup = recap.Pickup;
                expenses = recap.Expenses;
                fishingMinutes = recap.FishingMinutes;
                catches = recap.Catches;
                firstCastMinute = recap.FirstCastMinute ?? -1;
                pickupMinutes = recap.PickupMinutes;
                pickupFee = recap.PickupFee;
                income = recap.Income;
                debtChange = recap.DebtChange;
                ojolFares = recap.OjolFares;
            }

            public bool IsValid => day > 0 && day < int.MaxValue && Enum.IsDefined(typeof(PickupProvider), pickup) &&
                expenses >= 0 && fishingMinutes >= 0 && fishingMinutes <= 24 * 60 && catches >= 0 &&
                firstCastMinute >= -1 && firstCastMinute < 24 * 60 && pickupMinutes >= 0 &&
                pickupMinutes <= 24 * 60 && pickupFee >= 0 && pickupFee <= expenses && income >= 0 && ojolFares >= 0;

            public DayRecap ToRecap() => new DayRecap(day, pickup, expenses, fishingMinutes, catches,
                firstCastMinute < 0 ? null : firstCastMinute, pickupMinutes, pickupFee, income, debtChange, ojolFares);
        }

        public static CheckpointData Read(string json)
        {
            var data = new CheckpointData { cash = -1 };
            JsonUtility.FromJsonOverwrite(json, data);
            if (data.version == 1)
            {
                data.vehicles = Array.Empty<VehicleData>();
                data.version = 2;
            }
            if (data.version == 2)
            {
                data.npcFlags = Array.Empty<string>();
                data.version = 3;
            }
            if (data.version == 3)
            {
                data.billPaid = false;
                data.loanOutstanding = 0;
                data.loanDueDay = 0;
                data.version = 4;
            }
            if (data.version == 4)
            {
                data.loanOfferId = null;
                data.version = 5;
            }
            if (data.version == 5)
            {
                data.difficultyId = null;
                data.inheritedHistory = false;
                data.version = 6;
            }
            if (data.version == 6)
            {
                data.risk = Array.Empty<RiskGameState>();
                data.version = 7;
            }
            if (data.version == 7)
            {
                data.paidBills = data.billPaid ? 1 : 0;
                data.activeDay = null;
                data.transactions = Array.Empty<TransactionData>();
                data.version = 8;
            }
            if (data.version == 8 || data.version == 9)
            {
                data.version = CurrentVersion;
            }
            // JsonUtility writes a default inline object for a null active day.
            if (data.activeDay?.IsEmpty == true) data.activeDay = null;
            return data;
        }
    }
}
