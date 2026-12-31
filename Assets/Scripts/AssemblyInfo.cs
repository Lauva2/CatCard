#if UNITY_EDITOR
using System.Runtime.CompilerServices;

// Allow the editor validation menu to exercise the same saved turns and
// practice rules as the player without exposing a new runtime API.
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif
