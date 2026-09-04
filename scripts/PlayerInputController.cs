using System;
using Godot;

public partial class PlayerInputController : Node2D
{
    private EmpireController playerEmpire;
	private Vector2I? hoveredTile;
    private UIController uiController = null!;

    public override void _Ready()
    {
        uiController = GodotUtilities.FindNodeOfType<UIController>(GetTree().Root);
    }

	public override void _UnhandledInput(InputEvent inputEvent)
	{
        if (playerEmpire is null) return;

		if (inputEvent is InputEventMouseButton mouseButtonEvent && mouseButtonEvent.IsPressed())
		{
            if (mouseButtonEvent.ButtonIndex == MouseButton.Left)
            {
                HandleMouseOneClick();
            }
            else if (mouseButtonEvent.ButtonIndex == MouseButton.Right)
            {
                HandleMouseTwoClick();
            }

			return;
		}

		if (inputEvent is InputEventMouseMotion mouseMotionEvent)
		{
            HandleMouseMove();
			return;
		}

        // Debug
        if (inputEvent is InputEventKey keyEvent && keyEvent.Pressed)
        {
            if (keyEvent.Keycode == Key.Y)
            {
                RequestSpawnStore();
            }
            else if (keyEvent.Keycode == Key.U)
            {
                RequestSpawnFactory();
            }
            else if (keyEvent.Keycode == Key.I)
            {
                RequestUpgradeAtTile(GetMouseTilePosition());
            }
            else if (keyEvent.Keycode == Key.H)
            {
                RequestSellAtTile(GetMouseTilePosition());
            }
            else if (keyEvent.Keycode == Key.R)
            {
                if (!EntitySelector.TryGetTile(GetMouseTilePosition(), out var tileController)) return;
                if (tileController is not BuildingTileController building) return;

                building.RequestChangeEmployeeMorale(-10);
            }
            else if (keyEvent.Keycode == Key.T)
            {
                playerEmpire.RequestBuildingTakeover(GetMouseTilePosition());
            }
        }
	}

#region DEBUG
    [Rpc(mode: MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void RequestSellAtTile(Vector2I tilePosition)
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestSellAtTile, tilePosition);
            return;
        }

        var requesterPeerId = Multiplayer.GetUniqueId();

        if (Multiplayer.GetRemoteSenderId() != 0)
        {
            requesterPeerId = Multiplayer.GetRemoteSenderId();
        }

        if (!EntitySelector.TryGetTile(tilePosition, out var target) ||
            target is not StoreTileController && target is not FactoryTileController)
        {
            return;
        }

        var empire = EmpireController.GetPeerEmpire(requesterPeerId);

        if (target is StoreTileController store && store.OwnerEmpire != empire || 
            target is FactoryTileController targetFactory && targetFactory.OwnerEmpire != empire)
        {
            throw new InvalidOperationException("Rejected building sale: building is not owned by requester.");
        }

        var soldStore = target as StoreTileController;
        long[] affectedPeers = [];

        if (soldStore is not null)
        {
            var influenceSystem = GodotUtilities.FindNodeOfType<InfluenceSystem>(GetTree().Root);
            affectedPeers = influenceSystem.ChangePeerAreaOfInfluence(
                empire.GetOwnerPeerId(),
                soldStore.TilePosition,
                -StoreTileController.BaseInfluenceAmount,
                StoreTileController.InfluenceRadius);

            foreach (var affectedPeer in affectedPeers)
            {
                var peerEmpire = EmpireController.GetPeerEmpire(affectedPeer);
                peerEmpire.RecalculateCustomersAndIncome();
            }
        }

        empire.SellBuilding(target, refund: true);
        Rpc(MethodName.SyncSellBuilding, empire.EmpireUid, tilePosition, affectedPeers);
    }

    [Rpc()]
    private void SyncSellBuilding(string empireUid, Vector2I tilePosition, long[] influenceAffectedPeers)
    {
        if (!EntitySelector.TryGetEmpire(empireUid, out var empire) || empire is null)
        {
            throw new InvalidOperationException("Rejected sale sync: empire not found.");
        }

        if (!EntitySelector.TryGetTile(tilePosition, out var target) || target is null)
        {
            throw new InvalidOperationException("Rejected sale sync: target not found.");
        }

        var soldStore = target as StoreTileController;

        if (soldStore is not null)
        {
            foreach (var peer in influenceAffectedPeers)
            {
                var peerEmpire = EmpireController.GetPeerEmpire(peer);
                peerEmpire.RecalculateCustomersAndIncome();
            }
        }

        empire.SellBuilding(target, refund: false);
    }

    [Rpc(mode: MultiplayerApi.RpcMode.AnyPeer)]
    private void RequestUpgradeAtTile(Vector2I tilePosition)
    {
        var isServer = Multiplayer.IsServer();

        if (!isServer)
        {
            RpcId(1, MethodName.RequestUpgradeAtTile, tilePosition);
            return;
        }

        var requesterPeerId = isServer ? 1 : Multiplayer.GetRemoteSenderId();

        if (requesterPeerId == 0)
        {
            throw new InvalidOperationException("No valid peer ID given when handling building upgrade request");
        }

        HandleUpgradeRequest(requesterPeerId, tilePosition);
    }

    private void HandleUpgradeRequest(long requesterPeerId, Vector2I tilePosition)
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to handle building upgrade request from client");
        }

        if (!EntitySelector.TryGetTile(tilePosition, out var target) || target is null)
        {
            throw new InvalidOperationException($"Rejected building upgrade: no tile at {tilePosition}.");
        }

        var empire = EmpireController.GetPeerEmpire(requesterPeerId);
        if (!empire.TryUpgradeBuilding(target)) return;
        Rpc(MethodName.SyncBuildingUpgrade, tilePosition);
    }

    [Rpc()]
    private void SyncBuildingUpgrade(Vector2I tilePosition)
    {
        if (!EntitySelector.TryGetTile(tilePosition, out var target) || target is null)
        {
            throw new InvalidOperationException($"Rejected upgrade sync: no tile at {tilePosition}.");
        }

        switch (target)
        {
            case StoreTileController store:
                if (store.IsUpgraded) return;
                store.ApplyUpgradeSync();
                break;
            case FactoryTileController factory:
                if (factory.IsUpgraded) return;
                factory.ApplyUpgradeSync();
                factory.OwnerEmpire.RecalculateProductGenerationRate();
                break;
            default:
                throw new InvalidOperationException($"Rejected upgrade sync: tile at {tilePosition} is not a building.");
        }
    }

    [Rpc(mode: MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void RequestSpawnStore()
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestSpawnStore);
            return;
        }

        var mouseTilePosition = GetMouseTilePosition();
        var requesterPeerId = Multiplayer.GetRemoteSenderId();

        if (requesterPeerId == 0)
        {
            requesterPeerId = 1;
        }

        var playerEmpire = EmpireController.GetPeerEmpire(requesterPeerId);
        var storeUid = Guid.NewGuid().ToString();
        playerEmpire.AddNewStoreToEmpire(mouseTilePosition, storeUid);

        var influenceSystem = GodotUtilities.FindNodeOfType<InfluenceSystem>(GetTree().Root);
        influenceSystem.ChangePeerAreaOfInfluence(
            playerEmpire.GetOwnerPeerId(),
            mouseTilePosition,
            StoreTileController.BaseInfluenceAmount,
            StoreTileController.InfluenceRadius);
        playerEmpire.RecalculateCustomersAndIncome();
        Rpc(MethodName.SyncSpawnStore, storeUid, playerEmpire.EmpireUid, mouseTilePosition);
    }

    [Rpc(mode: MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    private void RequestSpawnFactory()
    {
        if (!Multiplayer.IsServer())
        {
            RpcId(1, MethodName.RequestSpawnFactory);
            return;
        }

        var mouseTilePosition = GetMouseTilePosition();
        var playerEmpire = EmpireController.GetPeerEmpire(Multiplayer.GetUniqueId());
        var factoryUid = Guid.NewGuid().ToString();
        playerEmpire.AddNewFactoryToEmpire(mouseTilePosition, factoryUid);
        Rpc(MethodName.SyncSpawnFactory, factoryUid, playerEmpire.EmpireUid, mouseTilePosition);
    }

    [Rpc()]
    private void SyncSpawnStore(string storeUid, string empireUid, Vector2I tilePosition)
    {
        if (!EntitySelector.TryGetEmpire(empireUid, out var empire)) return;
        empire.AddNewStoreToEmpire(tilePosition, storeUid);
        empire.RecalculateCustomersAndIncome();
    }

    [Rpc()]
    private void SyncSpawnFactory(string factoryUid, string empireUid, Vector2I tilePosition)
    {
        if (!EntitySelector.TryGetEmpire(empireUid, out var empire)) return;
        empire.AddNewFactoryToEmpire(tilePosition, factoryUid);
    }
#endregion DEBUG

    private void HandleMouseOneClick()
    {
        if (!playerEmpire.IsActivePlayerEmpire()) return;

        var mouseTilePosition = GetMouseTilePosition();

		if (!TileGrid.IsTileInBounds(mouseTilePosition)) return;

		if (EntitySelector.TryGetUnit(mouseTilePosition, out var unit) && unit is not null)
		{
            playerEmpire.HandleUnitSelection(unit);
            return;
		}

		if (EntitySelector.TryGetTile(mouseTilePosition, out var tileController) && tileController is not null)
		{
            playerEmpire.HandleTileSelection(tileController);
		}
    }

    private void HandleMouseTwoClick()
    {
        if (uiController.IsChoosingSupplyTargets)
        {
            var mouseTilePosition = GetMouseTilePosition();

            if (!TileGrid.IsTileInBounds(mouseTilePosition)) return;

            if (EntitySelector.TryGetTile(mouseTilePosition, out var genericTile) &&
                genericTile is not null &&
                genericTile is StoreTileController storeTile)
            {
                uiController.RemoveSupplyTargetSelection(storeTile);
            }

            return;
        }

        playerEmpire.Deselect();
    }

	private void HandleMouseMove()
	{
        var mouseTilePosition = GetMouseTilePosition();

		if (TileGrid.IsTileInBounds(mouseTilePosition))
		{
			if (playerEmpire.IsOwnUnitSelected && mouseTilePosition != hoveredTile)
			{
                playerEmpire.UpdateSelectedOwnUnitPathLine(mouseTilePosition);
			}

			hoveredTile = mouseTilePosition;
		}
		else
		{
			hoveredTile = null;
		}
	}

    public void SetTargetEmpire(EmpireController empire)
    {
        playerEmpire = empire;
    }

    public Vector2 GetMouseWorldPosition()
    {
		return GetViewport().GetCamera2D().GetGlobalMousePosition();
    }

    public Vector2I GetMouseTilePosition()
    {
		return TileGrid.WorldToTilePosition(GetMouseWorldPosition());
    }
}
