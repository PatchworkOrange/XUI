using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMFAttributes (mfobjects.h). Method order per header; only Get/SetUINT32 and Get/SetGUID are called by the player.
/// </summary>
[ComImport]
[Guid("2CD2D921-C447-44A7-A13C-4ADABFC247E3")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMFAttributes
{
    void GetItem(ref Guid guidKey, nint pValue);
    void GetItemType(ref Guid guidKey, out int type);
    void CompareItem(ref Guid guidKey, nint value, out int result);
    void Compare(object? theirs, uint matchType, out int result);
    void GetUINT32(ref Guid guidKey, out uint value);
    void GetUINT64(ref Guid guidKey, out ulong value);
    void GetDouble(ref Guid guidKey, out double value);
    void GetGUID(ref Guid guidKey, out Guid value);
    void GetStringLength(ref Guid guidKey, out uint length);
    void GetString(ref Guid guidKey, nint buffer, uint bufferChars, out uint length);
    void GetAllocatedString(ref Guid guidKey, out nint text, out uint length);
    void GetBlobSize(ref Guid guidKey, out uint size);
    void GetBlob(ref Guid guidKey, nint buffer, uint bufferBytes, out uint size);
    void GetAllocatedBlob(ref Guid guidKey, out nint blob, out uint size);
    void GetUnknown(ref Guid guidKey, ref Guid iid, out object? unknown);
    void SetItem(ref Guid guidKey, nint value);
    void DeleteItem(ref Guid guidKey);
    void DeleteAllItems();
    void SetUINT32(ref Guid guidKey, uint value);
    void SetUINT64(ref Guid guidKey, ulong value);
    void SetDouble(ref Guid guidKey, double value);
    void SetGUID(ref Guid guidKey, in Guid value);
    void SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string value);
    void SetBlob(ref Guid guidKey, nint blob, uint size);
    void SetUnknown(ref Guid guidKey, object unknown);
    void LockStore();
    void UnlockStore();
    void GetCount(out uint count);
    void GetItemByIndex(uint index, ref Guid guidKey, nint value);
    void CopyAllItems(object destination);
}

/// <summary>Convenience overload for callers that do not need the UTF-16 character count.</summary>
public static class MfAttributeExtensions
{
    public static void GetAllocatedString(this IMFAttributes attributes, ref Guid guidKey, out nint text) =>
        attributes.GetAllocatedString(ref guidKey, out text, out _);
}
