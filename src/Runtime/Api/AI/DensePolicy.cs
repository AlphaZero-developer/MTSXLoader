using System;

namespace Mgs.ModApi.AI;

// Weights are row-major. The hidden layer uses ReLU, output scores are linear.
public sealed class DensePolicy
{
    readonly float[] hiddenWeights, hiddenBias, outputWeights, outputBias;
    public int Inputs { get; }
    public int Outputs => outputBias.Length;
    public int Hidden => hiddenBias.Length;

    public DensePolicy(int inputs, float[] weights, float[] biases, float[] output, float[] offsets)
    {
        if (inputs < 1 || biases.Length == 0 || offsets.Length == 0 ||
            weights.Length != (long)inputs * biases.Length ||
            output.Length != (long)biases.Length * offsets.Length)
            throw new ArgumentException("Incompatible dense layer dimensions");
        Inputs = inputs;
        hiddenWeights = Copy(weights);
        hiddenBias = Copy(biases);
        outputWeights = Copy(output);
        outputBias = Copy(offsets);
    }

    static float[] Copy(float[] values)
    {
        foreach (var value in values)
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentException("Invalid model parameter");
        return (float[])values.Clone();
    }

    static float Dot(float[] input, float[] weights, int row, float bias)
    {
        int start = row * input.Length;
        for (int i = 0; i < input.Length; i++) bias += input[i] * weights[start+i];
        if (float.IsNaN(bias) || float.IsInfinity(bias))
            throw new ArithmeticException("Invalid model output");
        return bias;
    }

    public int Decide(float[] input, float[] scratch, float[] scores)
    {
        if (input.Length != Inputs || scratch.Length != Hidden || scores.Length != Outputs ||
            input == scratch || input == scores || scratch == scores)
            throw new ArgumentException("Provide independent input, hidden and output buffers");
        for (int i = 0; i < Hidden; i++)
            scratch[i] = Math.Max(0, Dot(input, hiddenWeights, i, hiddenBias[i]));
        int best = 0;
        for (int i = 0; i < Outputs; i++)
        {
            scores[i] = Dot(scratch, outputWeights, i, outputBias[i]);
            if (scores[i] > scores[best]) best = i;
        }
        return best;
    }
}
