using System;
using System.Collections.Generic;
using Godot;

#nullable enable
public partial class InfluenceSystem : Node
{
    // Each tile (Vector2I) has a dictionary of players' peer IDs (long) and
    // their influence (int) over the tile
    private Dictionary<Vector2I, Dictionary<long, int>> tileInfluences = new();
    // Each tile has a peer ID that controls the most influence over it
    private Dictionary<Vector2I, long> topTileInfluencers = new();
    // Each peer has a hash set of tiles they have the most influence over.
    private Dictionary<long, HashSet<Vector2I>> peerTopInfluenceTiles = new();

    private InfluencePolygonBuilder polygonBuilder = null!;

    public override void _Ready()
    {
        polygonBuilder = GodotUtilities.FindNodeOfType<InfluencePolygonBuilder>(GetTree().Root);
    }

    /// <summary>
    /// Change area of influence positively or negatively for a peer and recalculate the new
    /// top tile influencers. If top influencers change, also recompute each peers influence
    /// indicator polygons. Return an array of peers whose control over tiles changed.
    /// </summary>
    public long[] ChangePeerAreaOfInfluence(long peerId, Vector2I centerTilePosition, int signedInfluenceAmount, int radius = 1)
    {
        if (!Multiplayer.IsServer())
        {
            throw new InvalidOperationException("Tried to modify area of influence from a client.");
        }

        if (signedInfluenceAmount == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(signedInfluenceAmount), "Influence amount must not be zero.");
        }

        if (radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Influence radius cannot be negative.");
        }

        var affectedTiles = new List<(Vector2I TilePosition, int Delta)>();

        for (var yOffset = -radius; yOffset <= radius; yOffset++)
        {
            for (var xOffset = -radius; xOffset <= radius; xOffset++)
            {
                var tilePosition = centerTilePosition + new Vector2I(xOffset, yOffset);

                if (!TileGrid.IsTileInBounds(tilePosition)) continue;

                var distanceFromCenter = Math.Max(Math.Abs(xOffset), Math.Abs(yOffset));
                var influenceFalloffMultiplier = 1f / (1f + distanceFromCenter);
                var influenceDelta = (int)(Math.Abs(signedInfluenceAmount) * influenceFalloffMultiplier);

                if (influenceDelta == 0) continue;

                var signedDelta = Math.Sign(signedInfluenceAmount) * influenceDelta;
                affectedTiles.Add((tilePosition, signedDelta));

                if (signedDelta >= 0) continue;

                if (!tileInfluences.TryGetValue(tilePosition, out var playerInfluences) ||
                    !playerInfluences.TryGetValue(peerId, out var currentInfluence) ||
                    currentInfluence < influenceDelta)
                {
                    // Should never happen
                    throw new InvalidOperationException($"Peer {peerId} does not have enough influence to remove from tile {tilePosition}.");
                }
            }
        }

        EnsurePeerTopInfluenceTiles(peerId);
        var peersWhosePolygonsNeedUpdating = new HashSet<long>();

        foreach (var (tilePosition, delta) in affectedTiles)
        {
            if (!tileInfluences.TryGetValue(tilePosition, out var playerInfluencesOnTile))
            {
                playerInfluencesOnTile = new();
                tileInfluences.Add(tilePosition, playerInfluencesOnTile);
            }

            int currentInfluence;

            if (playerInfluencesOnTile.TryGetValue(peerId, out var existingInfluence))
            {
                currentInfluence = existingInfluence;
            }
            else
            {
                currentInfluence = 0;
            }

            var newInfluence = currentInfluence + delta;

            if (newInfluence < 0)
            {
                // Should never happen
                throw new InvalidOperationException($"Peer {peerId} influence became negative on tile {tilePosition}.");
            }

            if (newInfluence == 0)
            {
                playerInfluencesOnTile.Remove(peerId);
            }
            else
            {
                playerInfluencesOnTile[peerId] = newInfluence;
            }

            var newTopInfluencer = RecalculateTopInfluencer(
                tilePosition,
                actingPeerId: peerId,
                wasInfluenceAdded: signedInfluenceAmount > 0,
                out var oldTopInfluencer);

            if (oldTopInfluencer != newTopInfluencer)
            {
                if (oldTopInfluencer > 0 && peerTopInfluenceTiles.TryGetValue(oldTopInfluencer, out var oldTopTiles))
                {
                    oldTopTiles.Remove(tilePosition);
                    peersWhosePolygonsNeedUpdating.Add(oldTopInfluencer);
                }

                if (newTopInfluencer > 0)
                {
                    EnsurePeerTopInfluenceTiles(newTopInfluencer);
                    peerTopInfluenceTiles[newTopInfluencer].Add(tilePosition);
                    peersWhosePolygonsNeedUpdating.Add(newTopInfluencer);
                }
            }

            Rpc(
                MethodName.SyncTileInfluenceForPeer,
                peerId,
                tilePosition,
                newInfluence,
                newTopInfluencer);
        }

        SyncInfluencePolygons(peersWhosePolygonsNeedUpdating);

        var affectedPeers = new long[peersWhosePolygonsNeedUpdating.Count];
        peersWhosePolygonsNeedUpdating.CopyTo(affectedPeers, 0);

        HandleInfluenceWinCondition(affectedPeers);

        return affectedPeers;
    }

    /// <summary>
    /// Recalculate top influencer of given tile after the influence of a peer was changed.
    /// Acting peer should be the ID of the peer whose influence was most recently updated.
    /// </summary>
    private long RecalculateTopInfluencer(
        Vector2I tilePosition,
        long actingPeerId,
        bool wasInfluenceAdded,
        out long oldTopInfluencer)
    {
        if (topTileInfluencers.TryGetValue(tilePosition, out var existingTopInfluencer))
        {
            oldTopInfluencer = existingTopInfluencer;
        }
        else
        {
            oldTopInfluencer = 0;
        }

        if (!tileInfluences.TryGetValue(tilePosition, out var playerInfluences))
        {
            topTileInfluencers[tilePosition] = 0;
            return 0;
        }

        var highestInfluence = 0;
        var peersSharingHighestInfluence = new List<long>();

        foreach (var (peerId, influence) in playerInfluences)
        {
            if (influence > highestInfluence)
            {
                highestInfluence = influence;
                peersSharingHighestInfluence.Clear();
                peersSharingHighestInfluence.Add(peerId);
            }
            else if (influence == highestInfluence && influence > 0)
            {
                peersSharingHighestInfluence.Add(peerId);
            }
        }

        long topInfluencer = 0;

        if (peersSharingHighestInfluence.Count == 1)
        {
            topInfluencer = peersSharingHighestInfluence[0];
        }
        else if (peersSharingHighestInfluence.Count > 0)
        {
            if (wasInfluenceAdded && peersSharingHighestInfluence.Contains(actingPeerId))
            {
                // If the peer whose influence was most recently updated gained influence
                // and is now tied with previous top influencers, randomize final owner.
                var randomPeerIndex = Random.Shared.Next(0, peersSharingHighestInfluence.Count);
                topInfluencer = peersSharingHighestInfluence[randomPeerIndex];
            }
            else if (oldTopInfluencer > 0 && peersSharingHighestInfluence.Contains(oldTopInfluencer))
            {
                // If acting peer influence was reduced and top spot is now tied, keep the old owner.
                // This means players can't lose tiles if their influence is lowered to the level of others.
                // Also keep old owner if acting peer gained influence but didn't reach the level
                // of pre-existing top influencers.
                topInfluencer = oldTopInfluencer;
            }
            else
            {
                // If old owner's influence is reduced and other peers now share top spot,
                // randomize final owner.
                var randomPeerIndex = Random.Shared.Next(0, peersSharingHighestInfluence.Count);
                topInfluencer = peersSharingHighestInfluence[randomPeerIndex];
            }
        }

        topTileInfluencers[tilePosition] = topInfluencer;
        return topInfluencer;
    }

    private void SyncInfluencePolygons(HashSet<long> peersWhosePolygonsNeedUpdating)
    {
        foreach (var peerId in peersWhosePolygonsNeedUpdating)
        {
            if (!peerTopInfluenceTiles.TryGetValue(peerId, out var topInfluenceTiles))
            {
                topInfluenceTiles = EnsurePeerTopInfluenceTiles(peerId);
            }

            var empire = EmpireController.GetPeerEmpire(peerId);
            var empireColor = empire.EmpirePrimaryColor;
            empireColor.A = 0.65f;
            var influenceTiles = new Vector2[topInfluenceTiles.Count];
            var i = 0;

            foreach (var topInfluenceTile in topInfluenceTiles)
            {
                influenceTiles[i++] = (Vector2)topInfluenceTile;
            }

            polygonBuilder.SyncPeerInfluenceTiles(peerId, influenceTiles, empireColor);
        }
    }

    private HashSet<Vector2I> EnsurePeerTopInfluenceTiles(long peerId)
    {
        if (!peerTopInfluenceTiles.ContainsKey(peerId))
        {
            peerTopInfluenceTiles.Add(peerId, new());
        }

        return peerTopInfluenceTiles[peerId];
    }

    [Rpc()]
    private void SyncTileInfluenceForPeer(
        long targetPeerId,
        Vector2I tilePosition,
        int targetPeerInfluence,
        long topInfluencerId)
    {
        if (!tileInfluences.ContainsKey(tilePosition))
        {
            tileInfluences.Add(tilePosition, new());
        }

        var playerInfluencesDict = tileInfluences[tilePosition];

        if (targetPeerInfluence <= 0)
        {
            playerInfluencesDict.Remove(targetPeerId);
        }
        else
        {
            playerInfluencesDict[targetPeerId] = targetPeerInfluence;
        }

        long oldTopInfluencer;

        if (topTileInfluencers.TryGetValue(tilePosition, out var existingTopInfluencer))
        {
            oldTopInfluencer = existingTopInfluencer;
        }
        else
        {
            oldTopInfluencer = 0;
        }

        if (oldTopInfluencer != topInfluencerId && oldTopInfluencer > 0 &&
            peerTopInfluenceTiles.TryGetValue(oldTopInfluencer, out var oldTopTiles))
        {
            oldTopTiles.Remove(tilePosition);
        }

        topTileInfluencers[tilePosition] = topInfluencerId;

        if (topInfluencerId > 0)
        {
            EnsurePeerTopInfluenceTiles(topInfluencerId).Add(tilePosition);
        }
    }

    private void HandleInfluenceWinCondition(long[] updatedPeers)
    {
        foreach (var peer in updatedPeers)
        {
            var peerEmpire = EmpireController.GetPeerEmpire(peer);
            if (!peerEmpire.TryGetHq(out var peerHq) || peerHq is null)
            {
                // TODO: Determine whether this warning indicates unexpected game state or if
                // it can happen in valid scenarios like maybe a player has lost already but
                // they're still on the server spectating.
                GD.PushWarning($"Peer {peer} doesn't have a valid HQ when handling influence win condition");
                continue;
            }

            var topHqInfluencer = topTileInfluencers[peerHq.TilePosition];

            if (peer != topHqInfluencer)
            {
                DebugUtility.Print($"Peer {peer} has lost control of their HQ to peer {topHqInfluencer}!");
                WinConditionSystem.SetPeerControlOverPeer(topHqInfluencer, peer);
            }
        }
    }

    public HashSet<Vector2I> GetPeerTopInfluenceTiles(long peerId)
    {
        return EnsurePeerTopInfluenceTiles(peerId);
    }
}
