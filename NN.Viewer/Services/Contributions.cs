namespace NN.Viewer.Services;

/// <summary>One line in the network view: how much a source neuron pushed a target neuron.</summary>
/// <param name="Value">weight × source activation; positive pushes the target up.</param>
public readonly record struct Contribution(int Source, int Target, double Value);

public static class Contributions
{
    /// <summary>
    /// For every neuron of <paramref name="layer"/>, the <paramref name="k"/> incoming
    /// contributions (weight × source activation) with the largest magnitude.
    /// </summary>
    public static List<Contribution> TopK(LayerState source, LayerState layer, int k)
    {
        List<Contribution> result = new List<Contribution>(layer.Count * Math.Max(k, 0));
        if (k <= 0) return result;

        double[] a = source.Activations;
        Contribution[] best = new Contribution[k];

        for (int j = 0; j < layer.Count; j++)
        {
            ReadOnlySpan<double> w = layer.IncomingWeights(j);
            int found = 0;

            for (int i = 0; i < w.Length; i++)
            {
                double c = w[i] * a[i];
                double m = Math.Abs(c);

                if (found == k && m <= Math.Abs(best[k - 1].Value)) continue;

                // insertion into the small sorted list (largest magnitude first)
                int pos = found < k ? found++ : k - 1;
                while (pos > 0 && Math.Abs(best[pos - 1].Value) < m)
                {
                    best[pos] = best[pos - 1];
                    pos--;
                }
                best[pos] = new Contribution(i, j, c);
            }

            for (int n = 0; n < found; n++)
                result.Add(best[n]);
        }

        return result;
    }

    /// <summary>
    /// Sums of the positive and negative incoming contributions of one neuron;
    /// Up + Down = its net input z.
    /// </summary>
    public static (double Up, double Down) Pushes(LayerState source, LayerState layer, int neuron)
    {
        ReadOnlySpan<double> w = layer.IncomingWeights(neuron);
        double[] a = source.Activations;
        double up = 0, down = 0;

        for (int i = 0; i < w.Length; i++)
        {
            double c = w[i] * a[i];
            if (c >= 0) up += c; else down += c;
        }

        return (up, down);
    }
}
