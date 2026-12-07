using System.Collections.Generic;
using CodeBot.Core;
using NUnit.Framework;
using UnityEngine;

namespace CodeBot.Tests
{
    /// <summary>Teste pentru regulile de pe grilă: mers, rotiri, salt, porți, poduri, lasere, energie.</summary>
    public class SimulatorRulesTests
    {
        private static LevelLayout L(Direction dir, params string[] rows) => LevelLayout.Parse(rows, dir, null);

        private static LevelLayout L(Direction dir, LaserTiming[] lasers, params string[] rows) => LevelLayout.Parse(rows, dir, lasers);

        private static RunReport Run(LevelLayout layout, string notation)
        {
            var p = new ProgramModel();
            p.SetBlocks(ProgramCompiler.ParseNotation(notation));
            return GridSimulator.Run(layout, p);
        }

        [Test]
        public void ForwardReachesGoal()
        {
            var r = Run(L(Direction.East, "S..G"), "F F F");
            Assert.AreEqual(StepResult.Win, r.Result);
        }

        [Test]
        public void ProgramEndingEarlyFailsWithNotAtGoal()
        {
            var r = Run(L(Direction.East, "S..G"), "F");
            Assert.AreEqual(StepResult.Fail, r.Result);
            Assert.AreEqual(FailReason.NotAtGoal, r.Reason);
        }

        [Test]
        public void TurnsAreRelativeToFacing()
        {
            var sim = new GridSimulator(L(Direction.North, "...", ".S.", "..G"));
            sim.Step(CommandType.TurnRight);
            Assert.AreEqual(Direction.East, sim.Facing);
            sim.Step(CommandType.TurnRight);
            Assert.AreEqual(Direction.South, sim.Facing);
            sim.Step(CommandType.TurnLeft);
            Assert.AreEqual(Direction.East, sim.Facing);
            Assert.AreEqual(new Vector2Int(1, 1), sim.Position, "Rotirea nu mută robotul.");
        }

        [Test]
        public void WallBlocksForward()
        {
            var r = Run(L(Direction.East, "S#G"), "F");
            Assert.AreEqual(FailReason.Obstacle, r.Reason);
            Assert.AreEqual(new Vector2Int(0, 0), r.FinalPosition, "Robotul rămâne pe loc când se lovește.");
        }

        [Test]
        public void WalkingIntoVoidAndWaterFalls()
        {
            Assert.AreEqual(FailReason.Fall, Run(L(Direction.East, "S_G"), "F").Reason);
            Assert.AreEqual(FailReason.Water, Run(L(Direction.East, "S~G"), "F").Reason);
            Assert.AreEqual(FailReason.Fall, Run(L(Direction.West, "S.G"), "F").Reason, "Ieșirea de pe hartă = cădere.");
        }

        [Test]
        public void JumpCrossesGapWaterAndLowObstacle()
        {
            Assert.AreEqual(StepResult.Win, Run(L(Direction.East, "S_G"), "J").Result);
            Assert.AreEqual(StepResult.Win, Run(L(Direction.East, "S~G"), "J").Result);
            Assert.AreEqual(StepResult.Win, Run(L(Direction.East, "SoG"), "J").Result);
        }

        [Test]
        public void JumpCannotPassWallsConsolesOrClosedGates()
        {
            Assert.AreEqual(FailReason.JumpBlocked, Run(L(Direction.East, "S#G"), "J").Reason);
            Assert.AreEqual(FailReason.JumpBlocked, Run(L(Direction.East, "S1G"), "J").Reason);
            Assert.AreEqual(FailReason.JumpBlocked, Run(L(Direction.East, "SAG"), "J").Reason);
        }

        [Test]
        public void JumpCannotLandOnObstacleAndFallsIntoWideGap()
        {
            Assert.AreEqual(FailReason.Obstacle, Run(L(Direction.East, "S.o.G"), "J").Reason);
            Assert.AreEqual(FailReason.Water, Run(L(Direction.East, "S~~G"), "J").Reason);
        }

        [Test]
        public void ConsoleOpensGate()
        {
            //  S . A G
            //  # 1 # #
            var layout = L(Direction.East, "S.AG", "#1##");
            Assert.AreEqual(FailReason.Obstacle, Run(layout, "F F").Reason, "Poarta închisă blochează.");
            Assert.AreEqual(StepResult.Win, Run(layout, "F R I L F F").Result);
        }

        [Test]
        public void ConsoleTogglesEveryTime()
        {
            var layout = L(Direction.East, "S.AG", "#1##");
            Assert.AreEqual(FailReason.Obstacle, Run(layout, "F R I I L F F").Reason, "A doua activare închide poarta la loc.");
        }

        [Test]
        public void InteractWithoutConsoleConsumesStepOnly()
        {
            var sim = new GridSimulator(L(Direction.East, "S.G"));
            var o = sim.Step(CommandType.Interact);
            Assert.IsTrue(o.Has(SimEventType.InteractNothing));
            Assert.AreEqual(1, sim.Time);
            Assert.AreEqual(StepResult.Continue, o.Result);
        }

        [Test]
        public void ConsoleRefusesToCloseGateOnRobot()
        {
            // robotul stă pe poarta deschisă 'a' și activează consola 1 din fața lui
            var layout = L(Direction.East, "Sa1", "G..");
            var sim = new GridSimulator(layout);
            sim.Step(CommandType.Forward);
            var o = sim.Step(CommandType.Interact);
            Assert.IsTrue(o.Has(SimEventType.InteractRefused));
            Assert.IsTrue(sim.IsGateOpen(new Vector2Int(1, 0)));
        }

        [Test]
        public void BridgeTogglesBetweenFloorAndHole()
        {
            // pod X retras la început; consola 1 (în fața robotului după primul pas) îl extinde
            var layout = L(Direction.East, "S.1", "#XG");
            Assert.AreEqual(FailReason.Fall, Run(layout, "F R F").Reason);
            Assert.AreEqual(StepResult.Win, Run(layout, "F I R F L F").Result);
        }

        [Test]
        public void RetractingBridgeUnderRobotMakesItFall()
        {
            // robotul stă pe podul extins x și îl retrage cu consola 1 din fața lui
            var layout = L(Direction.East, "Sx1", "G..");
            var r = Run(layout, "F I");
            Assert.AreEqual(FailReason.Fall, r.Reason);
        }

        [Test]
        public void EnergyIsCollectedOnceAndRequiredForGoal()
        {
            var layout = L(Direction.East, "Se.G");
            var sim = new GridSimulator(layout);
            var o1 = sim.Step(CommandType.Forward);
            Assert.IsTrue(o1.Has(SimEventType.Collected));
            sim.Step(CommandType.TurnLeft); sim.Step(CommandType.TurnLeft);
            sim.Step(CommandType.Forward);
            sim.Step(CommandType.TurnLeft); sim.Step(CommandType.TurnLeft);
            var o2 = sim.Step(CommandType.Forward);
            Assert.IsFalse(o2.Has(SimEventType.Collected), "A doua trecere nu mai colectează.");
            Assert.AreEqual(1, sim.CollectedCount);
        }

        [Test]
        public void GoalWithoutEnergyDoesNotWin()
        {
            // destinația e pe drum, celula de energie după ea
            var layout = L(Direction.East, "S.Ge");
            var r = Run(layout, "F F");
            Assert.AreEqual(FailReason.Incomplete, r.Reason);
            var r2 = Run(layout, "F F F L L F");
            Assert.AreEqual(StepResult.Win, r2.Result);
        }

        [Test]
        public void JumpingOverEnergyDoesNotCollectIt()
        {
            var r = Run(L(Direction.East, "Se.G"), "J F");
            Assert.AreEqual(FailReason.Incomplete, r.Reason);
            Assert.AreEqual(0, r.Collected);
        }

        [Test]
        public void TeleporterMovesRobotToPartnerKeepingDirection()
        {
            // T pe rândul de sus, pereche jos; destinația lângă perechea de jos
            var layout = L(Direction.East, "ST__", "__TG");
            var sim = new GridSimulator(layout);
            var o = sim.Step(CommandType.Forward);
            Assert.IsTrue(o.Has(SimEventType.Teleported));
            Assert.AreEqual(new Vector2Int(2, 1), sim.Position);
            Assert.AreEqual(Direction.East, sim.Facing);
            Assert.AreEqual(StepResult.Win, sim.Step(CommandType.Forward).Result);
        }

        [Test]
        public void LaserTimingFormula()
        {
            var t = new LaserTiming('L', 4, 2, 0);
            var expected = new[] { true, true, false, false, true, true, false, false };
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], t.IsActiveAt(i), $"t={i}");
            var t2 = new LaserTiming('M', 3, 1, 1); // activ la t = 2, 5, 8
            Assert.IsTrue(t2.IsActiveAt(2)); Assert.IsFalse(t2.IsActiveAt(3)); Assert.IsTrue(t2.IsActiveAt(5));
        }

        [Test]
        public void EnteringActiveLaserFails()
        {
            // laser activ la t=0 (înainte de primul pas): intrarea în el la pasul 1 e interzisă
            var layout = L(Direction.East, new[] { new LaserTiming('L', 4, 2, 0) }, "SL.G");
            var r = Run(layout, "F");
            Assert.AreEqual(FailReason.Laser, r.Reason);
        }

        [Test]
        public void LaserTurningOnUnderRobotFails()
        {
            // laser stins la t=0 și t=1, aprins la t=2: robotul intră la pasul 1 și așteaptă -> lovit la pasul 2
            var layout = L(Direction.East, new[] { new LaserTiming('L', 4, 2, 2) }, "SL.G");
            var sim = new GridSimulator(layout);
            Assert.AreEqual(StepResult.Continue, sim.Step(CommandType.Forward).Result);
            var o = sim.Step(CommandType.Wait);
            Assert.AreEqual(FailReason.Laser, o.Reason);
        }

        [Test]
        public void WaitingLetsRobotPassLaser()
        {
            // activ la t=0,1 ; stins la t=2,3
            var layout = L(Direction.East, new[] { new LaserTiming('L', 4, 2, 0) }, "SL.G");
            Assert.AreEqual(StepResult.Fail, Run(layout, "F F F").Result);
            Assert.AreEqual(StepResult.Win, Run(layout, "W W F F F").Result);
        }

        [Test]
        public void JumpingThroughActiveLaserFails()
        {
            var layout = L(Direction.East, new[] { new LaserTiming('L', 2, 1, 0) }, "SL.G");
            // t=0 activ: saltul trece prin el -> lovit
            Assert.AreEqual(FailReason.Laser, Run(layout, "J").Reason);
            // după un pas (t=1 stins) saltul trece
            Assert.AreEqual(StepResult.Win, Run(layout, "W J F").Result);
        }

        [Test]
        public void SameProgramGivesSameResult()
        {
            var layout = L(Direction.East, new[] { new LaserTiming('L', 3, 1, 1) }, "S.L.e", "####.", "G...." );
            var p = new ProgramModel();
            p.SetBlocks(ProgramCompiler.ParseNotation("F F F F R F R F F F F"));
            var a = GridSimulator.Run(layout, p);
            var b = GridSimulator.Run(layout, p);
            Assert.AreEqual(a.Result, b.Result);
            Assert.AreEqual(a.Reason, b.Reason);
            Assert.AreEqual(a.StepsExecuted, b.StepsExecuted);
            Assert.AreEqual(a.FinalPosition, b.FinalPosition);
        }

        [Test]
        public void ResetRestoresInitialState()
        {
            var layout = L(Direction.East, "Se1", "AXG");
            var sim = new GridSimulator(layout);
            sim.Step(CommandType.Forward);
            sim.Step(CommandType.Interact);
            Assert.AreEqual(1, sim.CollectedCount);
            Assert.IsTrue(sim.IsGroupToggled(0));
            sim.Reset();
            Assert.AreEqual(layout.Start, sim.Position);
            Assert.AreEqual(Direction.East, sim.Facing);
            Assert.AreEqual(0, sim.Time);
            Assert.AreEqual(0, sim.CollectedCount);
            Assert.IsFalse(sim.IsGroupToggled(0));
            Assert.IsFalse(sim.Finished);
        }

        [Test]
        public void ParserRejectsBadMaps()
        {
            Assert.Throws<System.FormatException>(() => LevelLayout.Parse(new List<string> { "..G" }, Direction.East, null));
            Assert.Throws<System.FormatException>(() => LevelLayout.Parse(new List<string> { "S.." }, Direction.East, null));
            Assert.Throws<System.FormatException>(() => LevelLayout.Parse(new List<string> { "SLG" }, Direction.East, null));
            Assert.Throws<System.FormatException>(() => LevelLayout.Parse(new List<string> { "STG" }, Direction.East, null));
            Assert.Throws<System.FormatException>(() => LevelLayout.Parse(new List<string> { "S?G" }, Direction.East, null));
        }
    }
}
