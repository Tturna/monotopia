using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

#nullable enable
public partial class FactoryTileController : TileController
{
    public string FactoryUid { get; private set; } = null!;
    public EmpireController OwnerEmpire { get; private set; } = null!;
    public bool IsUpgraded { get; private set; }
    public int ProductGenerationRate { get; private set; } = BaseProductGenerationRate;
    public int ProductsSuppliedCount { get; private set; }
    public Dictionary<StoreTileController, int> SupplyTargetsAndCounts { get; private set; } = new();

    public const int BaseProductGenerationRate = 3;
    public const int UpgradedProductGenerationRate = 4;
    public const int BaseCoinRefundOnSale = 2;
    public const int BaseEmployeeMorale = 100;
    public const int TakeoverMoraleThreshold = 25;
    public int EmployeeMorale { get; private set; } = BaseEmployeeMorale;

    public bool TryUpgrade()
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to upgrade factory from client");
        }

        if (IsUpgraded) return false;

        ApplyUpgradeSync();
        return true;
    }

    public void ApplyUpgradeSync()
    {
        IsUpgraded = true;
        ProductGenerationRate = UpgradedProductGenerationRate;
    }

    public void InitializeFactory(Vector2I tilePosition, EmpireController ownerEmpire, string factorfactory)
    {
        TilePosition = tilePosition;
        FactoryUid = factorfactory;
        OwnerEmpire = ownerEmpire;
        IsUpgraded = false;
        ProductGenerationRate = BaseProductGenerationRate;
        EmployeeMorale = BaseEmployeeMorale;
    }

    public int ApplyEmployeeMoraleChange(int amount)
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to change factory morale from client");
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
        WithdrawAllProducts();
    }

    public void ServeProducts(StoreTileController targetStore, int amount)
    {
        if (ProductsSuppliedCount + amount > ProductGenerationRate)
        {
            throw new InvalidOperationException("Tried to serve more products than what is available");
        }

        ProductsSuppliedCount += amount;

        if (SupplyTargetsAndCounts.ContainsKey(targetStore))
        {
            SupplyTargetsAndCounts[targetStore] += amount;
        }
        else
        {
            SupplyTargetsAndCounts.Add(targetStore, amount);
        }

        targetStore.AddSupplies(amount);
    }

    public void WithdrawProducts(StoreTileController targetStore, int amount)
    {
        if (amount <= 0 || ProductsSuppliedCount < amount || !SupplyTargetsAndCounts.TryGetValue(targetStore, out var supplied) || supplied < amount)
        {
            throw new InvalidOperationException("Invalid factory supply withdrawal.");
        }

        if (targetStore.SuppliesCount < amount)
        {
            throw new InvalidOperationException("Tried to withdraw more products than are in the target store");
        }

        ProductsSuppliedCount -= amount;
        targetStore.RemoveSupplies(amount);

        if (supplied == amount)
        {
            SupplyTargetsAndCounts.Remove(targetStore);
        }
        else
        {
            SupplyTargetsAndCounts[targetStore] = supplied - amount;
        }
    }

    public void WithdrawAllProducts()
    {
        foreach (var store in SupplyTargetsAndCounts.Keys.ToArray())
        {
            WithdrawProducts(store, SupplyTargetsAndCounts[store]);
        }

        if (ProductsSuppliedCount != 0 || SupplyTargetsAndCounts.Count != 0)
        {
            throw new InvalidOperationException("Factory retained products after withdrawal.");
        }
    }
}
