using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Automatically boots into the 3D Interactive Lobby when the app opens on iOS or Desktop.
    /// </summary>
    public class AutoSceneBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (Object.FindObjectOfType<LobbyManager>() != null || Object.FindObjectOfType<GameManager>() != null)
                return;
            var go = new GameObject("OfflineBR_Bootstrap");
            go.AddComponent<AutoSceneBootstrap>();
        }

        private void Start()
        {
            if (LobbyManager.Instance != null || GameManager.Instance != null) return;
            var lobbyGo = new GameObject("LobbyManager");
            var lobby = lobbyGo.AddComponent<LobbyManager>();
            lobby.OpenLobby();
        }
    }
}
