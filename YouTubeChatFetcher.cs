using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace InGameYoutubeChat;

public class ChatMsg
{
    public string id = "";
    public string author = "";
    public string text = "";
    public bool isOwner;
    public bool isMod;
    public bool isMember;
    public bool isVerified;
    public bool isSuperChat;
    public string superAmount = "";
    public bool isMemberJoin;
}

public class YouTubeChatFetcher : MonoBehaviour
{
    public List<ChatMsg> msgs = new();
    public string status = "OFFLINE";
    public string streamLabel = "";
    public int msgVersion;

    private Coroutine? loopCo;
    private readonly HashSet<string> seenIds = new();
    private readonly Queue<string> seenOrder = new();
    private string curCont = "";
    private int fakeIdx;
    private const string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    public void Connect(string rawInput)
    {
        if (loopCo != null)
        {
            StopCoroutine(loopCo);
            loopCo = null;
        }

        rawInput = (rawInput ?? "").Trim();
        if (rawInput.Length == 0)
        {
            status = "OFFLINE";
            streamLabel = "";
            msgVersion++;
            return;
        }

        curCont = "";
        seenIds.Clear();
        seenOrder.Clear();
        msgs.Clear();
        streamLabel = makeShortLabel(rawInput);
        status = "CONNECTING";
        msgVersion++;
        loopCo = StartCoroutine(RunChatLoop(rawInput));
    }

    public void Disconnect()
    {
        if (loopCo != null)
        {
            StopCoroutine(loopCo);
            loopCo = null;
        }

        curCont = "";
        status = "OFFLINE";
        msgVersion++;
    }

    public void AddFakeTestMsg()
    {
        fakeIdx++;
        var m = new ChatMsg
        {
            id = "fake_" + fakeIdx,
            author = "Test",
            text = "Olibobs is the best modder!"
        };

        pushMsg(m);
        if (status == "OFFLINE")
            status = "LIVE";
        msgVersion++;
    }

    private string makeShortLabel(string raw)
    {
        var s = raw.Trim();
        s = Regex.Replace(s, @"^https?://(www\.)?youtube\.com/", "", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"^https?://youtu\.be/", "", RegexOptions.IgnoreCase);
        if (s.Length > 28)
            s = s.Substring(0, 28);
        return s;
    }

    private string? grabDirectVideoId(string input)
    {
        if (Regex.IsMatch(input, @"^[A-Za-z0-9_-]{11}$"))
            return input;

        var m = Regex.Match(input, @"[?&]v=([A-Za-z0-9_-]{11})");
        if (m.Success)
            return m.Groups[1].Value;

        m = Regex.Match(input, @"youtu\.be/([A-Za-z0-9_-]{11})", RegexOptions.IgnoreCase);
        if (m.Success)
            return m.Groups[1].Value;

        m = Regex.Match(input, @"/live/([A-Za-z0-9_-]{11})", RegexOptions.IgnoreCase);
        if (m.Success)
            return m.Groups[1].Value;

        return null;
    }

    private string buildLiveUrl(string input)
    {
        var s = input.Trim();
        if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            s = s.TrimEnd('/');
            if (!s.EndsWith("/live", StringComparison.OrdinalIgnoreCase))
                s += "/live";
            return s;
        }

        if (s.StartsWith("@"))
            return "https://www.youtube.com/" + s.TrimEnd('/') + "/live";

        if (s.StartsWith("youtube.com/", StringComparison.OrdinalIgnoreCase) || s.StartsWith("www.youtube.com/", StringComparison.OrdinalIgnoreCase))
        {
            s = "https://" + s.TrimEnd('/');
            if (!s.EndsWith("/live", StringComparison.OrdinalIgnoreCase))
                s += "/live";
            return s;
        }

        return "https://www.youtube.com/@" + s.TrimEnd('/') + "/live";
    }

    private void setGetHeaders(UnityWebRequest req)
    {
        req.SetRequestHeader("User-Agent", ua);
        req.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
        req.SetRequestHeader("Cookie", "CONSENT=YES+cb");
    }

    private IEnumerator RunChatLoop(string rawInput)
    {
        while (true)
        {
            status = "CONNECTING";
            msgVersion++;

            var vid = grabDirectVideoId(rawInput);
            if (string.IsNullOrEmpty(vid))
            {
                var liveUrl = buildLiveUrl(rawInput);
                string html = "";
                using (var req = UnityWebRequest.Get(liveUrl))
                {
                    req.timeout = 15;
                    setGetHeaders(req);
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success)
                        html = req.downloadHandler.text ?? "";
                }

                if (html.Length == 0)
                {
                    status = "OFFLINE";
                    msgVersion++;
                    yield return new WaitForSeconds(10f);
                    continue;
                }

                var cm = Regex.Match(html, "<link[^>]+rel=\"canonical\"[^>]+href=\"https?://www\\.youtube\\.com/watch\\?v=([A-Za-z0-9_-]{11})\"", RegexOptions.IgnoreCase);
                if (cm.Success)
                {
                    vid = cm.Groups[1].Value;
                }
                else
                {
                    var hasLive = html.Contains("\"isLive\":true") || html.Contains("\"isLiveNow\":true");
                    if (hasLive)
                    {
                        var vm = Regex.Match(html, "\"videoId\"\\s*:\\s*\"([A-Za-z0-9_-]{11})\"");
                        if (vm.Success)
                            vid = vm.Groups[1].Value;
                    }
                }

                if (string.IsNullOrEmpty(vid))
                {
                    status = "OFFLINE";
                    msgVersion++;
                    yield return new WaitForSeconds(10f);
                    continue;
                }
            }

            string chatPage = "";
            using (var req = UnityWebRequest.Get("https://www.youtube.com/live_chat?is_popout=1&v=" + vid))
            {
                req.timeout = 15;
                setGetHeaders(req);
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                    chatPage = req.downloadHandler.text ?? "";
            }

            if (chatPage.Length == 0)
            {
                status = "ERROR";
                msgVersion++;
                yield return new WaitForSeconds(10f);
                continue;
            }

            var apiKeyMatch = Regex.Match(chatPage, "\"INNERTUBE_API_KEY\"\\s*:\\s*\"([^\"]+)\"");
            if (!apiKeyMatch.Success)
            {
                status = "OFFLINE";
                msgVersion++;
                yield return new WaitForSeconds(10f);
                continue;
            }

            var apiKey = apiKeyMatch.Groups[1].Value;
            var verMatch = Regex.Match(chatPage, "\"INNERTUBE_CLIENT_VERSION\"\\s*:\\s*\"([^\"]+)\"");
            var clientVer = verMatch.Success ? verMatch.Groups[1].Value : "2.20250101.00.00";

            curCont = "";
            var initJson = grabInitialDataJson(chatPage);
            if (!string.IsNullOrEmpty(initJson))
            {
                try
                {
                    var obj = JObject.Parse(initJson);
                    var conts = obj.SelectToken("contents.liveChatRenderer.continuations") as JArray;
                    var got = readContinuation(conts);
                    curCont = got.token;

                    var initActs = obj.SelectToken("contents.liveChatRenderer.actions") as JArray;
                    if (initActs != null)
                        parseActions(initActs);
                }
                catch (Exception ex)
                {
                    Plugin.Instance?.Log.WriteLine("init json parse err: " + ex.Message);
                }
            }

            if (string.IsNullOrEmpty(curCont))
            {
                var fallbackCont = Regex.Match(chatPage, "\"(?:invalidationContinuationData|timedContinuationData|reloadContinuationData)\"\\s*:\\s*\\{[^}]*\"continuation\"\\s*:\\s*\"([^\"]+)\"");
                if (fallbackCont.Success)
                    curCont = fallbackCont.Groups[1].Value;
            }

            if (string.IsNullOrEmpty(curCont))
            {
                status = "OFFLINE";
                msgVersion++;
                yield return new WaitForSeconds(10f);
                continue;
            }

            streamLabel = vid + "";
            var shortRaw = makeShortLabel(rawInput);
            if (shortRaw.StartsWith("@"))
                streamLabel = shortRaw;

            status = "LIVE";
            msgVersion++;

            var badCount = 0;
            var pollUrl = "https://www.youtube.com/youtubei/v1/live_chat/get_live_chat?key=" + Uri.EscapeDataString(apiKey);

            while (!string.IsNullOrEmpty(curCont))
            {
                var payloadObj = new JObject
                {
                    ["context"] = new JObject
                    {
                        ["client"] = new JObject
                        {
                            ["clientName"] = "WEB",
                            ["clientVersion"] = clientVer
                        }
                    },
                    ["continuation"] = curCont
                };

                var bodyBytes = Encoding.UTF8.GetBytes(payloadObj.ToString());
                var waitMs = 2500;
                var ok = false;

                using (var req = new UnityWebRequest(pollUrl, "POST"))
                {
                    req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.timeout = 15;
                    req.SetRequestHeader("Content-Type", "application/json");
                    req.SetRequestHeader("User-Agent", ua);
                    req.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        ok = true;
                        badCount = 0;
                        var respText = req.downloadHandler.text ?? "";
                        try
                        {
                            var root = JObject.Parse(respText);
                            var lc = root.SelectToken("continuationContents.liveChatContinuation");
                            if (lc != null)
                            {
                                var acts = lc["actions"] as JArray;
                                if (acts != null)
                                    parseActions(acts);

                                var next = readContinuation(lc["continuations"] as JArray);
                                curCont = next.token;
                                waitMs = next.timeoutMs;
                            }
                            else
                            {
                                curCont = "";
                            }
                        }
                        catch (Exception ex)
                        {
                            Plugin.Instance?.Log.WriteLine("poll parse err: " + ex.Message);
                            badCount++;
                        }
                    }
                    else
                    {
                        badCount++;
                    }
                }

                if (!ok && badCount > 3)
                {
                    status = "ERROR";
                    msgVersion++;
                    yield return new WaitForSeconds(5f);
                    break;
                }

                if (string.IsNullOrEmpty(curCont))
                {
                    status = "OFFLINE";
                    msgVersion++;
                    yield return new WaitForSeconds(10f);
                    break;
                }

                if (status != "LIVE")
                {
                    status = "LIVE";
                    msgVersion++;
                }

                var waitSec = Mathf.Clamp(waitMs / 1000f, 1.5f, 5.0f);
                yield return new WaitForSeconds(waitSec);
            }
        }
    }

    private string grabInitialDataJson(string html)
    {
        var markers = new[]
        {
            "window[\"ytInitialData\"] =",
            "window[\"ytInitialData\"]=",
            "var ytInitialData =",
            "var ytInitialData="
        };

        var start = -1;
        foreach (var mk in markers)
        {
            var idx = html.IndexOf(mk, StringComparison.Ordinal);
            if (idx >= 0)
            {
                start = html.IndexOf('{', idx + mk.Length);
                if (start >= 0)
                    break;
            }
        }

        if (start < 0)
            return "";

        var depth = 0;
        var inStr = false;
        var esc = false;

        for (var i = start; i < html.Length; i++)
        {
            var c = html[i];
            if (inStr)
            {
                if (esc)
                {
                    esc = false;
                }
                else if (c == '\\')
                {
                    esc = true;
                }
                else if (c == '"')
                {
                    inStr = false;
                }
                continue;
            }

            if (c == '"')
            {
                inStr = true;
            }
            else if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                    return html.Substring(start, i - start + 1);
            }
        }

        return "";
    }

    private (string token, int timeoutMs) readContinuation(JArray? arr)
    {
        if (arr == null || arr.Count == 0)
            return ("", 2500);

        var keys = new[]
        {
            "invalidationContinuationData",
            "timedContinuationData",
            "reloadContinuationData",
            "liveChatReplayContinuationData"
        };

        foreach (var entry in arr)
        {
            foreach (var k in keys)
            {
                var d = entry[k];
                if (d == null)
                    continue;

                var tok = d["continuation"]?.ToString() ?? "";
                if (tok.Length == 0)
                    continue;

                var ms = 2500;
                var msTok = d["timeoutMs"];
                if (msTok != null && int.TryParse(msTok.ToString(), out var parsed))
                    ms = parsed;

                return (tok, ms);
            }
        }

        return ("", 2500);
    }

    private void parseActions(JArray acts)
    {
        var added = false;
        foreach (var act in acts)
        {
            var item = act.SelectToken("addChatItemAction.item");
            if (item == null)
                continue;

            var txtR = item["liveChatTextMessageRenderer"];
            if (txtR != null)
            {
                var m = new ChatMsg
                {
                    id = txtR["id"]?.ToString() ?? "",
                    author = txtR.SelectToken("authorName.simpleText")?.ToString() ?? "viewer",
                    text = readRuns(txtR.SelectToken("message.runs") as JArray)
                };
                readBadges(txtR["authorBadges"] as JArray, m);
                if (pushMsg(m))
                    added = true;
                continue;
            }

            var paidR = item["liveChatPaidMessageRenderer"];
            if (paidR != null)
            {
                var m = new ChatMsg
                {
                    id = paidR["id"]?.ToString() ?? "",
                    author = paidR.SelectToken("authorName.simpleText")?.ToString() ?? "viewer",
                    text = readRuns(paidR.SelectToken("message.runs") as JArray),
                    isSuperChat = true,
                    superAmount = paidR.SelectToken("purchaseAmountText.simpleText")?.ToString() ?? ""
                };
                readBadges(paidR["authorBadges"] as JArray, m);
                if (pushMsg(m))
                    added = true;
                continue;
            }

            var stickR = item["liveChatPaidStickerRenderer"];
            if (stickR != null)
            {
                var m = new ChatMsg
                {
                    id = stickR["id"]?.ToString() ?? "",
                    author = stickR.SelectToken("authorName.simpleText")?.ToString() ?? "viewer",
                    text = "sent a Super Sticker",
                    isSuperChat = true,
                    superAmount = stickR.SelectToken("purchaseAmountText.simpleText")?.ToString() ?? ""
                };
                readBadges(stickR["authorBadges"] as JArray, m);
                if (pushMsg(m))
                    added = true;
                continue;
            }

            var memR = item["liveChatMembershipItemRenderer"];
            if (memR != null)
            {
                var txt = readRuns(memR.SelectToken("headerSubtext.runs") as JArray);
                if (txt.Length == 0)
                    txt = "joined the membership";
                var m = new ChatMsg
                {
                    id = memR["id"]?.ToString() ?? "",
                    author = memR.SelectToken("authorName.simpleText")?.ToString() ?? "viewer",
                    text = txt,
                    isMemberJoin = true,
                    isMember = true
                };
                readBadges(memR["authorBadges"] as JArray, m);
                if (pushMsg(m))
                    added = true;
            }
        }

        if (added)
            msgVersion++;
    }

    private string readRuns(JArray? runs)
    {
        if (runs == null)
            return "";

        var sb = new StringBuilder();
        foreach (var r in runs)
        {
            var t = r["text"]?.ToString();
            if (t != null)
            {
                sb.Append(t);
                continue;
            }

            var emoji = r["emoji"];
            if (emoji != null)
            {
                var sc = emoji["shortcuts"] as JArray;
                if (sc != null && sc.Count > 0)
                {
                    sb.Append(sc[0]?.ToString() ?? "");
                }
                else
                {
                    var lbl = emoji.SelectToken("image.accessibility.accessibilityData.label")?.ToString();
                    if (!string.IsNullOrEmpty(lbl))
                        sb.Append(':').Append(lbl).Append(':');
                }
            }
        }

        return sb.ToString();
    }

    private void readBadges(JArray? badges, ChatMsg m)
    {
        if (badges == null)
            return;

        foreach (var b in badges)
        {
            var br = b["liveChatAuthorBadgeRenderer"];
            if (br == null)
                continue;

            var iconType = br.SelectToken("icon.iconType")?.ToString() ?? "";
            if (iconType == "OWNER")
                m.isOwner = true;
            else if (iconType == "MODERATOR")
                m.isMod = true;
            else if (iconType == "VERIFIED")
                m.isVerified = true;

            if (br["customThumbnail"] != null)
                m.isMember = true;
        }
    }

    private bool pushMsg(ChatMsg m)
    {
        if (!string.IsNullOrEmpty(m.id))
        {
            if (seenIds.Contains(m.id))
                return false;

            seenIds.Add(m.id);
            seenOrder.Enqueue(m.id);
            while (seenOrder.Count > 500)
                seenIds.Remove(seenOrder.Dequeue());
        }

        msgs.Add(m);
        if (msgs.Count > 120)
            msgs.RemoveRange(0, msgs.Count - 120);

        return true;
    }
}
