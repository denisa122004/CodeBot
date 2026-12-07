using CodeBot.Core;
using NUnit.Framework;

namespace CodeBot.Tests
{
    /// <summary>Teste pentru editorul de program: adăugare, ștergere, validare, Repetă, compilare.</summary>
    public class ProgramModelTests
    {
        private static ProgramModel Make(string notation)
        {
            var p = new ProgramModel();
            p.SetBlocks(ProgramCompiler.ParseNotation(notation));
            return p;
        }

        [Test]
        public void AddRemoveAndClear()
        {
            var p = new ProgramModel();
            p.Add(CommandType.Forward);
            p.Add(CommandType.TurnLeft);
            p.Add(CommandType.Jump);
            Assert.AreEqual(3, p.Count);

            Assert.IsTrue(p.RemoveAt(1));
            Assert.AreEqual(CommandType.Jump, p[1].Type);

            Assert.IsTrue(p.RemoveLast());
            Assert.AreEqual(1, p.Count);

            p.Clear();
            Assert.AreEqual(0, p.Count);
            Assert.IsFalse(p.RemoveLast(), "Ștergerea din program gol nu trebuie să eșueze cu excepție.");
        }

        [Test]
        public void InsertAfterSelectionKeepsOrder()
        {
            var p = Make("F F");
            int at = p.Insert(CommandType.TurnRight, 1);
            Assert.AreEqual(1, at);
            Assert.AreEqual(CommandType.TurnRight, p[1].Type);
            Assert.AreEqual(3, p.Count);
        }

        [Test]
        public void ChangedEventIsRaised()
        {
            var p = new ProgramModel();
            int calls = 0;
            p.Changed += () => calls++;
            p.Add(CommandType.Forward);
            p.RemoveLast();
            p.Clear(); // gol: nu ar trebui să notifice
            Assert.AreEqual(2, calls);
        }

        [Test]
        public void EmptyProgramIsInvalid()
        {
            var r = new ProgramModel().Validate(CommandSet.All, 0);
            Assert.IsFalse(r.IsValid);
        }

        [Test]
        public void ValidRepeatCompilesToExpandedSteps()
        {
            var p = Make("F (L F)x3 J");
            Assert.IsTrue(p.Validate(CommandSet.All, 0).IsValid);
            var steps = ProgramCompiler.Compile(p);
            Assert.AreEqual(1 + 2 * 3 + 1, steps.Count);
            Assert.AreEqual(CommandType.TurnLeft, steps[1].Command);
            Assert.AreEqual(1, steps[1].Iteration);
            Assert.AreEqual(3, steps[6].Iteration);
            Assert.AreEqual(3, steps[6].IterationTotal);
            Assert.AreEqual(1, steps[1].RepeatBlockIndex, "Pașii din grup indică blocul Repetă.");
            Assert.AreEqual(CommandType.Jump, steps[7].Command);
            Assert.AreEqual(-1, steps[7].RepeatBlockIndex);
        }

        [Test]
        public void BlockCountingTreatsRepeatGroupAsOneBlock()
        {
            // Repetă(1) + F + R + F + L = 5, plus F final = 6
            var p = Make("(F R F L)x5 F");
            Assert.AreEqual(6, p.CountedBlocks);
            Assert.AreEqual(21, ProgramCompiler.CountExecutedSteps(p));
        }

        [Test]
        public void UnclosedRepeatIsRejected()
        {
            var p = new ProgramModel();
            p.Add(CommandType.RepeatStart);
            p.Add(CommandType.Forward);
            var r = p.Validate(CommandSet.All, 0);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(0, r.BlockIndex);
            StringAssert.Contains("nu este închis", r.Message);
        }

        [Test]
        public void EndWithoutStartIsRejected()
        {
            var p = new ProgramModel();
            p.Add(CommandType.Forward);
            p.Add(CommandType.RepeatEnd);
            var r = p.Validate(CommandSet.All, 0);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(1, r.BlockIndex);
        }

        [Test]
        public void NestedRepeatIsRejected()
        {
            var p = new ProgramModel();
            p.Add(CommandType.RepeatStart);
            p.Add(CommandType.RepeatStart);
            p.Add(CommandType.Forward);
            p.Add(CommandType.RepeatEnd);
            p.Add(CommandType.RepeatEnd);
            var r = p.Validate(CommandSet.All, 0);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(1, r.BlockIndex);
        }

        [Test]
        public void EmptyRepeatIsRejected()
        {
            var p = new ProgramModel();
            p.Add(CommandType.RepeatStart);
            p.Add(CommandType.RepeatEnd);
            Assert.IsFalse(p.Validate(CommandSet.All, 0).IsValid);
        }

        [Test]
        public void RepeatCountIsClampedBetween2And5()
        {
            var p = new ProgramModel();
            p.Add(CommandType.RepeatStart);
            Assert.AreEqual(ProgramModel.DefaultRepeat, p[0].RepeatCount);
            p.SetRepeatCount(0, 9);
            Assert.AreEqual(5, p[0].RepeatCount);
            p.SetRepeatCount(0, 1);
            Assert.AreEqual(2, p[0].RepeatCount);
            Assert.IsFalse(p.SetRepeatCount(0, 2), "Valoare neschimbată -> false.");
        }

        [Test]
        public void InvalidRepeatCountFromNotationIsRejected()
        {
            var p = Make("(F)x7");
            Assert.IsFalse(p.Validate(CommandSet.All, 0).IsValid);
        }

        [Test]
        public void LockedCommandIsRejected()
        {
            var p = Make("F J");
            var r = p.Validate(CommandSet.Forward | CommandSet.TurnLeft, 0);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(1, r.BlockIndex);
        }

        [Test]
        public void BlockLimitIsEnforced()
        {
            var p = Make("F F F F");
            Assert.IsTrue(p.Validate(CommandSet.All, 4).IsValid);
            Assert.IsFalse(p.Validate(CommandSet.All, 3).IsValid);
            Assert.IsTrue(p.Validate(CommandSet.All, 0).IsValid, "0 = fără limită");
        }

        [Test]
        public void TooManyExecutedStepsIsRejected()
        {
            // 5 * 45 = 225 pași > 200
            var notation = "(" + string.Join(" ", System.Linq.Enumerable.Repeat("W", 45)) + ")x5";
            var p = Make(notation);
            var r = p.Validate(CommandSet.All, 0);
            Assert.IsFalse(r.IsValid);
            StringAssert.Contains("200", r.Message);
        }

        [Test]
        public void IndentMarksBlocksInsideRepeat()
        {
            var p = Make("F (L F)x2 J");
            Assert.AreEqual(0, p.IndentOf(0));
            Assert.AreEqual(0, p.IndentOf(1)); // Repetă
            Assert.AreEqual(1, p.IndentOf(2));
            Assert.AreEqual(1, p.IndentOf(3));
            Assert.AreEqual(0, p.IndentOf(4)); // Sfârșit
            Assert.AreEqual(0, p.IndentOf(5));
        }

        [Test]
        public void HasOpenRepeatTracksUnclosedGroup()
        {
            var p = new ProgramModel();
            p.Add(CommandType.RepeatStart);
            Assert.IsTrue(p.HasOpenRepeat);
            p.Add(CommandType.Forward);
            p.Add(CommandType.RepeatEnd);
            Assert.IsFalse(p.HasOpenRepeat);
        }
    }
}
