using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using NN.Model;
using NN.Solver;

namespace UnitTests.UTModel
{
    [TestClass]
    public class UT_Model
    {
        private static List<NeuroSignal> MakeSignals(double[] values)
        {
            var list = new List<NeuroSignal>();
            for (int i = 0; i < values.Length; i++)
                list.Add(new NeuroSignal(i, values[i]));
            return list;
        }

        private static double[] RandomInput(int size, int seed)
        {
            Random rnd = new Random(seed);
            return Enumerable.Range(0, size).Select(_ => rnd.NextDouble()).ToArray();
        }

        private static double[] Outputs(NeuroNetwork n) =>
            n.SynapticKnobs.Select(k => k.Value).ToArray();

        /// <summary>A small valid model to break in the validation tests.</summary>
        private static NetworkModel SmallModel()
        {
            NeuroNetwork n = new NeuroNetwork(4, 3, 2);
            n.Seed(1);
            NetworkModel m = n.ToModel();
            m.Input.Width = 2;
            m.Input.Height = 2;
            return m;
        }


        [TestMethod]
        public void RoundTrip_Json_OutputsBitExact()
        {
            NeuroNetwork original = new NeuroNetwork(16, 8, 6, 11);
            original.Seed(7);

            NetworkModel model = original.ToModel();
            model.Name = "roundtrip";
            model.Input.Width = 4;
            model.Input.Height = 4;
            model.Labels = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "none" };
            model.Training = new TrainingInfo { Epochs = 3, LearningRate = 0.1, Seed = 7, WeightInit = "ScaledNormal" };

            string json = ModelJson.Serialize(model);
            NetworkModel loaded = ModelJson.Deserialize(json);
            NeuroNetwork restored = NeuroNetwork.FromModel(loaded);

            double[] input = RandomInput(16, 123);
            original.ProcessData(MakeSignals(input));
            restored.ProcessData(MakeSignals(input));

            double[] a = Outputs(original);
            double[] b = Outputs(restored);

            Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i++)
                Assert.AreEqual(BitConverter.DoubleToInt64Bits(a[i]), BitConverter.DoubleToInt64Bits(b[i]),
                    $"Output {i} differs: {a[i]:R} vs {b[i]:R}");

            Assert.AreEqual("roundtrip", loaded.Name);
            Assert.AreEqual("none", loaded.Labels[10]);
            Assert.AreEqual(3, loaded.Training.Epochs);
            Assert.IsNull(loaded.Layers[0].Biases);
        }

        [TestMethod]
        public void Json_UsesCamelCase_AndOmitsComputedSize()
        {
            string json = ModelJson.Serialize(SmallModel());

            StringAssert.Contains(json, "\"format\":\"neuro-net-model\"");
            StringAssert.Contains(json, "\"version\":1");
            StringAssert.Contains(json, "\"weights\":[");
            Assert.IsFalse(json.Contains("\"size\""), "Computed InputSpec.Size must not be serialized.");
        }

        [TestMethod]
        public void Validate_AcceptsSmallModel()
        {
            ModelValidator.Validate(SmallModel());
        }

        [TestMethod]
        public void Validate_RejectsWrongFormat()
        {
            NetworkModel m = SmallModel();
            m.Format = "something-else";
            AssertInvalid(m, "Unknown format");
        }

        [TestMethod]
        public void Validate_RejectsNewerVersion()
        {
            NetworkModel m = SmallModel();
            m.Version = NetworkModel.CurrentVersion + 1;
            AssertInvalid(m, "Unsupported format version");
        }

        [TestMethod]
        public void Validate_RejectsInputSizeMismatch()
        {
            NetworkModel m = SmallModel();
            m.Input.Width = 3; // 3x2 = 6, but first layer has 4 inputs
            AssertInvalid(m, "input size is 3x2 = 6");
        }

        [TestMethod]
        public void Validate_RejectsLayerChainMismatch()
        {
            NetworkModel m = SmallModel();
            m.Layers[1].Inputs = 5;
            m.Layers[1].Weights = new double[5 * 2];
            AssertInvalid(m, "previous layer has 3 outputs");
        }

        [TestMethod]
        public void Validate_RejectsWrongWeightCount()
        {
            NetworkModel m = SmallModel();
            m.Layers[0].Weights = new double[11];
            AssertInvalid(m, "expected 4 x 3 = 12 weights, got 11");
        }

        [TestMethod]
        public void Validate_RejectsWrongBiasCount()
        {
            NetworkModel m = SmallModel();
            m.Layers[0].Biases = new double[2];
            AssertInvalid(m, "expected 3 biases, got 2");
        }

        [TestMethod]
        public void Validate_RejectsNaNWeight()
        {
            NetworkModel m = SmallModel();
            m.Layers[0].Weights[5] = double.NaN;
            AssertInvalid(m, "diverged");
        }

        [TestMethod]
        public void Validate_RejectsLabelCountMismatch()
        {
            NetworkModel m = SmallModel();
            m.Labels = new[] { "a", "b", "c" };
            AssertInvalid(m, "Expected 2 labels");
        }

        [TestMethod]
        public void Deserialize_RejectsBrokenJson()
        {
            Assert.ThrowsExactly<ModelFormatException>(() => ModelJson.Deserialize("{ not json"));
        }

        [TestMethod]
        public void FromModel_RejectsBiasesUntilSupported()
        {
            NetworkModel m = SmallModel();
            m.Layers[0].Biases = new double[3];
            Assert.ThrowsExactly<NotSupportedException>(() => NeuroNetwork.FromModel(m));
        }

        [TestMethod]
        public void FromModel_RejectsUnknownActivation()
        {
            NetworkModel m = SmallModel();
            m.Layers[0].Activation = "relu";
            Assert.ThrowsExactly<NotSupportedException>(() => NeuroNetwork.FromModel(m));
        }


        private static void AssertInvalid(NetworkModel m, string expectedMessagePart)
        {
            ModelFormatException ex = Assert.ThrowsExactly<ModelFormatException>(() => ModelValidator.Validate(m));
            StringAssert.Contains(ex.Message, expectedMessagePart);
        }
    }
}
