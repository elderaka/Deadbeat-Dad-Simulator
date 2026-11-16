using System;
using UnityEngine;

namespace BapakSimulator
{
    [Serializable]
    internal sealed class RecurringPayment
    {
        [SerializeField, Min(1)] private int firstDay;
        [SerializeField, Min(1)] private int intervalDays;

        internal bool IsValid => firstDay > 0 && intervalDays > 0;
        internal int DayFor(int occurrence) => DayFor(firstDay, intervalDays, occurrence);

        internal static int DayFor(int firstDay, int intervalDays, int occurrence) => (int)Math.Min(int.MaxValue,
            firstDay + (long)intervalDays * occurrence);
    }
}
