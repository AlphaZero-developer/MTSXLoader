using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml.Linq;

namespace Mgs.ModApi.AI;

// Two dense layers, ReLU, masked softmax cross-entropy and mini-batch Adam.
internal sealed class PolicyFit
{
    const int Width = 16, Inputs = 5, Batch = 32;
    const int Output = Width * (Inputs + 1);
    readonly int count;
    readonly double[] p, grad, first, second;
    readonly double[] activation = new double[Width], scores;
    uint seed = 137;
    int steps;

    uint Next()
    {
        seed ^= seed << 13;
        seed ^= seed >> 17;
        seed ^= seed << 5;
        return seed;
    }

    internal PolicyFit(int choices)
    {
        count = choices;
        scores = new double[count];
        int length = Output + count * (Width + 1);
        p = new double[length];
        grad = new double[length];
        first = new double[length];
        second = new double[length];
        for (int i = 0; i < length; i++)
            p[i] = (Next() / (double)uint.MaxValue - .5) * (i < Output ? 1.5 : .6);
        for (int i = 0; i < Width; i++) p[i * 6 + Inputs] = .2;
    }

    void Accumulate(TrainingSet.Row row)
    {
        var x = row.Input;
        for (int j = 0; j < Width; j++)
        {
            int k = j * (Inputs + 1);
            double sum = p[k + Inputs];
            for (int i = 0; i < Inputs; i++) sum += x[i] * p[k + i];
            activation[j] = Math.Max(0, sum);
        }
        double maximum = double.NegativeInfinity;
        for (int c = 0; c < count; c++)
        {
            if ((row.Mask & (1 << c)) == 0) { scores[c] = double.NegativeInfinity; continue; }
            int k = Output + c * (Width + 1);
            double sum = p[k + Width];
            for (int j = 0; j < Width; j++) sum += activation[j] * p[k + j];
            scores[c] = sum;
            maximum = Math.Max(maximum, sum);
        }
        double total = 0;
        for (int c = 0; c < count; c++) total += scores[c] = Math.Exp(scores[c] - maximum);
        for (int c = 0; c < count; c++)
        {
            double error = scores[c] / total - (row.Label == c ? 1 : 0);
            if (error == 0) continue;
            int k = Output + c * (Width + 1);
            grad[k + Width] += error;
            for (int j = 0; j < Width; j++)
            {
                if (activation[j] <= 0) continue;
                grad[k + j] += error * activation[j];
                double back = error * p[k + j];
                int start = j * (Inputs + 1);
                grad[start + Inputs] += back;
                for (int i = 0; i < Inputs; i++) grad[start + i] += back * x[i];
            }
        }
    }

    void Update(int size)
    {
        steps++;
        double a = 1 - Math.Pow(.9, steps), b = 1 - Math.Pow(.999, steps);
        for (int i = 0; i < p.Length; i++)
        {
            double g = grad[i] / size + .0001 * p[i];
            first[i] = .9 * first[i] + .1 * g;
            second[i] = .999 * second[i] + .001 * g * g;
            p[i] -= .015 * (first[i] / a) / (Math.Sqrt(second[i] / b) + 1e-8);
            grad[i] = 0;
        }
    }

    internal void Fit(TrainingSet data, CancellationToken token)
    {
        var train = data.Rows.Where(r => !r.Test).ToArray();
        int epochs = Math.Min(500, 500000 / train.Length);
        for (int epoch = 0; epoch < epochs; epoch++)
        {
            token.ThrowIfCancellationRequested();
            for (int i = train.Length - 1; i > 0; i--)
            {
                int j = (int)(Next() % (uint)(i + 1));
                (train[i], train[j]) = (train[j], train[i]);
            }
            int pending = 0;
            foreach (var row in train)
            {
                Accumulate(row);
                if (++pending == Batch) { Update(pending); pending = 0; }
            }
            if (pending > 0) Update(pending);
        }
        string Value(int i) => ((float)p[i]).ToString("R", CultureInfo.InvariantCulture);
        void Write(XElement node, int start, int size)
        {
            node.SetAttributeValue("weights", string.Join(" ", Enumerable.Range(start, size).Select(Value)));
            node.SetAttributeValue("bias", Value(start + size));
        }
        var choices = data.Node.Elements("Choice").ToArray();
        data.Node.Elements("Neuron").Remove();
        data.Document.DescendantNodes().OfType<XText>().Where(x => string.IsNullOrWhiteSpace(x.Value)).Remove();
        for (int i = 0; i < Width; i++)
        {
            var neuron = new XElement("Neuron");
            Write(neuron, i * (Inputs + 1), Inputs);
            choices[0].AddBeforeSelf(neuron);
        }
        for (int i = 0; i < count; i++) Write(choices[i], Output + i * (Width + 1), Width);
    }
}
