using HarmonyLib;

namespace InGameYoutubeChat.Patches;

public static class HarmonyPatches
{
    private static Harmony? _h;

    private static Harmony H
    {
        get
        {
            _h ??= new Harmony(Constants.Guid);
            return _h;
        }
    }

    public static void Patch()
    {
        H.PatchAll();
    }

    public static void Unpatch()
    {
        H.UnpatchSelf();
    }
}
