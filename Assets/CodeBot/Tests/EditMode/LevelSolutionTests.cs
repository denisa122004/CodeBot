using System.Collections.Generic;
using CodeBot.Core;
using CodeBot.Data;
using CodeBot.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace CodeBot.Tests
{
    /// <summary>
    /// Verifică fiecare dintre cele 12 niveluri cu soluția documentată (Tools/levels.json):
    ///  - soluția este validă (comenzi permise, limită de blocuri, Repetă corect);
    ///  - soluția câștigă nivelul;
    ///  - nivelul nu poate fi câștigat ignorând celulele de energie;
    ///  - asset-ul LevelData generat coincide cu definiția JSON.
    /// </summary>
    public class LevelSolutionTests
    {
        private static LevelJsonFile _file;
        private static LevelJsonFile File => _file ?? (_file = LevelJson.Load());

        public static IEnumerable<int> LevelNumbers()
        {
            for (int i = 1; i <= 12; i++) yield return i;
        }

        private static LevelJsonEntry Entry(int number) => File.levels.Find(l => l.number == number);

        [Test]
        public void ThereAreTwelveLevelsInThreeZones()
        {
            Assert.AreEqual(12, File.levels.Count);
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(i + 1, File.levels[i].number);
                Assert.AreEqual(i / 4, File.levels[i].zone, $"Nivelul {i + 1} e în zona greșită.");
            }
        }

        [TestCaseSource(nameof(LevelNumbers))]
        public void SolutionIsValidAndWins(int number)
        {
            var e = Entry(number);
            Assert.IsNotNull(e, $"Lipsește nivelul {number}");
            Assert.IsFalse(string.IsNullOrWhiteSpace(e.solution), "Fiecare nivel are o soluție documentată.");
            var layout = e.BuildLayout();
            var program = new ProgramModel();
            program.SetBlocks(ProgramCompiler.ParseNotation(e.solution));

            var allowed = CommandInfo.ParseSet(e.commands);
            var validation = program.Validate(allowed, e.limit);
            Assert.IsTrue(validation.IsValid, $"Nivel {number}: soluție invalidă: {validation.Message}");

            var report = GridSimulator.Run(layout, program);
            Assert.AreEqual(StepResult.Win, report.Result,
                $"Nivel {number}: soluția nu câștigă ({report.Reason} după {report.StepsExecuted} pași, energie {report.Collected}).");
            Assert.AreEqual(layout.EnergyCells.Count, report.Collected);
        }

        [TestCaseSource(nameof(LevelNumbers))]
        public void LevelCannotBeWonWithoutEnergy(int number)
        {
            var e = Entry(number);
            var layout = e.BuildLayout();
            if (layout.EnergyCells.Count == 0)
            {
                Assert.Pass("Nivel fără celule de energie (tutorial).");
                return;
            }
            // Variantă a hărții fără energie: dacă destinația e accesibilă, robotul o poate atinge
            // fără celule. Pe harta reală, atingerea destinației fără energie NU trebuie să câștige.
            var sim = new GridSimulator(layout);
            // simulăm direct „teleportarea” pe destinație: verificăm regula de câștig
            Assert.IsFalse(sim.AllCollected);
            var bfsWin = ShortestWinIgnoringEnergy(layout);
            if (bfsWin != null)
            {
                var program = new ProgramModel();
                program.SetBlocks(bfsWin);
                var report = GridSimulator.Run(layout, program);
                Assert.AreNotEqual(StepResult.Win, report.Result,
                    $"Nivel {number}: drumul cel mai scurt spre destinație (fără energie) nu ar trebui să câștige.");
                Assert.AreEqual(FailReason.Incomplete, report.Reason);
            }
        }

        [TestCaseSource(nameof(LevelNumbers))]
        public void GeneratedAssetMatchesJson(int number)
        {
            var e = Entry(number);
            var asset = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/CodeBot/Generated/Levels/Level{number:00}.asset");
            if (asset == null)
            {
                Assert.Inconclusive("Asset-urile nu au fost încă generate (CodeBot ▸ Generează tot).");
                return;
            }
            CollectionAssert.AreEqual(e.map, asset.map, "Harta din asset diferă de JSON – rulează generatorul.");
            Assert.AreEqual(CommandInfo.ParseSet(e.commands), asset.allowedCommands);
            Assert.AreEqual(e.limit, asset.blockLimit);
            Assert.AreEqual(e.StartDirection, asset.startDirection);
            Assert.AreEqual(e.lasers.Count, asset.lasers.Count);
            Assert.DoesNotThrow(() => asset.BuildLayout());
        }

        /// <summary>
        /// BFS pe poziție/direcție/mecanisme (fără energie) care caută cel mai scurt drum până pe destinație,
        /// folosind simulatorul real. Returnează programul liniar sau null dacă destinația nu e accesibilă.
        /// </summary>
        private static List<ProgramBlock> ShortestWinIgnoringEnergy(LevelLayout layout)
        {
            var cmds = new[] { CommandType.Forward, CommandType.TurnLeft, CommandType.TurnRight, CommandType.Jump, CommandType.Interact, CommandType.Wait };
            var queue = new Queue<List<CommandType>>();
            var seen = new HashSet<string>();
            queue.Enqueue(new List<CommandType>());
            while (queue.Count > 0)
            {
                var path = queue.Dequeue();
                if (path.Count > 45) continue;
                foreach (var c in cmds)
                {
                    var next = new List<CommandType>(path) { c };
                    var sim = new GridSimulator(layout);
                    StepOutcome last = null;
                    foreach (var s in next) { last = sim.Step(s); if (last.Result != StepResult.Continue) break; }
                    if (last.Result != StepResult.Continue) continue; // eșec sau câștig cu toată energia
                    if (sim.Position == layout.Goal && !sim.AllCollected)
                    {
                        var blocks = new List<ProgramBlock>();
                        foreach (var s in next) blocks.Add(new ProgramBlock(s));
                        return blocks;
                    }
                    string key = $"{sim.Position}|{sim.Facing}|{sim.IsGroupToggled(0)}{sim.IsGroupToggled(1)}{sim.IsGroupToggled(2)}|{sim.Time % 12}|{sim.CollectedCount}";
                    if (seen.Add(key)) queue.Enqueue(next);
                }
            }
            return null;
        }
    }
}
