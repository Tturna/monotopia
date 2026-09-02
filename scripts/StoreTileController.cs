using System;
using Godot;

public partial class StoreTileController : TileController
{
    public string StoreUid { get; private set; }
    public EmpireController OwnerEmpire { get; private set; } = null!;
    public int AvailableServiceCapacity { get; private set; }
    public int MaxSupplyCapacity { get; private set; }
    public int SuppliesCount { get; private set; }
    public bool IsUpgraded { get; private set; }

    public const int BaseMaxSupplyCapacity = 2;
    public const int BaseCoinRefundOnSale = 3;
    public const int BaseEmployeeMorale = 100;
    public const int TakeoverMoraleThreshold = 25;
    public int EmployeeMorale { get; private set; } = BaseEmployeeMorale;

    public void InitializeStore(Vector2I tilePosition, EmpireController ownerEmpire, string storeUid)
    {
        OwnerEmpire = ownerEmpire;
        TilePosition = tilePosition;
        StoreUid = storeUid;
        MaxSupplyCapacity = BaseMaxSupplyCapacity;
        IsUpgraded = false;
        EmployeeMorale = BaseEmployeeMorale;
    }

    public int ApplyEmployeeMoraleChange(int amount)
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to change store morale from client");
        }

        EmployeeMorale = Math.Clamp(EmployeeMorale + amount, 0, 100);
        return EmployeeMorale;
    }

    public void SetEmployeeMoraleSync(int value)
    {
        EmployeeMorale = Math.Clamp(value, 0, 100);
    }

    public bool IsWeakEnoughForTakeover() => EmployeeMorale <= TakeoverMoraleThreshold;

    internal void SetOwnerEmpire(EmpireController empire)
    {
        OwnerEmpire = empire;
    }

    internal void ResetForOwnershipTransfer()
    {
        ClearSupplies();
        AvailableServiceCapacity = 0;
    }

    public bool TryUpgrade()
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to upgrade store from client");
        }

        if (IsUpgraded) return false;

        ApplyUpgradeSync();
        return true;
    }

    public void ApplyUpgradeSync()
    {
        IsUpgraded = true;
        MaxSupplyCapacity = BaseMaxSupplyCapacity + 1;
    }

    public void ResetAvailableServiceCapacity()
    {
        AvailableServiceCapacity = SuppliesCount;
    }

    public void ClearSupplies()
    {
        if (SuppliesCount < 0 || AvailableServiceCapacity < 0)
        {
            throw new InvalidOperationException("Store has invalid supply state.");
        }

        SuppliesCount = 0;
        AvailableServiceCapacity = 0;
    }

    public int ServeCustomers(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative");
        }

        var served = Math.Min(amount, Math.Min(AvailableServiceCapacity, SuppliesCount));
        AvailableServiceCapacity -= served;
        return served;
    }

    public void AddSupplies(int amount)
    {
        if (SuppliesCount + amount > MaxSupplyCapacity)
        {
            throw new InvalidOperationException("Tried to add more supplies than store can take");
        }

        SuppliesCount += amount;
    }

    public void RemoveSupplies(int amount)
    {
        if (SuppliesCount - amount < 0)
        {
            throw new InvalidOperationException("Tried to remove more supplies than are in the store");
        }

        SuppliesCount -= amount;
    }
}
