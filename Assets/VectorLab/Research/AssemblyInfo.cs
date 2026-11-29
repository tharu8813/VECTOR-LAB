using System.Runtime.CompilerServices;

// Research is its own assembly in Unity; the editor checks and the legacy
// runtime scripts still exercise its internal fixtures and helpers.
[assembly: InternalsVisibleTo("Assembly-CSharp")]
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]
