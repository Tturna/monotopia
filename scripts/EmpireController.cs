using System;
using System.Collections.Generic;
using Godot;

#nullable enable
public partial class EmpireController : Node2D
{
	public string EmpireUid { get; private set; } = null!;
	public bool IsPlayerEmpire { get; private set; }
	public Color EmpirePrimaryColor { get; private set; }
    public const int BuildingUpgradeCost = 5;
    public int ProductGenerationRate { get; private set; }
    public int CustomerCount { get; private set; }
	public int Coins { get; private set; }
	public int TotalCoinIncome { get; private set; }
	public bool IsFrozen { get; private set; }
	public bool IsOwnHqSelected { get; private set; }
	public bool IsOwnFactorySelected { get; private set; }
	public bool IsOwnStoreSelected { get; private set; }
	public bool IsOwnUnitSelected { get; private set; }
	public TileController? SelectedTile { get; private set; }
	public bool HasSelection { get; private set; }
    public bool IsHqCreated { get; private set; }

    private HqController? hq;
	private List<FactoryTileController> factories = new();
	private List<StoreTileController> stores = new();
	
	private long? ownerPeerId = null;
	private BaseUnit? selectedUnit;
	private Dictionary<Vector2I, int>? reachableTileCostMap;
    private InfluenceSystem influenceSystem = null!;

	public delegate void SelectionChangedHandler(EmpireController empire);
    public delegate void ProductGenerationRateUpdatedHandler(int rate);
    public delegate void CustomersUpdatedHandler(int amount);
	public delegate void CoinsUpdatedHandler(int balance, int income);
	public delegate void UnitMovementPathUpdatedHandler(Vector2[] pathTiles);
	public event SelectionChangedHandler? SelectionChanged;
    public event ProductGenerationRateUpdatedHandler? ProductGenerationRateUpdated;
    public event CustomersUpdatedHandler? CustomersUpdated;
	public event CoinsUpdatedHandler? CoinsUpdated;
	public event UnitMovementPathUpdatedHandler? UnitMovementPathUpdated;

    public override void _Ready()
    {
        influenceSystem = GodotUtilities.FindNodeOfType<InfluenceSystem>(GetTree().Root);
    }

	public bool IsActivePlayerEmpire()
	{
		return (IsPlayerEmpire && !IsFrozen);
	}

	public void HandleUnitSelection(BaseUnit unit)
	{
		Deselect();

		if (unit.GetOwnerEmpire().IsPlayerEmpire)
		{
			HandleOwnUnitSelection(unit);
		}
		else
		{
			HandleForeignUnitSelection(unit);
		}
	}

	private void HandleOwnUnitSelection(BaseUnit unit)
	{
		IsOwnUnitSelected = true;
		selectedUnit = unit;
		HasSelection = true;

		if (unit.GetOwnerEmpire().IsPlayerEmpire)
		{
			reachableTileCostMap = unit.GetReachableTilesWithCosts();

			if (reachableTileCostMap.ContainsKey(unit.TilePosition))
			{
				reachableTileCostMap.Remove(unit.TilePosition);
			}
		}

		SelectionChanged?.Invoke(this);
	}

	private void HandleForeignUnitSelection(BaseUnit unit)
	{
		selectedUnit = unit;
		HasSelection = true;
		SelectionChanged?.Invoke(this);
	}

	public void HandleTileSelection(TileController tile)
	{
		if (selectedUnit is not null && selectedUnit.GetOwnerEmpire().IsPlayerEmpire)
		{
			selectedUnit.RequestMoveToTile(tile.TilePosition);
			Deselect();
			return;
		}

		Deselect();

		if (tile == SelectedTile) return;

		IsOwnHqSelected = tile is HqController hqController && hqController.OwnerEmpire == this;
        IsOwnFactorySelected = tile is FactoryTileController factoryController && factoryController.OwnerEmpire == this;
        IsOwnStoreSelected = tile is StoreTileController storeController && storeController.OwnerEmpire == this;
		HasSelection = true;
		SelectedTile = tile;
		SelectionChanged?.Invoke(this);
	}

	public void UpdateSelectedOwnUnitPathLine(Vector2I mouseTilePosition)
	{
		if (selectedUnit is null) return;

		var pathTiles = selectedUnit.GetPathToTargetTile(mouseTilePosition);
		var pathIndicatorOffset = (Vector2)TileGrid.TilePixelSize / 2;

		for (var i = 0; i < pathTiles.Length; i++)
		{
			var tilePos = (Vector2I)pathTiles[i];
			var tileWorldPos = TileGrid.TileToWorldPosition(tilePos);
			pathTiles[i] = tileWorldPos + pathIndicatorOffset;
		}

		UnitMovementPathUpdated?.Invoke(pathTiles);
	}

	public void Deselect()
	{
		if (!HasSelection) return;

		IsOwnHqSelected = false;
        IsOwnFactorySelected = false;
        IsOwnStoreSelected = false;
		IsOwnUnitSelected = false;
		selectedUnit = null;
		SelectedTile = null;
		reachableTileCostMap = null;
		HasSelection = false;
		SelectionChanged?.Invoke(this);
	}

	[Rpc(CallLocal = true)]
	private void SyncSetCoinState(int newCoinBalance, int newCoinIncome)
	{
		Coins = newCoinBalance;
		TotalCoinIncome = newCoinIncome;

		if (IsPlayerEmpire)
		{
			CoinsUpdated?.Invoke(Coins, TotalCoinIncome);
		}
	}

	public void InitializeEmpire(
		long ownerPeerId,
		string empireUid,
		Color empireColor,
		bool isPlayerEmpire = false)
	{
		this.ownerPeerId = ownerPeerId;
		EmpireUid = empireUid;
		EmpirePrimaryColor = empireColor;
		IsPlayerEmpire = isPlayerEmpire;
	}

	public long GetOwnerPeerId()
	{
		if (ownerPeerId is null)
		{
			throw new InvalidOperationException("Owner peer ID is null");
		}

		return (long)ownerPeerId;
	}

	public void AddHqToEmpire(Vector2I tilePosition, string newHqUid)
	{
        if (IsHqCreated)
        {
            throw new InvalidOperationException("HQ already created");
        }

		var hqController = TileGrid.AddHq(tilePosition);
        hq = hqController;
		hqController.InitializeHq(tilePosition, ownerEmpire: this, newHqUid);
		EntitySelector.SetHq(newHqUid, hqController);
        IsHqCreated = true;
        RecalculateProductGenerationRate();
        TotalCoinIncome += hqController.CoinsGenerated;

        if (IsPlayerEmpire)
        {
            CoinsUpdated?.Invoke(Coins, TotalCoinIncome);
        }
	}

    internal void RegisterStore(StoreTileController store)
    {
        if (!stores.Contains(store))
        {
            stores.Add(store);
        }
    }

    internal void UnregisterStore(StoreTileController store)
    {
        stores.Remove(store);
    }

    internal void RegisterFactory(FactoryTileController factory)
    {
        if (!factories.Contains(factory))
        {
            factories.Add(factory);
        }
    }

    internal void UnregisterFactory(FactoryTileController factory)
    {
        factories.Remove(factory);
    }

    public void AddNewStoreToEmpire(Vector2I tilePosition, string newStoreUid)
    {
        var storeController = TileGrid.AddStore(tilePosition);
        storeController.InitializeStore(tilePosition, this, newStoreUid);
        RegisterStore(storeController);
    }

    public bool TryTransferBuilding(TileController target, EmpireController destination)
    {
        if (destination == this)
        {
            return false;
        }

        if (target is StoreTileController store)
        {
            if (store.OwnerEmpire != this)
            {
                return false;
            }
            foreach (var empire in EntitySelector.GetEmpiresDict().Values)
            {
                foreach (var factory in empire.GetAllFactories().ToArray())
                {
                    if (factory.SupplyTargetsAndCounts.TryGetValue(store, out var amount))
                    {
                        factory.WithdrawProducts(store, amount);
                    }
                }
            }
            if (hq?.SupplyTarget == store)
            {
                hq.WithdrawProducts();
            }
            UnregisterStore(store);
            store.ResetForOwnershipTransfer();
            destination.RegisterStore(store);
            store.SetOwnerEmpire(destination);
        }
        else if (target is FactoryTileController factory)
        {
            if (factory.OwnerEmpire != this)
            {
                return false;
            }
            factory.ResetForOwnershipTransfer();
            UnregisterFactory(factory);
            destination.RegisterFactory(factory);
            factory.SetOwnerEmpire(destination);
        }
        else
        {
            return false;
        }

        RecalculateProductGenerationRate();
        destination.RecalculateProductGenerationRate();
        RecalculateCustomersAndIncome();
        destination.RecalculateCustomersAndIncome();
        return true;
    }

    public void AddNewFactoryToEmpire(Vector2I tilePosition, string newFactoryUid)
    {
        var factoryController = TileGrid.AddFactory(tilePosition);
        factoryController.InitializeFactory(tilePosition, this, newFactoryUid);
        RegisterFactory(factoryController);
        RecalculateProductGenerationRate();
    }

    public void RecalculateProductGenerationRate()
    {
        var totalRate = hq?.BaseProductsGenerated ?? 0;
        foreach (var factory in factories)
        {
            totalRate += factory.ProductGenerationRate;
        }

        ProductGenerationRate = totalRate;
        if (IsPlayerEmpire)
        {
            ProductGenerationRateUpdated?.Invoke(ProductGenerationRate);
        }
    }

    public bool TryUpgradeBuilding(TileController target)
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to upgrade building from client");
        }

        if (target is not StoreTileController && target is not FactoryTileController)
        {
            throw new InvalidOperationException("Rejected building upgrade: target is not a store or factory.");
        }

        if ((target is StoreTileController store && store.OwnerEmpire != this) ||
            (target is FactoryTileController factory && factory.OwnerEmpire != this))
        {
            throw new InvalidOperationException("Rejected building upgrade: building is not owned by the requesting empire.");
        }

        if (Coins < BuildingUpgradeCost)
        {
            throw new InvalidOperationException("Rejected building upgrade: insufficient coins.");
        }

        var upgraded = target switch
        {
            StoreTileController storeTarget => storeTarget.TryUpgrade(),
            FactoryTileController factoryTarget => factoryTarget.TryUpgrade(),
            _ => false
        };
        if (!upgraded)
        {
            throw new InvalidOperationException("Rejected building upgrade: building is already upgraded.");
        }

        if (target is FactoryTileController)
        {
            RecalculateProductGenerationRate();
        }

        RequestSetCoinState(Coins - BuildingUpgradeCost, TotalCoinIncome);
        return true;
    }

    public void SellBuilding(TileController target, bool refund)
    {
        if (Multiplayer.GetRemoteSenderId() == 0 && !Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to sell building without RPC");
        }

        if (target is HqController || (target is not StoreTileController && target is not FactoryTileController))
        {
            throw new InvalidOperationException("Only stores and factories can be sold.");
        }

        if (target is StoreTileController store && store.OwnerEmpire != this || target is FactoryTileController targetFactory && targetFactory.OwnerEmpire != this)
        {
            throw new InvalidOperationException("Building is not owned by this empire.");
        }

        if (!EntitySelector.TryGetTile(target.TilePosition, out var current) || current != target)
        {
            throw new InvalidOperationException("Building is not the current tile at its position.");
        }

        if (target is StoreTileController soldStore)
        {
            if (hq?.SupplyTarget == soldStore)
            {
                hq.WithdrawProducts();
            }

            foreach (var factory in factories.ToArray())
            {
                if (factory.SupplyTargetsAndCounts.ContainsKey(soldStore))
                {
                    factory.WithdrawProducts(soldStore, factory.SupplyTargetsAndCounts[soldStore]);
                }
            }

            soldStore.ClearSupplies();
            stores.Remove(soldStore);

            if (refund)
            {
                RequestSetCoinState(Coins + StoreTileController.BaseCoinRefundOnSale, TotalCoinIncome);
            }
        }
        else
        {
            var soldFactory = (FactoryTileController)target;

            soldFactory.WithdrawAllProducts();
            factories.Remove(soldFactory);
            RecalculateProductGenerationRate();

            if (refund)
            {
                RequestSetCoinState(Coins + FactoryTileController.BaseCoinRefundOnSale, TotalCoinIncome);
            }
        }

        if (SelectedTile == target)
        {
            Deselect();
        }

        RecalculateCustomersAndIncome();
        TileGrid.RestoreOpenRealEstateTile(target.TilePosition);
    }

	public void RequestUpdateCoins(int change)
	{
		RequestSetCoinState(Coins + change, TotalCoinIncome);
	}

	[Rpc(mode: MultiplayerApi.RpcMode.AnyPeer)]
	public void RequestSetCoinState(int newCoinBalance, int newCoinIncome)
	{
		if (!Multiplayer.IsServer())
		{
			RpcId(1, MethodName.RequestSetCoinState, newCoinBalance, newCoinIncome);
			return;
		}

		// Coin data should only be updated for each player's own empire
		Coins = newCoinBalance;
		TotalCoinIncome = newCoinIncome;
		RpcId(GetOwnerPeerId(), MethodName.SyncSetCoinState, newCoinBalance, newCoinIncome);
	}

	public bool TryGetSelectedHq(out HqController? hqController)
	{
		hqController = null;

		if (SelectedTile is not null && SelectedTile is HqController selectedHqController)
		{
			hqController = selectedHqController;
			return true;
		}

		return false;
	}

    public bool TryGetSelectedFactory(out FactoryTileController? factoryController)
    {
        factoryController = null;

        if (SelectedTile is not null && SelectedTile is FactoryTileController selectedFactoryController)
        {
            factoryController = selectedFactoryController;
            return true;
        }

        return false;
    }

    public bool TryGetSelectedStore(out StoreTileController? storeController)
    {
        storeController = null;

        if (SelectedTile is not null && SelectedTile is StoreTileController selectedStoreController)
        {
            storeController = selectedStoreController;
            return true;
        }

        return false;
    }

	public bool TryGetSelectedUnit(out BaseUnit? unit)
	{
		unit = null;

		if (selectedUnit is not null)
		{
			unit = selectedUnit;
			return true;
		}

		return false;
	}

	public bool TryGetReachableTileCostMap(out Dictionary<Vector2I, int> costMap)
	{
		if (IsOwnUnitSelected && reachableTileCostMap is not null && reachableTileCostMap.Count > 0)
		{
			costMap = reachableTileCostMap;
			return true;
		}

		costMap = new();
		return false;
	}

    public void RecalculateCustomersAndIncome()
    {
        foreach (var store in stores)
        {
            store.ResetAvailableServiceCapacity();
        }

        var topInfluenceTiles = influenceSystem.GetPeerTopInfluenceTiles(GetOwnerPeerId());
        var totalServedCustomers = 0;

        foreach (var tilePosition in topInfluenceTiles)
        {
            if (!EntitySelector.TryGetTile(tilePosition, out var tileController))
            {
                throw new InvalidOperationException($"No tile at given position {tilePosition}");
            }

            if (tileController is not ResidentialTileController residentialController) continue;

            var clientsToServe = residentialController.Residents;

            while (clientsToServe > 0)
            {
                StoreTileController? closestAvailableStore = null;
                var closestStoreDistance = float.MaxValue;

                foreach (var store in stores)
                {
                    if (closestAvailableStore is null && store.AvailableServiceCapacity > 0)
                    {
                        closestAvailableStore = store;
                        continue;
                    }

                    var storeDistance = tilePosition.DistanceTo(store.TilePosition);

                    if (storeDistance < closestStoreDistance && store.AvailableServiceCapacity > 0)
                    {
                        closestAvailableStore = store;
                        closestStoreDistance = storeDistance;
                    }
                }

                if (closestAvailableStore is null) break;

                var servedCustomers = closestAvailableStore.ServeCustomers(clientsToServe);

                if (servedCustomers <= 0)
                {
                    throw new InvalidOperationException($"Selected store at {closestAvailableStore.TilePosition} could not serve any customers despite having available service capacity.");
                }

                clientsToServe -= servedCustomers;
                totalServedCustomers += servedCustomers;
            }
        }

        CustomerCount = totalServedCustomers;
        var customerIncome = CustomerCount;
        var totalIncome = customerIncome;

        // factor in other than customer income
        if (TryGetHq(out var empireHq) && empireHq is not null)
        {
            totalIncome += empireHq.CoinsGenerated;
        }

        TotalCoinIncome = totalIncome;

        if (IsPlayerEmpire)
        {
            CustomersUpdated?.Invoke(CustomerCount);
            CoinsUpdated?.Invoke(Coins, TotalCoinIncome);
        }
    }

	public static void FreezeAllEmpires(Node rootNode)
	{
		var empiresDict = EntitySelector.GetEmpiresDict();
		var empires = empiresDict.Values;

		foreach (EmpireController empire in empires)
		{
			empire.IsFrozen = true;
		}
	}

    public static EmpireController GetPeerEmpire(long peerId)
    {
        var empiresDict = EntitySelector.GetEmpiresDict();

        foreach (var empire in empiresDict.Values)
        {
            if (empire.GetOwnerPeerId() == peerId)
            {
                return empire;
            }
        }

        throw new InvalidOperationException("No empire found for given peer ID");
    }

    public bool TryGetHq(out HqController? empireHq)
    {
        empireHq = null;
        if (hq is null) return false;
        empireHq = hq;
        return true;
    }

    public List<StoreTileController> GetAllStores()
    {
        return stores;
    }

    public List<FactoryTileController> GetAllFactories()
    {
        return factories;
    }
}
