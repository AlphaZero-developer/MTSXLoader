using System;

namespace Mgs.ModApi;

// A studio-specific 9-6-1 tanh network. Refit from the retained window so late sales
// replace early estimates and a save/load reconstructs the same weights.
internal sealed class AgentForecast
{
    const int Inputs = 9, Hidden = 6;
    readonly float[] x = new float[Inputs], h = new float[Hidden];
    readonly float[] weights = new float[Hidden * Inputs], output = new float[Hidden];
    float bias;
    bool trained;

    void Features(int genre, int topic)
    {
        x[0] = 1;
        for (int i = 1; i < Inputs; i++)
        {
            int id = i <= 5 ? genre : topic;
            uint hash = unchecked((uint)(id * 2654435761L + i * 2246822519L));
            hash = unchecked((hash ^ (hash >> 16)) * 0x7feb352du);
            x[i] = id < 0 ? 0 : (hash >> 16) / 32768f - 1;
        }
    }

    float Forward()
    {
        float sum = bias;
        for (int j = 0; j < Hidden; j++)
        {
            float a = 0;
            for (int k = 0; k < Inputs; k++) a += x[k] * weights[j * Inputs + k];
            h[j] = (float)Math.Tanh(a);
            sum += h[j] * output[j];
        }
        return sum;
    }

    internal float Predict(int genre, int topic = -1)
    {
        if (!trained) return 0;
        Features(genre, topic);
        return Math.Max(-1, Math.Min(1, Forward()));
    }

    internal void Fit(AgentResult[] games, int count)
    {
        if (count == 0) return;
        trained = true;
        bias = 0;
        Array.Clear(output, 0, output.Length);
        for (int i = 0; i < weights.Length; i++)
            weights[i] = (float)Math.Sin((i + 1) * (i + 11)) * .45f;
        for (int epoch = 0; epoch < 6; epoch++)
            for (int i = count - 1; i >= 0; i--)
            {
                var game = games[i];
                Features(game.Genre, game.Topic);
                float error = Math.Max(-1, Math.Min(1, game.Reward)) - Forward();
                float step = .105f * error / (1 + i * .12f);
                bias += step;
                for (int j = 0; j < Hidden; j++)
                {
                    float delta = step * output[j] * (1 - h[j] * h[j]);
                    output[j] += step * h[j];
                    for (int k = 0; k < Inputs; k++) weights[j * Inputs + k] += delta * x[k];
                }
            }
    }
}
