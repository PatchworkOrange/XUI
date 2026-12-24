using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace XUI.Pdf;

public sealed class XPdfDocument : IDisposable
{
    private nint _doc;

    private readonly Dictionary<int, nint> _pages = new Dictionary<int, nint>();

    private bool _disposed;

    private byte[] _data = Array.Empty<byte>();

    private string? _password;

    private Task<PdfStructure?>? _structure;

    private bool _engineCopy;

    private byte[] _full = Array.Empty<byte>();

    private readonly List<int> _versions = new List<int>();

    private int _version;

    private int _savedVersion;

    private readonly SemaphoreSlim _editLock = new SemaphoreSlim(1, 1);

    public string Name { get; }

    public int PageCount { get; private set; }

    public IReadOnlyList<SizeF> PageSizes { get; private set; } = Array.Empty<SizeF>();

    public bool IsPasswordProtected { get; private set; }

    public static bool IsSupported => PdfWorker.Run(() => PdfInterop.Factory != 0).GetAwaiter().GetResult();

    private Task<PdfStructure?> Structure => _structure ?? (_structure = Task.Run(() =>
    {
        try
        {
            return new PdfStructure(_data, _password);
        }
        catch (Exception ex) when (!(ex is OutOfMemoryException))
        {
            Debug.WriteLine("PDF text parser: " + ex.Message);
            return (PdfStructure?)null;
        }
    }));

    public bool IsModified => _version != _savedVersion;

    public bool CanUndo => _version > 0;

    public bool CanRedo => _version < _versions.Count - 1;

    public event EventHandler<PdfDocumentChangedEventArgs>? Changed;

    private XPdfDocument(string name)
    {
        Name = name;
    }

    public static Task<XPdfDocument> LoadAsync(string path, string? password = null)
    {
        return LoadAsync(File.ReadAllBytes(path), password, Path.GetFileName(path));
    }

    public static Task<XPdfDocument> LoadAsync(byte[] data, string? password = null, string name = "")
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        return PdfWorker.Run(() =>
        {
            XPdfDocument xPdfDocument = new XPdfDocument(name)
            {
                _data = data,
                _password = password
            };
            try
            {
                xPdfDocument._doc = PdfInterop.LoadDocument(data, password);
            }
            catch (COMException) when (IsEncrypted(data))
            {
                byte[] data2 = new PdfFile(data, password).WriteDecrypted();
                xPdfDocument._doc = PdfInterop.LoadDocument(data2, null);
                xPdfDocument._engineCopy = true;
            }

            xPdfDocument._full = data;
            xPdfDocument._versions.Add(data.Length);
            xPdfDocument.PageCount = PdfInterop.PageCount(xPdfDocument._doc);
            xPdfDocument.IsPasswordProtected = PdfInterop.IsPasswordProtected(xPdfDocument._doc);
            SizeF[] array = new SizeF[xPdfDocument.PageCount];
            for (int i = 0; i < array.Length; i++)
            {
                array[i] = PdfInterop.PageSize(xPdfDocument.Page(i));
            }

            xPdfDocument.PageSizes = array;
            return xPdfDocument;
        });
    }

    private static bool IsEncrypted(byte[] data)
    {
        string text = Encoding.Latin1.GetString(data, Math.Max(0, data.Length - 4096), Math.Min(4096, data.Length));
        return text.Contains("/Encrypt", StringComparison.Ordinal)
            || Encoding.Latin1.GetString(data).Contains("/Encrypt", StringComparison.Ordinal);
    }

    public static XPdfDocument Load(string path, string? password = null)
    {
        return LoadAsync(path, password).GetAwaiter().GetResult();
    }

    private nint Page(int index)
    {
        if (!_pages.TryGetValue(index, out var value))
        {
            value = (_pages[index] = PdfInterop.GetPage(_doc, index));
        }

        return value;
    }

    public Task<Bitmap> RenderPageAsync(
        int index,
        int widthPx,
        Color? background = null,
        CancellationToken cancel = default(CancellationToken))
    {
        if (index < 0 || index >= PageCount)
        {
            throw new ArgumentOutOfRangeException("index");
        }

        Color bg = background ?? Color.White;
        return PdfWorker.Run(() =>
        {
            cancel.ThrowIfCancellationRequested();
            ObjectDisposedException.ThrowIf(_disposed, this);
            SizeF sizeF = PageSizes[index];
            int num = Math.Clamp(widthPx, 1, 8192);
            int height = Math.Clamp((int)Math.Round((float)num * sizeF.Height / Math.Max(1f, sizeF.Width)), 1, 16384);
            return PdfInterop.Render(Page(index), num, height, bg);
        }, cancel);
    }

    public Bitmap RenderPage(int index, int widthPx, Color? background = null)
    {
        return RenderPageAsync(index, widthPx, background).GetAwaiter().GetResult();
    }

    public async Task<PdfPageText> GetPageTextAsync(int page)
    {
        PdfStructure? s = await Structure.ConfigureAwait(continueOnCapturedContext: false);
        if (s == null || page < 0 || page >= s.PageCount)
        {
            return PdfPageText.Empty(page);
        }

        return await Task.Run(() => s.GetText(page)).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<string> GetTextAsync()
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < PageCount; i++)
        {
            if (i > 0)
            {
                sb.Append('\f');
            }

            StringBuilder stringBuilder = sb;
            stringBuilder.Append((await GetPageTextAsync(i).ConfigureAwait(continueOnCapturedContext: false)).Text);
        }

        return sb.ToString();
    }

    public async Task<IReadOnlyList<PdfSearchResult>> SearchAsync(
        string query,
        bool matchCase = false,
        bool wholeWord = false,
        CancellationToken cancel = default(CancellationToken),
        IProgress<int>? progress = null)
    {
        PdfStructure? s = await Structure.ConfigureAwait(continueOnCapturedContext: false);
        if (s == null)
        {
            return Array.Empty<PdfSearchResult>();
        }

        return await Task
            .Run(() => s.Search(query, matchCase, wholeWord, cancel, progress), cancel)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<IReadOnlyList<PdfOutlineItem>> GetOutlineAsync()
    {
        PdfStructure? s = await Structure.ConfigureAwait(continueOnCapturedContext: false);
        return (s != null)
            ? (await Task.Run((Func<List<PdfOutlineItem>>)s.Outline).ConfigureAwait(continueOnCapturedContext: false))
            : new List<PdfOutlineItem>();
    }

    public async Task<IReadOnlyList<PdfLink>> GetLinksAsync(int page)
    {
        PdfStructure? s = await Structure.ConfigureAwait(continueOnCapturedContext: false);
        return (s != null) ? (await Task.Run(() => s.Links(page)).ConfigureAwait(continueOnCapturedContext: false)) : new List<PdfLink>();
    }

    public async Task<IReadOnlyList<PdfAnnotation>> GetAnnotationsAsync(int page)
    {
        PdfStructure? s = await Structure.ConfigureAwait(continueOnCapturedContext: false);
        return (s != null)
            ? (await Task.Run(() => s.Annotations(page)).ConfigureAwait(continueOnCapturedContext: false))
            : new List<PdfAnnotation>();
    }

    public async Task<IReadOnlyList<PdfFormField>> GetFormFieldsAsync()
    {
        PdfStructure? s = await Structure.ConfigureAwait(continueOnCapturedContext: false);
        return (s != null)
            ? (await Task.Run((Func<List<PdfFormField>>)s.Fields).ConfigureAwait(continueOnCapturedContext: false))
            : new List<PdfFormField>();
    }

    public async Task<PdfAnnotation> AddAnnotationAsync(PdfAnnotation annotation)
    {
        return (await AddAnnotationsAsync((new PdfAnnotation[] { annotation })))[0];
    }

    public Task<IReadOnlyList<PdfAnnotation>> AddAnnotationsAsync(IEnumerable<PdfAnnotation> annotations)
    {
        List<PdfAnnotation> list = annotations.ToList();
        return EditAsync((PdfStructure s, PdfUpdate u) => ((IReadOnlyList<PdfAnnotation> Result, IEnumerable<int> Pages))(Result: list
            .Select((PdfAnnotation a) => s.AddAnnotation(u, a))
            .ToList(), Pages: list.Select((PdfAnnotation a) => a.Page)));
    }

    public Task<PdfAnnotation> UpdateAnnotationAsync(PdfAnnotation annotation)
    {
        return EditAsync((
            PdfStructure s,
            PdfUpdate u) => ((PdfAnnotation Result, IEnumerable<int> Pages))(Result: s.UpdateAnnotation(
                u,
                annotation), Pages: new int[1] { annotation.Page }));
    }

    public Task RemoveAnnotationAsync(PdfAnnotation annotation)
    {
        return EditAsync((PdfStructure s, PdfUpdate u) =>
        {
            s.RemoveAnnotation(u, annotation);
            return ((bool Result, IEnumerable<int> Pages))(Result: true, Pages: new int[1] { annotation.Page });
        });
    }

    public Task SetFieldValueAsync(string name, string value)
    {
        return SetFieldValuesAsync(new Dictionary<string, string> { [name] = value });
    }

    public Task SetFieldValuesAsync(IReadOnlyDictionary<string, string> values)
    {
        return EditAsync((PdfStructure s, PdfUpdate u) =>
        {
            List<PdfFormField> source = s.Fields();
            HashSet<int> hashSet = new HashSet<int>();
            foreach (KeyValuePair<string, string> value2 in values)
            {
                var (name, value) = value2;
                PdfFormField pdfFormField = source.FirstOrDefault((PdfFormField x) => x.Name == name) ?? throw new KeyNotFoundException("No form field named \"" + name + "\".");
                s.SetFieldValue(u, pdfFormField, value);
                foreach (PdfFieldWidget widget in pdfFormField.Widgets)
                {
                    hashSet.Add(widget.Page);
                }
            }

            return ((bool Result, IEnumerable<int> Pages))(Result: true, Pages: hashSet);
        });
    }

    public async Task ResetFormAsync()
    {
        Dictionary<string, string> values = (await GetFormFieldsAsync()).Where((PdfFormField f) => f.IsFillable).ToDictionary((PdfFormField f) => f.Name, (PdfFormField f) =>
        {
            PdfFieldKind kind = f.Kind;
            string result = ((kind != PdfFieldKind.CheckBox && kind != PdfFieldKind.RadioButton)
                ? f.DefaultValue
                : ((f.DefaultValue.Length > 0) ? f.DefaultValue : "Off"));
            return result;
        });
        if (values.Count > 0)
        {
            await SetFieldValuesAsync(values);
        }
    }

    public Task UndoAsync()
    {
        return CanUndo ? MoveToAsync(_version - 1) : Task.CompletedTask;
    }

    public Task RedoAsync()
    {
        return CanRedo ? MoveToAsync(_version + 1) : Task.CompletedTask;
    }

    public byte[] ToArray()
    {
        return _data.ToArray();
    }

    public void Save(Stream stream)
    {
        stream.Write(_data);
        _savedVersion = _version;
    }

    public async Task SaveAsync(string path)
    {
        await File.WriteAllBytesAsync(path, _data);
        _savedVersion = _version;
    }

    private async Task<T> EditAsync<T>(Func<PdfStructure, PdfUpdate, (T Result, IEnumerable<int> Pages)> build)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _editLock.WaitAsync();
        try
        {
            PdfStructure s = (await Structure) ?? throw new InvalidOperationException("This document can't be edited (its structure couldn't be read).");
            bool rebased = false;
            var (bytes, next, result, pages) = await Task.Run(() =>
            {
                if (s.File.WasReconstructed)
                {
                    if (s.File.Crypt != null)
                    {
                        throw new NotSupportedException("This encrypted document is damaged and can't be edited.");
                    }

                    s = new PdfStructure(s.File.WriteDecrypted(), null, s);
                    rebased = true;
                }

                PdfUpdate pdfUpdate = new PdfUpdate(s.File);
                (T, IEnumerable<int>) tuple2 = build(s, pdfUpdate);
                T item = tuple2.Item1;
                IEnumerable<int> item2 = tuple2.Item2;
                byte[] array = pdfUpdate.Write();
                return (b: array, new PdfStructure(array, _password, s), r: item, item2.Distinct().ToList());
            });
            await LoadBytesAsync(bytes, next);
            if (rebased)
            {
                _versions.Clear();
                _versions.Add(bytes.Length);
                _version = 0;
                _savedVersion = -1;
                _full = bytes;
            }
            else
            {
                if (_version < _versions.Count - 1)
                {
                    _versions.RemoveRange(_version + 1, _versions.Count - _version - 1);
                }

                _versions.Add(bytes.Length);
                _version++;
                _full = bytes;
            }

            Changed?.Invoke(this, new PdfDocumentChangedEventArgs(pages));
            return result;
        }
        finally
        {
            _editLock.Release();
        }
    }

    private async Task MoveToAsync(int version)
    {
        await _editLock.WaitAsync();
        try
        {
            PdfStructure? previous = await Structure;
            byte[] bytes = ((version == _versions.Count - 1) ? _full : _full[.._versions[version]]);
            await LoadBytesAsync(structure: await Task.Run(() => new PdfStructure(bytes, _password, previous)), bytes: bytes);
            _version = version;
            Changed?.Invoke(this, new PdfDocumentChangedEventArgs(null));
        }
        finally
        {
            _editLock.Release();
        }
    }

    private async Task LoadBytesAsync(byte[] bytes, PdfStructure structure)
    {
        _data = bytes;
        _structure = Task.FromResult<PdfStructure?>(structure);
        bool copy = _engineCopy;
        string? pw = _password;
        await PdfWorker.Run(() =>
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            nint doc = PdfInterop.LoadDocument(copy ? new PdfFile(bytes, pw).WriteDecrypted() : bytes, copy ? null : pw);
            foreach (nint value in _pages.Values)
            {
                PdfInterop.Release(value);
            }

            _pages.Clear();
            PdfInterop.Release(_doc);
            _doc = doc;
            return true;
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        List<nint> pages = _pages.Values.ToList();
        nint doc = _doc;
        _pages.Clear();
        _doc = 0;
        PdfWorker.Run(() =>
        {
            foreach (nint item in pages)
            {
                PdfInterop.Release(item);
            }

            PdfInterop.Release(doc);
            return true;
        });
    }
}
