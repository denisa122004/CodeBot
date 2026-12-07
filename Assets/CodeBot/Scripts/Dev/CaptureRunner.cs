using System.Collections;
using System.Collections.Generic;
using System.IO;
using CodeBot.Core;
using CodeBot.Game;
using CodeBot.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CodeBot.Dev
{
    /// <summary>
    /// Instrument de verificare (nu face parte din joc): pornit DOAR cu argumentul
    /// <c>-codebotCapture &lt;folder&gt;</c>, parcurge automat meniul și câteva niveluri și salvează capturi
    /// de ecran reale (PNG), folosite pentru verificarea vizuală și pentru documentație.
    ///
    /// Argumente opționale:
    ///   -codebotLevels 1,5,9,12          nivelurile capturate (implicit toate)
    ///   -codebotSolutions &lt;levels.json&gt;  fișierul cu soluții (Tools/levels.json); soluțiile NU sunt incluse în build
    ///
    /// Progresul jucătorului nu este afectat: se folosește o cheie de salvare separată.
    /// </summary>
    public class CaptureRunner : MonoBehaviour
    {
        [System.Serializable] private class Entry { public int number; public string solution; }
        [System.Serializable] private class FileData { public List<Entry> levels; }

        private string _dir;
        private List<int> _levels = new List<int>();
        private Dictionary<int, string> _solutions = new Dictionary<int, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("-codebotCapture");
            if (string.IsNullOrEmpty(dir)) return;
            SaveSystem.Key = "CodeBot.Save.Capture";
            SaveSystem.ClearCacheForTests();
            var go = new GameObject("CaptureRunner");
            DontDestroyOnLoad(go);
            var r = go.AddComponent<CaptureRunner>();
            r._dir = dir;
        }

        private static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            string lv = Arg("-codebotLevels");
            if (!string.IsNullOrEmpty(lv)) foreach (var s in lv.Split(',')) _levels.Add(int.Parse(s.Trim()));
            else for (int i = 1; i <= 12; i++) _levels.Add(i);
            string sol = Arg("-codebotSolutions");
            if (!string.IsNullOrEmpty(sol) && File.Exists(sol))
                foreach (var e in JsonUtility.FromJson<FileData>(File.ReadAllText(sol)).levels) _solutions[e.number] = e.solution;

            string res = $"{Screen.width}x{Screen.height}";
            yield return Wait(2.5f);
            yield return Shot($"menu_{res}");
            Click("Levels");
            yield return Wait(1f);
            yield return Shot($"menu_levels_{res}");
            Click("Back");
            Click("HowTo");
            yield return Wait(1f);
            yield return Shot($"menu_howto_{res}");
            Click("Close");
            Click("Settings");
            yield return Wait(1f);
            yield return Shot($"menu_settings_{res}");

            foreach (int n in _levels)
            {
                GameSession.PlayLevel(n - 1);
                yield return Wait(2.5f);
                yield return Shot($"level{n:00}_intro_{res}");
                Click("Start");
                yield return Wait(1f);
                yield return Shot($"level{n:00}_map_{res}");
                var c = LevelController.Current;
                if (c == null || !_solutions.TryGetValue(n, out var notation)) continue;

                c.Program.SetBlocks(ProgramCompiler.ParseNotation(notation));
                bool done = false;
                c.Won += _ => done = true;
                c.Failed += _ => done = true;
                yield return Wait(0.5f);
                yield return Shot($"level{n:00}_program_{res}");
                c.Execute();
                // captură la jumătatea execuției
                int half = Mathf.Max(1, c.TotalSteps / 2);
                float t = 0;
                while (!done && c.CurrentStepNumber < half && t < 120f) { t += Time.unscaledDeltaTime; yield return null; }
                yield return Wait(0.25f);
                yield return Shot($"level{n:00}_running_{res}");
                c.SetSpeed(4f);
                t = 0;
                while (!done && t < 180f) { t += Time.unscaledDeltaTime; yield return null; }
                yield return Wait(1.2f);
                yield return Shot($"level{n:00}_result_{res}");
                Debug.Log($"[Capture] Nivelul {n}: fallback={c.Sync.FallbackCount}, physics={c.Sync.PhysicsCount}");
            }
            PlayerPrefs.DeleteKey(SaveSystem.Key);
            Debug.Log("[Capture] Gata.");
            Application.Quit();
        }

        private static IEnumerator Wait(float s)
        {
            float t = 0;
            while (t < s) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var path = Path.Combine(_dir, name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("[Capture] " + path);
        }

        /// <summary>Apasă primul buton activ cu numele dat (ca un click real pe buton).</summary>
        private static void Click(string name)
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b.name != name || !b.isActiveAndEnabled || !b.interactable) continue;
                b.onClick.Invoke();
                return;
            }
            Debug.LogWarning("[Capture] Butonul nu a fost găsit: " + name);
        }
    }
}
