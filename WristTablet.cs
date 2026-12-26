using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace InGameYoutubeChat;

public class WristTablet : MonoBehaviour
{
    public YouTubeChatFetcher ytStuff = null!;

    private GameObject? tabletRoot;
    private Canvas? uiCanvas;
    private TextMeshProUGUI? chatText;
    private TextMeshProUGUI? headerText;
    private Image? statusDot;
    private TMP_FontAsset? robotoFont;

    private readonly List<BtnStuff> btns = new();
    private bool visible = true;
    private bool pinned;
    private int scrollBack;
    private int lastVer = -1;
    private int lastScroll = -1;
    private float pokeCd;
    private bool lastTogglePressed;

    private bool showMenu;
    private bool showPcTablet;
    private float lastF9Time = -10f;
    private Rect winRect = new Rect(24, 24, 380, 100);
    private Rect pcRect = new Rect(424, 24, 460, 320);
    private string urlInput = "";

    private Texture2D? ytLogoTex;
    private Texture2D? dotTex;
    private string cachedHeader = "OFFLINE";
    private string cachedChatRich = "";

    private Texture2D? texBody;
    private Texture2D? texBar;
    private Texture2D? texRim;
    private Texture2D? texBtn;
    private Texture2D? texBtnHover;
    private Texture2D? texLine;
    private GUIStyle? pcWinStyle;
    private GUIStyle? pcBarStyle;
    private GUIStyle? pcChatStyle;
    private GUIStyle? pcHeaderStyle;
    private GUIStyle? pcBtnStyle;

    private static readonly Color32 colBody = new(25, 25, 25, 255);
    private static readonly Color32 colRim = new(41, 41, 41, 255);
    private static readonly Color32 colScreen = new(25, 25, 25, 255);
    private static readonly Color32 colBar = new(32, 32, 32, 255);
    private static readonly Color32 colLine = new(44, 44, 44, 255);
    private static readonly Color32 colBtn = new(38, 38, 38, 255);
    private static readonly Color32 colBtnFlash = new(61, 61, 61, 255);
    private static readonly Color32 colBtnPin = new(54, 34, 34, 255);
    private static readonly Color32 colLive = new(255, 0, 0, 255);
    private static readonly Color32 colWait = new(212, 167, 44, 255);
    private static readonly Color32 colOff = new(102, 102, 102, 255);

    private class BtnStuff
    {
        public string label = "";
        public RectTransform rect = null!;
        public Image img = null!;
        public float flashUntil;
        public Action action = null!;
    }

    public void makeTablet()
    {
        var cfg = Plugin.Instance;
        if (cfg != null)
        {
            visible = cfg.StartVisible.Value;
            showPcTablet = cfg.ShowOnPcDisplay.Value;
            urlInput = cfg.StreamTarget.Value;
        }

        loadRoboto();

        tabletRoot = new GameObject("YTChatTablet");

        var bodyMat = makeSolidMat(colBody);
        var rimMat = makeSolidMat(colRim);

        var body = makeBox("Body", tabletRoot.transform, Vector3.zero, new Vector3(0.17f, 0.115f, 0.008f), bodyMat);
        var rim = makeBox("Rim", tabletRoot.transform, new Vector3(0f, 0f, 0.0014f), new Vector3(0.174f, 0.119f, 0.006f), rimMat);
        body.layer = 0;
        rim.layer = 0;

        var cGo = new GameObject("Canvas");
        cGo.transform.SetParent(tabletRoot.transform, false);
        cGo.transform.localPosition = new Vector3(0f, 0f, -0.0046f);
        cGo.transform.localRotation = Quaternion.identity;
        cGo.transform.localScale = Vector3.one * 0.00024f;

        uiCanvas = cGo.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.WorldSpace;
        cGo.AddComponent<CanvasScaler>();

        var cRect = cGo.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(680f, 460f);

        var bg = makePanel("Bg", cRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, colScreen);

        var header = makePanel("Header", bg, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -56f), Vector2.zero, colBar);
        makePanel("HeaderLine", bg, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -57f), new Vector2(0f, -56f), colLine);

        var ytGo = new GameObject("YTLogo");
        var ytRect = ytGo.AddComponent<RectTransform>();
        ytRect.SetParent(header, false);
        ytRect.anchorMin = new Vector2(0f, 0.5f);
        ytRect.anchorMax = new Vector2(0f, 0.5f);
        ytRect.pivot = new Vector2(0f, 0.5f);
        ytRect.anchoredPosition = new Vector2(14f, 0f);
        ytRect.sizeDelta = new Vector2(44f, 30f);
        var ytImg = ytGo.AddComponent<Image>();
        ytImg.sprite = makeYouTubeSprite();

        var dotGo = new GameObject("StatusDot");
        var dotRect = dotGo.AddComponent<RectTransform>();
        dotRect.SetParent(header, false);
        dotRect.anchorMin = new Vector2(0f, 0.5f);
        dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0.5f, 0.5f);
        dotRect.anchoredPosition = new Vector2(74f, 0f);
        dotRect.sizeDelta = new Vector2(11f, 11f);
        statusDot = dotGo.AddComponent<Image>();
        statusDot.sprite = makeDotSprite();
        statusDot.color = colOff;

        headerText = makeTmp("HeaderText", header, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(90f, 0f), new Vector2(-12f, 0f), 19f, new Color32(235, 235, 235, 255));
        headerText.alignment = TextAlignmentOptions.MidlineLeft;
        headerText.overflowMode = TextOverflowModes.Ellipsis;
        headerText.textWrappingMode = TextWrappingModes.NoWrap;

        var chatArea = makePanel("ChatArea", bg, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 60f), new Vector2(-12f, -64f), colScreen);
        chatArea.gameObject.AddComponent<RectMask2D>();

        chatText = makeTmp("ChatText", chatArea, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), cfg != null ? cfg.FontSize.Value : 18f, new Color32(241, 241, 241, 255));
        chatText.alignment = TextAlignmentOptions.BottomLeft;
        chatText.textWrappingMode = TextWrappingModes.Normal;
        chatText.overflowMode = TextOverflowModes.Overflow;
        chatText.richText = true;
        chatText.lineSpacing = 6f;

        makePanel("BotLine", bg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 52f), new Vector2(0f, 53f), colLine);
        var botBar = makePanel("BotBar", bg, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 52f), colBar);

        btns.Clear();
        makeBtn(botBar, 0, "PIN", () => togglePin());
        makeBtn(botBar, 1, "UP", () => scrollUp());
        makeBtn(botBar, 2, "DN", () => scrollDown());
        makeBtn(botBar, 3, "CONNECT", () => pasteAndConnect());
        makeBtn(botBar, 4, "RELOAD", () => reloadChat());
        makeBtn(botBar, 5, "HIDE", () => setVisible(false));

        attachToWrist();
        applyTransform();
        setVisible(visible);
        refreshChat(true);
    }

    private void loadRoboto()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Roboto-Regular.ttf", StringComparison.OrdinalIgnoreCase));
            if (resName != null)
            {
                var dir = Path.Combine(Application.persistentDataPath, Constants.Name);
                Directory.CreateDirectory(dir);
                var ttfPath = Path.Combine(dir, "Roboto-Regular.ttf");

                if (!File.Exists(ttfPath) || new FileInfo(ttfPath).Length == 0)
                {
                    using var stream = asm.GetManifestResourceStream(resName);
                    if (stream != null)
                    {
                        using var fs = File.Create(ttfPath);
                        stream.CopyTo(fs);
                    }
                }

                if (File.Exists(ttfPath) && new FileInfo(ttfPath).Length > 0)
                {
                    robotoFont = TMP_FontAsset.CreateFontAsset(ttfPath, 0, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                    if (robotoFont != null)
                    {
                        robotoFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                        robotoFont.isMultiAtlasTexturesEnabled = true;

                        var existingFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                        TMP_FontAsset? refFont = null;
                        foreach (var f in existingFonts)
                        {
                            if (f != null && f != robotoFont && f.material != null && f.material.shader != null)
                            {
                                refFont = f;
                                break;
                            }
                        }

                        if (refFont != null)
                        {
                            if (robotoFont.material != null && (robotoFont.material.shader == null || !robotoFont.material.shader.name.Contains("TextMeshPro")))
                                robotoFont.material.shader = refFont.material.shader;

                            if (robotoFont.fallbackFontAssetTable == null)
                                robotoFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
                            robotoFont.fallbackFontAssetTable.Add(refFont);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Instance?.Log.WriteLine("roboto load fail: " + ex.Message);
        }

        if (robotoFont == null)
        {
            if (TMP_Settings.defaultFontAsset != null)
                robotoFont = TMP_Settings.defaultFontAsset;
            else
                robotoFont = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f != null);
        }
    }

    private Material makeSolidMat(Color32 col)
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Sprites/Default")
            ?? Shader.Find("UI/Default");
        var mat = new Material(sh);
        mat.color = col;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", col);
        return mat;
    }

    private GameObject makeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);
        var ren = go.GetComponent<MeshRenderer>();
        if (ren != null)
            ren.material = mat;
        return go;
    }

    private RectTransform makePanel(string name, RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color32 col)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        var img = go.AddComponent<Image>();
        img.color = col;
        return rt;
    }

    private TextMeshProUGUI makeTmp(string name, RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, float size, Color32 col)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (robotoFont != null)
            tmp.font = robotoFont;
        tmp.fontSize = size;
        tmp.color = col;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void makeBtn(RectTransform bar, int idx, string label, Action onClick)
    {
        var w = 1f / 6f;
        var pad = 4f;
        var aMin = new Vector2(idx * w, 0f);
        var aMax = new Vector2((idx + 1) * w, 1f);
        var oMin = new Vector2(idx == 0 ? 8f : pad, 8f);
        var oMax = new Vector2(idx == 5 ? -8f : -pad, -8f);
        var rt = makePanel("Btn_" + label, bar, aMin, aMax, oMin, oMax, colBtn);
        var img = rt.GetComponent<Image>();
        var t = makeTmp("Lbl_" + label, rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 13.5f, new Color32(228, 228, 228, 255));
        t.text = label;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;

        btns.Add(new BtnStuff
        {
            label = label,
            rect = rt,
            img = img,
            action = onClick
        });
    }

    private Sprite makeYouTubeSprite()
    {
        var w = 64;
        var h = 44;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var r = 10f;
        var clear = new Color32(0, 0, 0, 0);
        var red = new Color32(255, 0, 0, 255);
        var white = new Color32(255, 255, 255, 255);

        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var inside = true;
                var cx = x < r ? r : (x > w - 1 - r ? w - 1 - r : x);
                var cy = y < r ? r : (y > h - 1 - r ? h - 1 - r : y);
                var dx = x - cx;
                var dy = y - cy;
                if (dx * dx + dy * dy > r * r)
                    inside = false;

                if (!inside)
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                var tx1 = 25f;
                var tx2 = 43f;
                var tyMid = (h - 1) * 0.5f;
                var inTri = false;
                if (x >= tx1 && x <= tx2)
                {
                    var frac = (x - tx1) / (tx2 - tx1);
                    var halfH = (1f - frac) * 10.5f;
                    if (Mathf.Abs(y - tyMid) <= halfH)
                        inTri = true;
                }

                tex.SetPixel(x, y, inTri ? white : red);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        ytLogoTex = tex;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    private Sprite makeDotSprite()
    {
        var s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var c = (s - 1) * 0.5f;
        var r = c - 1f;
        for (var y = 0; y < s; y++)
        {
            for (var x = 0; x < s; x++)
            {
                var d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                var a = Mathf.Clamp01(r + 0.5f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        dotTex = tex;
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private Transform? getWristTransform()
    {
        var right = Plugin.Instance != null && Plugin.Instance.UseRightWrist.Value;
        var gt = GorillaTagger.Instance;
        if (gt == null)
            return null;

        if (gt.offlineVRRig != null)
        {
            var rigHand = right ? gt.offlineVRRig.rightHandTransform : gt.offlineVRRig.leftHandTransform;
            if (rigHand != null)
                return rigHand;
        }

        return right ? gt.rightHandTransform : gt.leftHandTransform;
    }

    private void attachToWrist()
    {
        if (tabletRoot == null || pinned)
            return;

        var wrist = getWristTransform();
        if (wrist != null)
            tabletRoot.transform.SetParent(wrist, false);
    }

    private void applyTransform()
    {
        if (tabletRoot == null || Plugin.Instance == null)
            return;

        var cfg = Plugin.Instance;
        tabletRoot.transform.localScale = Vector3.one * Mathf.Clamp(cfg.TabletScale.Value, 0.4f, 2.2f);
        if (!pinned)
        {
            tabletRoot.transform.localPosition = new Vector3(cfg.OffsetX.Value, cfg.OffsetY.Value, cfg.OffsetZ.Value);
            tabletRoot.transform.localRotation = Quaternion.Euler(cfg.RotX.Value, cfg.RotY.Value, cfg.RotZ.Value);
        }

        if (chatText != null)
            chatText.fontSize = Mathf.Clamp(cfg.FontSize.Value, 10f, 34f);
    }

    private void setVisible(bool v)
    {
        visible = v;
        if (tabletRoot != null)
            tabletRoot.SetActive(visible);
    }

    private void togglePin()
    {
        if (tabletRoot == null)
            return;

        pinned = !pinned;
        if (pinned)
        {
            tabletRoot.transform.SetParent(null, true);
        }
        else
        {
            attachToWrist();
            applyTransform();
        }
    }

    private void scrollUp()
    {
        if (ytStuff == null)
            return;
        var maxScroll = Mathf.Max(0, ytStuff.msgs.Count - 1);
        scrollBack = Mathf.Clamp(scrollBack + 3, 0, maxScroll);
    }

    private void scrollDown()
    {
        scrollBack = Mathf.Max(0, scrollBack - 3);
    }

    private void pasteAndConnect()
    {
        var clip = (GUIUtility.systemCopyBuffer ?? "").Trim();
        if (clip.Length == 0)
            return;

        urlInput = clip;
        if (Plugin.Instance != null)
            Plugin.Instance.StreamTarget.Value = clip;
        scrollBack = 0;
        ytStuff.Connect(clip);
    }

    private void reloadChat()
    {
        scrollBack = 0;
        var target = Plugin.Instance != null ? Plugin.Instance.StreamTarget.Value : urlInput;
        if (!string.IsNullOrWhiteSpace(target))
            ytStuff.Connect(target);
    }

    private void Update()
    {
        if (tabletRoot == null)
            return;

        if (!pinned && tabletRoot.transform.parent == null)
        {
            attachToWrist();
            applyTransform();
        }

        checkHotkeys();
        checkVrToggle();

        if (visible)
        {
            checkPokes();
            updateBtnColors();
        }

        if ((visible || showPcTablet) && ytStuff != null && (ytStuff.msgVersion != lastVer || scrollBack != lastScroll))
            refreshChat(false);
    }

    private bool keyDownF8()
    {
        try
        {
            var kb = Keyboard.current;
            if (kb != null)
                return kb.f8Key.wasPressedThisFrame;
        }
        catch
        {
        }

        try
        {
            return Input.GetKeyDown(KeyCode.F8);
        }
        catch
        {
            return false;
        }
    }

    private bool keyDownF9()
    {
        try
        {
            var kb = Keyboard.current;
            if (kb != null)
                return kb.f9Key.wasPressedThisFrame;
        }
        catch
        {
        }

        try
        {
            return Input.GetKeyDown(KeyCode.F9);
        }
        catch
        {
            return false;
        }
    }

    private void toggleMenu()
    {
        if (Time.unscaledTime - lastF9Time < 0.18f)
            return;

        lastF9Time = Time.unscaledTime;
        showMenu = !showMenu;
        if (showMenu)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void setPcTablet(bool v)
    {
        showPcTablet = v;
        if (Plugin.Instance != null)
            Plugin.Instance.ShowOnPcDisplay.Value = showPcTablet;
        if (showPcTablet)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            refreshChat(true);
        }
    }

    private void checkHotkeys()
    {
        if (keyDownF8())
            setVisible(!visible);
        if (keyDownF9())
            toggleMenu();
    }

    private void checkVrToggle()
    {
        var poller = ControllerInputPoller.instance;
        if (poller == null || Plugin.Instance == null)
            return;

        var mode = (Plugin.Instance.ToggleButton.Value ?? "LeftSecondary").Trim();
        bool pressed;
        var isLeftBuzz = true;

        if (mode.Equals("LeftPrimary", StringComparison.OrdinalIgnoreCase))
        {
            pressed = poller.leftControllerPrimaryButton;
            isLeftBuzz = true;
        }
        else if (mode.Equals("RightSecondary", StringComparison.OrdinalIgnoreCase))
        {
            pressed = poller.rightControllerSecondaryButton;
            isLeftBuzz = false;
        }
        else if (mode.Equals("RightPrimary", StringComparison.OrdinalIgnoreCase))
        {
            pressed = poller.rightControllerPrimaryButton;
            isLeftBuzz = false;
        }
        else
        {
            pressed = poller.leftControllerSecondaryButton;
            isLeftBuzz = true;
        }

        if (pressed && !lastTogglePressed)
        {
            setVisible(!visible);
            GorillaTagger.Instance?.StartVibration(isLeftBuzz, 0.2f, 0.05f);
        }

        lastTogglePressed = pressed;
    }

    private Vector3? getFingerPos(bool left)
    {
        var gt = GorillaTagger.Instance;
        if (gt == null)
            return null;

        var trig = left ? gt.leftHandTriggerCollider : gt.rightHandTriggerCollider;
        if (trig != null)
            return trig.transform.position;

        if (gt.offlineVRRig != null)
        {
            var idx = left ? gt.offlineVRRig.leftIndex : gt.offlineVRRig.rightIndex;
            if (idx != null && idx.fingerBone3 != null)
                return idx.fingerBone3.position;

            var ht = left ? gt.offlineVRRig.leftHandTransform : gt.offlineVRRig.rightHandTransform;
            if (ht != null)
                return ht.position;
        }

        return null;
    }

    private void checkPokes()
    {
        if (Time.time - pokeCd < 0.35f)
            return;

        var cfg = Plugin.Instance;
        var scale = cfg != null ? Mathf.Clamp(cfg.TabletScale.Value, 0.4f, 2.2f) : 1f;
        var hitDist = 0.019f * scale;
        var onRight = cfg != null && cfg.UseRightWrist.Value;

        var checkLeft = pinned || onRight;
        var checkRight = pinned || !onRight;

        if (checkLeft && tryPokeWithHand(true, hitDist))
            return;
        if (checkRight)
            tryPokeWithHand(false, hitDist);
    }

    private bool tryPokeWithHand(bool leftHand, float hitDist)
    {
        var pos = getFingerPos(leftHand);
        if (pos == null)
            return false;

        foreach (var b in btns)
        {
            if (Vector3.Distance(pos.Value, b.rect.position) <= hitDist)
            {
                pokeCd = Time.time;
                b.flashUntil = Time.time + 0.14f;
                b.action();
                GorillaTagger.Instance?.StartVibration(leftHand, 0.25f, 0.06f);
                return true;
            }
        }

        return false;
    }

    private void updateBtnColors()
    {
        var now = Time.time;
        foreach (var b in btns)
        {
            if (now < b.flashUntil)
                b.img.color = colBtnFlash;
            else if (b.label == "PIN" && pinned)
                b.img.color = colBtnPin;
            else
                b.img.color = colBtn;
        }
    }

    private string cleanTxt(string s)
    {
        if (string.IsNullOrEmpty(s))
            return "";
        return s.Replace("<", "‹").Replace(">", "›").Replace("\r", "").Replace("\n", " ");
    }

    private void refreshChat(bool force)
    {
        if (ytStuff == null || chatText == null || headerText == null || statusDot == null)
            return;

        if (!force && ytStuff.msgVersion == lastVer && scrollBack == lastScroll)
            return;

        lastVer = ytStuff.msgVersion;
        lastScroll = scrollBack;

        if (ytStuff.status == "LIVE")
            statusDot.color = colLive;
        else if (ytStuff.status == "CONNECTING")
            statusDot.color = colWait;
        else
            statusDot.color = colOff;

        var hdr = ytStuff.status;
        if (!string.IsNullOrEmpty(ytStuff.streamLabel))
            hdr += "  •  " + cleanTxt(ytStuff.streamLabel);
        if (scrollBack > 0)
            hdr += "  [SCROLLED]";
        cachedHeader = hdr;
        headerText.text = hdr;

        var list = ytStuff.msgs;
        if (list.Count == 0)
        {
            cachedChatRich = "<color=#777777>No messages yet. Press F9 on PC to paste a URL or @handle.</color>";
            chatText.text = cachedChatRich;
            return;
        }

        var end = Mathf.Clamp(list.Count - scrollBack, 0, list.Count);
        var start = Mathf.Max(0, end - 36);
        var sb = new StringBuilder();

        for (var i = start; i < end; i++)
        {
            var m = list[i];
            var auth = cleanTxt(m.author);
            var msg = cleanTxt(m.text);
            var tick = m.isVerified ? " ✓" : "";

            if (m.isSuperChat)
            {
                sb.Append("<color=#FFB300><b>[SC ");
                sb.Append(cleanTxt(m.superAmount));
                sb.Append("] ");
                sb.Append(auth);
                sb.Append(tick);
                sb.Append(":</b> ");
                sb.Append(msg);
                sb.Append("</color>\n");
            }
            else if (m.isMemberJoin)
            {
                sb.Append("<color=#2BA640><b>[NEW MEMBER] ");
                sb.Append(auth);
                sb.Append(tick);
                sb.Append("</b> ");
                sb.Append(msg);
                sb.Append("</color>\n");
            }
            else if (m.isOwner)
            {
                sb.Append("<color=#FFD600><b>[OWNER] ");
                sb.Append(auth);
                sb.Append(tick);
                sb.Append("</b></color>: <color=#F1F1F1>");
                sb.Append(msg);
                sb.Append("</color>\n");
            }
            else if (m.isMod)
            {
                sb.Append("<color=#5E84F1><b>[MOD] ");
                sb.Append(auth);
                sb.Append(tick);
                sb.Append("</b></color>: <color=#F1F1F1>");
                sb.Append(msg);
                sb.Append("</color>\n");
            }
            else if (m.isMember)
            {
                sb.Append("<color=#2BA640><b>[MEM] ");
                sb.Append(auth);
                sb.Append(tick);
                sb.Append("</b></color>: <color=#F1F1F1>");
                sb.Append(msg);
                sb.Append("</color>\n");
            }
            else
            {
                sb.Append("<color=#A8A8A8>");
                sb.Append(auth);
                sb.Append(tick);
                sb.Append("</color>: <color=#F1F1F1>");
                sb.Append(msg);
                sb.Append("</color>\n");
            }
        }

        cachedChatRich = sb.ToString().TrimEnd('\n');
        chatText.text = cachedChatRich;
    }

    private Texture2D makeSolidTex(Color32 col)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }

    private void ensurePcStyles()
    {
        if (pcWinStyle != null)
            return;

        texBody = makeSolidTex(colBody);
        texBar = makeSolidTex(colBar);
        texRim = makeSolidTex(colRim);
        texBtn = makeSolidTex(colBtn);
        texBtnHover = makeSolidTex(colBtnFlash);
        texLine = makeSolidTex(colLine);

        pcWinStyle = new GUIStyle
        {
            padding = new RectOffset(2, 2, 2, 2),
            border = new RectOffset(0, 0, 0, 0)
        };
        pcWinStyle.normal.background = texBody;

        pcBarStyle = new GUIStyle
        {
            padding = new RectOffset(8, 8, 6, 6)
        };
        pcBarStyle.normal.background = texBar;

        pcChatStyle = new GUIStyle
        {
            richText = true,
            wordWrap = true,
            alignment = TextAnchor.LowerLeft,
            clipping = TextClipping.Clip,
            padding = new RectOffset(10, 10, 6, 6),
            fontSize = 14
        };
        pcChatStyle.normal.textColor = new Color32(241, 241, 241, 255);
        pcChatStyle.normal.background = texBody;

        pcHeaderStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 13,
            clipping = TextClipping.Clip
        };
        pcHeaderStyle.normal.textColor = new Color32(235, 235, 235, 255);

        pcBtnStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12
        };
        pcBtnStyle.normal.background = texBtn;
        pcBtnStyle.hover.background = texBtnHover;
        pcBtnStyle.active.background = texBtnHover;
        pcBtnStyle.normal.textColor = new Color32(228, 228, 228, 255);
        pcBtnStyle.hover.textColor = new Color32(255, 255, 255, 255);
        pcBtnStyle.active.textColor = new Color32(255, 255, 255, 255);
    }

    private void OnGUI()
    {
        if (Event.current != null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F9)
        {
            toggleMenu();
            Event.current.Use();
        }

        if (Plugin.Instance == null)
            return;

        if (!showMenu && !showPcTablet)
            return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (showPcTablet)
        {
            ensurePcStyles();
            pcRect = GUI.Window(94822, pcRect, drawPcTablet, "", pcWinStyle);
            pcRect.x = Mathf.Clamp(pcRect.x, 0f, Mathf.Max(0f, Screen.width - 80f));
            pcRect.y = Mathf.Clamp(pcRect.y, 0f, Mathf.Max(0f, Screen.height - 40f));
        }

        if (showMenu)
        {
            winRect = GUILayout.Window(94821, winRect, drawWindow, "InGameYoutubeChat (F9)");
            winRect.x = Mathf.Clamp(winRect.x, 0f, Mathf.Max(0f, Screen.width - 80f));
            winRect.y = Mathf.Clamp(winRect.y, 0f, Mathf.Max(0f, Screen.height - 40f));
        }
    }

    private void drawPcTablet(int id)
    {
        var w = pcRect.width;
        var h = pcRect.height;

        if (texBody != null)
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBody);

        if (texRim != null)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, 2f), texRim);
            GUI.DrawTexture(new Rect(0f, h - 2f, w, 2f), texRim);
            GUI.DrawTexture(new Rect(0f, 0f, 2f, h), texRim);
            GUI.DrawTexture(new Rect(w - 2f, 0f, 2f, h), texRim);
        }

        if (texBar != null)
            GUI.DrawTexture(new Rect(2f, 2f, w - 4f, 34f), texBar);

        if (texLine != null)
            GUI.DrawTexture(new Rect(2f, 36f, w - 4f, 1f), texLine);

        if (ytLogoTex != null)
            GUI.DrawTexture(new Rect(10f, 10f, 26f, 18f), ytLogoTex);

        if (dotTex != null)
        {
            var prev = GUI.color;
            if (ytStuff != null && ytStuff.status == "LIVE")
                GUI.color = colLive;
            else if (ytStuff != null && ytStuff.status == "CONNECTING")
                GUI.color = colWait;
            else
                GUI.color = colOff;
            GUI.DrawTexture(new Rect(44f, 14.5f, 9f, 9f), dotTex);
            GUI.color = prev;
        }

        GUI.Label(new Rect(60f, 2f, w - 98f, 34f), cachedHeader, pcHeaderStyle);

        if (GUI.Button(new Rect(w - 30f, 8f, 22f, 22f), "X", pcBtnStyle))
            setPcTablet(false);

        if (pcChatStyle != null)
        {
            var fs = Plugin.Instance != null ? Plugin.Instance.FontSize.Value : 18f;
            pcChatStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(fs * 0.78f, 11f, 22f));
            GUI.Label(new Rect(2f, 37f, w - 4f, h - 76f), cachedChatRich, pcChatStyle);
        }

        if (texLine != null)
            GUI.DrawTexture(new Rect(2f, h - 39f, w - 4f, 1f), texLine);

        if (texBar != null)
            GUI.DrawTexture(new Rect(2f, h - 38f, w - 4f, 36f), texBar);

        var gap = 5f;
        var bw = (w - 16f - gap * 4f) / 5f;
        var by = h - 32f;
        var bh = 24f;
        var bx = 8f;

        if (GUI.Button(new Rect(bx, by, bw, bh), "UP", pcBtnStyle))
            scrollUp();
        bx += bw + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "DN", pcBtnStyle))
            scrollDown();
        bx += bw + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "CONNECT", pcBtnStyle))
            pasteAndConnect();
        bx += bw + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "RELOAD", pcBtnStyle))
            reloadChat();
        bx += bw + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "HIDE", pcBtnStyle))
            setPcTablet(false);

        GUI.DragWindow(new Rect(0f, 0f, 10000f, 10000f));
    }

    private void drawWindow(int id)
    {
        var cfg = Plugin.Instance!;
        GUILayout.BeginVertical();

        GUILayout.Label("YouTube URL / Video ID / @handle:");
        urlInput = GUILayout.TextField(urlInput);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Connect"))
        {
            cfg.StreamTarget.Value = urlInput.Trim();
            scrollBack = 0;
            ytStuff.Connect(urlInput);
        }
        if (GUILayout.Button("Disconnect"))
        {
            ytStuff.Disconnect();
        }
        if (GUILayout.Button("Test Msg"))
        {
            ytStuff.AddFakeTestMsg();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.Label("Status: " + ytStuff.status + "  (" + ytStuff.msgs.Count + " msgs)");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button(visible ? "Hide Tablet" : "Show Tablet"))
            setVisible(!visible);
        if (GUILayout.Button(pinned ? "Unpin to Wrist" : "Pin in World"))
            togglePin();
        if (GUILayout.Button(cfg.UseRightWrist.Value ? "Wrist: Right" : "Wrist: Left"))
        {
            cfg.UseRightWrist.Value = !cfg.UseRightWrist.Value;
            if (!pinned)
            {
                attachToWrist();
                applyTransform();
            }
        }
        GUILayout.EndHorizontal();

        if (GUILayout.Button(showPcTablet ? "Hide PC Display" : "Show on PC Display"))
            setPcTablet(!showPcTablet);

        GUILayout.Space(8);
        GUILayout.Label("Scale: " + cfg.TabletScale.Value.ToString("0.00"));
        var ns = GUILayout.HorizontalSlider(cfg.TabletScale.Value, 0.5f, 2.0f);
        if (Mathf.Abs(ns - cfg.TabletScale.Value) > 0.001f)
        {
            cfg.TabletScale.Value = ns;
            applyTransform();
        }

        GUILayout.Label("Font Size: " + cfg.FontSize.Value.ToString("0"));
        var nf = GUILayout.HorizontalSlider(cfg.FontSize.Value, 12f, 30f);
        if (Mathf.Abs(nf - cfg.FontSize.Value) > 0.05f)
        {
            cfg.FontSize.Value = nf;
            applyTransform();
        }

        GUILayout.Label("Offset X / Y / Z:");
        var ox = GUILayout.HorizontalSlider(cfg.OffsetX.Value, -0.25f, 0.25f);
        var oy = GUILayout.HorizontalSlider(cfg.OffsetY.Value, -0.25f, 0.25f);
        var oz = GUILayout.HorizontalSlider(cfg.OffsetZ.Value, -0.25f, 0.25f);
        if (Mathf.Abs(ox - cfg.OffsetX.Value) > 0.0005f || Mathf.Abs(oy - cfg.OffsetY.Value) > 0.0005f || Mathf.Abs(oz - cfg.OffsetZ.Value) > 0.0005f)
        {
            cfg.OffsetX.Value = ox;
            cfg.OffsetY.Value = oy;
            cfg.OffsetZ.Value = oz;
            applyTransform();
        }

        GUILayout.Label("Rot X / Y / Z:");
        var rx = GUILayout.HorizontalSlider(cfg.RotX.Value, -180f, 180f);
        var ry = GUILayout.HorizontalSlider(cfg.RotY.Value, -180f, 180f);
        var rz = GUILayout.HorizontalSlider(cfg.RotZ.Value, -180f, 180f);
        if (Mathf.Abs(rx - cfg.RotX.Value) > 0.1f || Mathf.Abs(ry - cfg.RotY.Value) > 0.1f || Mathf.Abs(rz - cfg.RotZ.Value) > 0.1f)
        {
            cfg.RotX.Value = rx;
            cfg.RotY.Value = ry;
            cfg.RotZ.Value = rz;
            applyTransform();
        }

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Reset Pos"))
        {
            cfg.TabletScale.Value = 1.0f;
            cfg.FontSize.Value = 18f;
            cfg.OffsetX.Value = -0.04f;
            cfg.OffsetY.Value = 0.08f;
            cfg.OffsetZ.Value = -0.02f;
            cfg.RotX.Value = 15f;
            cfg.RotY.Value = 90f;
            cfg.RotZ.Value = 180f;
            applyTransform();
        }
        if (GUILayout.Button("Close (F9)"))
            showMenu = false;
        GUILayout.EndHorizontal();

        GUILayout.EndVertical();
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 10000f));
    }
}
