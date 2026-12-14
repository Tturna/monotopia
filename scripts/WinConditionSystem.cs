using System.Collections.Generic;
using Godot;

public partial class WinConditionSystem : Node
{
    const int InfluenceVictoryRequiredHqControlTurns = 3;

    private class PeerControlData
    {
        public long VictimPeer;
        public int ControlTurnsElapsed;

        public PeerControlData(long victimPeer, int controlTurnsElapsed)
        {
            VictimPeer = victimPeer;
            ControlTurnsElapsed = controlTurnsElapsed;
        }
    }

    private static Dictionary<long, HashSet<PeerControlData>> peersInfluencingPeersMap = new();
    private UIController uiController;

    public override void _Ready()
    {
        uiController = GodotUtilities.FindNodeOfType<UIController>(GetTree().Root);
    }

    private void OnTurnStarted(int turn)
    {
        DebugUtility.Print("Updating influence victory state");

        foreach (var (controllerPeer, controlledPeersData) in peersInfluencingPeersMap)
        {
            DebugUtility.Print($"Peer {controllerPeer} has control over other peers. Updating state...");

            foreach (var controlData in controlledPeersData)
            {
                var oldControlTurns = controlData.ControlTurnsElapsed;

                DebugUtility.Print($"Peer {controllerPeer} has control over {controlData.VictimPeer} with {oldControlTurns} of control. Updating to {oldControlTurns + 1}...");

                if (oldControlTurns + 1 == InfluenceVictoryRequiredHqControlTurns)
                {
                    DebugUtility.Print($"Peer {controllerPeer} eliminated peer {controlData.VictimPeer} with influence!");

                    if (Multiplayer.GetUniqueId() == controlData.VictimPeer)
                    {
                        uiController.ShowGameEndedOverlay(didPlayerWin: false);
                    }

                    continue;
                }

                controlData.ControlTurnsElapsed++;
                DebugUtility.Print($"New data has {controlData.ControlTurnsElapsed} control turns");
            }
        }
    }

    public void Initialize(TurnSystem turnSystem)
    {
        turnSystem.TurnStarted += OnTurnStarted;
    }

    /// <summary>
    /// Set a peer to have control over another peer. If the controller peer stays in
    /// control for long enough, they will eliminate the victim peer. This function
    /// is idempotent.
    /// </summary>
    public static void SetPeerControlOverPeer(long controllerPeer, long victimPeer)
    {
        if (!peersInfluencingPeersMap.ContainsKey(controllerPeer))
        {
            var controlData = new PeerControlData(victimPeer, controlTurnsElapsed: 0);
            peersInfluencingPeersMap.Add(controllerPeer, [controlData]);
            return;
        }

        var controlledPeersData = peersInfluencingPeersMap[controllerPeer];

        foreach (var peerControlData in controlledPeersData)
        {
            if (peerControlData.VictimPeer == victimPeer) return;
        }

        var newControlData = new PeerControlData(victimPeer, controlTurnsElapsed: 0);
        peersInfluencingPeersMap[controllerPeer].Add(newControlData);
    }

    /// <summary>
    /// If a peer had control over the target peer, relinquish that control and give it
    /// back to the target victim. This stops the control-based elimination process if it was
    /// active before.
    /// </summary>
    public static void RegainSelfControlForPeer(long peer)
    {
        foreach (var (controllerPeer, victimPeerControlDataSet) in peersInfluencingPeersMap)
        {
            foreach (var peerControlData in victimPeerControlDataSet)
            {
                if (peerControlData.VictimPeer == peer)
                {
                    victimPeerControlDataSet.Remove(peerControlData);

                    // Assume only one peer can control another at a time
                    break;
                }
            }
        }
    }
}
