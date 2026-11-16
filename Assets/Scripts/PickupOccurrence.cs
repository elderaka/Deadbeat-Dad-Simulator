using System;

namespace BapakSimulator
{
    internal enum PickupStatus { Pending, Completed, Missed }
    internal enum PickupCoverage { None, Family, Transport }

    internal sealed class PickupOccurrence
    {
        internal PickupStatus Status { get; private set; }
        internal PickupCoverage Coverage { get; private set; }
        internal bool CanArrange => Status == PickupStatus.Pending && Coverage == PickupCoverage.None;

        internal void Reset(PickupCoverage coverage) => Restore(PickupStatus.Pending, coverage);
        internal void Confirm(PickupCoverage coverage) => Coverage = coverage;
        internal void Complete() => Status = PickupStatus.Completed;
        internal void Miss() => Status = PickupStatus.Missed;

        internal bool TryFulfill(Func<bool> fulfill)
        {
            if (Status != PickupStatus.Pending || Coverage == PickupCoverage.None || !fulfill()) return false;
            Complete();
            return true;
        }

        internal void Restore(PickupStatus status, PickupCoverage coverage)
        {
            Status = status;
            Coverage = coverage;
        }
    }
}
