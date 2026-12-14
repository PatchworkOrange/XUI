using System.IO.Compression;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private readonly record struct Matrix(double A, double B, double C, double D, double E, double F)
    {
        public static Matrix Identity => new Matrix(1.0, 0.0, 0.0, 1.0, 0.0, 0.0);

        public Matrix(double[] v)
            : this(v[0], v[1], v[2], v[3], v[4], v[5])
        {
        }

        public static Matrix Translate(double x, double y)
        {
            return new Matrix(1.0, 0.0, 0.0, 1.0, x, y);
        }

        public static Matrix operator *(Matrix m, Matrix n)
        {
            return new Matrix(
                m.A * n.A + m.B * n.C,
                m.A * n.B + m.B * n.D,
                m.C * n.A + m.D * n.C,
                m.C * n.B + m.D * n.D,
                m.E * n.A + m.F * n.C + n.E,
                m.E * n.B + m.F * n.D + n.F);
        }

        public (double X, double Y) Apply(double x, double y)
        {
            return (X: x * A + y * C + E, Y: x * B + y * D + F);
        }

        public (double, double) Direction()
        {
            double num = Math.Sqrt(A * A + B * B);
            return (num < 1E-12) ? (1.0, 0.0) : (A / num, B / num);
        }
    }
}
