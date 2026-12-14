using System;
using System.Collections.Generic;
using Godot;

public partial class FounderUnit : BaseUnit
{
    public const int MoraleBoostPerTurn = 5;

    public static Texture2D Sprite => (Texture2D)GD.Load("res://sprites/unit_founder_3.png");

    private InfluenceSystem influenceSystem;

    public FounderUnit(EmpireController unitOwner) : base(unitOwner)
    {
        MovementRange = 2;
    }

    public override Texture2D GetSprite() => Sprite;
    public override string GetUnitName() => "Founder";

    public override void _Ready()
    {
        influenceSystem = GodotUtilities.FindNodeOfType<InfluenceSystem>(GetTree().Root);
        base._Ready();

        if (Multiplayer.IsServer())
        {
            TurnSystem.TurnStarted += OnTurnStartApplyMoraleAura;
        }
    }

    public override void _ExitTree()
    {
        TurnSystem.TurnStarted -= OnTurnStartApplyMoraleAura;
        base._ExitTree();
    }

    [Rpc(mode: MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void RequestSpawnHQ()
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestSpawnHQ);
            return;
        }

        var requesterPeerId = Multiplayer.GetRemoteSenderId();

        // The server doesn't send an RPC so remote sender ID doesn't match its peer ID.
        if (requesterPeerId == 0)
        {
            requesterPeerId = 1;
        }

        if (requesterPeerId != OwnerEmpire.GetOwnerPeerId())
        {
            throw new InvalidOperationException("Requested HQ spawn from an unowned unit.");
        }

        var hqUid = Guid.NewGuid().ToString();
        OwnerEmpire.AddHqToEmpire(TilePosition, hqUid);

        influenceSystem.ChangePeerAreaOfInfluence(
            OwnerEmpire.GetOwnerPeerId(),
            TilePosition,
            signedInfluenceAmount: 4,
            radius: 2);
        OwnerEmpire.RecalculateCustomersAndIncome();
        Rpc(MethodName.SyncSpawnHQ, hqUid);
    }

    [Rpc()]
    private void SyncSpawnHQ(string hqUid)
    {
        OwnerEmpire.AddHqToEmpire(TilePosition, hqUid);
        OwnerEmpire.RecalculateCustomersAndIncome();
    }

    public override UnitAction[] GetUnitActions()
    {
        List<UnitAction> actionList = new();

        if (!OwnerEmpire.IsHqCreated)
        {
            actionList.Add(new (ActionName: "Found HQ", ActionCallback: RequestSpawnHQ, IsSingleUse: true));
        }

        return actionList.ToArray();
    }

    private void OnTurnStartApplyMoraleAura(int turn)
    {
        if (!Multiplayer.IsServer()) return;

        var affectedPositions = new List<Vector2I> { TilePosition };
        affectedPositions.AddRange(TileGrid.GetTileNeighbors(TilePosition));

        foreach (var position in affectedPositions)
        {
            if (!EntitySelector.TryGetTile(position, out var tile)) continue;
            if (tile is not BuildingTileController building) continue;
            if (building.OwnerEmpire != OwnerEmpire) continue;
            if (!building.CanReceiveEmployeeMoraleChanges()) continue;
            if (building.EmployeeMorale >= BuildingTileController.BaseEmployeeMorale) continue;

            building.RequestChangeEmployeeMorale(MoraleBoostPerTurn);
        }
    }
}
