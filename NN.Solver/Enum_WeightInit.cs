namespace NN.Solver;

/// <summary>
/// How trainable weights get their starting values.
/// </summary>
public enum WeightInit
{
    /// <summary>
    /// Uniform in [-0.5, 0.5], whatever the layer size.
    /// Works for tiny networks; with hundreds of inputs the weighted sums
    /// get large, the sigmoid saturates and learning stalls.
    /// </summary>
    Uniform,

    /// <summary>
    /// Normal distribution, mean 0, standard deviation 1/√(inputs).
    /// Keeps weighted sums near 0, where the sigmoid is steep and learns fast.
    /// (Rashid, "Make Your Own Neural Network".)
    /// </summary>
    ScaledNormal,
}
