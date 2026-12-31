using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using DisplaySetting = ColonyDiagnosticUtility.DisplaySetting;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class SurfaceSettings
    {
        internal void Write(BinaryWriter writer)
        {
            writer.Write(display.Count);
            foreach (var item in display.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                writer.Write(item.Key);
                writer.Write((int)item.Value);
            }
            writer.Write(criteria.Count);
            foreach (var item in criteria.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                writer.Write(item.Key);
                writer.Write(item.Value.Count);
                foreach (var key in item.Value) writer.Write(key);
            }
            writer.Write(selections?.Count ?? -1);
            if (selections != null)
            {
                foreach (var group in selections)
                {
                    writer.Write(group.Count);
                    foreach (var item in group.OrderBy(pair => pair.Key.GetHash()))
                    {
                        WriteTag(writer, item.Key);
                        WriteTag(writer, item.Value);
                    }
                }
            }
            writer.Write(views.Count);
            foreach (var view in views)
            {
                writer.Write(view.key);
                writer.Write(view.relative.x);
                writer.Write(view.relative.y);
                writer.Write(view.relative.z);
                writer.Write(view.zoom);
            }
        }

        internal SurfaceSettings(BinaryReader reader)
        {
            display = new Dictionary<string, DisplaySetting>();
            for (int i = Count(reader); i > 0; i--)
            {
                string key = reader.ReadString();
                var value = (DisplaySetting)reader.ReadInt32();
                if (string.IsNullOrEmpty(key) || value < DisplaySetting.Always || value >= DisplaySetting.LENGTH)
                    throw new InvalidDataException("Invalid diagnostic display setting.");
                display.Add(key, value);
            }
            criteria = new Dictionary<string, List<string>>();
            for (int i = Count(reader); i > 0; i--)
            {
                string key = reader.ReadString();
                var disabled = new List<string>();
                for (int j = Count(reader); j > 0; j--) disabled.Add(reader.ReadString());
                criteria.Add(key, disabled);
            }
            int groups = Count(reader, true);
            if (groups >= 0)
            {
                selections = new List<Dictionary<Tag, Tag>>();
                for (int i = 0; i < groups; i++)
                {
                    var group = new Dictionary<Tag, Tag>();
                    for (int j = Count(reader); j > 0; j--) group.Add(ReadTag(reader), ReadTag(reader));
                    selections.Add(group);
                }
            }
            var keys = new HashSet<int>();
            for (int i = Count(reader); i > 0; i--)
            {
                int key = reader.ReadInt32();
                var pos = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                float zoom = reader.ReadSingle();
                if (key < -1 || key >= Hotkeys.Count || !keys.Add(key) ||
                    !(pos.x >= 0 && pos.x < LocalTerrain.Width && pos.y >= 0 && pos.y < LocalTerrain.Height) ||
                    float.IsNaN(pos.z) || float.IsInfinity(pos.z) || !(zoom > 0 && zoom < float.PositiveInfinity))
                    throw new InvalidDataException("Invalid saved camera position.");
                views.Add(new View { key = key, relative = pos, zoom = zoom });
            }
        }

        private static int Count(BinaryReader reader, bool nullable = false)
        {
            int count = reader.ReadInt32();
            if (count < (nullable ? -1 : 0) || count > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new InvalidDataException("Invalid saved settings count.");
            return count;
        }

        // The game also constructs tags from an integer without populating Name.
        private static void WriteTag(BinaryWriter writer, Tag tag)
        {
            writer.Write(tag.Name ?? string.Empty);
            writer.Write(tag.GetHash());
        }

        private static Tag ReadTag(BinaryReader reader)
        {
            string name = reader.ReadString();
            int hash = reader.ReadInt32();
            var tag = name.Length == 0 ? new Tag(hash) : new Tag(name);
            if (tag.GetHash() != hash) throw new InvalidDataException("Invalid material tag.");
            return tag;
        }
    }
}
