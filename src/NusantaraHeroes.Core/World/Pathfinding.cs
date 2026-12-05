using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Core.World;

public readonly record struct PathStep(TileCoord Coord, int CumulativeCost, bool RequiresShip);

/// <summary>
/// Reusable zero-per-query-allocation A* pathfinder over <see cref="ArchipelagoMap"/>.
/// Supports 8-directional movement, terrain costs, and Harbor sea-embarkation transitions.
/// </summary>
public sealed class ArchipelagoPathfinder
{
    private static readonly (int dx, int dy, int scalePct)[] Directions =
    [
        (1, 0, 100), (-1, 0, 100), (0, 1, 100), (0, -1, 100),
        (1, 1, 141), (-1, 1, 141), (1, -1, 141), (-1, -1, 141)
    ];

    private int[] _gScore = [];
    private int[] _cameFrom = [];
    private uint[] _visitStamp = [];
    private uint _currentStamp;
    private readonly PriorityQueue<int, int> _open = new(256);

    public bool FindPath(
        ArchipelagoMap map,
        TileCoord start,
        TileCoord goal,
        bool startOnShip,
        SeasonPhase season,
        List<PathStep> destination,
        Func<TileCoord, bool>? isBlockedExtra = null)
    {
        destination.Clear();
        if (!map.InBounds(start) || !map.InBounds(goal) || start == goal) return false;

        int totalCells = map.Width * map.Height;
        EnsureCapacity(totalCells);

        _currentStamp++;
        if (_currentStamp == 0)
        {
            Array.Clear(_visitStamp);
            _currentStamp = 1;
        }
        _open.Clear();

        int w = map.Width;
        int startIdx = start.Y * w + start.X;
        int goalIdx = goal.Y * w + goal.X;

        _gScore[startIdx] = 0;
        _cameFrom[startIdx] = -1;
        _visitStamp[startIdx] = _currentStamp;
        _open.Enqueue(startIdx, Heuristic(start, goal));

        while (_open.TryDequeue(out int current, out _))
        {
            if (current == goalIdx)
            {
                ReconstructPath(map, current, startIdx, destination);
                return true;
            }

            int cx = current % w;
            int cy = current / w;
            ref readonly var curTile = ref map.TileAt(cx, cy);
            bool curWater = curTile.IsWater;
            bool curHarbor = curTile.Object?.Kind == MapObjectKind.Harbor;
            int curG = _gScore[current];

            for (int d = 0; d < Directions.Length; d++)
            {
                int nx = cx + Directions[d].dx;
                int ny = cy + Directions[d].dy;
                if (!map.InBounds(nx, ny)) continue;

                int nIdx = ny * w + nx;
                var nCoord = new TileCoord(nx, ny);
                ref readonly var nextTile = ref map.TileAt(nx, ny);

                // Check walkability (Harbors allow land<->water transitions; ShallowSea near coast allows disembark)
                bool nextWater = nextTile.IsWater;
                bool canStep;
                if (nextWater)
                {
                    canStep = curWater || curHarbor || (current == startIdx && startOnShip);
                }
                else
                {
                    canStep = nextTile.IsPassableOnLand &&
                              (!curWater || nextTile.Terrain == TerrainType.CoastalSand || nextTile.Object?.Kind == MapObjectKind.Harbor || nIdx == goalIdx);
                }

                if (!canStep) continue;

                // Stop on interactive blocking objects unless it's the goal itself
                if (nIdx != goalIdx && nextTile.Object is { } obj)
                {
                    if (obj.Kind is MapObjectKind.NeutralArmy or MapObjectKind.ColossalBossLair or MapObjectKind.Town or MapObjectKind.PusakaObelisk)
                        continue;
                }

                if (nIdx != goalIdx && isBlockedExtra != null && isBlockedExtra(nCoord))
                    continue;

                int stepCost = (nextTile.MoveCost(season, nextWater) * Directions[d].scalePct) / 100;
                if (curWater != nextWater) stepCost += 80; // Embark/disembark cost

                int tentativeG = curG + stepCost;
                if (_visitStamp[nIdx] != _currentStamp || tentativeG < _gScore[nIdx])
                {
                    _visitStamp[nIdx] = _currentStamp;
                    _gScore[nIdx] = tentativeG;
                    _cameFrom[nIdx] = current;
                    int f = tentativeG + Heuristic(nCoord, goal);
                    _open.Enqueue(nIdx, f);
                }
            }
        }

        return false;
    }

    private void ReconstructPath(ArchipelagoMap map, int goalIdx, int startIdx, List<PathStep> destination)
    {
        int w = map.Width;
        int cur = goalIdx;
        while (cur != -1 && cur != startIdx)
        {
            int x = cur % w;
            int y = cur / w;
            bool isWater = map.TileAt(x, y).IsWater;
            destination.Add(new PathStep(new TileCoord(x, y), _gScore[cur], isWater));
            cur = _cameFrom[cur];
        }
        destination.Reverse();
    }

    private void EnsureCapacity(int size)
    {
        if (_gScore.Length >= size) return;
        _gScore = new int[size];
        _cameFrom = new int[size];
        _visitStamp = new uint[size];
    }

    private static int Heuristic(TileCoord a, TileCoord b)
    {
        int dx = Math.Abs(a.X - b.X);
        int dy = Math.Abs(a.Y - b.Y);
        int diag = Math.Min(dx, dy);
        int straight = Math.Abs(dx - dy);
        return diag * 135 + straight * 95;
    }
}
