using System.IO;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    // Taking part of a pile can leave the original size until the next native mass refresh.
    internal static class OreSize
    {
        // Codes 1..3 describe the three native ore sizes. Zero means to use the mass tier.
        private static readonly (float radius, HashedString animation)[] Sizes =
        {
            (0.15f, "idle1"), (0.2f, "idle2"), (0.25f, "idle3")
        };

        private static byte Tier(HashedString animation)
        {
            for (int i = 0; i < Sizes.Length; i++)
                if (Sizes[i].animation == animation) return (byte)(i + 1);
            throw new InvalidDataException("Unknown ore size.");
        }

        internal static byte Capture(Pickupable item, float mass)
        {
            var shape = item.GetComponent<KCircleCollider2D>();
            byte size = Tier(item.GetComponent<KBatchedAnimController>().currentAnim);
            var visual = GameComps.OreSizeVisualizers.GetHandle(item.gameObject);
            if (!visual.IsValid() || GameComps.OreSizeVisualizers.GetData(visual).tierSetType != OreSizeVisualizerComponents.TiersSetType.Ores ||
                shape.radius != Sizes[size - 1].radius || shape.restOffset != Vector2.zero)
                throw new InvalidDataException("Unsupported ore collider.");
            if (item.storage == null)
            {
                var faller = GameComps.Fallers.GetData(GameComps.Fallers.GetHandle(item.gameObject));
                if (faller.transform != item.transform || faller.offset != shape.radius)
                    throw new InvalidDataException("Unsupported ore collider.");
            }
            return size == Tier(OreSizeVisualizerComponents.GetAnimForMass(mass)) ? (byte)0 : size;
        }

        internal static float Radius(byte size, float mass)
        {
            byte normal = Tier(OreSizeVisualizerComponents.GetAnimForMass(mass));
            if (size > Sizes.Length || size == normal) throw new InvalidDataException("Invalid ore size override.");
            return Sizes[(size == 0 ? normal : size) - 1].radius;
        }

        internal static void Restore(Pickupable item, byte size)
        {
            if (size == 0) return;
            var (radius, animation) = Sizes[size - 1];
            item.GetComponent<KCircleCollider2D>().radius = radius;
            item.GetComponent<KBatchedAnimController>().Play(animation);
            if (item.storage != null) return;
            var handle = GameComps.Fallers.GetHandle(item.gameObject);
            var faller = GameComps.Fallers.GetData(handle);
            faller.offset = radius;
            GameComps.Fallers.SetData(handle, faller);
        }
    }
}
