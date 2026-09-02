using System;
using Godot;

#nullable enable
public abstract partial class BuildingTileController : TileController
{
    public const int BaseEmployeeMorale = 100;
    public const int TakeoverMoraleThreshold = 25;

    public EmpireController OwnerEmpire { get; private set; } = null!;
    public int EmployeeMorale { get; private set; } = BaseEmployeeMorale;

    public virtual bool CanReceiveEmployeeMoraleChanges()
    {
        return false;
    }

    public virtual bool IsEligibleForTakeover()
    {
        return false;
    }

    protected void InitializeBuilding(
        Vector2I tilePosition,
        EmpireController ownerEmpire)
    {
        TilePosition = tilePosition;
        OwnerEmpire = ownerEmpire;
        EmployeeMorale = BaseEmployeeMorale;
    }

    internal void SetOwnerEmpire(EmpireController ownerEmpire)
    {
        OwnerEmpire = ownerEmpire;
    }

    [Rpc(mode: MultiplayerApi.RpcMode.AnyPeer)]
    public void RequestChangeEmployeeMorale(int amount)
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestChangeEmployeeMorale, amount);
            return;
        }

        if (!CanReceiveEmployeeMoraleChanges())
        {
            throw new InvalidOperationException("Tried to change morale on a building that does not support morale.");
        }

        EmployeeMorale = Math.Clamp(EmployeeMorale + amount, 0, 100);
        DebugUtility.Print($"Morale for building at {TilePosition} changed to {EmployeeMorale}");
        Rpc(MethodName.SyncEmployeeMorale, EmployeeMorale);
    }

    [Rpc()]
    private void SyncEmployeeMorale(int value)
    {
        EmployeeMorale = Math.Clamp(value, 0, 100);
    }
}
