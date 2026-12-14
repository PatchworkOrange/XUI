using System.IO.Compression;
using System.Runtime.InteropServices;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private sealed partial class ContentInterpreter(PdfFile file, List<Glyph> output)
    {
        private readonly Dictionary<PdfDict, PdfFont> _fonts = new Dictionary<PdfDict, PdfFont>(ReferenceEqualityComparer.Instance);

        private readonly HashSet<object> _forms = new HashSet<object>(ReferenceEqualityComparer.Instance);

        public void Run(byte[] data, PdfDict? resources, Matrix ctm, int depth)
        {
            if (depth > 12)
            {
                return;
            }

            GState gState = new GState
            {
                Ctm = ctm
            };
            Stack<GState> stack = new Stack<GState>();
            Matrix tm = Matrix.Identity;
            Matrix matrix = Matrix.Identity;
            PdfLexer pdfLexer = new PdfLexer(data);
            List<object?> ops = new List<object>();
            int num = 0;
            while (num++ < 5000000)
            {
                int pos = pdfLexer.Pos;
                object obj = pdfLexer.Next();
                if (obj == null)
                {
                    break;
                }

                if (obj is PdfKeyword { Value: "[" })
                {
                    List<object> list = new List<object>();
                    while (true)
                    {
                        object obj2 = pdfLexer.Next();
                        if (obj2 == null || (obj2 is PdfKeyword pdfKeyword2 && pdfKeyword2.Value == "]"))
                        {
                            break;
                        }

                        list.Add(obj2);
                    }

                    ops.Add(list);
                    continue;
                }

                if (obj is PdfKeyword { Value: "<<" })
                {
                    pdfLexer.Pos = pos;
                    ops.Add(pdfLexer.ReadObject());
                    continue;
                }

                if (!(obj is PdfKeyword pdfKeyword4))
                {
                    ops.Add(obj);
                    continue;
                }

                switch (pdfKeyword4.Value)
                {
                    case "q":
                        stack.Push(gState.Clone());
                        break;
                    case "Q":
                        if (stack.Count > 0)
                        {
                            gState = stack.Pop();
                        }

                        break;
                    case "cm":
                        if (ops.Count >= 6)
                        {
                            gState.Ctm = new Matrix(N(0), N(1), N(2), N(3), N(4), N(5)) * gState.Ctm;
                        }

                        break;
                    case "BT":
                        tm = (matrix = Matrix.Identity);
                        break;
                    case "Tf":
                        {
                            if (ops.Count < 2)
                            {
                                break;
                            }

                            gState.Size = N(1);
                            if (!(ops[0] is PdfName pdfName2))
                            {
                                break;
                            }

                            PdfDict pdfDict2 = file.Dict(resources, "Font");
                            if (pdfDict2 != null && file.Get(pdfDict2, pdfName2.Value) is PdfDict pdfDict3)
                            {
                                if (!_fonts.TryGetValue(pdfDict3, out PdfFont value))
                                {
                                    value = (_fonts[pdfDict3] = PdfFont.Load(file, pdfDict3));
                                }

                                gState.Font = value;
                            }

                            break;
                        }

                    case "Tc":
                        gState.Tc = N(0);
                        break;
                    case "Tw":
                        gState.Tw = N(0);
                        break;
                    case "Tz":
                        gState.Th = N(0) / 100.0;
                        break;
                    case "TL":
                        gState.TL = N(0);
                        break;
                    case "Ts":
                        gState.Rise = N(0);
                        break;
                    case "Td":
                        matrix = Matrix.Translate(N(0), N(1)) * matrix;
                        tm = matrix;
                        break;
                    case "TD":
                        gState.TL = 0.0 - N(1);
                        matrix = Matrix.Translate(N(0), N(1)) * matrix;
                        tm = matrix;
                        break;
                    case "Tm":
                        if (ops.Count >= 6)
                        {
                            matrix = new Matrix(N(0), N(1), N(2), N(3), N(4), N(5));
                            tm = matrix;
                        }

                        break;
                    case "T*":
                        matrix = Matrix.Translate(0.0, 0.0 - gState.TL) * matrix;
                        tm = matrix;
                        break;
                    case "Tj":
                        if (ops.Count > 0)
                        {
                            List<object?> list5 = ops;
                            if (list5[list5.Count - 1] is PdfString pdfString3)
                            {
                                Show(pdfString3.Bytes, gState, ref tm);
                            }
                        }

                        break;
                    case "'":
                        matrix = Matrix.Translate(0.0, 0.0 - gState.TL) * matrix;
                        tm = matrix;
                        if (ops.Count > 0)
                        {
                            List<object?> list4 = ops;
                            if (list4[list4.Count - 1] is PdfString pdfString2)
                            {
                                Show(pdfString2.Bytes, gState, ref tm);
                            }
                        }

                        break;
                    case "\"":
                        if (ops.Count >= 3)
                        {
                            gState.Tw = N(0);
                            gState.Tc = N(1);
                        }

                        matrix = Matrix.Translate(0.0, 0.0 - gState.TL) * matrix;
                        tm = matrix;
                        if (ops.Count > 0)
                        {
                            List<object?> list3 = ops;
                            if (list3[list3.Count - 1] is PdfString pdfString)
                            {
                                Show(pdfString.Bytes, gState, ref tm);
                            }
                        }

                        break;
                    case "TJ":
                        {
                            if (ops.Count <= 0)
                            {
                                break;
                            }

                            List<object?> list6 = ops;
                            if (!(list6[list6.Count - 1] is List<object> list7))
                            {
                                break;
                            }

                            foreach (object item in list7)
                            {
                                if (item is PdfString pdfString4)
                                {
                                    Show(pdfString4.Bytes, gState, ref tm);
                                }
                                else if (item is long || item is double)
                                {
                                    double x = (0.0 - PdfFile.Num(item)) / 1000.0 * gState.Size * gState.Th;
                                    tm = Matrix.Translate(x, 0.0) * tm;
                                }
                            }

                            break;
                        }

                    case "Do":
                        {
                            if (ops.Count <= 0 || !(ops[0] is PdfName pdfName))
                            {
                                break;
                            }

                            PdfDict pdfDict = file.Dict(resources, "XObject");
                            if (pdfDict != null
                                && file.Get(pdfDict, pdfName.Value) is PdfStream pdfStream
                                && (file.Get(pdfStream.Dict, "Subtype") as PdfName)?.Value == "Form"
                                && _forms.Add(pdfStream))
                            {
                                Matrix matrix2 = ((file.Get(pdfStream.Dict, "Matrix") is List<object> { Count: 6 } list2)
                                    ? new Matrix(list2.Select((object v) => PdfFile.Num(file.Resolve(v))).ToArray())
                                    : Matrix.Identity);
                                Run(
                                    file.Decode(pdfStream),
                                    file.Dict(pdfStream.Dict, "Resources") ?? resources,
                                    matrix2 * gState.Ctm,
                                    depth + 1);
                                _forms.Remove(pdfStream);
                            }

                            break;
                        }

                    case "BI":
                        SkipInlineImage(pdfLexer);
                        break;
                }

                ops.Clear();
            }

            double N(int i)
            {
                return (i < ops.Count) ? PdfFile.Num(ops[i]) : 0.0;
            }
        }

        private static void SkipInlineImage(PdfLexer lx)
        {
            object obj;
            do
            {
                obj = lx.Next();
            }
            while (obj != null && (!(obj is PdfKeyword pdfKeyword) || !(pdfKeyword.Value == "ID")));
            byte[] data = lx.Data;
            int i;
            for (i = lx.Pos + 1; i + 2 < data.Length
                && (data[i] != 69
                    || data[i + 1] != 73
                    || !PdfLexer.IsWhite(data[i - 1])
                    || (i + 2 < data.Length && !PdfLexer.IsWhite(data[i + 2]) && !PdfLexer.IsDelim(data[i + 2]))); i++)
            {
            }

            lx.Pos = Math.Min(data.Length, i + 2);
        }

        private void Show(byte[] bytes, GState gs, ref Matrix tm)
        {
            PdfFont pdfFont = gs.Font ?? (gs.Font = PdfFont.Load(file, null));
            foreach (var item4 in pdfFont.Decode(bytes))
            {
                string item = item4.Text;
                double item2 = item4.Width;
                bool item3 = item4.IsSpace;
                Matrix matrix = new Matrix(gs.Size * gs.Th, 0.0, 0.0, gs.Size, 0.0, gs.Rise) * tm * gs.Ctm;
                (double, double) tuple = matrix.Apply(0.0, pdfFont.Descent);
                (double, double) tuple2 = matrix.Apply(item2, pdfFont.Descent);
                (double, double) tuple3 = matrix.Apply(0.0, pdfFont.Ascent);
                (double, double) tuple4 = matrix.Apply(item2, pdfFont.Ascent);
                (double, double) tuple5 = matrix.Apply(0.0, 0.0);
                (double, double) tuple6 = matrix.Apply(item2, 0.0);
                double num = tuple6.Item1 - tuple5.Item1;
                double num2 = tuple6.Item2 - tuple5.Item2;
                double num3 = Math.Sqrt(num * num + num2 * num2);
                (double, double) tuple7 = matrix.Apply(0.0, 1.0);
                double num4 = Math.Sqrt((tuple7.Item1 - tuple5.Item1) * (tuple7.Item1 - tuple5.Item1) + (tuple7.Item2 - tuple5.Item2) * (tuple7.Item2 - tuple5.Item2));
                if (num3 < 1E-09)
                {
                    (double, double) tuple8 = matrix.Direction();
                    num = tuple8.Item1;
                    num2 = tuple8.Item2;
                    num3 = 0.0;
                }
                else
                {
                    num /= num3;
                    num2 /= num3;
                }

                RectangleF box = RectangleF.FromLTRB(
                    (float)Math.Min(Math.Min(tuple.Item1, tuple2.Item1), Math.Min(tuple3.Item1, tuple4.Item1)),
                    (float)Math.Min(Math.Min(tuple.Item2, tuple2.Item2), Math.Min(tuple3.Item2, tuple4.Item2)),
                    (float)Math.Max(Math.Max(tuple.Item1, tuple2.Item1), Math.Max(tuple3.Item1, tuple4.Item1)),
                    (float)Math.Max(Math.Max(tuple.Item2, tuple2.Item2), Math.Max(tuple3.Item2, tuple4.Item2)));
                if (item.Length > 0 && num4 > 0.01)
                {
                    output.Add(new Glyph(item, tuple5.Item1, tuple5.Item2, num, num2, num3, num4, box));
                }

                double x = (item2 * gs.Size + gs.Tc + (item3 ? gs.Tw : 0.0)) * gs.Th;
                tm = Matrix.Translate(x, 0.0) * tm;
            }
        }
    }
}
