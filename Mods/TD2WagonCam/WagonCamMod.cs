using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Il2CppAssets.Scripts.Controllers;
using Il2CppAssets.Scripts.Sim;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(TD2WagonCam.WagonCamMod), "TD2 Wagon Cam", "1.0.0", "Sebastian")]
[assembly: MelonGame("TTSK", "TrainDriver2")]

namespace TD2WagonCam
{
    public class WagonCamMod : MelonMod
    {
        internal static WagonCamMod Instance;

        // ---- Einstellungen (UserData/MelonPreferences.cfg, Kategorie "WagonCam") ----
        private MelonPreferences_Entry<KeyCode> _nextKey, _prevKey, _debugKey;
        private MelonPreferences_Entry<bool> _needCtrl, _needAlt, _needShift;
        private MelonPreferences_Entry<bool> _debugLog;
        private MelonPreferences_Entry<float> _mouseSensitivity;
        private MelonPreferences_Entry<KeyCode> _moveForward, _moveBack, _moveLeft, _moveRight;
        private MelonPreferences_Entry<float> _zoomSpeed, _orbitSpeed, _fastFactor, _minDistance;


        // ---- Zustand ----
        private bool _active;
        private readonly List<Vehicle> _train = new List<Vehicle>();   // Reihenfolge: hinter der Lok zuerst
        private int _index = -1;
        private Vehicle _loco;
        private Vehicle _target;
        private Transform _track;         // bewegtes Objekt des Wagens (Wurzel steht still)

        // Orbit-Kamera (relativ zum Wagen)
        private float _yaw = 150f, _pitch = 12f, _distance = 18f;
        private Vector3 _pivotLocal;      // Pivot im lokalen Raum des Wagens
        private float _baseDistance = 18f;
        private Vector3 _lastMouse;

        // gesicherte Pose der Spielkamera (lokal zum Parent), wird vor der Spiellogik zurückgesetzt
        private bool _applied;
        private Transform _camT;
        private Vector3 _savedLocalPos;
        private Quaternion _savedLocalRot;

        // Diagnose: nach Tastendruck 1-8 einen Frame später loggen
        private int _pendingViewLog = -1;
        private int _pendingViewLogFrame;

        public override void OnInitializeMelon()
        {
            Instance = this;
            var cat = MelonPreferences.CreateCategory("WagonCam", "Wagon Camera");
            _nextKey = cat.CreateEntry("NextWagonKey", KeyCode.W, "Taste: Kamera auf nächsten Wagen (weiter nach hinten)");
            _prevKey = cat.CreateEntry("PrevWagonKey", KeyCode.Q, "Taste: Kamera auf vorherigen Wagen (Richtung Lok)");
            _debugKey = cat.CreateEntry("DebugDumpKey", KeyCode.D, "Taste: Diagnose-Dump ins MelonLoader-Log");
            _needCtrl = cat.CreateEntry("RequireCtrl", true, "Strg muss gedrückt sein");
            _needAlt = cat.CreateEntry("RequireAlt", true, "Alt muss gedrückt sein");
            _needShift = cat.CreateEntry("RequireShift", false, "Shift muss gedrückt sein");
            _debugLog = cat.CreateEntry("DebugLog", true, "Kamera-Infos beim Drücken von 1-8 loggen");
            _mouseSensitivity = cat.CreateEntry("MouseSensitivity", 0.25f, "Maus-Empfindlichkeit der Wagenkamera (Rechtsklick ziehen)");

            _moveForward = cat.CreateEntry("MoveCloserKey", KeyCode.W, "Wagenkamera: näher ran");
            _moveBack = cat.CreateEntry("MoveAwayKey", KeyCode.S, "Wagenkamera: weiter weg");
            _moveLeft = cat.CreateEntry("OrbitLeftKey", KeyCode.A, "Wagenkamera: nach links um den Wagen");
            _moveRight = cat.CreateEntry("OrbitRightKey", KeyCode.D, "Wagenkamera: nach rechts um den Wagen");
            _zoomSpeed = cat.CreateEntry("ZoomSpeed", 8f, "Meter pro Sekunde für näher/weiter");
            _orbitSpeed = cat.CreateEntry("OrbitSpeed", 60f, "Grad pro Sekunde für links/rechts");
            _fastFactor = cat.CreateEntry("ShiftFactor", 3f, "Faktor mit gedrückter Shift-Taste");
            _minDistance = cat.CreateEntry("MinDistance", 1.5f, "Minimaler Abstand zum Wagen-Mittelpunkt (Meter)");

            LoggerInstance.Msg($"=== TD2 Wagon Cam geladen === Hotkeys: {Combo(_nextKey.Value)} = nächster Wagen, {Combo(_prevKey.Value)} = vorheriger Wagen, 1 = zurück in den Führerstand.");
        }

        private string Combo(KeyCode k)
        {
            var sb = new StringBuilder();
            if (_needCtrl.Value) sb.Append("Strg+");
            if (_needAlt.Value) sb.Append("Alt+");
            if (_needShift.Value) sb.Append("Shift+");
            return sb.Append(k).ToString();
        }

        private bool ModifiersHeld()
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            return ctrl == _needCtrl.Value && alt == _needAlt.Value && shift == _needShift.Value;
        }

        private bool ComboDown(KeyCode k) => Input.GetKeyDown(k) && ModifiersHeld();

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (_active) Deactivate("Szenenwechsel");
        }

        public override void OnUpdate()
        {
            RestoreGamePose();

            if (_debugLog.Value && !_active)
                foreach (var k in new[] { _nextKey.Value, _prevKey.Value })
                    if (Input.GetKeyDown(k))
                        LoggerInstance.Msg($"Taste {k} empfangen (Strg={Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)}, Alt={Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr)}, Shift={Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)})");

            if (ComboDown(_nextKey.Value)) Step(+1);
            else if (ComboDown(_prevKey.Value)) Step(-1);
            else if (ComboDown(_debugKey.Value)) DumpDiagnostics("Manueller Dump");

            for (int i = 1; i <= 8; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + i)) // nur die Zahlenreihe, NICHT der Nummernblock
                {
                    if (i == 1 && _active) Deactivate("Taste 1");
                    else if (_active) ApplyPreset(i);

                    if (_debugLog.Value) { _pendingViewLog = i; _pendingViewLogFrame = Time.frameCount + 2; }
                }
            }

            if (_pendingViewLog > 0 && Time.frameCount >= _pendingViewLogFrame)
            {
                DumpCamera($"Nach Taste {_pendingViewLog}");
                _pendingViewLog = -1;
            }

            if (_active) HandleOrbitInput();
        }

        public override void OnLateUpdate() => ApplyWagonPose();

        // ------------------------------------------------------------------
        // Wagen-Auswahl
        // ------------------------------------------------------------------
        private void Step(int dir)
        {
            if (!_active || !IsAlive(_loco))
            {
                if (!BuildTrain())
                {
                    LoggerInstance.Warning("Kein Zug mit Wagen gefunden.");
                    return;
                }
                _index = dir > 0 ? 0 : _train.Count - 1;
            }
            else
            {
                BuildTrain(); // Zug kann sich geändert haben (an-/abkuppeln)
                if (_train.Count == 0) { Deactivate("Keine Wagen mehr"); return; }
                _index = ((_index + dir) % _train.Count + _train.Count) % _train.Count;
            }

            SelectTarget(_train[_index]);
            _active = true;
            LoggerInstance.Msg($"Kamera auf Wagen {_index + 1}/{_train.Count}: {Describe(_target)}");
        }

        private bool BuildTrain()
        {
            _train.Clear();
            _loco = FindPlayerVehicle();
            if (_loco == null) return false;

            var sideFront = Walk(_loco, _loco.couplerFront);
            var sideRear = Walk(_loco, _loco.couplerRear);

            // Die Seite mit mehr Fahrzeugen gilt als "hinter der Lok"
            if (sideFront.Count > sideRear.Count) { _train.AddRange(sideFront); _train.AddRange(sideRear); }
            else { _train.AddRange(sideRear); _train.AddRange(sideFront); }

            if (_train.Count == 0)
            {
                // Fallback: nahe Fahrzeuge nach Entfernung
                var all = UnityEngine.Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
                var list = new List<(float, Vehicle)>();
                foreach (var v in all)
                {
                    if (v == null || v.Pointer == _loco.Pointer) continue;
                    float d = Vector3.Distance(v.transform.position, _loco.transform.position);
                    if (d < 400f) list.Add((d, v));
                }
                list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                foreach (var e in list) _train.Add(e.Item2);
            }
            return _train.Count > 0;
        }

        private static List<Vehicle> Walk(Vehicle start, ScrewCoupler firstCoupler)
        {
            var result = new List<Vehicle>();
            var seen = new HashSet<IntPtr> { start.Pointer };
            Vehicle prev = start;
            ScrewCoupler c = firstCoupler;
            for (int guard = 0; guard < 500 && c != null; guard++)
            {
                var other = c.connectedCoupler;
                if (other == null) break;
                Vehicle next = other.owner;
                if (next == null || seen.Contains(next.Pointer)) break;
                seen.Add(next.Pointer);
                result.Add(next);
                // am nächsten Fahrzeug den Kuppler nehmen, der NICHT zurück zeigt
                c = other.Pointer == SafePtr(next.couplerFront) ? next.couplerRear : next.couplerFront;
                prev = next;
            }
            return result;
        }

        private static IntPtr SafePtr(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase o) => o == null ? IntPtr.Zero : o.Pointer;

        private static Vehicle FindPlayerVehicle()
        {
            try
            {
                var pv = BaseVehicle.playerVehicle;
                if (pv != null)
                {
                    var v = pv.TryCast<Vehicle>();
                    if (v != null) return v;
                }
            }
            catch { }

            var all = UnityEngine.Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
            foreach (var v in all) if (v != null && v.controlledByPlayer) return v;

            var cam = Camera.main;
            if (cam == null) return null;
            Vehicle best = null; float bestD = float.MaxValue;
            foreach (var v in all)
            {
                if (v == null) continue;
                float d = Vector3.Distance(v.transform.position, cam.transform.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        private void SelectTarget(Vehicle v)
        {
            _target = v;
            // Pivot und Abstand aus den Renderer-Bounds des Wagens
            Bounds b = new Bounds(v.transform.position + Vector3.up * 2f, Vector3.one);
            bool init = false;
            foreach (var r in v.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || !r.enabled) continue;
                if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
            }
            _track = FindMovingTransform(v, b);
            _pivotLocal = _track.InverseTransformPoint(b.center);
            float len = Mathf.Max(b.extents.x, b.extents.z) * 2f;
            _baseDistance = Mathf.Clamp(len * 0.9f, 10f, 45f);
            if (!_active) { _distance = _baseDistance; _yaw = 150f; _pitch = 12f; }
        }

        /// <summary>Die Fahrzeug-Wurzel steht fest (z.B. bei y=-100); bewegt wird ein Kind wie "main".</summary>
        private static Transform FindMovingTransform(Vehicle v, Bounds b)
        {
            var main = v.transform.Find("main");
            if (main != null) return main;
            Transform best = null; float bestSize = -1f;
            foreach (var r in v.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null) continue;
                float size = r.bounds.size.sqrMagnitude;
                if (size > bestSize) { bestSize = size; best = r.transform; }
            }
            return best ?? v.transform;
        }

        private void Deactivate(string reason)
        {
            RestoreGamePose();
            _active = false;
            _target = null;
            _track = null;
            _index = -1;
            LoggerInstance.Msg($"Wagenkamera aus ({reason}).");
        }

        private static bool IsAlive(UnityEngine.Object o) => o != null && o.WasCollected == false && o;

        // ------------------------------------------------------------------
        // Orbit-Kamera
        // ------------------------------------------------------------------
        private void ApplyPreset(int key)
        {
            switch (key)
            {
                case 2: _yaw = 30f; _pitch = 10f; _distance = _baseDistance; break;          // vorne links schräg
                case 3: _yaw = 90f; _pitch = 5f; _distance = _baseDistance; break;           // Seite links
                case 4: _yaw = 150f; _pitch = 10f; _distance = _baseDistance; break;         // hinten links schräg
                case 5: _yaw = 180f; _pitch = 8f; _distance = _baseDistance * 0.8f; break;   // von hinten
                case 6: _yaw = 210f; _pitch = 10f; _distance = _baseDistance; break;         // hinten rechts schräg
                case 7: _yaw = 270f; _pitch = 5f; _distance = _baseDistance; break;          // Seite rechts
                case 8: _pitch = 60f; _distance = _baseDistance * 1.2f; break;               // von oben
            }
        }

        private void HandleOrbitInput()
        {
            Vector3 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(1)) _lastMouse = mouse;
            if (Input.GetMouseButton(1))
            {
                Vector3 d = mouse - _lastMouse;
                _yaw += d.x * _mouseSensitivity.Value;
                _pitch = Mathf.Clamp(_pitch - d.y * _mouseSensitivity.Value, -5f, 85f);
            }
            _lastMouse = mouse;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
                _distance = Mathf.Clamp(_distance * (1f - scroll * 0.1f), _minDistance.Value, 120f);

            // Nur ohne Strg/Alt, damit die Hotkeys (Strg+Alt+W usw.) nicht mitbewegen
            bool ctrlAlt = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
                        || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr);
            if (ctrlAlt) return;

            float dt = Time.unscaledDeltaTime;
            float fast = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? _fastFactor.Value : 1f;
            float zoom = 0f, orbit = 0f;
            if (Input.GetKey(_moveForward.Value)) zoom -= 1f;
            if (Input.GetKey(_moveBack.Value)) zoom += 1f;
            if (Input.GetKey(_moveLeft.Value)) orbit += 1f;
            if (Input.GetKey(_moveRight.Value)) orbit -= 1f;

            // näher am Wagen langsamer, weiter weg schneller
            float scale = Mathf.Clamp(_distance / 15f, 0.3f, 3f);
            _distance = Mathf.Clamp(_distance + zoom * _zoomSpeed.Value * scale * fast * dt, _minDistance.Value, 120f);
            _yaw += orbit * _orbitSpeed.Value * fast * dt;
        }

        private void ApplyWagonPose()
        {
            if (!_active) return;
            if (!IsAlive(_target) || !IsAlive(_track)) { Deactivate("Wagen nicht mehr vorhanden"); return; }

            var cam = Camera.main;
            if (cam == null) return;
            var t = cam.transform;

            if (!_applied || _camT == null || _camT.Pointer != t.Pointer)
            {
                _camT = t;
                _savedLocalPos = t.localPosition;
                _savedLocalRot = t.localRotation;
                _applied = true;
            }

            var wt = _track;
            Vector3 pivot = wt.TransformPoint(_pivotLocal);
            Quaternion basis = Quaternion.LookRotation(Vector3.ProjectOnPlane(wt.forward, Vector3.up).normalized, Vector3.up);
            Quaternion orbit = basis * Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pos = pivot - orbit * Vector3.forward * _distance;
            t.SetPositionAndRotation(pos, Quaternion.LookRotation(pivot - pos, Vector3.up));
        }

        /// <summary>Stellt die Kamera-Pose wieder her, die das Spiel zuletzt gesetzt hat, bevor die Spiellogik läuft.</summary>
        internal void RestoreGamePose()
        {
            if (!_applied) return;
            _applied = false;
            if (_camT == null) return;
            try
            {
                _camT.localPosition = _savedLocalPos;
                _camT.localRotation = _savedLocalRot;
            }
            catch { }
        }

        internal void AfterGameCameraLateUpdate() => ApplyWagonPose();


        // ------------------------------------------------------------------
        // Diagnose
        // ------------------------------------------------------------------
        private static string Describe(Component c)
        {
            if (c == null) return "<null>";
            return $"{c.gameObject.name} @ {c.transform.position}";
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 30; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        private void DumpCamera(string title)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== {title} (frame {Time.frameCount}) ===");
            var cam = Camera.main;
            if (cam == null) { sb.AppendLine("Camera.main = null"); LoggerInstance.Msg(sb.ToString()); return; }
            var t = cam.transform;
            sb.AppendLine($"Camera.main: {PathOf(t)}");
            sb.AppendLine($"  world pos {t.position} rot {t.eulerAngles} | local pos {t.localPosition} rot {t.localEulerAngles}");
            sb.AppendLine($"  fov {cam.fieldOfView} scene '{cam.gameObject.scene.name}'");
            sb.Append("  Komponenten: ");
            foreach (var mb in cam.GetComponents<MonoBehaviour>())
                if (mb != null) sb.Append($"{mb.GetIl2CppType().Name}({(mb.enabled ? "on" : "off")}) ");
            sb.AppendLine();

            var loco = FindPlayerVehicle();
            if (loco != null)
            {
                Vector3 rel = loco.transform.InverseTransformPoint(t.position);
                sb.AppendLine($"  relativ zur Lok '{loco.name}': {rel}  (Lok in Szene '{loco.gameObject.scene.name}')");
            }

            var cc = CameraController.instance;
            if (cc != null)
            {
                sb.AppendLine($"CameraController: {PathOf(cc.transform)} enabled={cc.enabled} freeCam={cc.freeCam} cab='{cc.cabName}' x={cc.x} y={cc.y}");
                if (cc.camera != null) sb.AppendLine($"  cc.camera: {PathOf(cc.camera.transform)} same as main={cc.camera.Pointer == cam.Pointer}");
                try
                {
                    var keys = cc._bindCameraKeys;
                    if (keys != null)
                    {
                        sb.Append("  _bindCameraKeys: ");
                        for (int i = 0; i < keys.Length; i++) sb.Append(keys[i]).Append(' ');
                        sb.AppendLine();
                    }
                }
                catch (Exception e) { sb.AppendLine("  _bindCameraKeys: " + e.Message); }
            }
            else sb.AppendLine("CameraController.instance = null");

            foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (c != null && c.enabled && c.gameObject.activeInHierarchy)
                    sb.AppendLine($"  aktive Kamera: {PathOf(c.transform)} depth={c.depth}");

            LoggerInstance.Msg(sb.ToString());
        }

        private void DumpDiagnostics(string title)
        {
            DumpCamera(title);
            var sb = new StringBuilder();
            var loco = FindPlayerVehicle();
            sb.AppendLine($"Spielerfahrzeug: {(loco == null ? "<keins>" : PathOf(loco.transform))}");
            if (loco != null)
            {
                sb.AppendLine($"  cabinScene='{loco.cabinScene}' driverCabA={(loco.driverCabA == null ? "-" : PathOf(loco.driverCabA.transform))}");
                var f = Walk(loco, loco.couplerFront);
                var r = Walk(loco, loco.couplerRear);
                sb.AppendLine($"  Front-Seite: {f.Count} Fahrzeuge, Heck-Seite: {r.Count} Fahrzeuge");
                foreach (var v in r) sb.AppendLine($"    R: {v.name} len={v.L} root={v.transform.position} main={(v.transform.Find("main") == null ? "-" : v.transform.Find("main").position.ToString())}");
                foreach (var v in f) sb.AppendLine($"    F: {v.name} len={v.L}");
            }
            LoggerInstance.Msg(sb.ToString());
        }
    }

    // Vor der Spiellogik die echte Kamera-Pose zurücksetzen, danach die Wagen-Pose anwenden.
    [HarmonyPatch(typeof(CameraController), nameof(CameraController.Update))]
    internal static class CameraControllerUpdatePatch
    {
        private static void Prefix() => WagonCamMod.Instance?.RestoreGamePose();
    }

    [HarmonyPatch(typeof(CameraController), nameof(CameraController.LateUpdate))]
    internal static class CameraControllerLateUpdatePatch
    {
        private static void Prefix() => WagonCamMod.Instance?.RestoreGamePose();
        private static void Postfix() => WagonCamMod.Instance?.AfterGameCameraLateUpdate();
    }
}
