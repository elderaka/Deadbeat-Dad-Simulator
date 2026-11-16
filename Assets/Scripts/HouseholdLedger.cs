using System;
using System.Collections.Generic;

namespace BapakSimulator
{
    internal sealed class HouseholdLedger
    {
        private readonly List<CheckpointData.TransactionData> entries = new();
        internal CheckpointData.TransactionData? Last => entries.Count == 0 ? null : entries[entries.Count - 1];

        internal void Add(CheckpointData.TransactionData entry)
        {
            entry.sequence = entries.Count + 1;
            entries.Add(entry);
        }

        internal CheckpointData.TransactionData[] Capture() => entries.ToArray();

        internal void Restore(CheckpointData.TransactionData[] snapshot)
        {
            entries.Clear();
            entries.AddRange(snapshot);
        }

        internal static bool IsValid(CheckpointData.TransactionData[] snapshot, int savedDay)
        {
            int previousDay = 0;
            for (int i = 0; i < snapshot.Length; i++)
            {
                var entry = snapshot[i];
                if (entry.sequence != i + 1 || entry.day < 1 || entry.day < previousDay || entry.day > savedDay ||
                    entry.minute < 0 || entry.minute > 24 * 60 || entry.cashIn < 0 ||
                    !Enum.IsDefined(typeof(TransactionKind), entry.kind)) return false;
                previousDay = entry.day;
            }
            return true;
        }

        internal int LastDay(TransactionKind kind, string sourceId)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var entry = entries[i];
                if (entry.kind == kind && entry.sourceId == sourceId) return entry.day;
            }
            return 0;
        }

        internal void GetDayTotals(int day, out long income, out long debtChange, out int ojolFares)
        {
            income = debtChange = 0;
            ojolFares = 0;
            for (int i = entries.Count - 1; i >= 0 && entries[i].day == day; i--)
            {
                var entry = entries[i];
                if (entry.kind != TransactionKind.Borrow) income += entry.cashIn;
                debtChange += entry.debtChange;
                if (entry.kind == TransactionKind.Fare) ojolFares++;
            }
        }
    }
}
