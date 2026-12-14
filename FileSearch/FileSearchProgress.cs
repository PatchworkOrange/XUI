namespace XUI.FileSearch;

/// <summary>
/// Periodic scan progress (files examined so far / hits emitted so far).
/// </summary>
public sealed record FileSearchProgress(int ScannedFiles, int MatchedFiles);
