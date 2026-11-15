using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AppRoot : MonoBehaviour
{
    private void Start()
    {
        SceneManager.LoadSceneAsync("Seance", LoadSceneMode.Single);
    }
}
