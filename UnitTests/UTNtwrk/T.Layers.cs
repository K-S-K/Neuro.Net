using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using NN.Solver;

namespace UnitTests.UTNtwrk
{
    [TestClass]
    public class UT_Layers
    {
        private static List<NeuroSignal> MakeSignals(double[] values)
        {
            var list = new List<NeuroSignal>();
            for (int i = 0; i < values.Length; i++)
                list.Add(new NeuroSignal(i, values[i]));
            return list;
        }

        private static double StdDev(double[] values)
        {
            double mean = values.Average();
            return Math.Sqrt(values.Select(v => (v - mean) * (v - mean)).Average());
        }


        [TestMethod]
        public void Layers_ExposeTopology()
        {
            NeuroNetwork n = new NeuroNetwork(4, 3, 2);

            Assert.AreEqual(3, n.Layers.Count);

            ILayerView input = n.Layers[0];
            Assert.AreEqual(LayerRole.Input, input.Role);
            Assert.AreEqual(ActivationFooType.Identity, input.Activation);
            Assert.IsFalse(input.HasWeights);
            Assert.AreEqual(4, input.OutputCount);

            ILayerView hidden = n.Layers[1];
            Assert.AreEqual(LayerRole.Inner, hidden.Role);
            Assert.AreEqual(ActivationFooType.Sigmoid, hidden.Activation);
            Assert.IsTrue(hidden.HasWeights);
            Assert.AreEqual(4, hidden.InputCount);
            Assert.AreEqual(3, hidden.OutputCount);

            Assert.AreEqual(LayerRole.Output, n.Layers[2].Role);
        }

        [TestMethod]
        public void Layers_WeightsMatchSetWeights()
        {
            // The classic 3-3-3 network sets known weights in its constructor.
            NeuroNetwork n = new NeuroNetwork();

            ILayerView hidden = n.Layers[1];
            Assert.AreEqual(0.9, hidden.GetWeight(0, 0));
            Assert.AreEqual(0.3, hidden.GetWeight(0, 1));
            Assert.AreEqual(0.5, hidden.GetWeight(2, 1));

            double[] w = new double[9];
            hidden.CopyWeightsTo(w);
            CollectionAssert.AreEqual(new[] { 0.9, 0.3, 0.4, 0.2, 0.8, 0.2, 0.1, 0.5, 0.6 }, w);
        }

        [TestMethod]
        public void Layers_ActivationsAreSnapshotOfLastPass()
        {
            NeuroNetwork n = new NeuroNetwork();
            double[] input = { 0.9, 0.1, 0.8 };
            n.ProcessData(MakeSignals(input));

            // Input layer passes values through unchanged.
            double[] a0 = new double[3];
            n.Layers[0].CopyActivationsTo(a0);
            CollectionAssert.AreEqual(input, a0);

            // Hidden layer: activation = sigmoid(net input).
            double[] net1 = new double[3];
            double[] a1 = new double[3];
            n.Layers[1].CopyNetInputsTo(net1);
            n.Layers[1].CopyActivationsTo(a1);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(1.0 / (1.0 + Math.Exp(-net1[i])), a1[i], 1e-15);

            // net input of hidden neuron 0 = 0.9*0.9 + 0.3*0.1 + 0.4*0.8
            Assert.AreEqual(0.9 * 0.9 + 0.3 * 0.1 + 0.4 * 0.8, net1[0], 1e-15);

            // Output layer view equals SynapticKnobs.
            double[] a2 = new double[3];
            n.Layers[2].CopyActivationsTo(a2);
            CollectionAssert.AreEqual(n.SynapticKnobs.Select(k => k.Value).ToArray(), a2);
        }

        [TestMethod]
        public void InputLayer_HasNoWeights()
        {
            NeuroNetwork n = new NeuroNetwork(4, 3, 2);
            ILayerView input = n.Layers[0];

            Assert.ThrowsExactly<InvalidOperationException>(() => input.GetWeight(0, 0));
            Assert.ThrowsExactly<InvalidOperationException>(() => input.CopyWeightsTo(new double[16]));
        }

        [TestMethod]
        public void CopyTo_RejectsSmallBuffer()
        {
            NeuroNetwork n = new NeuroNetwork(4, 3, 2);
            Assert.ThrowsExactly<ArgumentException>(() => n.Layers[1].CopyActivationsTo(new double[2]));
        }

        [TestMethod]
        public void SetWeights_RejectsWrongShape()
        {
            NeuroLayer layer = new NeuroLayer(2, 4, 3, LayerRole.Inner);
            Assert.ThrowsExactly<ArgumentException>(() => layer.SetWeights(new double[3, 3]));
            Assert.ThrowsExactly<ArgumentException>(() => layer.SetWeights(new double[11].AsSpan()));
        }

        /// <summary>
        /// The saturation problem, measured: 784 inputs in [0, 1], 100 hidden neurons.
        ///
        /// Uniform [-0.5, 0.5]: var(w) = 1/12, E[x²] = 1/3,
        ///   std(net) ≈ √(784 · 1/12 · 1/3) ≈ 4.7 — many sigmoids sit on the flat part.
        /// ScaledNormal sd = 1/√784: std(net) ≈ √(784 · 1/784 · 1/3) ≈ 0.58 — the steep part.
        /// </summary>
        [TestMethod]
        public void WeightInit_ScaledNormalKeepsNetInputsSmall()
        {
            Random rnd = new Random(5);
            double[] input = Enumerable.Range(0, 784).Select(_ => rnd.NextDouble()).ToArray();

            (double std, double saturated) Measure(WeightInit init)
            {
                NeuroNetwork n = new NeuroNetwork(784, 100, 10);
                n.Seed(11, init);
                n.ProcessData(MakeSignals(input));

                double[] net = new double[100];
                double[] act = new double[100];
                n.Layers[1].CopyNetInputsTo(net);
                n.Layers[1].CopyActivationsTo(act);

                // "saturated" = sigmoid derivative o(1-o) below 0.05 (max is 0.25)
                double sat = act.Count(o => o * (1 - o) < 0.05) / 100.0;
                return (StdDev(net), sat);
            }

            var uniform = Measure(WeightInit.Uniform);
            var scaled = Measure(WeightInit.ScaledNormal);

            Assert.IsTrue(uniform.std > 3.0, $"Uniform std(net) = {uniform.std:F2}, expected > 3");
            Assert.IsTrue(scaled.std < 1.0, $"ScaledNormal std(net) = {scaled.std:F2}, expected < 1");
            Assert.IsTrue(uniform.saturated > 0.3, $"Uniform saturated share = {uniform.saturated:P0}");
            Assert.IsTrue(scaled.saturated < 0.05, $"ScaledNormal saturated share = {scaled.saturated:P0}");

            Console.WriteLine($"Uniform:      std(net) = {uniform.std:F2}, saturated = {uniform.saturated:P0}");
            Console.WriteLine($"ScaledNormal: std(net) = {scaled.std:F2}, saturated = {scaled.saturated:P0}");
        }
    }
}
