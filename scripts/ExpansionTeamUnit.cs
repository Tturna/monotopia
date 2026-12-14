using System;
using Godot;

public partial class ExpansionTeamUnit : BaseUnit, IBuildable
{
    public static BuildController.BuildableItemType ItemType => BuildController.BuildableItemType.ExpansionTeam;
    public static string ItemName => "Expansion Team";
    public static int Cost => 2;
    public static bool IsUnit => true;
    public static Texture2D Sprite => (Texture2D)GD.Load("res://sprites/unit_expansionteam_1.png");

    public override Texture2D GetSprite() => Sprite;
    public override string GetUnitName() => ItemName;

    private InfluenceSystem influenceSystem;

    public ExpansionTeamUnit(EmpireController unitOwner) : base(unitOwner)
    {
        MovementRange = 3;
    }

    public override void _Ready()
    {
        influenceSystem = GodotUtilities.FindNodeOfType<InfluenceSystem>(GetTree().Root);

        base._Ready();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void RequestSpawnStore()
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestSpawnStore);
            return;
        }

        if (!TileGrid.CanBuildOnTile(TilePosition))
        {
            throw new InvalidOperationException("Tried to build store on illegal tile");
        }

        var storeUid = Guid.NewGuid().ToString();
        OwnerEmpire.AddNewStoreToEmpire(TilePosition, storeUid);

        influenceSystem.ChangePeerAreaOfInfluence(
            OwnerEmpire.GetOwnerPeerId(),
            TilePosition,
            StoreTileController.BaseInfluenceAmount,
            StoreTileController.InfluenceRadius);
        OwnerEmpire.RecalculateCustomersAndIncome();
        Rpc(MethodName.SyncSpawnStore, storeUid);
        RequestDeath();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void RequestSpawnFactory()
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestSpawnFactory);
            return;
        }

        if (!TileGrid.CanBuildOnTile(TilePosition))
        {
            throw new InvalidOperationException("Tried to build factory on illegal tile");
        }

        var factoryUid = Guid.NewGuid().ToString();
        OwnerEmpire.AddNewFactoryToEmpire(TilePosition, factoryUid);
        Rpc(MethodName.SyncSpawnFactory, factoryUid);

        RequestDeath();
    }

    [Rpc()]
    private void SyncSpawnStore(string storeUid)
    {
        OwnerEmpire.AddNewStoreToEmpire(TilePosition, storeUid);
        OwnerEmpire.RecalculateCustomersAndIncome();
    }

    [Rpc()]
    private void SyncSpawnFactory(string factoryUid)
    {
        OwnerEmpire.AddNewFactoryToEmpire(TilePosition, factoryUid);
    }

    public override UnitAction[] GetUnitActions()
    {
        var isDisabled = !TileGrid.CanBuildOnTile(TilePosition);

        return [
            new (ActionName: "Build store", ActionCallback: RequestSpawnStore, isDisabled: isDisabled),
            new (ActionName: "Build factory", ActionCallback: RequestSpawnFactory, isDisabled: isDisabled)
        ];
    }
}
