using BepInEx;
using BepInEx.Configuration;
using InGameYoutubeChat.Classes;
using InGameYoutubeChat.Patches;
using InGameYoutubeChat.Utilities;
using UnityEngine;

namespace InGameYoutubeChat;

[BepInPlugin(Constants.Guid, Constants.Name, Constants.Version)]
public class Plugin : BaseUnityPlugin
{
    public static Plugin? Instance;
    public GorillaLog Log = new();

    public ConfigEntry<string> StreamTarget = null!;
    public ConfigEntry<bool> UseRightWrist = null!;
    public ConfigEntry<string> ToggleButton = null!;
    public ConfigEntry<bool> StartVisible = null!;
    public ConfigEntry<bool> ShowOnPcDisplay = null!;
    public ConfigEntry<float> TabletScale = null!;
    public ConfigEntry<float> FontSize = null!;
    public ConfigEntry<float> OffsetX = null!;
    public ConfigEntry<float> OffsetY = null!;
    public ConfigEntry<float> OffsetZ = null!;
    public ConfigEntry<float> RotX = null!;
    public ConfigEntry<float> RotY = null!;
    public ConfigEntry<float> RotZ = null!;

    private bool spawned;

    private void Awake()
    {
        Instance = this;
        StreamTarget = Config.Bind("YouTube", "StreamTarget", "", "YouTube stream URL, video ID, or @handle");
        UseRightWrist = Config.Bind("Tablet", "UseRightWrist", false, "Put tablet on right wrist instead of left");
        ToggleButton = Config.Bind("Tablet", "ToggleButton", "LeftSecondary", "LeftSecondary, LeftPrimary, RightSecondary, RightPrimary");
        StartVisible = Config.Bind("Tablet", "StartVisible", true, "Show tablet when spawning in");
        ShowOnPcDisplay = Config.Bind("Tablet", "ShowOnPcDisplay", false, "Show chat tablet on PC display");
        TabletScale = Config.Bind("Tablet", "TabletScale", 1.0f, "Scale multiplier for the tablet");
        FontSize = Config.Bind("Tablet", "FontSize", 18f, "Chat font size");
        OffsetX = Config.Bind("Tablet", "OffsetX", -0.04f, "Wrist offset X");
        OffsetY = Config.Bind("Tablet", "OffsetY", 0.08f, "Wrist offset Y");
        OffsetZ = Config.Bind("Tablet", "OffsetZ", -0.02f, "Wrist offset Z");
        RotX = Config.Bind("Tablet", "RotX", 15f, "Wrist rotation X");
        RotY = Config.Bind("Tablet", "RotY", 90f, "Wrist rotation Y");
        RotZ = Config.Bind("Tablet", "RotZ", 180f, "Wrist rotation Z");
    }

    private void Start()
    {
        HarmonyPatches.Patch();
        GorillaTagger.OnPlayerSpawned(() => MethodUtilities.Attempt(OnPlayerSpawned));
    }

    private void OnPlayerSpawned()
    {
        if (spawned)
            return;

        spawned = true;
        Log.WriteLine("yt chat mod loaded");

        var go = new GameObject("InGameYoutubeChatHost");
        DontDestroyOnLoad(go);
        var yt = go.AddComponent<YouTubeChatFetcher>();
        var tab = go.AddComponent<WristTablet>();
        tab.ytStuff = yt;
        tab.makeTablet();

        if (!string.IsNullOrWhiteSpace(StreamTarget.Value))
            yt.Connect(StreamTarget.Value);
    }

    private void OnDestroy()
    {
        try
        {
            HarmonyPatches.Unpatch();
        }
        catch
        {
        }
    }
}
