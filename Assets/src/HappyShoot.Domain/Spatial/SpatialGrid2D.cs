using System;
using System.Collections.Generic;

namespace HappyShoot.Domain.Spatial
{
    /// <summary>
    /// High-performance 2D spatial hash grid for fast O(1) proximity queries,
    /// immediate empty-cell pruning, O(1) swap-back removal, and zero-allocation bucket recycling.
    /// </summary>
    public class SpatialGrid2D<T> : ISpatialGrid2D where T : class, ISpatialEntity
    {
        private const int MaxPooledLists = 512;

        private readonly float _cellSize;
        private readonly float _invCellSize;
        private readonly Dictionary<long, List<T>> _grid;
        private readonly Dictionary<int, long> _entityCellMap;
        private readonly Stack<List<T>> _listPool;
        private readonly List<long> _pruneKeysBuffer;

        public float CellSize => _cellSize;
        public int EntityCount => _entityCellMap.Count;
        public int OccupiedCellCount => _grid.Count;
        public int PooledBucketCount => _listPool.Count;

        public SpatialGrid2D(float cellSize = 2.0f)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));
            _cellSize = cellSize;
            _invCellSize = 1.0f / cellSize;
            _grid = new Dictionary<long, List<T>>(256);
            _entityCellMap = new Dictionary<int, long>(256);
            _listPool = new Stack<List<T>>(128);
            _pruneKeysBuffer = new List<long>(64);
        }

        private List<T> RentBucket()
        {
            return _listPool.Count > 0 ? _listPool.Pop() : new List<T>(8);
        }

        private void ReturnBucket(List<T> bucket)
        {
            if (bucket == null) return;
            bucket.Clear();
            if (_listPool.Count < MaxPooledLists)
            {
                _listPool.Push(bucket);
            }
        }

        private static bool RemoveSwapBack(List<T> list, T entity)
        {
            int count = list.Count;
            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(list[i], entity))
                {
                    int lastIndex = count - 1;
                    if (i != lastIndex)
                    {
                        list[i] = list[lastIndex];
                    }
                    list.RemoveAt(lastIndex);
                    return true;
                }
            }
            return false;
        }

        private void RemoveFromCell(long cellKey, T entity)
        {
            if (_grid.TryGetValue(cellKey, out var list))
            {
                RemoveSwapBack(list, entity);
                if (list.Count == 0)
                {
                    _grid.Remove(cellKey);
                    ReturnBucket(list);
                }
            }
        }

        private long GetCellKey(int cellX, int cellY)
        {
            return ((long)cellX << 32) | (uint)cellY;
        }

        private long GetCellKeyFromPosition(Vector2D position)
        {
            int cellX = (int)Math.Floor(position.X * _invCellSize);
            int cellY = (int)Math.Floor(position.Y * _invCellSize);
            return GetCellKey(cellX, cellY);
        }

        /// <summary>
        /// Registers an entity in the spatial grid (idempotent if already registered).
        /// </summary>
        public void Register(T entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            if (_entityCellMap.ContainsKey(entity.Id))
            {
                UpdatePosition(entity);
                return;
            }

            long cellKey = GetCellKeyFromPosition(entity.Position);
            if (!_grid.TryGetValue(cellKey, out var list))
            {
                list = RentBucket();
                _grid[cellKey] = list;
            }

            list.Add(entity);
            _entityCellMap[entity.Id] = cellKey;
        }

        /// <summary>
        /// Updates the entity's cell assignment if it moved across cells, pruning empty cells immediately.
        /// </summary>
        public void UpdatePosition(T entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            if (!_entityCellMap.TryGetValue(entity.Id, out long oldKey))
            {
                Register(entity);
                return;
            }

            long newKey = GetCellKeyFromPosition(entity.Position);
            if (oldKey != newKey)
            {
                RemoveFromCell(oldKey, entity);

                if (!_grid.TryGetValue(newKey, out var newList))
                {
                    newList = RentBucket();
                    _grid[newKey] = newList;
                }

                newList.Add(entity);
                _entityCellMap[entity.Id] = newKey;
            }
        }

        /// <summary>
        /// Removes an entity from the spatial grid and prunes the cell if it becomes empty.
        /// </summary>
        public void Unregister(T entity)
        {
            if (entity == null) return;

            if (_entityCellMap.TryGetValue(entity.Id, out long cellKey))
            {
                RemoveFromCell(cellKey, entity);
                _entityCellMap.Remove(entity.Id);
            }
        }

        /// <summary>
        /// Defensive sweep that removes any empty cell entries and recycles their list buckets.
        /// </summary>
        public int PruneEmptyCells()
        {
            _pruneKeysBuffer.Clear();
            foreach (var kvp in _grid)
            {
                if (kvp.Value == null || kvp.Value.Count == 0)
                {
                    _pruneKeysBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _pruneKeysBuffer.Count; i++)
            {
                long key = _pruneKeysBuffer[i];
                if (_grid.TryGetValue(key, out var bucket))
                {
                    _grid.Remove(key);
                    ReturnBucket(bucket);
                }
            }

            int pruned = _pruneKeysBuffer.Count;
            _pruneKeysBuffer.Clear();
            return pruned;
        }

        /// <summary>
        /// Performs a zero-allocation query for all active entities within a circular radius.
        /// </summary>
        public int QueryRadiusNonAlloc(Vector2D center, float radius, IList<T> resultsBuffer)
        {
            if (resultsBuffer == null) throw new ArgumentNullException(nameof(resultsBuffer));
            resultsBuffer.Clear();

            int minX = (int)Math.Floor((center.X - radius) * _invCellSize);
            int maxX = (int)Math.Floor((center.X + radius) * _invCellSize);
            int minY = (int)Math.Floor((center.Y - radius) * _invCellSize);
            int maxY = (int)Math.Floor((center.Y + radius) * _invCellSize);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    long key = GetCellKey(x, y);
                    if (_grid.TryGetValue(key, out var cellList))
                    {
                        for (int i = 0; i < cellList.Count; i++)
                        {
                            T candidate = cellList[i];
                            if (!candidate.IsActive) continue;

                            float sqrDist = Vector2D.SqrDistance(center, candidate.Position);
                            float combinedRadius = radius + candidate.Radius;
                            if (sqrDist <= combinedRadius * combinedRadius)
                            {
                                resultsBuffer.Add(candidate);
                            }
                        }
                    }
                }
            }

            return resultsBuffer.Count;
        }

        /// <summary>
        /// Finds the closest active entity within maxRadius.
        /// </summary>
        public bool TryGetClosest(Vector2D center, float maxRadius, out T closest)
        {
            closest = null;
            float closestSqrDist = maxRadius * maxRadius;

            int minX = (int)Math.Floor((center.X - maxRadius) * _invCellSize);
            int maxX = (int)Math.Floor((center.X + maxRadius) * _invCellSize);
            int minY = (int)Math.Floor((center.Y - maxRadius) * _invCellSize);
            int maxY = (int)Math.Floor((center.Y + maxRadius) * _invCellSize);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    long key = GetCellKey(x, y);
                    if (_grid.TryGetValue(key, out var cellList))
                    {
                        for (int i = 0; i < cellList.Count; i++)
                        {
                            T candidate = cellList[i];
                            if (!candidate.IsActive) continue;

                            float sqrDist = Vector2D.SqrDistance(center, candidate.Position);
                            if (sqrDist < closestSqrDist)
                            {
                                closestSqrDist = sqrDist;
                                closest = candidate;
                            }
                        }
                    }
                }
            }

            return closest != null;
        }

        int ISpatialGrid2D.QueryRadiusNonAlloc(Vector2D center, float radius, IList<ISpatialEntity> resultsBuffer)
        {
            if (resultsBuffer == null) throw new ArgumentNullException(nameof(resultsBuffer));
            resultsBuffer.Clear();

            int minX = (int)Math.Floor((center.X - radius) * _invCellSize);
            int maxX = (int)Math.Floor((center.X + radius) * _invCellSize);
            int minY = (int)Math.Floor((center.Y - radius) * _invCellSize);
            int maxY = (int)Math.Floor((center.Y + radius) * _invCellSize);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    long key = GetCellKey(x, y);
                    if (_grid.TryGetValue(key, out var cellList))
                    {
                        for (int i = 0; i < cellList.Count; i++)
                        {
                            T candidate = cellList[i];
                            if (!candidate.IsActive) continue;

                            float sqrDist = Vector2D.SqrDistance(center, candidate.Position);
                            float combinedRadius = radius + candidate.Radius;
                            if (sqrDist <= combinedRadius * combinedRadius)
                            {
                                resultsBuffer.Add(candidate);
                            }
                        }
                    }
                }
            }

            return resultsBuffer.Count;
        }

        bool ISpatialGrid2D.TryGetClosest(Vector2D center, float maxRadius, out ISpatialEntity closest)
        {
            bool found = TryGetClosest(center, maxRadius, out T typedClosest);
            closest = typedClosest;
            return found;
        }

        /// <summary>
        /// Clears all grid cell mappings and recycles allocated bucket lists back to the internal pool.
        /// </summary>
        public void Clear()
        {
            foreach (var list in _grid.Values)
            {
                ReturnBucket(list);
            }
            _grid.Clear();
            _entityCellMap.Clear();
        }
    }
}
