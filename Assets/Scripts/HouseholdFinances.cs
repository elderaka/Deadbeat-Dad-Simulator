using System;
using System.Collections.Generic;
using UnityEngine;

namespace BapakSimulator
{
    [DisallowMultipleComponent, RequireComponent(typeof(PickupDay))]
    public sealed class HouseholdFinances : MonoBehaviour
    {
        [SerializeField] private string billName;
        [SerializeField, Min(1)] private int billAmount;
        [SerializeField, Min(1)] private int billDueDay;
        [SerializeField, Min(0)] private int billRepeatDays;
        [SerializeField] private NpcProfile wageRecipient;
        [SerializeField] private NpcRoutineLocation workplace;
        [SerializeField] private RecurringPayment payday;
        [SerializeField, Min(1)] private int wages;
        [SerializeField, Min(0)] private int agreedContribution;
        [SerializeField] private LoanOffer[] loanOffers = Array.Empty<LoanOffer>();

        private readonly Dictionary<string, LoanOffer> offersById = new();
        private PickupDay household;
        private int shiftEndMinute;
        private int wagePayments;
        private int attemptedWageDay;
        private int personalCash;
        private int paidBills;

        public string BillName => billName;
        public int BillAmount => billAmount;
        public int BillDueDay => RecurringPayment.DayFor(billDueDay, billRepeatDays, paidBills);
        public IReadOnlyList<LoanOffer> LoanOffers => loanOffers;
        public int QuotedDueDay(LoanOffer offer) => (int)Math.Min(int.MaxValue, (long)household.DayNumber + offer.TermDays);
        internal string LoanOfferId { get; private set; }
        public string ActiveLender => LoanOfferId != null && offersById.TryGetValue(LoanOfferId, out var offer)
            ? offer.LenderName : "Pinjol";
        public bool BillPaid => billRepeatDays == 0 && paidBills > 0;
        public int LoanOutstanding { get; private set; }
        public int LoanDueDay { get; private set; }
        public bool BillOverdue => !BillPaid && household.DayNumber > BillDueDay;
        public bool LoanOverdue => LoanOutstanding > 0 && household.DayNumber > LoanDueDay;

        public bool CanPayBill => CanTransact && !BillPaid && paidBills < int.MaxValue &&
            (billRepeatDays == 0 || household.DayNumber >= BillDueDay - 1) && household.AvailableCash >= billAmount;
        public bool CanBorrow(LoanOffer offer) => CanTransact && LoanOutstanding == 0 && offer != null && offer.IsValid &&
            offersById.TryGetValue(offer.PersistentId, out var authoredOffer) && authoredOffer == offer &&
            offer.Principal <= int.MaxValue - household.Cash &&
            (long)household.DayNumber + offer.TermDays <= int.MaxValue;
        public bool CanRepay => CanTransact && LoanOutstanding > 0 && household.AvailableCash >= LoanOutstanding;

        private bool CanTransact => isActiveAndEnabled && household.IsConfigured && household.IsDayRunning;

        private void Awake()
        {
            household = GetComponent<PickupDay>();
            bool valid = !string.IsNullOrWhiteSpace(billName) && billAmount > 0 && billDueDay > 0 && loanOffers.Length > 0;
            foreach (var offer in loanOffers)
                valid &= offer != null && offer.IsValid && offersById.TryAdd(offer.PersistentId, offer);
            if (valid && billRepeatDays >= 0 && ConfigureWages()) return;

            Debug.LogError($"Household Finances on '{name}' needs a valid bill, unique loan offers, and a valid wage recipient, workplace, payday and contribution when wages are enabled.", this);
            enabled = false;
        }

        private bool ConfigureWages()
        {
            if (wageRecipient == null) return wages == 0 && agreedContribution == 0;
            if (!wageRecipient.IsValid || workplace == null || payday == null || !payday.IsValid ||
                wages <= 0 || agreedContribution < 0 || agreedContribution > wages) return false;
            foreach (var entry in wageRecipient.Routine)
                if (entry.location == workplace) shiftEndMinute = Math.Max(shiftEndMinute, entry.endMinute);
            return shiftEndMinute > 0;
        }

        internal int? ScheduledWageMinute
        {
            get
            {
                if (!isActiveAndEnabled || wageRecipient == null || !household.IsDayRunning ||
                    household.DayNumber == attemptedWageDay || wagePayments == int.MaxValue ||
                    household.DayNumber < payday.DayFor(wagePayments)) return null;
                return shiftEndMinute;
            }
        }

        internal void SettleScheduledWages()
        {
            if (ScheduledWageMinute is not int payMinute || household.Minute < payMinute) return;
            attemptedWageDay = household.DayNumber;
            household.TryCommit(TransactionKind.HouseholdContribution, wageRecipient.Identity.PersistentId, () =>
            {
                if (agreedContribution > int.MaxValue - household.Cash ||
                    wages - agreedContribution > int.MaxValue - personalCash) return false;
                personalCash += wages - agreedContribution;
                household.Progression.CreditCash(agreedContribution);
                wagePayments++;
                household.ReportActivity($"{wageRecipient.DisplayName} menerima gaji Rp{wages:N0} • Kontribusi rumah Rp{agreedContribution:N0}.");
                return true;
            });
        }

        public bool TryPayBill() => CanPayBill &&
            household.TryCommit(TransactionKind.BillPayment, null, PayBill);

        private bool PayBill()
        {
            if (!CanPayBill || !household.TrySpendCash(billAmount)) return false;
            paidBills++;
            household.ReportActivity($"{billName} dibayar • Rp{billAmount:N0}.");
            return true;
        }

        public bool TryBorrow(LoanOffer offer) => CanBorrow(offer) &&
            household.TryCommit(TransactionKind.Borrow, offer.PersistentId, () => Borrow(offer));

        private bool Borrow(LoanOffer offer)
        {
            if (!CanBorrow(offer)) return false;
            LoanOfferId = offer.PersistentId;
            LoanOutstanding = offer.Repayment;
            LoanDueDay = QuotedDueDay(offer);
            household.Progression.CreditCash(offer.Principal);
            household.ReportActivity($"Pinjaman masuk • Rp{offer.Principal:N0}.");
            return true;
        }

        public bool TryRepay() => CanRepay &&
            household.TryCommit(TransactionKind.LoanPayment, LoanOfferId, Repay);

        private bool Repay()
        {
            if (!CanRepay || !household.TrySpendCash(LoanOutstanding)) return false;
            LoanOutstanding = 0;
            LoanDueDay = 0;
            LoanOfferId = null;
            household.ReportActivity("Pinjaman lunas.");
            return true;
        }

        internal void SetInheritedLoan(int amount, int dueDay)
        {
            LoanOutstanding = amount;
            LoanDueDay = amount > 0 ? dueDay : 0;
            LoanOfferId = null;
        }

        internal void Restore(CheckpointData data)
        {
            paidBills = data.paidBills;
            wagePayments = data.wagePayments;
            personalCash = data.wageRecipientCash;
            LoanOutstanding = data.loanOutstanding;
            LoanDueDay = data.loanDueDay;
            LoanOfferId = data.loanOfferId;
        }

        internal int PaidBills => paidBills;
        internal int WagePayments => wagePayments;
        internal int WageRecipientCash => personalCash;
    }
}
