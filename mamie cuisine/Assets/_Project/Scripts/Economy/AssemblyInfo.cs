using System.Runtime.CompilerServices;

// Allow test assembly to access internal test hooks (_getTimestamp, _getToday delegates)
[assembly: InternalsVisibleTo("MamieCuisine.Tests.EditMode")]
