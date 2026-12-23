namespace CicdLight;

/// <summary>Stan ostatniego deploymentu w jednym środowisku release'u; <see cref="Health.Unknown"/> oznacza brak deploymentu.</summary>
public record ReleaseEnvironmentInfo(string Name, Health Health);
