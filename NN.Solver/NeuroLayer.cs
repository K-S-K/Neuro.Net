using System;
using System.Text;
using System.Collections.Generic;

namespace NN.Solver;

public class NeuroLayer : INeuroLayer, ILayerView
{
    #region -> Events
    public event NeuroImpulseDelegate NeuroImpulse;
    #endregion


    #region -> Data
    private readonly object sync;

    /// <summary>
    /// weights[outputNeuron, inputNeuron] — dimensions are [countOut x countIn].
    /// Null for the input layer: it is a passthrough and has nothing to train.
    /// </summary>
    private readonly Matrix.Matrix weights;
    private readonly Dictionary<int, NeuroItem> nucleus;
    private readonly Dictionary<int, NeuroSignal> input;
    private readonly Dictionary<int, NeuroSignal> output;
    #endregion


    #region -> Properties
    /// <summary>
    /// Layer number
    /// </summary>
    public int LayerID { get; }

    public LayerRole Role { get; }

    public ActivationFooType Activation { get; }

    public int InputCount => input.Count;

    public int OutputCount => output.Count;

    public bool HasWeights => weights != null;

    /// <summary>
    /// Dendrites terminal
    /// </summary>
    /// <remarks>
    /// Must be filled from
    /// pervious layer or input
    /// </remarks>
    public IEnumerable<INeuroTransmitter> Dendrites => input.Values;

    /// <summary>
    /// Axon terminal
    /// </summary>
    /// <remarks>
    /// Must be filled from
    /// nucleus activators
    /// </remarks>
    public IEnumerable<INeuroTransmitter> SynapticKnobs => output.Values;
    #endregion


    #region -> Methods
    /// <summary>
    /// Process input data,
    /// calculate output data,
    /// fire output signal event.
    /// </summary>
    /// <param name="incoming">Incoming parameters set</param>
    public void ProcessData(IEnumerable<INeuroTransmitter> incoming)
    {
        lock (sync) { ProcessInputData(incoming); }
    }

    /// <summary>
    /// Same as <see cref="ProcessData(IEnumerable{INeuroTransmitter})"/>, but takes
    /// plain values: incoming[i] goes to input i. No allocations.
    /// </summary>
    public void ProcessData(ReadOnlySpan<double> incoming)
    {
        if (incoming.Length != input.Count)
            throw new ArgumentException($"Layer {this} expects {input.Count} inputs, got {incoming.Length}.");

        lock (sync)
        {
            for (int i = 0; i < incoming.Length; i++)
                input[i].Value = incoming[i];

            ComputeAndNotify();
        }
    }

    /// <summary>
    /// Backpropagate errors through this layer and update weights.
    /// Returns the error signal for the previous layer.
    /// </summary>
    /// <param name="errors">Error for each output neuron of this layer</param>
    /// <param name="learningRate">Learning rate</param>
    /// <param name="computePreviousErrors">
    /// False for the first trainable layer: nobody needs errors for the input layer,
    /// so the W^T * delta step is skipped and null is returned.
    /// </param>
    public double[] Backpropagate(double[] errors, double learningRate, bool computePreviousErrors = true)
    {
        RequireWeights();

        int outCount = output.Count;
        int inCount = input.Count;

        // delta[i] = error[i] * activation'(output[i])
        double[] deltas = new double[outCount];
        for (int i = 0; i < outCount; i++)
        {
            double o = output[i].Value;
            double deriv = Activation == ActivationFooType.Identity ? 1.0 : o * (1.0 - o);
            deltas[i] = errors[i] * deriv;
        }

        // propagate error back through weight matrix: W^T * delta
        // (must use the weights *before* the update below)
        double[] prevErrors = null;
        if (computePreviousErrors)
        {
            prevErrors = new double[inCount];
            for (int j = 0; j < inCount; j++)
                for (int i = 0; i < outCount; i++)
                    prevErrors[j] += weights[i, j] * deltas[i];
        }

        // update weights
        for (int i = 0; i < outCount; i++)
            for (int j = 0; j < inCount; j++)
                weights[i, j] += learningRate * deltas[i] * input[j].Value;

        return prevErrors;
    }

    /// <summary>
    /// Overwrite the weight matrix from a 2-D array [outputNeuron, inputNeuron].
    /// Dimensions must match the layer topology.
    /// </summary>
    public void SetWeights(double[,] w)
    {
        RequireWeights();

        if (w.GetLength(0) != OutputCount || w.GetLength(1) != InputCount)
            throw new ArgumentException(
                $"Layer {this} expects weights [{OutputCount}, {InputCount}], got [{w.GetLength(0)}, {w.GetLength(1)}].");

        for (int i = 0; i < OutputCount; i++)
            for (int j = 0; j < InputCount; j++)
                weights[i, j] = w[i, j];
    }

    /// <summary>
    /// Overwrite the weight matrix from a flat row-major array [out * InputCount + in].
    /// </summary>
    public void SetWeights(ReadOnlySpan<double> rowMajor)
    {
        RequireWeights();

        if (rowMajor.Length != OutputCount * InputCount)
            throw new ArgumentException(
                $"Layer {this} expects {OutputCount} x {InputCount} = {OutputCount * InputCount} weights, got {rowMajor.Length}.");

        int k = 0;
        for (int i = 0; i < OutputCount; i++)
            for (int j = 0; j < InputCount; j++)
                weights[i, j] = rowMajor[k++];
    }

    /// <summary>
    /// Re-initialize all trainable weights. The input layer is not affected.
    /// </summary>
    public void RandomizeWeights(Random rnd, WeightInit init = WeightInit.ScaledNormal)
    {
        if (!HasWeights) return;

        double sigma = 1.0 / Math.Sqrt(InputCount);

        for (int i = 0; i < weights.Row; i++)
            for (int j = 0; j < weights.Col; j++)
                weights[i, j] = init == WeightInit.Uniform
                    ? rnd.NextDouble() - 0.5
                    : NextGaussian(rnd) * sigma;
    }

    public double GetWeight(int outNeuron, int inNeuron)
    {
        RequireWeights();
        return weights[outNeuron, inNeuron];
    }

    public void CopyWeightsTo(Span<double> target)
    {
        RequireWeights();
        RequireLength(target, OutputCount * InputCount);

        int k = 0;
        for (int i = 0; i < OutputCount; i++)
            for (int j = 0; j < InputCount; j++)
                target[k++] = weights[i, j];
    }

    public void CopyActivationsTo(Span<double> target)
    {
        RequireLength(target, OutputCount);

        for (int i = 0; i < OutputCount; i++)
            target[i] = output[i].Value;
    }

    public void CopyNetInputsTo(Span<double> target)
    {
        RequireLength(target, OutputCount);

        for (int i = 0; i < OutputCount; i++)
            target[i] = nucleus[i].NetInput;
    }

    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();

        sb.AppendFormat("[{0}]:", LayerID);
        sb.AppendFormat(" {0}", Role);

        return sb.ToString();
    }
    #endregion


    #region -> Implementation
    private void ProcessInputData(IEnumerable<INeuroTransmitter> incoming)
    {
        // 1) In the beginning we must accept incoming data values
        foreach (INeuroTransmitter item in incoming)
        {
            if (input.TryGetValue(item.ItemID, out NeuroSignal signalIn))
            {
                signalIn.Value = item.Value;
            }
        }

        ComputeAndNotify();
    }

    private void ComputeAndNotify()
    {
        // 2) Next, we must calculate outputs
        foreach (NeuroItem core in nucleus.Values)
        {
            core.ProcessData();

            if (output.TryGetValue(core.Number, out NeuroSignal signalOut))
            {
                signalOut.Value = core.Axon.Value;
            }

        }

        // 3) Then, we must notify next level or user class
        NeuroImpulse?.Invoke(SynapticKnobs);
    }

    private void TransmitInput(NeuroSignal dataSum)
    {
        double val = 0.0;

        if (Role == LayerRole.Input)
        {
            if (input.TryGetValue(dataSum.ItemID, out NeuroSignal incoming))
            {
                val = incoming.Value;
            }
            else
            {
                throw new Exception($"Can't found input[{dataSum.ItemID}] in the layer {this}");
            }
        }

        else
        {
            int row = dataSum.ItemID;

            // Calculate neuron input according weight matrix data
            foreach (INeuroTransmitter item in Dendrites)
            {
                int col = item.ItemID;

                val += item.Value * weights[row, col];
            }
        }


        dataSum.Value = val;
    }

    private void RequireWeights()
    {
        if (!HasWeights)
            throw new InvalidOperationException($"Layer {this} is a passthrough and has no weights.");
    }

    private static void RequireLength(Span<double> target, int length)
    {
        if (target.Length < length)
            throw new ArgumentException($"Target buffer too small: need {length}, got {target.Length}.");
    }

    /// <summary>
    /// Standard normal sample (mean 0, sd 1) via the Box–Muller transform.
    /// </summary>
    private static double NextGaussian(Random rnd)
    {
        double u1 = 1.0 - rnd.NextDouble(); // (0, 1] — avoids Log(0)
        double u2 = rnd.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
    #endregion


    #region -> Ctor
    public NeuroLayer(int id, int countIn, int countOut, LayerRole role)
    {
        if (role == LayerRole.Input && countIn != countOut)
            throw new ArgumentException($"Input layer must have countIn == countOut, got {countIn} and {countOut}.");

        sync = new object();
        Role = role;
        LayerID = id;

        nucleus = [];
        input = [];
        output = [];

        Activation = Role == LayerRole.Input ? ActivationFooType.Identity : ActivationFooType.Sigmoid;

        if (Role != LayerRole.Input)
        {
            weights = new Matrix.Matrix(countOut, countIn);
        }

        for (int num = 0; num < countIn; num++)
        {
            input.Add(num, new NeuroSignal(num));
        }

        for (int num = 0; num < countOut; num++)
        {
            NeuroItem ni =
                new NeuroItem(num, TransmitInput, Activation);

            nucleus.Add(num, ni);
            output.Add(num, new NeuroSignal(num));
        }

        RandomizeWeights(new Random());
    }
    #endregion
}
