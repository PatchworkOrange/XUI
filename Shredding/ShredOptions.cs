namespace XUI.Shredding;

/// <summary>
/// Overwrite plan for shredding: a sequence of passes, each either a fixed byte
/// pattern or cryptographically random filler (verified by regeneration).
/// </summary>
public sealed class ShredOptions
{
    /// <summary>
    /// Fill byte for a pass, or null for random filler. Args: (passIndex, passCount).
    /// </summary>
    public Func<int, int, byte?>? PatternForPass
 { get; init; }

    public int Passes { get; init; } = 3;

    /// <summary>
    /// Read back after each pass and compare against what was written.
    /// </summary>
    public bool Verify { get; init; } = true;

    /// <summary>
    /// Rename the file to a random name before deleting it.
    /// </summary>
    public bool RenameBeforeDelete { get; init; } = true;

    /// <summary>
    /// Delete the file when passes complete (false = leave the overwritten file for inspection).
    /// </summary>
    public bool DeleteAfter { get; init; } = true;

    public int ChunkSize { get; init; } = 1 << 20;

    /// <summary>
    /// Single 0x00 pass (fast).
    /// </summary>
    public static ShredOptions Quick => new()
    {
        Passes = 1,
        PatternForPass = (_, _) => 0x00,
        Verify = false,
    };

    /// <summary>
    /// NIST SP 800-88 "Clear": one random pass with verification.
    /// </summary>
    public static ShredOptions NistClear => new()
    {
        Passes = 1,
        PatternForPass = null,
        Verify = true,
    };

    /// <summary>
    /// DoD 5220.22-M ECE: 0x00, 0xFF, random — with verification.
    /// </summary>
    public static ShredOptions Dod5220 => new()
    {
        Passes = 3,
        Verify = true,
        PatternForPass = (pass, _) => pass switch
        {
            0 => (byte)0x00,
            1 => (byte)0xFF,
            _ => null,
        },
    };
}
