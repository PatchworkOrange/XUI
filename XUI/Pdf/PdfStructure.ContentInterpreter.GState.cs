using System.IO.Compression;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private sealed partial class ContentInterpreter
    {
        private sealed class GState
        {
            public Matrix Ctm = Matrix.Identity;

            public PdfFont? Font;

            public double Size = 12.0;

            public double Tc;

            public double Tw;

            public double Th = 1.0;

            public double TL;

            public double Rise;

            public GState Clone()
            {
                return (GState)MemberwiseClone();
            }
        }
    }
}
