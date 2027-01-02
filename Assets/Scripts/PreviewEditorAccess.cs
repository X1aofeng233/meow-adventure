#if UNITY_EDITOR
// Let the scene preview use the same internal PipePath and PortalScope as Play.
// No editor dependency, attribute or executable code is included in the player.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif
