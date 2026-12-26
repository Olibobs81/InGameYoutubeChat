using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace InGameYoutubeChat.Utilities;

public static class AssetBundleUtilities
{
    private static readonly Dictionary<string, AssetBundle> bundleCache = new();

    public static bool LoadToCache(string path, out AssetBundle? bundle)
    {
        bundleCache.TryGetValue(path, out var b);
        b ??= AssetBundle.LoadFromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream(path));

        if (b == null)
        {
            Debug.LogError("The asset bundle has failed to load.");
            bundle = null;
            return false;
        }

        bundleCache.TryAdd(path, b);
        bundle = b;
        return true;
    }

    public static AssetBundle? LoadAssetBundle(string path)
    {
        if (LoadToCache(path, out var bundle))
            return bundle;

        return null;
    }

    public static T? Load<T>(string path, string name) where T : Object
    {
        var ab = LoadAssetBundle(path);
        var obj = ab?.LoadAsset<T>(name);

        if (ab == null || obj == null)
        {
            Debug.LogError(
                $"Cannot load assetbundle \"{path}\" object \"{name}\" to type \"{typeof(T).FullName}.\nValid streams: \n\t{Assembly.GetExecutingAssembly().GetManifestResourceNames().Join("\n\t")}");
            return null;
        }

        return obj;
    }

    public static void FreeCache()
    {
        foreach (var ab in bundleCache.Values)
            ab.Unload(false);

        bundleCache.Clear();
    }

    public static GameObject? Load(string path, string name) => Load<GameObject>(path, name);

    public static bool LoadToCache(string path) => LoadToCache(path, out _);
}
