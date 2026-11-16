namespace BapakSimulator
{
    public enum PickupProvider { Missed, Bapak, Ibu, PaidTransport }

    public readonly struct DayRecap
    {
        public int DayNumber { get; }
        public PickupProvider Pickup { get; }
        public int Expenses { get; }
        public int FishingMinutes { get; }
        public int Catches { get; }
        public int? FirstCastMinute { get; }
        public int PickupMinutes { get; }
        public int PickupFee { get; }
        public long Income { get; }
        public long DebtChange { get; }
        public int OjolFares { get; }

        public DayRecap(int dayNumber, PickupProvider pickup, int expenses, int fishingMinutes,
            int catches, int? firstCastMinute, int pickupMinutes = 0, int pickupFee = 0,
            long income = 0, long debtChange = 0, int ojolFares = 0)
        {
            DayNumber = dayNumber;
            Pickup = pickup;
            Expenses = expenses;
            FishingMinutes = fishingMinutes;
            Catches = catches;
            FirstCastMinute = firstCastMinute;
            PickupMinutes = pickupMinutes;
            PickupFee = pickupFee;
            Income = income;
            DebtChange = debtChange;
            OjolFares = ojolFares;
        }
    }
}
