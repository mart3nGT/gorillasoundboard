using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.XR;

namespace SoundboardPanel
{
    [BepInPlugin("com.yourname.soundboardpanel", "Soundboard Panel", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        const int Columns = 4;
        const float BtnW = 0.18f, BtnH = 0.07f, Gap = 0.02f;
        const float TouchDepth = 0.05f, Cooldown = 0.4f;

        class Btn
        {
            public GameObject Obj;
            public Renderer Rend;
            public AudioClip Clip;
            public float LastPlay;
        }

        readonly List<AudioClip> clips = new List<AudioClip>();
        readonly List<Btn> buttons = new List<Btn>();
        GameObject panel;
        AudioSource source;
        bool wasHeld;
        Color idle = new Color(0.15f, 0.15f, 0.2f), active = new Color(0.2f, 0.8f, 0.4f);

        void Start()
        {
            string dir = Path.Combine(Paths.PluginPath, "Soundboard");
            Directory.CreateDirectory(dir);
            StartCoroutine(LoadAll(dir));
        }

        IEnumerator LoadAll(string dir)
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLower();
                AudioType type;
                if (ext == ".wav") type = AudioType.WAV;
                else if (ext == ".mp3") type = AudioType.MPEG;
                else if (ext == ".ogg") type = AudioType.OGGVORBIS;
                else continue;

                using (var req = UnityWebRequestMultimedia.GetAudioClip("file:///" + f.Replace("\\", "/"), type))
                {
                    yield return req.SendWebRequest();
                    if (req.isNetworkError || req.isHttpError) { Logger.LogWarning("Failed: " + f); continue; }
                    var clip = DownloadHandlerAudioClip.GetContent(req);
                    clip.name = Path.GetFileNameWithoutExtension(f);
                    clips.Add(clip);
                }
            }
            Logger.LogInfo("Loaded " + clips.Count + " sounds");
        }

        void Update()
        {
            if (Player.Instance == null) return;

            bool held = false;
            var dev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (dev.isValid) dev.TryGetFeatureValue(CommonUsages.secondaryButton, out held); // B button

            if (held && !wasHeld) OpenPanel();
            if (!held && wasHeld) ClosePanel();
            wasHeld = held;

            if (panel != null) CheckTouch(dev);
        }

        void OpenPanel()
        {
            if (clips.Count == 0) return;
            if (panel != null) Destroy(panel);
            buttons.Clear();

            Transform head = Camera.main.transform;
            Vector3 pos = head.position + head.forward * 0.6f + Vector3.down * 0.05f;

            panel = new GameObject("SoundboardPanel");
            panel.transform.position = pos;
            panel.transform.rotation = Quaternion.LookRotation(pos - head.position, Vector3.up);

            source = panel.AddComponent<AudioSource>();
            source.spatialBlend = 0f;

            int rows = Mathf.CeilToInt(clips.Count / (float)Columns);
            float totalW = Columns * BtnW + (Columns - 1) * Gap;
            float totalH = rows * BtnH + (rows - 1) * Gap;

            // backdrop
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(panel.transform, false);
            bg.transform.localScale = new Vector3(totalW + 0.06f, totalH + 0.06f, 0.01f);
            bg.transform.localPosition = new Vector3(0, 0, 0.02f);
            Tint(bg.GetComponent<Renderer>(), new Color(0.05f, 0.05f, 0.08f));

            for (int i = 0; i < clips.Count; i++)
            {
                int r = i / Columns, c = i % Columns;
                float x = -totalW / 2f + BtnW / 2f + c * (BtnW + Gap);
                float y = totalH / 2f - BtnH / 2f - r * (BtnH + Gap);

                var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(o.GetComponent<Collider>());
                o.transform.SetParent(panel.transform, false);
                o.transform.localScale = new Vector3(BtnW, BtnH, 0.01f);
                o.transform.localPosition = new Vector3(x, y, 0);
                var rend = o.GetComponent<Renderer>();
                Tint(rend, idle);

                var labelObj = new GameObject("Label");
                labelObj.transform.SetParent(panel.transform, false);
                labelObj.transform.localPosition = new Vector3(x, y, -0.008f);
                var tm = labelObj.AddComponent<TextMesh>();
                tm.text = Shorten(clips[i].name, 12);
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.characterSize = 0.012f;
                tm.fontSize = 40;
                tm.color = Color.white;

                buttons.Add(new Btn { Obj = o, Rend = rend, Clip = clips[i], LastPlay = -10f });
            }
        }

        void ClosePanel()
        {
            if (panel != null) Destroy(panel);
            panel = null;
            buttons.Clear();
        }

        void CheckTouch(InputDevice dev)
        {
            Vector3 hand = Player.Instance.rightControllerTransform.position;
            Vector3 local = panel.transform.InverseTransformPoint(hand);

            foreach (var b in buttons)
            {
                Vector3 p = b.Obj.transform.localPosition;
                bool inside = Mathf.Abs(local.x - p.x) < BtnW / 2f
                           && Mathf.Abs(local.y - p.y) < BtnH / 2f
                           && Mathf.Abs(local.z) < TouchDepth;

                Tint(b.Rend, inside ? active : idle);

                if (inside && Time.time - b.LastPlay > Cooldown)
                {
                    b.LastPlay = Time.time;
                    source.PlayOneShot(b.Clip);
                    if (dev.isValid) dev.SendHapticImpulse(0, 0.3f, 0.05f);
                }
            }
        }

        static void Tint(Renderer r, Color c)
        {
            if (r.material.shader.name != "Sprites/Default")
                r.material.shader = Shader.Find("Sprites/Default");
            r.material.color = c;
        }

        static string Shorten(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + ".";
    }
}
