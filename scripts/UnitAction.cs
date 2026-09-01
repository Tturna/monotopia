using System;

public record class UnitAction(
    string ActionName,
    Action ActionCallback,
    bool IsSingleUse = false,
    bool isDisabled = false)
{
}
