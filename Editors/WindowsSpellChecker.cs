using System.Globalization;
using System.Runtime.InteropServices;

namespace XUI.Editors;

/// <summary>
/// Windows Spell Checking API (Windows 8+; the same dictionaries as Edge and Office's OS integration), called through
/// raw COM vtables. Every language with a Windows language pack works. IsAvailable is false where the API is missing.
/// </summary>
public sealed unsafe partial class WindowsSpellChecker : ISpellChecker, IDisposable
{
    private static readonly Guid CLSID_SpellCheckerFactory = new("7AB36653-1796-484B-BDFA-E74F1DB7C1DC");
    private static readonly Guid IID_ISpellCheckerFactory = new("8E018A9D-2415-4677-BF08-794EA61F94BB");

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid rclsid, nint pUnkOuter, uint dwClsContext, in Guid riid, out nint ppv);

    [LibraryImport("ole32.dll")]
    private static partial int CoInitializeEx(nint reserved, uint coInit);

    private static void** V(nint obj) => *(void***)obj;

    private static void Release(nint obj)
    {
        if (obj != 0)
        {
            ((delegate* unmanaged[Stdcall]<nint, uint>)V(obj)[2])(obj);
        }
    }

    private nint _checker;

    /// <summary>
    /// Creates a checker for a BCP-47 language tag ("en-US", "de-DE"). Empty = the current UI language.
    /// </summary>
    public WindowsSpellChecker(string? language = null)
    {
        Language = string.IsNullOrEmpty(language) ? CultureInfo.CurrentUICulture.Name : language;
        if (string.IsNullOrEmpty(Language))
        {
            Language = "en-US";
        }

        try
        {
            var factory = CreateFactory();
            if (factory == 0)
            {
                return;
            }

            try
            {
                fixed (char* tag = Language)
                {
                    int supported = 0;
                    ((delegate* unmanaged[Stdcall]<nint, char*, int*, int>)V(factory)[4])(factory, tag, &supported);      // IsSupported
                    if (supported == 0)
                    {
                        return;
                    }

                    nint checker = 0;
                    if (((delegate* unmanaged[Stdcall]<nint, char*, nint*, int>)V(factory)[5])(
                        factory,
                        tag,
                        &checker) >= 0) // CreateSpellChecker
                    {
                        _checker = checker;
                    }
                }
            }
            finally
            {
                Release(factory);
            }
        }
        catch (Exception ex) when (ex is COMException or DllNotFoundException or EntryPointNotFoundException)
        {
            _checker = 0;
        }
    }

    public string Language
 { get; }

    public bool IsAvailable => _checker != 0;

    private static nint CreateFactory()
    {
        int hr = CoCreateInstance(CLSID_SpellCheckerFactory, 0, 1 | 4 /*INPROC|LOCAL*/, IID_ISpellCheckerFactory, out var f);
        if (hr == unchecked((int)0x800401F0)) // CO_E_NOTINITIALIZED
        {
            CoInitializeEx(0, 2 /*COINIT_APARTMENTTHREADED*/);
            hr = CoCreateInstance(CLSID_SpellCheckerFactory, 0, 1 | 4, IID_ISpellCheckerFactory, out f);
        }

        return hr >= 0 ? f : 0;
    }

    /// <summary>
    /// Language tags the installed dictionaries cover.
    /// </summary>
    public static IReadOnlyList<string> SupportedLanguages
    {
        get
        {
            var list = new List<string>();
            var factory = CreateFactory();
            if (factory == 0)
            {
                return list;
            }

            nint e = 0;
            try
            {
                if (((delegate* unmanaged[Stdcall]<nint, nint*, int>)V(factory)[3])(factory, &e) >= 0)
                {
                    ReadEnumString(e, list); // get_SupportedLanguages
                }
            }
            finally
            {
                Release(e);
                Release(factory);
            }

            return list;
        }
    }

    private static void ReadEnumString(nint e, List<string> into)
    {
        while (true)
        {
            char* s = null;
            uint fetched = 0;
            int hr = ((delegate* unmanaged[Stdcall]<nint, uint, char**, uint*, int>)V(e)[3])(e, 1, &s, &fetched); // IEnumString.Next
            if (hr != 0 || fetched == 0)
            {
                break;
            }

            into.Add(new string(s));
            Marshal.FreeCoTaskMem((nint)s);
        }
    }

    public IReadOnlyList<SpellingError> Check(string text)
    {
        var result = new List<SpellingError>();
        if (_checker == 0 || string.IsNullOrEmpty(text))
        {
            return result;
        }

        nint errors = 0;
        fixed (char* p = text)
        {
            if (((delegate* unmanaged[Stdcall]<nint, char*, nint*, int>)V(_checker)[4])(_checker, p, &errors) < 0)
            {
                return result; // Check
            }
        }

        try
        {
            while (true)
            {
                nint err = 0;
                if (((delegate* unmanaged[Stdcall]<nint, nint*, int>)V(errors)[3])(errors, &err) != 0 || err == 0)
                {
                    break; // Next (S_FALSE = done)
                }

                try
                {
                    uint start = 0;
                    uint length = 0;
                    int action = 0;
                    char* repl = null;
                    ((delegate* unmanaged[Stdcall]<nint, uint*, int>)V(err)[3])(err, &start);     // get_StartIndex
                    ((delegate* unmanaged[Stdcall]<nint, uint*, int>)V(err)[4])(err, &length);    // get_Length
                    ((delegate* unmanaged[Stdcall]<nint, int*, int>)V(err)[5])(err, &action);     // get_CorrectiveAction
                    ((delegate* unmanaged[Stdcall]<nint, char**, int>)V(err)[6])(err, &repl);     // get_Replacement
                    string r = repl == null ? "" : new string(repl);
                    if (repl != null)
                    {
                        Marshal.FreeCoTaskMem((nint)repl);
                    }

                    result.Add(new SpellingError((int)start, (int)length, (SpellingAction)Math.Clamp(action, 0, 3), r));
                }
                finally
                {
                    Release(err);
                }
            }
        }
        finally
        {
            Release(errors);
        }

        return result;
    }

    public IReadOnlyList<string> Suggest(string word)
    {
        var list = new List<string>();
        if (_checker == 0 || string.IsNullOrEmpty(word))
        {
            return list;
        }

        nint e = 0;
        fixed (char* p = word)
        {
            if (((delegate* unmanaged[Stdcall]<nint, char*, nint*, int>)V(_checker)[5])(_checker, p, &e) < 0)
            {
                return list; // Suggest
            }
        }

        try
        {
            ReadEnumString(e, list);
        }
        finally
        {
            Release(e);
        }

        return list;
    }

    public void Add(string word) => Call(6, word);
    public void Ignore(string word) => Call(7, word);

    private void Call(int slot, string word)
    {
        if (_checker == 0 || string.IsNullOrEmpty(word))
        {
            return;
        }

        fixed (char* p = word)
        {
            ((delegate* unmanaged[Stdcall]<nint, char*, int>)V(_checker)[slot])(_checker, p);
        }
    }

    public void Dispose()
    {
        Release(_checker);
        _checker = 0;
        GC.SuppressFinalize(this);
    }

    ~WindowsSpellChecker()
    { /* COM objects are apartment-bound; let the process clean up */
    }
}
