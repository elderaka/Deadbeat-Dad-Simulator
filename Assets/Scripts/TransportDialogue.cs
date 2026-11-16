using UnityEngine;

namespace BapakSimulator
{
    public sealed class TransportDialogue : MonoBehaviour
    {
        [SerializeField] private NeighborhoodDialogue dialogue;
        [SerializeField] private PickupDay household;
        [SerializeField] private string node;

        public void Talk()
        {
            if (!isActiveAndEnabled || dialogue == null || household == null || !household.IsConfigured) return;
            int dayNumber = household.DayNumber;
            dialogue.TryStart(node, variables =>
            {
                variables.SetValue("$transport_fee", household.TransportFee.ToString("N0"));
                variables.SetValue("$transport_today", household.HasPaidPickupToday);
                variables.SetValue("$transport_can_change_tomorrow", household.CanChangeTomorrowTransport);
                variables.SetValue("$transport_tomorrow_paused", household.TransportPausedTomorrow);
                variables.SetValue("$pickup_open", household.CanPromiseManualPickup);
            }, action => household.DayNumber == dayNumber && (action switch
            {
                "arrange_transport" => household.TryArrangeTransport(),
                "pause_transport_tomorrow" => household.TrySetTomorrowTransportPaused(true),
                "resume_transport_tomorrow" => household.TrySetTomorrowTransportPaused(false),
                _ => false
            }));
        }
    }
}
