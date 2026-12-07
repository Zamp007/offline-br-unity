using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Automatically initializes the entire Offline Battle Royale match as soon as Play is pressed,
    /// requiring zero manual prefab or scene wiring.
    /// </summary>
    public class AutoSceneBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMatchBootstrapped()
        {
            if (Object.FindObjectOfType<GameManager>() != null) return;
            var go = new GameObject("OfflineBR_Bootstrap");
            go.AddComponent<AutoSceneBootstrap>();
        }

        private void Start()
        {
            if (GameManager.Instance != null) return;
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.InitializeMatch();
        }
    }
}
