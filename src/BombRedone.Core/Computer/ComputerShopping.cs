using BombRedone.Core.Economy;

namespace BombRedone.Core.Computer;

/// <summary>
/// A computer player in the shop (docs/analyse/computer.md section 7): it uses the same shop as a human, without keys and
/// without Random. Each pass of the shop loop it picks one tile by its decision (intelligence +0Eh) and selects one more
/// bundle there ("+"); when it finds none, it presses Done.
/// </summary>
/// <remarks>
/// [ORIGINAL] O3:1608–1A43 (BOMB.OVR 0x0A094 ff.), probe computer.py einkauf. Money is score − spent − selected
/// (<see cref="Shop.Unallocated"/>), prices are LongInt:
/// <list type="bullet">
/// <item>1: tiles from the last to the first, the first one in tile order wins: a weapon 1..4 (set O3:0DBF) whose stock
/// plus amount · selected bundles is below 20 and whose price the money covers.</item>
/// <item>2: tiles from the first to the last, the last one wins: a weapon 1..4 the money covers; 3 the same with weapons
/// 1..5 (set O3:0DDF, the laser); 4 from the last to the first: a defense (set O3:0DFF) the money covers.</item>
/// <item>2, 3, 4 then take tile 1 whenever stock of weapon 1 plus its amount · the bundles selected on tile 1 is below 20,
/// without looking at the money.</item>
/// </list>
/// </remarks>
public static class ComputerShopping
{
    /// <summary>The weapons strategy 1 and 2 buy (O3:0DBF).</summary>
    public static readonly IReadOnlySet<int> Weapons1To4 = new HashSet<int> { 1, 2, 3, 4 };

    /// <summary>The weapons strategy 3 buys (O3:0DDF), with the laser.</summary>
    public static readonly IReadOnlySet<int> Weapons1To5 = new HashSet<int> { 1, 2, 3, 4, 5 };

    /// <summary>
    /// Plays the visit of a computer with decision <paramref name="decision"/> (1..4) to its end (Done).
    /// </summary>
    /// <returns>Bundles bought.</returns>
    /// <exception cref="InvalidOperationException">
    /// [APPROX] The original never leaves the shop when the chosen tile cannot take another bundle (9 selected, or tile 1
    /// without money): the same tile is chosen again in every pass of O3:11FE (probe: "hang", docs/analyse/computer.md
    /// section 7). How the remake should end such a visit is open (decision of the user).
    /// </exception>
    public static int Visit(Shop shop, int decision)
    {
        ArgumentNullException.ThrowIfNull(shop);
        while (true)
        {
            var pick = Choose(shop, decision);
            if (pick is null)
                return shop.Done();
            if (!shop.Select(pick))
            {
                throw new InvalidOperationException(
                    $"[APPROX] The original loops forever in the shop (O3:11FE): decision {decision} chooses "
                    + $"{pick.Item.Name} again, which takes no more bundles (selected {pick.Quantity}).");
            }
        }
    }

    /// <summary>The tile a computer with <paramref name="decision"/> selects next, null for Done.</summary>
    public static ShopOffer? Choose(Shop shop, int decision)
    {
        ArgumentNullException.ThrowIfNull(shop);
        var offers = shop.Offers;
        var money = shop.Unallocated;
        ShopOffer? pick = null;
        switch (decision)
        {
            case 1:
                for (var k = offers.Count - 1; k >= 0; k--)
                {
                    var o = offers[k];
                    if (IsWeapon(o, Weapons1To4) && Units(shop, o) < 20 && money >= o.Item.Price)
                        pick = o;
                }

                return pick;
            case 2:
            case 3:
                foreach (var o in offers)
                {
                    if (IsWeapon(o, decision == 2 ? Weapons1To4 : Weapons1To5) && money >= o.Item.Price)
                        pick = o;
                }

                return FirstTile(shop) ?? pick;
            case 4:
                for (var k = offers.Count - 1; k >= 0; k--)
                {
                    var o = offers[k];
                    if (o.Item.Kind == ItemKind.Defense && money >= o.Item.Price)
                        pick = o;
                }

                return FirstTile(shop) ?? pick;
            default:
                return null;
        }
    }

    private static bool IsWeapon(ShopOffer o, IReadOnlySet<int> set) =>
        o.Item.Kind == ItemKind.Weapon && set.Contains(o.Item.Index);

    /// <summary>Stock plus amount · selected bundles (LongInt; O3:1666–16BD).</summary>
    private static long Units(Shop shop, ShopOffer o) =>
        (long)shop.Account.Stock(o.Item) + (long)o.Item.Amount * o.Quantity;

    /// <summary>
    /// [ORIGINAL] O3:17E0–181C: tile 1 when stock of weapon 1 + amount of weapon 1 (DS:2CC6) · bundles on tile 1
    /// (DS:3C34) is below 20. Tile 1 is always weapon 1 in practice (the cheapest item; a visit needs its price).
    /// </summary>
    private static ShopOffer? FirstTile(Shop shop)
    {
        if (shop.Offers.Count == 0)
            return null;
        var catalogAmount = shop.Catalog.Get(ItemKind.Weapon, 1).Amount;
        var units = (long)shop.Account.Stock(ItemKind.Weapon, 1) + (long)catalogAmount * shop.Offers[0].Quantity;
        return units < 20 ? shop.Offers[0] : null;
    }
}
