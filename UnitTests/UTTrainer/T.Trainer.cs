using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using NN.Data;
using NN.Solver;
using NN.Trainer;

namespace UnitTests.UTTrainer
{
    [TestClass]
    public class UT_Trainer
    {
        #region -> Span overloads of the solver
        [TestMethod]
        public void SpanOverloads_MatchSignalVersions()
        {
            NeuroNetwork a = new NeuroNetwork(6, 5, 3);
            NeuroNetwork b = new NeuroNetwork(6, 5, 3);
            a.Seed(4);
            b.Seed(4);

            Random rnd = new Random(8);
            for (int step = 0; step < 200; step++)
            {
                double[] x = Enumerable.Range(0, 6).Select(_ => rnd.NextDouble()).ToArray();
                double[] t = Enumerable.Range(0, 3).Select(_ => rnd.NextDouble()).ToArray();

                a.Train(x.Select((v, i) => new NeuroSignal(i, v)).ToList(), t, 0.3);
                b.Train(x, t, 0.3);
            }

            double[] probe = { 0.1, 0.9, 0.3, 0.5, 0.7, 0.2 };
            a.ProcessData(probe.Select((v, i) => new NeuroSignal(i, v)).ToList());
            b.ProcessData(probe);

            CollectionAssert.AreEqual(
                a.SynapticKnobs.Select(k => k.Value).ToArray(),
                b.SynapticKnobs.Select(k => k.Value).ToArray());
        }

        [TestMethod]
        public void SpanOverloads_RejectWrongLengths()
        {
            NeuroNetwork n = new NeuroNetwork(3, 2, 2);
            Assert.ThrowsExactly<ArgumentException>(() => n.ProcessData(new double[4]));
            Assert.ThrowsExactly<ArgumentException>(() => n.Train(new double[3], new double[3], 0.1));
        }
        #endregion


        #region -> Command line
        [TestMethod]
        public void CommandLine_ParsesOptions()
        {
            CommandLine cl = new CommandLine(new[] { "train", "--res", "28", "--layers", "100, 50", "--lr", "0.25" });

            Assert.AreEqual("train", cl.Command);
            Assert.AreEqual(28, cl.GetInt("res", 16));
            CollectionAssert.AreEqual(new[] { 100, 50 }, cl.GetIntList("layers", null));
            Assert.AreEqual(0.25, cl.GetDouble("lr", 0.1));
            Assert.AreEqual(5, cl.GetInt("epochs", 5));
            Assert.AreEqual(WeightInit.Uniform, new CommandLine(new[] { "x", "--init", "uniform" }).GetEnum("init", WeightInit.ScaledNormal));
            cl.EnsureAllUsed();
        }

        [TestMethod]
        public void CommandLine_ReportsTypos()
        {
            CommandLine cl = new CommandLine(new[] { "train", "--epoch", "5" });
            cl.GetInt("epochs", 5);

            UsageException ex = Assert.ThrowsExactly<UsageException>(() => cl.EnsureAllUsed());
            StringAssert.Contains(ex.Message, "--epoch");
        }

        [TestMethod]
        public void CommandLine_RejectsBadValues()
        {
            Assert.ThrowsExactly<UsageException>(() => new CommandLine(new[] { "train", "--lr" }));
            Assert.ThrowsExactly<UsageException>(() => new CommandLine(new[] { "train", "--lr", "abc" }).GetDouble("lr", 0.1));
            Assert.ThrowsExactly<UsageException>(() => new CommandLine(new[] { "train", "--init", "zeros" }).GetEnum("init", WeightInit.Uniform));
        }
        #endregion


        #region -> Evaluation
        [TestMethod]
        public void ConfusionMatrix_Counts()
        {
            ConfusionMatrix cm = new ConfusionMatrix(3);
            cm.Add(0, 0);
            cm.Add(0, 0);
            cm.Add(0, 2);
            cm.Add(1, 1);

            Assert.AreEqual(4, cm.Total);
            Assert.AreEqual(0.75, cm.Accuracy);
            Assert.AreEqual(2.0 / 3.0, cm.ClassAccuracy(0), 1e-12);
            Assert.AreEqual(1, cm[0, 2]);
            Assert.AreEqual(0, cm.ClassAccuracy(2), "no samples → 0, not NaN");
        }

        [TestMethod]
        public void ArgMax_PicksFirstLargest()
        {
            Assert.AreEqual(2, Evaluation.ArgMax(new[] { 0.1, 0.5, 0.9, 0.9 }));
        }

        [TestMethod]
        public void LogPath_NextToModel()
        {
            Assert.AreEqual("models/a.log.json", TrainCommand.LogPathFor("models/a.model.json"));
            Assert.AreEqual("models/a.log.json", TrainCommand.LogPathFor("models/a.json"));
        }
        #endregion


        #region -> End to end (needs downloaded MNIST)
        /// <summary>
        /// Train 256-20-11 on 3000 real samples for one pass and check it learned
        /// something: well above the 1/11 ≈ 9% of random guessing.
        /// Inconclusive when data/mnist is not downloaded.
        /// </summary>
        [TestMethod]
        public void EndToEnd_SmallTrainingLearns()
        {
            string dir = FindMnistDir();
            if (dir == null)
                Assert.Inconclusive("MNIST not downloaded; run: dotnet run --project NN.Trainer -- download");

            List<LabeledImage> all = DigitDataset.LoadTrain(dir, noneCount: 300, seed: 1);
            Random rnd = new Random(1);
            List<LabeledImage> train = all.OrderBy(_ => rnd.Next()).Take(3000).ToList();
            List<LabeledImage> test = DigitDataset.LoadTest(dir, noneCount: 100).Take(1000).ToList();

            Preprocessor pre = new Preprocessor(16);
            NeuroNetwork n = new NeuroNetwork(256, 20, DigitClasses.Count);
            n.Seed(1);

            double[] input = new double[pre.InputSize];
            foreach (LabeledImage s in train)
            {
                double[] t = Enumerable.Range(0, DigitClasses.Count).Select(i => i == s.Label ? 0.99 : 0.01).ToArray();
                pre.Apply(s.Pixels, input);
                n.Train(input, t, 0.1);
            }

            ConfusionMatrix cm = Evaluation.Evaluate(n, test, pre);
            Assert.IsTrue(cm.Accuracy > 0.5, $"accuracy {cm.Accuracy:P1}");
        }

        private static string FindMnistDir()
        {
            DirectoryInfo d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null)
            {
                string candidate = Path.Combine(d.FullName, "data", "mnist");
                if (File.Exists(Path.Combine(candidate, MnistFiles.TrainImages)))
                    return candidate;
                d = d.Parent;
            }
            return null;
        }
        #endregion
    }
}
