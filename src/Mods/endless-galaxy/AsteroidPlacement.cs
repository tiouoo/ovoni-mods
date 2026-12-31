using System.Collections.Generic;
using System.IO;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class AsteroidPlacement
    {
        internal static readonly Vector2I Size = new Vector2I(LocalTerrain.Width, LocalTerrain.Height);

        internal static Vector2I Find(List<WorldContainer> worlds, List<PendingRocketInteriorDestruction> pending)
        {
            if (worlds.Count >= ClusterManager.INVALID_WORLD_IDX)
                throw new InvalidDataException("No world ID available.");
            if (Grid.WidthInCells < Size.x || Grid.HeightInCells < Size.y || Grid.TopBorderHeight != 2 ||
                Grid.WorldIdx.Length != Grid.CellCount || Grid.CellCount != Grid.WidthInCells * Grid.HeightInCells)
                throw new InvalidDataException("Unsupported grid dimensions or top border.");

            // StepTheSim also uses a world's byte ID as a list index.
            for (int i = 0; i < worlds.Count; i++)
            {
                WorldContainer world = worlds[i];
                if (world == null || world.id != i || !Fits(world.WorldOffset, world.WorldSize))
                    throw new InvalidDataException($"Invalid world at index {i}.");
            }
            foreach (var item in pending)
                if (!Fits(item.position, item.size)) throw new InvalidDataException("Invalid pending interior.");

            Vector2I required = BestFit.GetGridOffset(worlds, pending, Size, out Vector2I offset);
            ValidateBounds(offset, required);
            foreach (WorldContainer world in worlds) CheckGap(offset, world.WorldOffset, world.WorldSize);
            foreach (var item in pending) CheckGap(offset, item.position, item.size);
            // Native allocation also places a barrier just outside the requested rectangle.
            int left = System.Math.Max(0, offset.x - 1);
            int bottom = System.Math.Max(0, offset.y - 1);
            int right = System.Math.Min(Grid.WidthInCells, offset.x + Size.x + 1);
            int top = System.Math.Min(Grid.HeightInCells, offset.y + Size.y + 1);
            ushort vacuum = ElementLoader.GetElementIndex(SimHashes.Vacuum);
            for (int y = bottom; y < top; y++)
            for (int x = left; x < right; x++)
            {
                int cell = Grid.XYToCell(x, y);
                if (Grid.WorldIdx[cell] != ClusterManager.INVALID_WORLD_IDX)
                    throw new InvalidDataException($"Cell {cell} already belongs to a world.");
                if (Grid.ElementIdx[cell] != vacuum || Grid.Mass[cell] != 0f)
                    throw new InvalidDataException($"Nonempty allocation cell {cell}.");
                foreach (var layer in Grid.ObjectLayers)
                    if (layer.ContainsKey(cell)) throw new InvalidDataException($"Object at cell {cell}.");
            }
            // Some mobile and stored objects have no Grid.ObjectLayers entry.
            foreach (var group in SaveLoader.Instance.saveManager.GetLists().Values)
            foreach (SaveLoadRoot root in group)
            {
                var position = root.transform.position;
                if (position.x >= left && position.x < right && position.y >= bottom && position.y < top)
                    throw new InvalidDataException($"Save object at {position}.");
            }
            return offset;
        }

        internal static int GameCell(Vector2I offset, int index) =>
            Grid.XYToCell(offset.x + index % Size.x, offset.y + index / Size.x);

        private static bool Fits(Vector2I offset, Vector2I size) =>
            size.x > 0 && size.y > 0 && offset.x >= 0 && offset.y >= 0 &&
            offset.x <= Grid.WidthInCells - size.x && offset.y <= Grid.HeightInCells - size.y;

        internal static void ValidateBounds(Vector2I offset, Vector2I required)
        {
            if (!Fits(offset, Size) || required.x != Grid.WidthInCells || required.y != Grid.HeightInCells)
                throw new InvalidDataException($"No space at ({offset}), required ({required}).");
        }

        internal static void CheckGap(Vector2I offset, Vector2I other, Vector2I size)
        {
            if (offset.x < other.x + size.x + 2 && offset.x + Size.x + 2 > other.x &&
                offset.y < other.y + size.y + 2 && offset.y + Size.y + 2 > other.y)
                throw new InvalidDataException($"Insufficient gap from ({other}).");
        }
    }
}
