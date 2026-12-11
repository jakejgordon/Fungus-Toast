using System.Collections;
using System.Collections.Generic;

namespace FungusToast.Core.Board
{
    public partial class GameBoard
    {
        /// <summary>
        /// Occupancy index: tile id to cell, enumerated in ascending tile id. Every board walk that
        /// draws randomness per cell goes through this order, so it must not depend on the history
        /// of inserts and removals (a Dictionary's order does). A board restored from a snapshot
        /// then iterates exactly like the board that was saved.
        /// </summary>
        private sealed class TileCellIndex : IEnumerable<KeyValuePair<int, FungalCell>>
        {
            private readonly FungalCell?[] cellsByTileId;
            private readonly SortedSet<int> occupiedTileIds = new();

            public TileCellIndex(int tileCount)
            {
                cellsByTileId = new FungalCell?[tileCount];
            }

            public int Count => occupiedTileIds.Count;

            public FungalCell this[int tileId]
            {
                set
                {
                    cellsByTileId[tileId] = value;
                    occupiedTileIds.Add(tileId);
                }
            }

            public bool TryGetValue(int tileId, out FungalCell cell)
            {
                if (tileId >= 0 && tileId < cellsByTileId.Length && cellsByTileId[tileId] is FungalCell found)
                {
                    cell = found;
                    return true;
                }

                cell = null!;
                return false;
            }

            public bool Remove(int tileId)
            {
                if (!occupiedTileIds.Remove(tileId))
                {
                    return false;
                }

                cellsByTileId[tileId] = null;
                return true;
            }

            public IEnumerable<int> Keys => occupiedTileIds;

            public IEnumerable<FungalCell> Values
            {
                get
                {
                    foreach (int tileId in occupiedTileIds)
                    {
                        yield return cellsByTileId[tileId]!;
                    }
                }
            }

            public IEnumerator<KeyValuePair<int, FungalCell>> GetEnumerator()
            {
                foreach (int tileId in occupiedTileIds)
                {
                    yield return new KeyValuePair<int, FungalCell>(tileId, cellsByTileId[tileId]!);
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
