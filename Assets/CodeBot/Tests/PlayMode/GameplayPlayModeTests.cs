using System.Collections;
using System.Collections.Generic;
using System.IO;
using CodeBot.Core;
using CodeBot.Game;
using CodeBot.Gameplay;
using CodeBot.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodeBot.Tests
{
    /// <summary>
    /// Teste în scena reală „Game”: nivelul e construit din prefaburi, robotul se mișcă animat,
    /// iar evenimentele (colectare, destinație, laser, cădere...) trebuie confirmate de trigger-ele Unity.
    /// Soluțiile sunt citite din Tools/levels.json (nu sunt incluse în build).
    /// </summary>
    public class GameplayPlayModeTests
    {
        [System.Serializable] private class LevelEntry { public int number; public string solution; }
        [System.Serializable] private class LevelFile { public List<LevelEntry> levels; }

        private static List<LevelEntry> LoadSolutions()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "levels.json"));
            return JsonUtility.FromJson<LevelFile>(File.ReadAllText(path)).levels;
        }

        private string _savedKey;

        [SetUp]
        public void SetUp()
        {
            // progresul real al jucătorului nu este atins de teste
            _savedKey = SaveSystem.Key;
            SaveSystem.Key = "CodeBot.Save.PlayModeTests";
            SaveSystem.ClearCacheForTests();
            SaveSystem.ResetProgress();
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(SaveSystem.Key);
            SaveSystem.Key = _savedKey;
            SaveSystem.ClearCacheForTests();
            Time.timeScale = 1f;
        }

        private static IEnumerator LoadLevel(int index)
        {
            GameSession.SetLevelWithoutLoading(index);
            var op = SceneManager.LoadSceneAsync(GameSession.GameScene);
            while (!op.isDone) yield return null;
            yield return null; // Start() pentru UI
            yield return null;
            Assert.IsNotNull(LevelController.Current, "LevelController lipsește din scena Game");
            Assert.AreEqual(index, LevelController.Current.LevelIndex);
        }

        private class Outcome { public bool Done, Won; public FailInfo Fail; public WinInfo Win; }

        private static IEnumerator RunUntilDone(LevelController c, Outcome o, float timeout)
        {
            c.Won += w => { o.Done = true; o.Won = true; o.Win = w; };
            c.Failed += f => { o.Done = true; o.Fail = f; };
            Assert.IsTrue(c.Execute(), "Execute() a refuzat programul");
            float t = 0f;
            while (!o.Done && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(o.Done, $"Programul nu s-a terminat în {timeout} s");
        }

        private static readonly int[] AllLevels = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };

        [UnityTest, Timeout(240000)]
        public IEnumerator SolutionWinsInRealScene([ValueSource(nameof(AllLevels))] int index)
        {
            var entry = LoadSolutions()[index];
            yield return LoadLevel(index);
            var c = LevelController.Current;
            c.Program.SetBlocks(ProgramCompiler.ParseNotation(entry.solution));
            c.SetSpeed(4f);
            var o = new Outcome();
            yield return RunUntilDone(c, o, 200f);
            Assert.IsTrue(o.Won, $"Nivelul {entry.number}: soluția a eșuat – {o.Fail.Title}: {o.Fail.Explanation}");
            Assert.AreEqual(c.Layout.EnergyCells.Count, c.CollectedShown, "Energia afișată nu corespunde");
            Debug.Log($"[PlayMode] Nivelul {entry.number}: câștig; evenimente fizice confirmate = {c.Sync.PhysicsCount}, rezervă = {c.Sync.FallbackCount}");
            Assert.AreEqual(0, c.Sync.FallbackCount, "Unele evenimente nu au fost confirmate de coliziunile/trigger-ele Unity");
            Assert.IsTrue(SaveSystem.IsCompleted(index), "Progresul nu a fost salvat");
            if (index < 11) Assert.IsTrue(SaveSystem.IsUnlocked(index + 1), "Nivelul următor nu a fost deblocat");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator GoalWithoutEnergyFails()
        {
            // Nivelul 3: dacă robotul ajunge la destinație fără energie, nivelul NU este câștigat.
            yield return LoadLevel(2);
            var c = LevelController.Current;
            // caută un program scurt care atinge destinația fără toate celulele: folosim simulatorul pur
            var program = FindGoalWithoutEnergy(c.Layout);
            Assert.IsNotNull(program, "Nu am găsit un traseu de test spre destinație");
            c.Program.SetBlocks(program);
            c.SetSpeed(4f);
            var o = new Outcome();
            yield return RunUntilDone(c, o, 120f);
            Assert.IsFalse(o.Won, "Nivelul a fost câștigat fără toate celulele de energie");
            Assert.AreEqual(FailReason.Incomplete, o.Fail.Reason);
            Assert.IsFalse(SaveSystem.IsCompleted(2));
        }

        /// <summary>BFS în simulator: un program (doar F/L/R) care oprește robotul pe destinație fără toată energia.</summary>
        private static List<ProgramBlock> FindGoalWithoutEnergy(LevelLayout layout)
        {
            var cmds = new[] { CommandType.Forward, CommandType.TurnLeft, CommandType.TurnRight };
            var queue = new Queue<List<CommandType>>();
            queue.Enqueue(new List<CommandType>());
            var seen = new HashSet<string>();
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (p.Count > 24) break;
                foreach (var cmd in cmds)
                {
                    var next = new List<CommandType>(p) { cmd };
                    var sim = new GridSimulator(layout);
                    bool dead = false;
                    foreach (var x in next) { var r = sim.Step(x); if (r.Result != StepResult.Continue) { dead = true; break; } }
                    if (dead) continue;
                    if (sim.Position == layout.Goal && sim.CollectedCount < layout.EnergyCells.Count)
                    {
                        var blocks = new List<ProgramBlock>();
                        foreach (var x in next) blocks.Add(new ProgramBlock(x));
                        return blocks;
                    }
                    string key = $"{sim.Position}{sim.Facing}{sim.CollectedCount}";
                    if (seen.Add(key)) queue.Enqueue(next);
                }
            }
            return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StopDuringRunResetsWorldAndKeepsProgram()
        {
            yield return LoadLevel(2);
            var c = LevelController.Current;
            var entry = LoadSolutions()[2];
            c.Program.SetBlocks(ProgramCompiler.ParseNotation(entry.solution));
            int blocks = c.Program.Count;
            var start = c.View.Robot.transform.position;
            Assert.IsTrue(c.Execute());
            Assert.IsFalse(c.Execute(), "A doua execuție simultană nu trebuie permisă");
            Assert.IsFalse(c.TryInsert(CommandType.Forward, -1), "Editarea trebuie blocată în timpul execuției");
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(c.Sim.Time, 0, "Simularea ar fi trebuit să avanseze");

            c.SetPaused(true);
            int t = c.Sim.Time;
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(RunState.Paused, c.State);
            Assert.AreEqual(t, c.Sim.Time, "Simularea nu trebuie să avanseze în pauză");
            c.SetPaused(false);
            yield return new WaitForSeconds(0.8f);

            c.StopAndReset();
            yield return null;
            Assert.AreEqual(RunState.Editing, c.State);
            Assert.AreEqual(0, c.Sim.Time);
            Assert.AreEqual(0, c.CollectedShown);
            Assert.AreEqual(blocks, c.Program.Count, "Programul trebuie păstrat după resetare");
            Assert.Less(Vector3.Distance(start, c.View.Robot.transform.position), 0.01f, "Robotul trebuie să revină la start");
            // după resetare, nicio colectare/trigger întârziat nu trebuie să modifice starea
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, c.CollectedShown);
            Assert.AreEqual(0, c.Sim.CollectedCount);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator InvalidRepeatIsRejectedBeforeRunning()
        {
            yield return LoadLevel(9); // nivelul 10 are „Repetă”
            var c = LevelController.Current;
            Assert.IsTrue(c.TryInsert(CommandType.RepeatStart, -1));
            Assert.IsTrue(c.TryInsert(CommandType.Forward, -1));
            Assert.IsFalse(c.Execute(), "Un grup „Repetă” neînchis nu trebuie executat");
            Assert.AreEqual(RunState.Editing, c.State);
            Assert.AreEqual(0, c.Attempts);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator IntroShownWhenMovingToNextLevel()
        {
            yield return LoadLevel(0);
            GameSession.PlayLevel(2);
            for (int i = 0; i < 30; i++) yield return null;
            OverlayPanel intro = null;
            foreach (var p in Object.FindObjectsByType<OverlayPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.name == "IntroPanel") intro = p;
            Assert.IsNotNull(intro);
            Assert.IsTrue(intro.IsVisible, "Prezentarea nivelului trebuie afișată și la trecerea de la un nivel la altul");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator MainMenuLoadsWithAllPanelsHidden()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.MenuScene);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu);
            Assert.IsFalse(OverlayPanel.AnyOpen, "Niciun panou modal nu trebuie să fie deschis la pornire");
            var font = Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include);
            foreach (var t in font) Assert.IsNotNull(t.font, $"Text fără font: {t.name}");
        }
    }
}
