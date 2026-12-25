using System;
using System.IO;
using Newtonsoft.Json;
using Ovoni.Common;

namespace Ovoni.Options
{
    public abstract class OvoniOptions<T> where T : OvoniOptions<T>, new()
    {
        private static string ConfigPath => Path.Combine(KMod.Manager.GetDirectory(), "config",
            typeof(T).Assembly.GetName().Name, "config.json");

        private static T instance;
        public static T Instance => instance ??= Load();

        private static T Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                    return JsonConvert.DeserializeObject<T>(File.ReadAllText(ConfigPath)) ?? new T();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                OvoniMod.Log.Warning($"Cannot read {ConfigPath}, using defaults: {ex.Message}");
            }
            return new T();
        }

        internal static bool Save(T settings)
        {
            string path = ConfigPath;
            string temp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, JsonConvert.SerializeObject(settings, Formatting.Indented));
                if (File.Exists(path))
                    File.Replace(temp, path, null);
                else
                    File.Move(temp, path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                OvoniMod.Log.Warning($"Cannot save {path}: {ex.Message}");
                return false;
            }

            var previous = instance;
            instance = settings;
            settings.OnSaved(previous);
            return true;
        }

        // Option rows fill the visible fields. A dynamic list can also retain unlisted keys.
        protected internal virtual T CreateDraft() => new T();

        protected virtual void OnSaved(T previous) { }

        protected static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
    }
}
